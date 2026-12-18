using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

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
    private readonly XFileDialog _fileDialog = new();
    private readonly XMessageBox _messageBox = new();
    internal readonly ConcurrentDictionary<nuint, XWindow> Windows = new();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon()
        => new XTrayIcon(this);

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
    /// 初始化 <see cref="XApplication"/> 类的新实例并连接到默认 X11 显示服务器。
    /// </summary>
    /// <param name="dispatcher">可选的调度器实例。</param>
    /// <exception cref="InvalidOperationException">当无法打开 X11 显示连接时抛出。</exception>
    public XApplication(Dispatcher? dispatcher = null)
        : base(dispatcher)
    {
        Display = X11.XOpenDisplay(null);
        if (Display is 0)
            throw new InvalidOperationException("无法连接到 X11 显示服务器。");

        _clipboard = new(this);
    }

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
                if (xevent.Type is X11.SelectionRequest)
                    _clipboard.ProcessSelectionRequest(in xevent.SelectionRequest);
                else if (Windows.TryGetValue(xevent.Any.Window, out var window))
                    window.ProcessEvent(in xevent);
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
        X11.XRRMonitorInfo* xMonitors = X11.XRRGetMonitors(Display, root, true, out int count);
        if (xMonitors is not null)
        {
            try
            {
                for (int i = 0; i < count; i++)
                {
                    X11.XRRMonitorInfo info = xMonitors[i];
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
    public override void Shutdown()
        => _cancellationTokenSource.Cancel();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clipboard.Dispose();
            _cancellationTokenSource.Dispose();
        }

        if (Display is not 0)
        {
            _ = X11.XCloseDisplay(Display);
            Display = 0;
        }

        base.Dispose(disposing);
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

            using Process? process = Process.Start(startInfo);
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
