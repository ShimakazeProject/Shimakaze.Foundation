using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Microsoft.Win32;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 消息循环的 <see cref="Application"/> 实现。
/// </summary>
/// <remarks>
/// 初始化 <see cref="Win32Application"/> 类的新实例。
/// </remarks>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class Win32Application : Application
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly Win32Clipboard _clipboard = new();
    private readonly Win32FileDialog _fileDialog = new();
    private readonly Win32MessageBox _messageBox = new();
    private readonly Dictionary<int, (Key Key, KeyModifiers Modifiers)> _hotkeys = [];
    private SystemTheme _lastTheme = ReadSystemTheme();

    /// <inheritdoc />
    public override SystemTheme SystemTheme => ReadSystemTheme();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => new Win32TrayIcon();

    /// <inheritdoc />
    public override unsafe IReadOnlyList<MonitorInfo> GetMonitors()
    {
        List<MonitorInfo> monitors = [];
        var handle = GCHandle.Alloc(monitors);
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

    /// <summary>
    /// 初始化 <see cref="Win32Application"/> 类的新实例。
    /// </summary>
    public Win32Application()
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 15063))
            _ = PInvoke.SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        else if (OperatingSystem.IsWindowsVersionAtLeast(8, 1))
            _ = PInvoke.SetProcessDpiAwareness(PROCESS_DPI_AWARENESS.PROCESS_PER_MONITOR_DPI_AWARE);
        else if (OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            _ = PInvoke.SetProcessDPIAware();
    }

    /// <summary>
    /// 向 <see cref="WindowingPlatform"/> 注册 Win32 后端。
    /// </summary>
    public static void Initialize()
        => WindowingPlatform.Register(
            "Win32",
            OperatingSystem.IsWindows,
            static () => OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600)
                ? new Win32Application()
                : throw new PlatformNotSupportedException());

    /// <inheritdoc />
    public override Window CreateWindow() => new Win32Window();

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

                if (message.message is PInvoke.WM_HOTKEY)
                {
                    int id = (int)message.wParam.Value;
                    if (_hotkeys.TryGetValue(id, out var hotkey))
                        OnHotkeyPressed(new(id, hotkey.Key, hotkey.Modifiers));
                }

                PInvoke.TranslateMessage(message);
                PInvoke.DispatchMessage(message);
            }

            if (!worked)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    public override bool RegisterHotkey(int id, Key key, KeyModifiers modifiers)
    {
        var winModifiers = HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        if ((modifiers & KeyModifiers.Alt) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_ALT;
        if ((modifiers & KeyModifiers.Control) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_CONTROL;
        if ((modifiers & KeyModifiers.Shift) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_SHIFT;
        if ((modifiers & KeyModifiers.Super) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_WIN;

        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            return false;

        uint vk = MapKeyToVirtualKey(key);
        if (vk is 0 || !PInvoke.RegisterHotKey(HWND.Null, id, winModifiers, vk))
            return false;

        _hotkeys[id] = (key, modifiers);
        return true;
    }

    private static uint MapKeyToVirtualKey(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
            return (uint)(0x41 + (key - Key.A));
        if (key is >= Key.D1 and <= Key.D9)
            return (uint)(0x31 + (key - Key.D1));
        if (key is Key.D0)
            return 0x30;
        if (key is >= Key.F1 and <= Key.F12)
            return (uint)(0x70 + (key - Key.F1));
        if (key is >= Key.F13 and <= Key.F24)
            return (uint)(0x7C + (key - Key.F13));
        if (key is Key.Space)
            return 0x20;
        if (key is Key.Enter)
            return 0x0D;
        if (key is Key.Escape)
            return 0x1B;
        if (key is Key.Tab)
            return 0x09;
        if (key is Key.Backspace)
            return 0x08;
        return 0;
    }

    /// <inheritdoc />
    public override bool UnregisterHotkey(int id)
    {
        _hotkeys.Remove(id);
        return PInvoke.UnregisterHotKey(HWND.Null, id);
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
    /// 检查系统主题是否发生变化并触发 <see cref="Application.SystemThemeChanged"/> 事件。
    /// </summary>
    internal void NotifyThemeChanged()
    {
        var current = ReadSystemTheme();
        if (current == _lastTheme)
            return;

        _lastTheme = current;
        OnSystemThemeChanged(new(current));
    }

    /// <summary>
    /// 从 Windows 注册表读取当前系统应用主题。
    /// </summary>
    /// <returns>
    /// 当前系统主题枚举值。
    /// </returns>
    private static SystemTheme ReadSystemTheme()
        => Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme",
            null) switch
        {
            0 => SystemTheme.Dark,
            1 => SystemTheme.Light,
            _ => SystemTheme.Unknown
        };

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
        var bounds = Rectangle.FromLTRB(
            info.monitorInfo.rcMonitor.left,
            info.monitorInfo.rcMonitor.top,
            info.monitorInfo.rcMonitor.right,
            info.monitorInfo.rcMonitor.bottom);
        var workingArea = Rectangle.FromLTRB(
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