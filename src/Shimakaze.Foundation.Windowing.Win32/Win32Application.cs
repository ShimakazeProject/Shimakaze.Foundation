using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Win32;

using Shimakaze.Foundation.Windowing.Input;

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
[SupportedOSPlatform("windows5.1.2600")]
public sealed partial class Win32Application : Application
{
    private const uint WmWakeUp = 0x8000 + 1; // WM_APP + 1
    private const string HiddenWindowClassName = "Shimakaze.Foundation.Win32.HiddenMessageWindow";
    private static readonly TimeSpan DispatcherBudget = TimeSpan.FromMilliseconds(8);

    private readonly Win32Clipboard _clipboard = new();
    private readonly Win32FileDialog _fileDialog = new();
    private readonly Win32MessageBox _messageBox = new();
    private readonly HWND _hiddenWindow;
    private SystemTheme _lastTheme = ReadSystemTheme();

    /// <summary>
    /// 获取当前进程的模块实例句柄（<c>HINSTANCE</c>）。
    /// </summary>
    internal HINSTANCE Instance { get; }

    /// <inheritdoc />
    public override ApplicationCapabilities Capabilities =>
        ApplicationCapabilities.Clipboard
        | ApplicationCapabilities.FileDialog
        | ApplicationCapabilities.MessageBox
        | ApplicationCapabilities.TrayIcon
        | ApplicationCapabilities.GlobalHotkey
        | ApplicationCapabilities.SystemTheme
        | ApplicationCapabilities.Monitors;

    /// <inheritdoc />
    public override SystemTheme SystemTheme => _lastTheme;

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
                &MonitorEnumProc,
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
            PInvoke.SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        else if (OperatingSystem.IsWindowsVersionAtLeast(8, 1))
            PInvoke.SetProcessDpiAwareness(PROCESS_DPI_AWARENESS.PROCESS_PER_MONITOR_DPI_AWARE);
        else if (OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            PInvoke.SetProcessDPIAware();

        var hInstance = PInvoke.GetModuleHandle((PCWSTR)null);
        Instance = Unsafe.BitCast<HMODULE, HINSTANCE>(hInstance);

        _hiddenWindow = CreateHiddenWindow();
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
    protected override Window CreateWindowCore() => new Win32Window();

    /// <inheritdoc />
    protected override void RunCore()
    {
        while (PInvoke.GetMessage(out var message, HWND.Null, 0, 0))
        {
            PInvoke.TranslateMessage(message);
            PInvoke.DispatchMessage(message);
        }
    }

    /// <inheritdoc />
    protected override void WakeUpMainLoop()
    {
        if (!_hiddenWindow.IsNull)
            PInvoke.PostMessage(_hiddenWindow, WmWakeUp, default, default);
    }

    /// <inheritdoc />
    protected override bool RegisterHotkeyCore(int id, Key key, KeyModifiers modifiers)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            return false;

        var winModifiers = HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        if ((modifiers & KeyModifiers.Alt) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_ALT;
        if ((modifiers & KeyModifiers.Control) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_CONTROL;
        if ((modifiers & KeyModifiers.Shift) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_SHIFT;
        if ((modifiers & KeyModifiers.Super) is not 0)
            winModifiers |= HOT_KEY_MODIFIERS.MOD_WIN;

        uint vk = Win32Input.ToVirtualKey(key);
        return vk is not 0 && PInvoke.RegisterHotKey(_hiddenWindow, id, winModifiers, vk);
    }

    /// <inheritdoc />
    protected override void UnregisterHotkeyCore(int id)
        => PInvoke.UnregisterHotKey(_hiddenWindow, id);

    /// <inheritdoc />
    protected override void ShutdownCore() => PInvoke.PostQuitMessage(0);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (!_hiddenWindow.IsNull)
            PInvoke.DestroyWindow(_hiddenWindow);

        base.Dispose(disposing);
    }

    private static unsafe HWND CreateHiddenWindow()
    {
        var hInstance = PInvoke.GetModuleHandle((PCWSTR)null);
        fixed (char* pClassName = HiddenWindowClassName)
        {
            WNDCLASSEXW wndClass = new()
            {
                cbSize = (uint)Unsafe.SizeOf<WNDCLASSEXW>(),
                lpfnWndProc = &HiddenWndProc,
                hInstance = hInstance,
                lpszClassName = pClassName
            };

            PInvoke.RegisterClassEx(in wndClass);

            return PInvoke.CreateWindowEx(
                0,
                HiddenWindowClassName,
                string.Empty,
                WINDOW_STYLE.WS_OVERLAPPEDWINDOW,
                0,
                0,
                0,
                0,
                HWND.Null,
                null,
                null,
                null);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static LRESULT HiddenWndProc(HWND hWnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        if (Current is Win32Application app)
        {
            switch (msg)
            {
                case WmWakeUp:
                    app.ProcessDispatcherQueue(DispatcherBudget);
                    if (app.HasPendingDispatcherTasks)
                        PInvoke.PostMessage(hWnd, WmWakeUp, default, default);
                    return default;

                case PInvoke.WM_SETTINGCHANGE:
                    app.NotifyThemeChanged();
                    return default;

                case PInvoke.WM_HOTKEY:
                    app.RaiseHotkey((int)wParam.Value);
                    return default;

                default:
                    break;
            }
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    /// <summary>
    /// 检查系统主题是否发生变化并触发 <see cref="Application.SystemThemeChanged"/> 事件。
    /// </summary>
    private void NotifyThemeChanged()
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
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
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
        bool isPrimary = (info.monitorInfo.dwFlags & 1u) is not 0;

        double scaleFactor = 1.0;
        if (OperatingSystem.IsWindowsVersionAtLeast(8, 1)
            && PInvoke.GetDpiForMonitor(hMonitor, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, out uint dpiX, out _).Succeeded)
        {
            scaleFactor = dpiX / 96.0;
        }

        double invScale = scaleFactor > 0 ? 1.0 / scaleFactor : 1.0;
        LogicalRect bounds = new(
            info.monitorInfo.rcMonitor.left * invScale,
            info.monitorInfo.rcMonitor.top * invScale,
            (info.monitorInfo.rcMonitor.right - info.monitorInfo.rcMonitor.left) * invScale,
            (info.monitorInfo.rcMonitor.bottom - info.monitorInfo.rcMonitor.top) * invScale);
        LogicalRect workingArea = new(
            info.monitorInfo.rcWork.left * invScale,
            info.monitorInfo.rcWork.top * invScale,
            (info.monitorInfo.rcWork.right - info.monitorInfo.rcWork.left) * invScale,
            (info.monitorInfo.rcWork.bottom - info.monitorInfo.rcWork.top) * invScale);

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