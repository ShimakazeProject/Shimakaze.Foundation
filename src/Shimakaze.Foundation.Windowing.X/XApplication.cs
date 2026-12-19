using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Linux.Common;
using Shimakaze.Foundation.Windowing.Threading;
using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 X11 (Xlib) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class XApplication : Application
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly XClipboard _clipboard;
    private readonly Dictionary<int, (int KeyCode, uint Modifiers, Key Key, KeyModifiers KeyModifiers)> _hotkeys = [];
    internal readonly ConcurrentDictionary<nuint, XWindow> Windows = new();
    private Process? _themeMonitorProcess;
    private SystemTheme _lastTheme;

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => XdgPortalFileDialog.Instance;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => XdgNotificationMessageBox.Instance;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon()
        => new XdgTrayIcon(Dispatcher);

    /// <inheritdoc />
    public override SystemTheme SystemTheme
    {
        get
        {
            string? colorScheme = RunGSettings("get org.gnome.desktop.interface color-scheme");
            if (colorScheme is not null)
            {
                if (colorScheme.Contains("prefer-dark", StringComparison.OrdinalIgnoreCase))
                    return SystemTheme.Dark;

                if (colorScheme.Contains("prefer-light", StringComparison.OrdinalIgnoreCase)
                    || colorScheme.Contains("default", StringComparison.OrdinalIgnoreCase))
                {
                    return SystemTheme.Light;
                }
            }

            string? gtkTheme = RunGSettings("get org.gnome.desktop.interface gtk-theme");
            if (gtkTheme is not null)
            {
                return gtkTheme.Contains("dark", StringComparison.OrdinalIgnoreCase)
                    ? SystemTheme.Dark
                    : SystemTheme.Light;
            }

            return SystemTheme.Unknown;
        }
    }

    /// <summary>
    /// 获取当前应用程序关联的 X11 Display 句柄。
    /// </summary>
    internal nint Display { get; private set; }

    /// <summary>
    /// 获取当前应用程序关联的 XIM 输入法句柄。
    /// </summary>
    internal nint InputMethod { get; private set; }

    /// <summary>
    /// 初始化 <see cref="XApplication"/> 类的新实例并连接到默认 X11 显示服务器。
    /// </summary>
    /// <exception cref="InvalidOperationException">当无法打开 X11 显示连接时抛出。</exception>
    public XApplication()
        : base()
    {
        Display = X11.XOpenDisplay(null);
        if (Display is 0)
            throw new InvalidOperationException("无法连接到 X11 显示服务器。");

        _clipboard = new(this);
        _ = X11.setlocale(0, string.Empty);
        _ = X11.XSetLocaleModifiers(string.Empty);
        InputMethod = X11.XOpenIM(Display, 0, 0, 0);
        _lastTheme = SystemTheme;
        StartThemeMonitor();
    }

    /// <summary>
    /// 向 <see cref="WindowingPlatform"/> 注册 X11 后端。
    /// </summary>
    public static void Initialize()
        => WindowingPlatform.Register(
            "X11",
            static () => OperatingSystem.IsLinux() && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")),
            static () => OperatingSystem.IsLinux()
                ? new XApplication()
                : throw new PlatformNotSupportedException());

    /// <inheritdoc />
    public override Window CreateWindow() => new XWindow();

    /// <inheritdoc />
    public override void Run()
    {
        while (!_cancellationTokenSource.IsCancellationRequested)
        {
            bool worked = false;

            if (Dispatcher.Dequeue(out var task))
            {
                worked = true;
                if (!task.CancellationToken.IsCancellationRequested)
                    task.Invoke();
            }

            if (Display is not 0 && X11.XPending(Display) > 0)
            {
                worked = true;
                _ = X11.XNextEvent(Display, out var xevent);
                bool imeEnabled = !Windows.TryGetValue(xevent.Any.Window, out var imeWindow) || imeWindow.IsImeEnabled;
                if (imeEnabled && X11.XFilterEvent(ref xevent, 0))
                    continue;

                if (xevent.Type is X11.SelectionRequest)
                {
                    _clipboard.ProcessSelectionRequest(in xevent.SelectionRequest);
                }
                else if (xevent.Type is X11.KeyPress
                    && xevent.Any.Window == X11.XDefaultRootWindow(Display))
                {
                    HandleRootKeyPress(in xevent.Key);
                }
                else if (Windows.TryGetValue(xevent.Any.Window, out var window))
                {
                    window.ProcessEvent(in xevent);
                }
            }

            if (!worked)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    public override unsafe IReadOnlyList<MonitorInfo> GetMonitors()
    {
        if (Display is 0)
            return [];

        List<MonitorInfo> monitors = [];
        nuint root = X11.XDefaultRootWindow(Display);
        var xMonitors = X11.XRRGetMonitors(Display, root, true, out int count);
        if (xMonitors is not null)
        {
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var info = xMonitors[i];
                    string name = string.Empty;
                    if (info.Name is not 0)
                    {
                        nint namePtr = X11.XGetAtomName(Display, info.Name);
                        if (namePtr is not 0)
                        {
                            name = Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
                            _ = X11.XFree(namePtr);
                        }
                    }

                    Rectangle bounds = new(info.X, info.Y, info.Width, info.Height);
                    monitors.Add(new MonitorInfo
                    {
                        Handle = (nint)info.Name,
                        Name = name,
                        Bounds = bounds,
                        WorkingArea = bounds,
                        IsPrimary = info.Primary is not 0
                    });
                }
            }
            finally
            {
                X11.XRRFreeMonitors(xMonitors);
            }

            if (monitors.Count is not 0)
                return monitors;
        }

        int screen = X11.XDefaultScreen(Display);
        int width = X11.XDisplayWidth(Display, screen);
        int height = X11.XDisplayHeight(Display, screen);
        Rectangle screenBounds = new(0, 0, width, height);
        monitors.Add(new MonitorInfo
        {
            Handle = (nint)root,
            Name = $"Screen {screen}",
            Bounds = screenBounds,
            WorkingArea = screenBounds,
            IsPrimary = true
        });
        return monitors;
    }

    /// <inheritdoc />
    public override bool RegisterHotkey(int id, Key key, KeyModifiers modifiers)
    {
        if (Display is 0 || _hotkeys.ContainsKey(id))
            return false;

        nuint keySym = MapKeyToKeySym(key);
        if (keySym is 0)
            return false;

        byte keycode = X11.XKeysymToKeycode(Display, keySym);
        if (keycode is 0)
            return false;

        uint xMods = MapModifiersToX11(modifiers);
        nuint root = X11.XDefaultRootWindow(Display);
        const uint lockMask = 1u << 1; // CapsLock
        const uint mod2Mask = 1u << 4; // NumLock
        _ = X11.XGrabKey(Display, keycode, xMods, root, true, 1, 1);
        _ = X11.XGrabKey(Display, keycode, xMods | lockMask, root, true, 1, 1);
        _ = X11.XGrabKey(Display, keycode, xMods | mod2Mask, root, true, 1, 1);
        _ = X11.XGrabKey(Display, keycode, xMods | lockMask | mod2Mask, root, true, 1, 1);
        _ = X11.XFlush(Display);
        _hotkeys[id] = (keycode, xMods, key, modifiers);
        return true;
    }

    /// <inheritdoc />
    public override bool UnregisterHotkey(int id)
    {
        if (Display is 0 || !_hotkeys.Remove(id, out var entry))
            return false;

        nuint root = X11.XDefaultRootWindow(Display);
        const uint lockMask = 1u << 1; // CapsLock
        const uint mod2Mask = 1u << 4; // NumLock
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | lockMask, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | mod2Mask, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | lockMask | mod2Mask, root);
        _ = X11.XFlush(Display);
        return true;
    }

    /// <inheritdoc />
    public override void Shutdown()
        => _cancellationTokenSource.Cancel();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopThemeMonitor();
            _clipboard.Dispose();
            _cancellationTokenSource.Dispose();
        }

        if (InputMethod is not 0)
        {
            _ = X11.XCloseIM(InputMethod);
            InputMethod = 0;
        }

        if (Display is not 0)
        {
            _ = X11.XCloseDisplay(Display);
            Display = 0;
        }

        base.Dispose(disposing);
    }

    private void HandleRootKeyPress(in X11.XKeyEvent keyEvent)
    {
        uint state = keyEvent.State & 0x4Du;
        foreach (var (id, entry) in _hotkeys)
        {
            if (entry.KeyCode == (int)keyEvent.Keycode && entry.Modifiers == state)
            {
                OnHotkeyPressed(new(id, entry.Key, entry.KeyModifiers));
                break;
            }
        }
    }

    private static uint MapModifiersToX11(KeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(KeyModifiers.Shift))
            result |= 1u;
        if (modifiers.HasFlag(KeyModifiers.Control))
            result |= 4u;
        if (modifiers.HasFlag(KeyModifiers.Alt))
            result |= 8u;
        if (modifiers.HasFlag(KeyModifiers.Super))
            result |= 64u;
        return result;
    }

    private static nuint MapKeyToKeySym(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
            return (nuint)('a' + (key - Key.A));
        if (key is >= Key.F1 and <= Key.F12)
            return (nuint)(0xFFBE + (key - Key.F1));
        if (key is Key.Escape)
            return 0xFF1B;
        if (key is Key.Enter)
            return 0xFF0D;
        if (key is Key.Tab)
            return 0xFF09;
        if (key is Key.Space)
            return 0x0020;
        if (key is Key.Backspace)
            return 0xFF08;
        return 0;
    }

    private void StartThemeMonitor()
    {
        try
        {
            ProcessStartInfo startInfo = new("gsettings", "monitor org.gnome.desktop.interface")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var process = Process.Start(startInfo);
            if (process is null)
                return;

            _themeMonitorProcess = process;
            Thread thread = new(() =>
            {
                try
                {
                    while (!_cancellationTokenSource.IsCancellationRequested && !process.HasExited)
                    {
                        string? line = process.StandardOutput.ReadLine();
                        if (line is null)
                            break;

                        if (line.StartsWith("color-scheme:", StringComparison.OrdinalIgnoreCase)
                            || line.StartsWith("gtk-theme:", StringComparison.OrdinalIgnoreCase))
                        {
                            var current = SystemTheme;
                            if (current != _lastTheme)
                            {
                                _lastTheme = current;
                                _ = Dispatcher.InvokeAsync(DispatcherPriority.Normal, () => OnSystemThemeChanged(new(current)));
                            }
                        }
                    }
                }
                catch
                {
                    // Monitor stopped during shutdown.
                }
            })
            {
                IsBackground = true,
                Name = "X11 Theme Monitor"
            };
            thread.Start();
        }
        catch
        {
            // gsettings not available on this desktop.
        }
    }

    private void StopThemeMonitor()
    {
        var process = Interlocked.Exchange(ref _themeMonitorProcess, null);
        if (process is null)
            return;

        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Ignore shutdown races.
        }
        finally
        {
            process.Dispose();
        }
    }

    private static string? RunGSettings(string arguments)
    {
        try
        {
            ProcessStartInfo startInfo = new("gsettings", arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process is null)
                return null;

            string output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            return process.ExitCode is 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }
}