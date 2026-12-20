using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Linux.Common;
using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 X11 (Xlib) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class XApplication : Application
{
    private const short PollIn = 0x0001;
    private const int EfdNonblock = 0x00000800;
    private const int EfdCloexec = 0x00080000;
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private int _wakeEventFd = -1;
    private readonly XClipboard _clipboard;
    private readonly Dictionary<int, (int KeyCode, uint Modifiers, Key Key, KeyModifiers KeyModifiers)> _hotkeys = [];
    internal readonly ConcurrentDictionary<nuint, XWindow> Windows = new();
    private readonly XdgPortalTheme _themeMonitor;

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => XdgPortalFileDialog.Instance;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => XdgNotificationMessageBox.Instance;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon()
        => new XdgTrayIcon();

    /// <inheritdoc />
    public override SystemTheme SystemTheme => XdgPortalTheme.GetCurrentTheme();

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

        try
        {
            _wakeEventFd = X11.EventFd(0, EfdNonblock | EfdCloexec);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            _wakeEventFd = -1;
        }

        _clipboard = new(this);
        X11.setlocale(0, string.Empty);
        X11.XSetLocaleModifiers(string.Empty);
        InputMethod = X11.XOpenIM(Display, 0, 0, 0);
        _themeMonitor = new(theme => OnSystemThemeChanged(new(theme)));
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
    public override ApplicationCapabilities Capabilities { get; } =
        ApplicationCapabilities.Clipboard
        | ApplicationCapabilities.GlobalHotkey
        | ApplicationCapabilities.Monitors
        | XdgDBusLoop.Instance.GetAvailableCapabilities(includeGlobalShortcuts: false);

    /// <inheritdoc />
    protected override Window CreateWindowCore() => new XWindow();

    /// <inheritdoc />
    protected override void RunCore()
    {
        var budget = TimeSpan.FromMilliseconds(8);
        unsafe
        {
            X11.PollFd* pollFds = stackalloc X11.PollFd[2];
            while (!_cancellationTokenSource.IsCancellationRequested)
            {
                bool worked = ProcessDispatcherQueue(budget);

                while (Display is not 0 && X11.XPending(Display) > 0)
                {
                    worked = true;
                    X11.XNextEvent(Display, out var xevent);
                    bool imeEnabled = !Windows.TryGetValue(xevent.Any.Window, out var imeWindow) || imeWindow.IsImeEnabled;
                    if (imeEnabled && X11.XFilterEvent(ref xevent, 0))
                        continue;

                    if (xevent.Type is XEventType.SelectionRequest)
                    {
                        _clipboard.ProcessSelectionRequest(in xevent.SelectionRequest);
                    }
                    else if (xevent.Type is XEventType.KeyPress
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
                {
                    if (_wakeEventFd >= 0 && Display is not 0)
                    {
                        pollFds[0] = new()
                        {
                            Fd = X11.XConnectionNumber(Display),
                            Events = PollIn,
                        };
                        pollFds[1] = new()
                        {
                            Fd = _wakeEventFd,
                            Events = PollIn,
                        };

                        if (X11.Poll(pollFds, 2, -1) > 0 && (pollFds[1].Revents & PollIn) != 0)
                        {
                            ulong value = 0;
                            _ = X11.Read(_wakeEventFd, &value, sizeof(ulong));
                        }
                    }
                    else
                    {
                        Thread.Sleep(1);
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    protected override unsafe void WakeUpMainLoop()
    {
        if (_wakeEventFd >= 0)
        {
            ulong value = 1;
            _ = X11.Write(_wakeEventFd, &value, sizeof(ulong));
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

                    LogicalRect bounds = new(info.X, info.Y, info.Width, info.Height);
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
        LogicalRect screenBounds = new(0, 0, width, height);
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
    protected override bool RegisterHotkeyCore(int id, Key key, KeyModifiers modifiers)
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
        X11.XGrabKey(Display, keycode, xMods, root, true, 1, 1);
        X11.XGrabKey(Display, keycode, xMods | lockMask, root, true, 1, 1);
        X11.XGrabKey(Display, keycode, xMods | mod2Mask, root, true, 1, 1);
        X11.XGrabKey(Display, keycode, xMods | lockMask | mod2Mask, root, true, 1, 1);
        _ = X11.XFlush(Display);
        _hotkeys[id] = (keycode, xMods, key, modifiers);
        return true;
    }

    /// <inheritdoc />
    protected override void UnregisterHotkeyCore(int id)
    {
        if (Display is 0 || !_hotkeys.Remove(id, out var entry))
            return;

        nuint root = X11.XDefaultRootWindow(Display);
        const uint lockMask = 1u << 1; // CapsLock
        const uint mod2Mask = 1u << 4; // NumLock
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | lockMask, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | mod2Mask, root);
        _ = X11.XUngrabKey(Display, entry.KeyCode, entry.Modifiers | lockMask | mod2Mask, root);
        _ = X11.XFlush(Display);
    }

    /// <inheritdoc />
    protected override void ShutdownCore()
        => _cancellationTokenSource.Cancel();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _themeMonitor.Dispose();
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

        if (_wakeEventFd >= 0)
        {
            _ = X11.Close(_wakeEventFd);
            _wakeEventFd = -1;
        }

        base.Dispose(disposing);
    }

    private void HandleRootKeyPress(in XKeyEvent keyEvent)
    {
        uint state = keyEvent.State & 0x4Du;
        foreach (var (id, entry) in _hotkeys)
        {
            if (entry.KeyCode == (int)keyEvent.Keycode && entry.Modifiers == state)
            {
                RaiseHotkey(id);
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

#pragma warning disable IDE0072 // 仅映射 X11 支持的按键子集
    private static nuint MapKeyToKeySym(Key key) => key switch
#pragma warning restore IDE0072
    {
        >= Key.A and <= Key.Z => (nuint)('a' + (key - Key.A)),
        >= Key.D1 and <= Key.D9 => (nuint)('1' + (key - Key.D1)),
        Key.D0 => '0',
        >= Key.F1 and <= Key.F12 => (nuint)(0xFFBE + (key - Key.F1)),
        >= Key.F13 and <= Key.F24 => (nuint)(0xFFCA + (key - Key.F13)),
        Key.Escape => 0xFF1B,
        Key.Enter => 0xFF0D,
        Key.Tab => 0xFF09,
        Key.Space => 0x0020,
        Key.Backspace => 0xFF08,
        Key.Left => 0xFF51,
        Key.Up => 0xFF52,
        Key.Right => 0xFF53,
        Key.Down => 0xFF54,
        Key.Home => 0xFF50,
        Key.End => 0xFF57,
        Key.PageUp => 0xFF55,
        Key.PageDown => 0xFF56,
        Key.Insert => 0xFF63,
        Key.Delete => 0xFFFF,
        Key.Minus => 0x002D,
        Key.Equal => 0x003D,
        Key.LeftBracket => 0x005B,
        Key.RightBracket => 0x005D,
        Key.Backslash => 0x005C,
        Key.Semicolon => 0x003B,
        Key.Apostrophe => 0x0027,
        Key.Grave => 0x0060,
        Key.Comma => 0x002C,
        Key.Period => 0x002E,
        Key.Slash => 0x002F,
        Key.PrintScreen => 0xFF61,
        Key.ScrollLock => 0xFF14,
        Key.Pause => 0xFF13,
        _ => 0,
    };
}