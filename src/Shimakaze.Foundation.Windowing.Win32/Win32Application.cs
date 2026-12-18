using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 消息循环的 <see cref="Application"/> 实现。
/// </summary>
/// <remarks>
/// 初始化 <see cref="Win32Application"/> 类的新实例。
/// </remarks>
/// <param name="dispatcher">可选的调度器实例。</param>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class Win32Application(Dispatcher? dispatcher = null) : Application(dispatcher)
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly Win32Clipboard _clipboard = new();
    private readonly Win32FileDialog _fileDialog = new();
    private readonly Win32MessageBox _messageBox = new();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override unsafe IReadOnlyList<MonitorInfo> GetMonitors()
    {
        List<MonitorInfo> monitors = [];
        GCHandle handle = GCHandle.Alloc(monitors);
        try
        {
            PInvoke.EnumDisplayMonitors(
                HDC.Null,
                null,
                MonitorEnumProc,
                new LPARAM(GCHandle.ToIntPtr(handle)));
        }
        finally
        {
            handle.Free();
        }

        return monitors;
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

            if (PInvoke.PeekMessage(
                out var message,
                HWND.Null,
                0,
                0,
                PEEK_MESSAGE_REMOVE_TYPE.PM_REMOVE))
            {
                worked = true;
                if (message.message is PInvoke.WM_QUIT)
                    break;

                PInvoke.TranslateMessage(message);
                PInvoke.DispatchMessage(message);
            }

            if (!worked)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    public override void Shutdown()
    {
        _cancellationTokenSource.Cancel();
        PInvoke.PostQuitMessage(0);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellationTokenSource.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// 枚举显示器的原生回调函数。
    /// </summary>
    private static unsafe BOOL MonitorEnumProc(HMONITOR hMonitor, HDC hdc, RECT* lprcMonitor, LPARAM dwData)
    {
        if (GCHandle.FromIntPtr(dwData.Value).Target is not List<MonitorInfo> monitors)
            return false;

        MONITORINFOEXW info = new()
        {
            monitorInfo = new MONITORINFO
            {
                cbSize = (uint)Unsafe.SizeOf<MONITORINFOEXW>()
            }
        };

        if (!PInvoke.GetMonitorInfo(hMonitor, (MONITORINFO*)&info))
            return true;

        string name = info.szDevice.ToString();
        Rectangle bounds = Rectangle.FromLTRB(
            info.monitorInfo.rcMonitor.left,
            info.monitorInfo.rcMonitor.top,
            info.monitorInfo.rcMonitor.right,
            info.monitorInfo.rcMonitor.bottom);
        Rectangle workingArea = Rectangle.FromLTRB(
            info.monitorInfo.rcWork.left,
            info.monitorInfo.rcWork.top,
            info.monitorInfo.rcWork.right,
            info.monitorInfo.rcWork.bottom);
        bool isPrimary = (info.monitorInfo.dwFlags & 1u) is not 0;

        double scaleFactor = 1.0;
        if (OperatingSystem.IsWindowsVersionAtLeast(8, 1)
            && PInvoke.GetDpiForMonitor(hMonitor, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, out uint dpiX, out _).Succeeded)
        {
            scaleFactor = dpiX / 96.0;
        }

        int refreshRate = 0;
        DEVMODEW devMode = new()
        {
            dmSize = (ushort)Unsafe.SizeOf<DEVMODEW>()
        };
        if (PInvoke.EnumDisplaySettings(name, ENUM_DISPLAY_SETTINGS_MODE.ENUM_CURRENT_SETTINGS, ref devMode))
            refreshRate = (int)devMode.dmDisplayFrequency;

        monitors.Add(new MonitorInfo
        {
            Handle = (nint)hMonitor.Value,
            Name = name,
            Bounds = bounds,
            WorkingArea = workingArea,
            ScaleFactor = scaleFactor,
            RefreshRate = refreshRate,
            IsPrimary = isPrimary
        });

        return true;
    }
}
