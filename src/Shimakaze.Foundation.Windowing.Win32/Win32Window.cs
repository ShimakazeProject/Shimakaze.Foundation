using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Win32;

using Shimakaze.Foundation.Windowing.Input;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.Input;
using Windows.Win32.UI.Input.Ime;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 原生窗口的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
public sealed unsafe partial class Win32Window : Window
{
    private readonly Win32Application _app;
    private HWND _hwnd;
    private WindowState _lastState = WindowState.Normal;
    private InputMode _inputMode = InputMode.Standard;
    private bool _isBorderless;
    private bool _isTopMost;
    private double _opacity = 1.0;
    private LogicalSize _minSize;
    private LogicalSize _maxSize;
    private bool _isFullscreen;
    private bool _isMouseInside;

    /// <summary>
    /// 获取或设置 Windows 11 窗口的系统背景材质（Win32 专有）。
    /// </summary>
    public Win32SystemBackdrop SystemBackdrop
    {
        get;
        set
        {
            field = value;
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
                return;

            int backdrop = (int)value;
            unsafe
            {
                PInvoke.DwmSetWindowAttribute(_hwnd, (DWMWINDOWATTRIBUTE)38, &backdrop, sizeof(int));
            }
        }
    } = Win32SystemBackdrop.Auto;
    private WINDOWPLACEMENT _savedPlacement = new() { length = (uint)Unsafe.SizeOf<WINDOWPLACEMENT>() };
    private WINDOW_STYLE _savedStyle;
    private HICON _customIcon;
    private HCURSOR _customCursor;
    private Win32TsfManager? _tsfManager;
    private bool _isImeEnabled = true;
    private char _pendingHighSurrogate;

    /// <summary>
    /// 初始化 <see cref="Win32Window"/> 类的新实例并创建底层 Win32 窗口。
    /// </summary>
    /// <param name="title">窗口标题。</param>
    /// <param name="width">窗口初始宽度（以像素为单位）。</param>
    /// <param name="height">窗口初始高度（以像素为单位）。</param>
    public Win32Window(string title = "Shimakaze Window", int width = PInvoke.CW_USEDEFAULT, int height = PInvoke.CW_USEDEFAULT)
    {
        if (Application.Current is not Win32Application app)
            throw new InvalidOperationException("当前应用程序不是 Win32Application 实例。");

        _app = app;
        EnsureWindowClassRegistered();

        var hInstance = _app.Instance;

        fixed (char* pClassName = WindowClassName)
        fixed (char* pTitle = title)
        {
            _hwnd = PInvoke.CreateWindowEx(
                0,
                pClassName,
                pTitle,
                WINDOW_STYLE.WS_OVERLAPPEDWINDOW,
                PInvoke.CW_USEDEFAULT,
                PInvoke.CW_USEDEFAULT,
                width,
                height,
                HWND.Null,
                HMENU.Null,
                hInstance,
                null);
        }

        if (_hwnd.IsNull)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        Windows[(nint)_hwnd.Value] = this;
        ApplySystemTheme();
        PInvoke.DragAcceptFiles(_hwnd, true);
        _tsfManager = new Win32TsfManager(
            _hwnd,
            OnImeCompositionStart,
            (text, cursor) => OnImeCompositionUpdate(new(text, cursor)),
            OnImeCompositionEnd,
            text => OnTextInput(new(text)));
    }

    /// <inheritdoc />
    public override IWindowNativeHandle NativeHandle => new Win32NativeHandle((nint)_hwnd.Value, (nint)_app.Instance.Value);

    /// <inheritdoc />
    public override ISoftwareWindowPresenter CreateSoftwarePresenter()
        => new Win32SoftwarePresenter(_hwnd);

    /// <inheritdoc />
    public override bool IsBorderless
    {
        get => _isBorderless;
        set
        {
            if (_isBorderless == value)
                return;

            _isBorderless = value;
            if (_isFullscreen)
                return;

            var style = (WINDOW_STYLE)PInvoke.GetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);
            style = value
                ? (style & ~WINDOW_STYLE.WS_OVERLAPPEDWINDOW) | WINDOW_STYLE.WS_POPUP
                : (style & ~WINDOW_STYLE.WS_POPUP) | WINDOW_STYLE.WS_OVERLAPPEDWINDOW;

            _ = PInvoke.SetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE, (int)style);
            PInvoke.SetWindowPos(
                _hwnd,
                HWND.Null,
                0,
                0,
                0,
                0,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE
                | SET_WINDOW_POS_FLAGS.SWP_NOSIZE
                | SET_WINDOW_POS_FLAGS.SWP_NOZORDER
                | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
        }
    }

    /// <inheritdoc />
    public override bool IsTopMost
    {
        get => _isTopMost;
        set
        {
            if (_isTopMost == value)
                return;

            _isTopMost = value;
            PInvoke.SetWindowPos(
                _hwnd,
                value ? new HWND((void*)-1) : new HWND((void*)-2),
                0,
                0,
                0,
                0,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE);
        }
    }

    /// <inheritdoc />
    public override double Opacity
    {
        get => _opacity;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            if (_opacity.Equals(clamped))
                return;

            _opacity = clamped;
            var exStyle = (WINDOW_EX_STYLE)PInvoke.GetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if (clamped < 1.0)
            {
                if ((exStyle & WINDOW_EX_STYLE.WS_EX_LAYERED) is 0)
                    _ = PInvoke.SetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (int)(exStyle | WINDOW_EX_STYLE.WS_EX_LAYERED));

                byte alpha = (byte)(clamped * 255);
                PInvoke.SetLayeredWindowAttributes(_hwnd, default, alpha, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA);
            }
            else if ((exStyle & WINDOW_EX_STYLE.WS_EX_LAYERED) is not 0)
            {
                _ = PInvoke.SetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (int)(exStyle & ~WINDOW_EX_STYLE.WS_EX_LAYERED));
            }
        }
    }

    /// <inheritdoc />
    public override LogicalSize MinSize
    {
        get => _minSize;
        set => _minSize = value;
    }

    /// <inheritdoc />
    public override LogicalSize MaxSize
    {
        get => _maxSize;
        set => _maxSize = value;
    }

    /// <inheritdoc />
    public override bool IsFullscreen
    {
        get => _isFullscreen;
        set
        {
            if (_isFullscreen == value)
                return;

            _isFullscreen = value;
            if (value)
            {
                _savedStyle = (WINDOW_STYLE)PInvoke.GetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);
                _savedPlacement.length = (uint)Unsafe.SizeOf<WINDOWPLACEMENT>();
                if (PInvoke.GetWindowPlacement(_hwnd, ref _savedPlacement))
                {
                    var monitor = PInvoke.MonitorFromWindow(_hwnd, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
                    MONITORINFO monitorInfo = new() { cbSize = (uint)Unsafe.SizeOf<MONITORINFO>() };
                    if (PInvoke.GetMonitorInfo(monitor, ref monitorInfo))
                    {
                        _ = PInvoke.SetWindowLong(
                            _hwnd,
                            WINDOW_LONG_PTR_INDEX.GWL_STYLE,
                            (int)((_savedStyle & ~WINDOW_STYLE.WS_OVERLAPPEDWINDOW) | WINDOW_STYLE.WS_POPUP));

                        var rc = monitorInfo.rcMonitor;
                        PInvoke.SetWindowPos(
                            _hwnd,
                            HWND.Null,
                            rc.left,
                            rc.top,
                            rc.right - rc.left,
                            rc.bottom - rc.top,
                            SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
                    }
                }
            }
            else
            {
                var restoredStyle = _isBorderless
                    ? (_savedStyle & ~WINDOW_STYLE.WS_OVERLAPPEDWINDOW) | WINDOW_STYLE.WS_POPUP
                    : (_savedStyle & ~WINDOW_STYLE.WS_POPUP) | WINDOW_STYLE.WS_OVERLAPPEDWINDOW;

                _ = PInvoke.SetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE, (int)restoredStyle);
                PInvoke.SetWindowPlacement(_hwnd, in _savedPlacement);
                PInvoke.SetWindowPos(
                    _hwnd,
                    HWND.Null,
                    0,
                    0,
                    0,
                    0,
                    SET_WINDOW_POS_FLAGS.SWP_NOMOVE
                    | SET_WINDOW_POS_FLAGS.SWP_NOSIZE
                    | SET_WINDOW_POS_FLAGS.SWP_NOZORDER
                    | SET_WINDOW_POS_FLAGS.SWP_NOOWNERZORDER
                    | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
            }
        }
    }

    /// <inheritdoc />
    public override string Title
    {
        get
        {
            EnsureNotDestroyed();
            int length = PInvoke.GetWindowTextLength(_hwnd);
            if (length <= 0)
                return string.Empty;

            Span<char> buffer = stackalloc char[length + 1];
            fixed (char* pBuffer = buffer)
            {
                int copied = PInvoke.GetWindowText(_hwnd, pBuffer, buffer.Length);
                return buffer[..copied].ToString();
            }
        }
        set
        {
            EnsureNotDestroyed();
            PInvoke.SetWindowText(_hwnd, value);
        }
    }

    /// <inheritdoc />
    public override WindowCapabilities Capabilities =>
        WindowCapabilities.Location
        | WindowCapabilities.Opacity
        | WindowCapabilities.TopMost
        | WindowCapabilities.Borderless
        | WindowCapabilities.Fullscreen
        | WindowCapabilities.MinMaxSize
        | WindowCapabilities.Icon
        | WindowCapabilities.CustomCursor
        | WindowCapabilities.MouseCapture
        | WindowCapabilities.Ime
        | WindowCapabilities.FileDrop;

    /// <inheritdoc />
    public override LogicalPoint Location
    {
        get
        {
            EnsureNotDestroyed();
            PInvoke.GetWindowRect(_hwnd, out var rect);
            double invScale = 1.0 / ScaleFactor;
            return new(rect.left * invScale, rect.top * invScale);
        }
        set
        {
            EnsureNotDestroyed();
            float scale = ScaleFactor;
            PInvoke.SetWindowPos(
                _hwnd,
                HWND.Null,
                (int)Math.Round(value.X * scale),
                (int)Math.Round(value.Y * scale),
                0,
                0,
                SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }
    }

    /// <inheritdoc />
    public override float ScaleFactor
    {
        get
        {
            if (_hwnd.IsNull)
                return 1.0f;

            uint dpi = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393)
                ? PInvoke.GetDpiForWindow(_hwnd)
                : 96u;
            return dpi is 0 ? 1.0f : dpi / 96.0f;
        }
    }

    /// <inheritdoc />
    public override LogicalSize Size
    {
        get
        {
            EnsureNotDestroyed();
            PInvoke.GetClientRect(_hwnd, out var rect);
            double invScale = 1.0 / ScaleFactor;
            return new((rect.right - rect.left) * invScale, (rect.bottom - rect.top) * invScale);
        }
        set
        {
            EnsureNotDestroyed();
            float scale = ScaleFactor;
            RECT rect = new()
            {
                right = (int)Math.Round(value.Width * scale),
                bottom = (int)Math.Round(value.Height * scale),
            };
            var style = (WINDOW_STYLE)PInvoke.GetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);
            var exStyle = (WINDOW_EX_STYLE)PInvoke.GetWindowLong(_hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            uint dpi = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393)
                ? PInvoke.GetDpiForWindow(_hwnd)
                : 96u;
            if (dpi is not 0 && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
                PInvoke.AdjustWindowRectExForDpi(ref rect, style, false, exStyle, dpi);
            else
                PInvoke.AdjustWindowRectEx(ref rect, style, false, exStyle);

            PInvoke.SetWindowPos(
                _hwnd,
                HWND.Null,
                0,
                0,
                rect.right - rect.left,
                rect.bottom - rect.top,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }
    }

    /// <inheritdoc />
    public override PixelSize ClientPixelSize
    {
        get
        {
            EnsureNotDestroyed();
            PInvoke.GetClientRect(_hwnd, out var rect);
            return new(rect.right - rect.left, rect.bottom - rect.top);
        }
    }

    /// <inheritdoc />
    public override bool IsVisible => !_hwnd.IsNull && PInvoke.IsWindowVisible(_hwnd);

    /// <inheritdoc />
    public override InputMode InputMode
    {
        get => _inputMode;
        set
        {
            EnsureNotDestroyed();
            if (_inputMode == value)
                return;

            _inputMode = value;
            UpdateRawInputRegistration(value);
        }
    }

    /// <inheritdoc />
    public override WindowState WindowState
    {
        get
        {
            EnsureNotDestroyed();
            if (PInvoke.IsIconic(_hwnd))
                return WindowState.Minimized;

            if (PInvoke.IsZoomed(_hwnd))
                return WindowState.Maximized;

            return WindowState.Normal;
        }
        set
        {
            switch (value)
            {
                case WindowState.Normal:
                    Restore();
                    break;
                case WindowState.Minimized:
                    Minimize();
                    break;
                case WindowState.Maximized:
                    Maximize();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, null);
            }
        }
    }

    /// <inheritdoc />
    public override void Show()
    {
        EnsureNotDestroyed();
        PInvoke.ShowWindow(_hwnd, SHOW_WINDOW_CMD.SW_SHOW);
    }

    /// <inheritdoc />
    public override void Hide()
    {
        EnsureNotDestroyed();
        PInvoke.ShowWindow(_hwnd, SHOW_WINDOW_CMD.SW_HIDE);
    }

    /// <inheritdoc />
    public override void Minimize()
    {
        EnsureNotDestroyed();
        PInvoke.ShowWindow(_hwnd, SHOW_WINDOW_CMD.SW_MINIMIZE);
    }

    /// <inheritdoc />
    public override void Maximize()
    {
        EnsureNotDestroyed();
        PInvoke.ShowWindow(_hwnd, SHOW_WINDOW_CMD.SW_MAXIMIZE);
    }

    /// <inheritdoc />
    public override void Restore()
    {
        EnsureNotDestroyed();
        PInvoke.ShowWindow(_hwnd, SHOW_WINDOW_CMD.SW_RESTORE);
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (!_hwnd.IsNull)
            PInvoke.PostMessage(_hwnd, PInvoke.WM_CLOSE, 0, 0);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (!_hwnd.IsNull)
        {
            Windows.TryRemove((nint)_hwnd.Value, out _);
            PInvoke.DestroyWindow(_hwnd);
            _hwnd = HWND.Null;
        }

        if (!_customIcon.IsNull)
        {
            PInvoke.DestroyIcon(_customIcon);
            _customIcon = HICON.Null;
        }

        if (!_customCursor.IsNull)
        {
            PInvoke.DestroyCursor(_customCursor);
            _customCursor = HCURSOR.Null;
        }

        _tsfManager?.Dispose();
        _tsfManager = null;

        base.Dispose(disposing);
    }

    [Conditional("DEBUG")]
    private void EnsureNotDestroyed() => ObjectDisposedException.ThrowIf(_hwnd.IsNull, this);

    private void ApplySystemTheme()
    {
        if (_hwnd.IsNull)
            return;

        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
            return;

        BOOL useDarkMode = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme",
            1) is 0;
        PInvoke.DwmSetWindowAttribute(
            _hwnd,
            DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE,
            &useDarkMode,
            (uint)sizeof(BOOL));
    }

    /// <inheritdoc />
    public override bool IsImeEnabled
    {
        get => _isImeEnabled;
        set
        {
            if (_isImeEnabled == value)
                return;

            _isImeEnabled = value;
            if (value)
            {
                PInvoke.ImmAssociateContextEx(_hwnd, HIMC.Null, 0x0010u); // IACE_DEFAULT
                _tsfManager?.OnSetFocus();
            }
            else
            {
                _tsfManager?.OnKillFocus();
                PInvoke.ImmAssociateContextEx(_hwnd, HIMC.Null, 0u);
            }
        }
    }

    /// <inheritdoc />
    public override void SetImePosition(LogicalPoint position) => _tsfManager?.SetImePosition(position);

    /// <inheritdoc />
    public override void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        var newIcon = CreateIconOrCursor(rgbaData, width, height, true, 0, 0);
        if (newIcon.IsNull)
            return;

        var oldIcon = _customIcon;
        _customIcon = newIcon;

        PInvoke.SendMessage(_hwnd, PInvoke.WM_SETICON, new WPARAM(PInvoke.ICON_BIG), new LPARAM((nint)newIcon.Value));
        PInvoke.SendMessage(_hwnd, PInvoke.WM_SETICON, new WPARAM(PInvoke.ICON_SMALL), new LPARAM((nint)newIcon.Value));

        if (!oldIcon.IsNull)
            PInvoke.DestroyIcon(oldIcon);
    }

    /// <inheritdoc />
    public override void SetCustomCursor(ReadOnlySpan<byte> rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
        var handle = CreateIconOrCursor(rgbaData, width, height, false, hotX, hotY);
        if (handle.IsNull)
            return;

        HCURSOR newCursor = new(handle.Value);
        var oldCursor = _customCursor;
        _customCursor = newCursor;

        PInvoke.SetCursor(newCursor);

        if (!oldCursor.IsNull)
            PInvoke.DestroyCursor(oldCursor);
    }

    /// <summary>
    /// 从 RGBA 像素数据创建 Win32 图标或光标句柄。
    /// </summary>
    /// <param name="rgbaData">
    /// RGBA 格式的像素字节数组。
    /// </param>
    /// <param name="width">
    /// 图像宽度（像素）。
    /// </param>
    /// <param name="height">
    /// 图像高度（像素）。
    /// </param>
    /// <param name="isIcon">
    /// 如果为 <see langword="true"/> 则创建图标；否则创建光标。
    /// </param>
    /// <param name="hotX">
    /// 光标热点 X 坐标。
    /// </param>
    /// <param name="hotY">
    /// 光标热点 Y 坐标。
    /// </param>
    /// <returns>
    /// 创建的 <see cref="HICON"/> 句柄；失败时返回 <see cref="HICON.Null"/>。
    /// </returns>
    internal static HICON CreateIconOrCursor(ReadOnlySpan<byte> rgbaData, int width, int height, bool isIcon, int hotX, int hotY)
    {
        if (width <= 0 || height <= 0 || rgbaData.Length < width * height * 4)
            return HICON.Null;

        BITMAPINFO bmi = new()
        {
            bmiHeader = new BITMAPINFOHEADER
            {
                biSize = (uint)Unsafe.SizeOf<BITMAPINFOHEADER>(),
                biWidth = width,
                biHeight = -height,
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0
            }
        };

        void* bits = null;
        var hbmColor = PInvoke.CreateDIBSection(HDC.Null, &bmi, DIB_USAGE.DIB_RGB_COLORS, &bits, HANDLE.Null, 0);
        if (hbmColor.IsNull || bits is null)
            return HICON.Null;

        byte* dst = (byte*)bits;
        int pixelCount = width * height;
        for (int i = 0; i < pixelCount; i++)
        {
            int offset = i * 4;
            dst[offset] = rgbaData[offset + 2];
            dst[offset + 1] = rgbaData[offset + 1];
            dst[offset + 2] = rgbaData[offset];
            dst[offset + 3] = rgbaData[offset + 3];
        }

        var hbmMask = PInvoke.CreateBitmap(width, height, 1, 1, null);
        if (hbmMask.IsNull)
        {
            PInvoke.DeleteObject(hbmColor);
            return HICON.Null;
        }

        try
        {
            ICONINFO iconInfo = new()
            {
                fIcon = isIcon,
                xHotspot = (uint)hotX,
                yHotspot = (uint)hotY,
                hbmMask = hbmMask,
                hbmColor = hbmColor
            };

            using var safeHandle = PInvoke.CreateIconIndirect(in iconInfo);
            if (safeHandle.IsInvalid)
                return HICON.Null;

            HICON result = new(safeHandle.DangerousGetHandle());
            safeHandle.SetHandleAsInvalid();
            return result;
        }
        finally
        {
            PInvoke.DeleteObject(hbmColor);
            PInvoke.DeleteObject(hbmMask);
        }
    }

    /// <summary>
    /// 处理 <c>WM_DROPFILES</c> 消息并触发 <see cref="Window.FileDrop"/> 事件。
    /// </summary>
    /// <param name="wParam">
    /// 包含 <see cref="HDROP"/> 句柄的 <see cref="WPARAM"/> 参数。
    /// </param>
    private void HandleDropFiles(WPARAM wParam)
    {
        HDROP hDrop = new((void*)wParam.Value);
        try
        {
            LogicalPoint location = default;
            if (PInvoke.DragQueryPoint(hDrop, out var pt))
            {
                double invScale = 1.0 / ScaleFactor;
                location = new(pt.X * invScale, pt.Y * invScale);
            }

            uint count = PInvoke.DragQueryFile(hDrop, 0xFFFFFFFFu, default, 0);
            string[] files = new string[count];

            for (uint i = 0; i < count; i++)
            {
                uint length = PInvoke.DragQueryFile(hDrop, i, default, 0);
                char[] buffer = new char[length + 1];
                fixed (char* pBuffer = buffer)
                {
                    uint copied = PInvoke.DragQueryFile(hDrop, i, new PWSTR(pBuffer), length + 1);
                    files[i] = new string(pBuffer, 0, (int)copied);
                }
            }

            OnFileDrop(new(files, location));
        }
        finally
        {
            PInvoke.DragFinish(hDrop);
        }
    }

    private LRESULT WndProc(uint msg, WPARAM wParam, LPARAM lParam)
    {
        switch (msg)
        {
            case PInvoke.WM_MOVE:
                OnLocationChanged(new(Location));
                return default;

            case PInvoke.WM_SIZE:
                OnSizeChanged(new(Size));
                var currentState = (uint)wParam.Value switch
                {
                    PInvoke.SIZE_MINIMIZED => WindowState.Minimized,
                    PInvoke.SIZE_MAXIMIZED => WindowState.Maximized,
                    _ => WindowState.Normal,
                };
                if (currentState != _lastState)
                {
                    _lastState = currentState;
                    OnStateChanged(new(currentState));
                }
                return default;

            case PInvoke.WM_GETMINMAXINFO:
                if (lParam.Value is not 0)
                {
                    var minMaxInfo = (MINMAXINFO*)lParam.Value;
                    float scale = ScaleFactor;
                    if (_minSize.Width > 0)
                        minMaxInfo->ptMinTrackSize.X = (int)Math.Round(_minSize.Width * scale);
                    if (_minSize.Height > 0)
                        minMaxInfo->ptMinTrackSize.Y = (int)Math.Round(_minSize.Height * scale);
                    if (_maxSize.Width > 0)
                        minMaxInfo->ptMaxTrackSize.X = (int)Math.Round(_maxSize.Width * scale);
                    if (_maxSize.Height > 0)
                        minMaxInfo->ptMaxTrackSize.Y = (int)Math.Round(_maxSize.Height * scale);
                }
                return default;

            case PInvoke.WM_SETFOCUS:
                OnGotFocus(EventArgs.Empty);
                if (_isImeEnabled)
                    _tsfManager?.OnSetFocus();
                return default;

            case PInvoke.WM_KILLFOCUS:
                _pendingHighSurrogate = '\0';
                OnLostFocus(EventArgs.Empty);
                _tsfManager?.OnKillFocus();
                return default;

            case PInvoke.WM_MOUSELEAVE:
                _isMouseInside = false;
                OnMouseLeave(EventArgs.Empty);
                return default;

            case PInvoke.WM_DPICHANGED:
                uint newDpi = (uint)(wParam.Value & 0xFFFF);
                if (lParam.Value is not 0)
                {
                    var suggested = (RECT*)lParam.Value;
                    PInvoke.SetWindowPos(
                        _hwnd,
                        HWND.Null,
                        suggested->left,
                        suggested->top,
                        suggested->right - suggested->left,
                        suggested->bottom - suggested->top,
                        SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
                }
                OnDpiChanged(new(newDpi / 96.0f, ClientPixelSize));
                return default;

            case PInvoke.WM_SETCURSOR:
                if ((ushort)(lParam.Value & 0xFFFF) is 1 && !_customCursor.IsNull)
                {
                    PInvoke.SetCursor(_customCursor);
                    return new LRESULT(1);
                }
                break;

            case PInvoke.WM_SETTINGCHANGE:
                if (lParam.Value is not 0 && Marshal.PtrToStringUni(lParam.Value) == "ImmersiveColorSet")
                    ApplySystemTheme();
                return default;

            case PInvoke.WM_DROPFILES:
                HandleDropFiles(wParam);
                return default;

            case PInvoke.WM_CLOSE:
                CancelEventArgs args = new();
                OnClosing(args);
                if (!args.Cancel)
                    PInvoke.DestroyWindow(_hwnd);
                return default;

            case PInvoke.WM_DESTROY:
                Windows.TryRemove((nint)_hwnd.Value, out _);
                _hwnd = HWND.Null;
                OnClosed(EventArgs.Empty);
                return default;

            case PInvoke.WM_MOUSEMOVE:
                if (!_isMouseInside)
                {
                    _isMouseInside = true;
                    TRACKMOUSEEVENT tme = new()
                    {
                        cbSize = (uint)Unsafe.SizeOf<TRACKMOUSEEVENT>(),
                        dwFlags = TRACKMOUSEEVENT_FLAGS.TME_LEAVE,
                        hwndTrack = _hwnd,
                    };
                    PInvoke.TrackMouseEvent(ref tme);
                    OnMouseEnter(EventArgs.Empty);
                }

                if (_inputMode is InputMode.Standard)
                    OnMouseMove(new(GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_LBUTTONDOWN:
                if (_inputMode is InputMode.Standard)
                    OnMouseDown(new(MouseButton.Left, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_LBUTTONUP:
                if (_inputMode is InputMode.Standard)
                    OnMouseUp(new(MouseButton.Left, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_RBUTTONDOWN:
                if (_inputMode is InputMode.Standard)
                    OnMouseDown(new(MouseButton.Right, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_RBUTTONUP:
                if (_inputMode is InputMode.Standard)
                    OnMouseUp(new(MouseButton.Right, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_MBUTTONDOWN:
                if (_inputMode is InputMode.Standard)
                    OnMouseDown(new(MouseButton.Middle, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_MBUTTONUP:
                if (_inputMode is InputMode.Standard)
                    OnMouseUp(new(MouseButton.Middle, GetMousePosition(lParam), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_XBUTTONDOWN:
                if (_inputMode is InputMode.Standard)
                    OnMouseDown(new((MouseButton)(3 + ((uint)wParam.Value >> 16)), GetMousePosition(lParam), Win32Input.GetModifiers()));
                return (LRESULT)1;

            case PInvoke.WM_XBUTTONUP:
                if (_inputMode is InputMode.Standard)
                    OnMouseUp(new((MouseButton)(3 + ((uint)wParam.Value >> 16)), GetMousePosition(lParam), Win32Input.GetModifiers()));
                return (LRESULT)1;

            case PInvoke.WM_MOUSEWHEEL:
                if (_inputMode is InputMode.Standard)
                    OnMouseWheel(new(GetScreenMousePosition(lParam), 0, (short)((uint)wParam.Value >> 16) / 120f, Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_MOUSEHWHEEL:
                if (_inputMode is InputMode.Standard)
                    OnMouseWheel(new(GetScreenMousePosition(lParam), (short)((uint)wParam.Value >> 16) / 120f, 0, Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_KEYDOWN:
            case PInvoke.WM_SYSKEYDOWN:
                if (_inputMode is InputMode.Standard)
                    OnKeyDown(new(Win32Input.MapKey(wParam.Value, lParam.Value), Win32Input.GetModifiers(), (lParam.Value & (1 << 30)) is not 0));
                return default;

            case PInvoke.WM_KEYUP:
            case PInvoke.WM_SYSKEYUP:
                if (_inputMode is InputMode.Standard)
                    OnKeyUp(new(Win32Input.MapKey(wParam.Value, lParam.Value), Win32Input.GetModifiers()));
                return default;

            case PInvoke.WM_CHAR:
                if (_inputMode is InputMode.Standard
                    && _tsfManager is not { IsComposing: true })
                {
                    HandleCharInput((char)(wParam.Value & 0xFFFF));
                }
                return default;

            case PInvoke.WM_INPUT:
                if (_inputMode is InputMode.Raw)
                    ProcessRawInput(lParam);
                return default;
            default:
                break;
        }

        return PInvoke.DefWindowProc(_hwnd, msg, wParam, lParam);
    }

    private void UpdateRawInputRegistration(InputMode mode)
    {
        var flags = mode is InputMode.Raw ? default : RAWINPUTDEVICE_FLAGS.RIDEV_REMOVE;
        var target = mode is InputMode.Raw ? _hwnd : HWND.Null;
        Span<RAWINPUTDEVICE> devices =
        [
            new() { usUsagePage = 0x01, usUsage = 0x02, dwFlags = flags, hwndTarget = target },
            new() { usUsagePage = 0x01, usUsage = 0x06, dwFlags = flags, hwndTarget = target },
        ];
        PInvoke.RegisterRawInputDevices(devices, (uint)Unsafe.SizeOf<RAWINPUTDEVICE>());
    }

    private void ProcessRawInput(LPARAM lParam)
    {
        uint size = 0;
        uint headerSize = (uint)Unsafe.SizeOf<RAWINPUTHEADER>();
        PInvoke.GetRawInputData((HRAWINPUT)lParam.Value, RAW_INPUT_DATA_COMMAND_FLAGS.RID_INPUT, null, ref size, headerSize);
        if (size is 0)
            return;

        Span<byte> buffer = stackalloc byte[(int)size];
        if (PInvoke.GetRawInputData((HRAWINPUT)lParam.Value, RAW_INPUT_DATA_COMMAND_FLAGS.RID_INPUT, buffer, ref size, headerSize) != size)
            return;

        fixed (byte* pBuffer = buffer)
        {
            var raw = (RAWINPUT*)pBuffer;
            var modifiers = Win32Input.GetModifiers();

            if (raw->header.dwType is 0) // RIM_TYPEMOUSE
            {
                PInvoke.GetCursorPos(out var pt);
                PInvoke.ScreenToClient(_hwnd, ref pt);
                double invScale = 1.0 / ScaleFactor;
                LogicalPoint pos = new(pt.X * invScale, pt.Y * invScale);
                var mouse = raw->data.mouse;

                if (mouse.lLastX is not 0 || mouse.lLastY is not 0)
                    OnMouseMove(new(pos, modifiers, mouse.lLastX, mouse.lLastY, InputMode.Raw));

                ushort btnFlags = mouse.Anonymous.Anonymous.usButtonFlags;
                if ((btnFlags & 0x0001) is not 0)
                {
                    OnMouseDown(new(MouseButton.Left, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0002) is not 0)
                {
                    OnMouseUp(new(MouseButton.Left, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0004) is not 0)
                {
                    OnMouseDown(new(MouseButton.Right, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0008) is not 0)
                {
                    OnMouseUp(new(MouseButton.Right, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0010) is not 0)
                {
                    OnMouseDown(new(MouseButton.Middle, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0020) is not 0)
                {
                    OnMouseUp(new(MouseButton.Middle, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0040) is not 0)
                {
                    OnMouseDown(new(MouseButton.XButton1, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0080) is not 0)
                {
                    OnMouseUp(new(MouseButton.XButton1, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0100) is not 0)
                {
                    OnMouseDown(new(MouseButton.XButton2, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0200) is not 0)
                {
                    OnMouseUp(new(MouseButton.XButton2, pos, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0400) is not 0)
                {
                    OnMouseWheel(new(pos, 0, (short)mouse.Anonymous.Anonymous.usButtonData / 120f, modifiers, InputMode.Raw));
                }
                if ((btnFlags & 0x0800) is not 0)
                {
                    OnMouseWheel(new(pos, (short)mouse.Anonymous.Anonymous.usButtonData / 120f, 0, modifiers, InputMode.Raw));
                }
            }
            else if (raw->header.dwType is 1) // RIM_TYPEKEYBOARD
            {
                var kb = raw->data.keyboard;
                var key = Win32Input.MapKey(kb.VKey, (kb.Flags & 0x02) is not 0 ? 1 << 24 : 0);
                if ((kb.Flags & 0x01) is not 0)
                    OnKeyUp(new(key, modifiers, source: InputMode.Raw));
                else
                    OnKeyDown(new(key, modifiers, source: InputMode.Raw));
            }
        }
    }

    private void HandleCharInput(char ch)
    {
        if (char.IsHighSurrogate(ch))
        {
            _pendingHighSurrogate = ch;
            return;
        }

        if (char.IsLowSurrogate(ch))
        {
            char high = _pendingHighSurrogate;
            _pendingHighSurrogate = '\0';
            if (high is not '\0')
                OnTextInput(new(new string([high, ch])));

            return;
        }

        _pendingHighSurrogate = '\0';
        if (char.IsControl(ch))
            return;

        OnTextInput(new(ch.ToString()));
    }

    private LogicalPoint GetMousePosition(LPARAM lParam)
    {
        double invScale = 1.0 / ScaleFactor;
        return new((short)(lParam.Value & 0xFFFF) * invScale, (short)((lParam.Value >> 16) & 0xFFFF) * invScale);
    }

    private LogicalPoint GetScreenMousePosition(LPARAM lParam)
    {
        System.Drawing.Point point = new((short)(lParam.Value & 0xFFFF), (short)((lParam.Value >> 16) & 0xFFFF));
        PInvoke.ScreenToClient(_hwnd, ref point);
        double invScale = 1.0 / ScaleFactor;
        return new(point.X * invScale, point.Y * invScale);
    }
}