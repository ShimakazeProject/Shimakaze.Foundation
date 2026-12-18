using System;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 XEmbed 系统托盘协议的 X11 <see cref="ITrayIcon"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed unsafe class XTrayIcon : ITrayIcon
{
    private const nint SystemTrayRequestDock = 0;

    private readonly XApplication _application;
    private nuint _trayWindow;
    private string _tooltip = string.Empty;
    private bool _isVisible;
    private bool _isDocked;

    /// <summary>
    /// 初始化 <see cref="XTrayIcon"/> 类的新实例。
    /// </summary>
    /// <param name="application">
    /// 所属的 <see cref="XApplication"/> 实例。
    /// </param>
    public XTrayIcon(XApplication application)
    {
        _application = application;
        nint display = _application.Display;
        if (display is 0)
            return;

        nuint root = X11.XDefaultRootWindow(display);
        _trayWindow = X11.XCreateSimpleWindow(display, root, 0, 0, 24, 24, 0, 0, 0);
        if (_trayWindow is 0)
            return;

        _ = X11.XSelectInput(display, _trayWindow, X11.ButtonPressMask);

        nuint xembedInfoAtom = X11.XInternAtom(display, "_XEMBED_INFO", false);
        nuint* xembedInfo = stackalloc nuint[2];
        xembedInfo[0] = 0;
        xembedInfo[1] = 1; // XEMBED_MAPPED
        _ = X11.XChangeProperty(
            display,
            _trayWindow,
            xembedInfoAtom,
            xembedInfoAtom,
            32,
            X11.PropModeReplace,
            (byte*)xembedInfo,
            2);
    }

    /// <inheritdoc />
    public string Tooltip
    {
        get => _tooltip;
        set
        {
            _tooltip = value ?? string.Empty;
            nint display = _application.Display;
            if (display is not 0 && _trayWindow is not 0)
                _ = X11.XStoreName(display, _trayWindow, _tooltip);
        }
    }

    /// <inheritdoc />
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible == value)
                return;

            _isVisible = value;
            nint display = _application.Display;
            if (display is 0 || _trayWindow is 0)
                return;

            if (value)
            {
                if (!_isDocked)
                    DockToSystemTray(display);

                _ = X11.XMapWindow(display, _trayWindow);
            }
            else
            {
                _ = X11.XUnmapWindow(display, _trayWindow);
            }

            _ = X11.XFlush(display);
        }
    }

    /// <inheritdoc />
    public event EventHandler? Clicked;

    /// <inheritdoc />
    public event EventHandler? RightClicked;

    /// <inheritdoc />
    public void SetIcon(byte[] rgbaData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(rgbaData);

        nint display = _application.Display;
        if (display is 0 || _trayWindow is 0)
            return;

        int pixelCount = width * height;
        if (rgbaData.Length < pixelCount * 4)
            throw new ArgumentException("RGBA 数据长度不足。", nameof(rgbaData));

        nuint[] iconData = new nuint[2 + pixelCount];
        iconData[0] = (nuint)width;
        iconData[1] = (nuint)height;
        for (int i = 0; i < pixelCount; i++)
        {
            int offset = i * 4;
            byte r = rgbaData[offset];
            byte g = rgbaData[offset + 1];
            byte b = rgbaData[offset + 2];
            byte a = rgbaData[offset + 3];
            iconData[2 + i] = ((nuint)a << 24) | ((nuint)r << 16) | ((nuint)g << 8) | b;
        }

        nuint netWmIcon = X11.XInternAtom(display, "_NET_WM_ICON", false);
        fixed (nuint* ptr = iconData)
        {
            _ = X11.XChangeProperty(
                display,
                _trayWindow,
                netWmIcon,
                X11.XA_CARDINAL,
                32,
                X11.PropModeReplace,
                (byte*)ptr,
                iconData.Length);
        }

        _ = X11.XFlush(display);
    }

    /// <summary>
    /// 触发左键或右键点击事件。
    /// </summary>
    /// <param name="button">
    /// X11 鼠标按键编号。
    /// </param>
    internal void HandleButtonPress(uint button)
    {
        if (button is 1)
            Clicked?.Invoke(this, EventArgs.Empty);
        else if (button is 3)
            RightClicked?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        nint display = _application.Display;
        if (display is not 0 && _trayWindow is not 0)
        {
            _ = X11.XDestroyWindow(display, _trayWindow);
            _trayWindow = 0;
        }
    }

    private void DockToSystemTray(nint display)
    {
        int screen = X11.XDefaultScreen(display);
        nuint trayAtom = X11.XInternAtom(display, $"_NET_SYSTEM_TRAY_S{screen}", false);
        nuint trayOwner = X11.XGetSelectionOwner(display, trayAtom);
        if (trayOwner is 0)
            return;

        nuint opcodeAtom = X11.XInternAtom(display, "_NET_SYSTEM_TRAY_OPCODE", false);
        X11.XEvent xevent = new()
        {
            Type = X11.ClientMessage,
            ClientMessageEvent = new()
            {
                Type = X11.ClientMessage,
                Display = display,
                Window = trayOwner,
                MessageType = opcodeAtom,
                Format = 32,
                Data0 = 0,
                Data1 = SystemTrayRequestDock,
                Data2 = (nint)_trayWindow,
                Data3 = 0,
                Data4 = 0,
            },
        };

        _ = X11.XSendEvent(display, trayOwner, false, 0, ref xevent);
        _isDocked = true;
    }
}
