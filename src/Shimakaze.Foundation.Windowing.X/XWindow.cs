using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;


using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 X11 原生窗口的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe class XWindow : Window
{
    private readonly XApplication _app;
    private readonly nuint _wmDeleteWindow;
    private nuint _window;
    private bool _isVisible;
    private WindowState _state = WindowState.Normal;
    private Point _lastLocation;
    private Size _lastSize;

    /// <summary>
    /// 初始化 <see cref="XWindow"/> 类的新实例并创建底层 X11 窗口。
    /// </summary>
    /// <param name="title">窗口标题。</param>
    /// <param name="width">窗口初始宽度（以像素为单位）。</param>
    /// <param name="height">窗口初始高度（以像素为单位）。</param>
    public XWindow(string title = "Shimakaze Window", int width = 800, int height = 600)
    {
        if (Application.Current is not XApplication app)
            throw new InvalidOperationException("当前应用程序不是 XApplication 实例。");

        _app = app;
        int screen = X11.XDefaultScreen(_app.Display);
        nuint root = X11.XRootWindow(_app.Display, screen);
        nuint black = X11.XBlackPixel(_app.Display, screen);
        nuint white = X11.XWhitePixel(_app.Display, screen);

        _window = X11.XCreateSimpleWindow(
            _app.Display,
            root,
            0,
            0,
            (uint)width,
            (uint)height,
            1,
            black,
            white);

        if (_window is 0)
            throw new InvalidOperationException("创建 X11 窗口失败。");

        _lastSize = new(width, height);
        _ = X11.XSelectInput(
            _app.Display,
            _window,
            X11.KeyPressMask
            | X11.KeyReleaseMask
            | X11.ButtonPressMask
            | X11.ButtonReleaseMask
            | X11.PointerMotionMask
            | X11.StructureNotifyMask);

        _wmDeleteWindow = X11.XInternAtom(_app.Display, "WM_DELETE_WINDOW", false);
        nuint protocol = _wmDeleteWindow;
        _ = X11.XSetWMProtocols(_app.Display, _window, &protocol, 1);

        _app.Windows[_window] = this;
        Title = title;
    }

    /// <inheritdoc />
    public override nint Handle => (nint)_window;

    /// <inheritdoc />
    public override string Title
    {
        get
        {
            EnsureNotDestroyed();
            if (X11.XFetchName(_app.Display, _window, out nint namePtr) is 0 || namePtr is 0)
                return string.Empty;

            try
            {
                return Marshal.PtrToStringUTF8(namePtr) ?? string.Empty;
            }
            finally
            {
                _ = X11.XFree(namePtr);
            }
        }
        set
        {
            EnsureNotDestroyed();
            _ = X11.XStoreName(_app.Display, _window, value);
            _ = X11.XFlush(_app.Display);
        }
    }

    /// <inheritdoc />
    public override Point Location
    {
        get
        {
            EnsureNotDestroyed();
            _ = X11.XGetWindowAttributes(_app.Display, _window, out var attrs);
            return new(attrs.X, attrs.Y);
        }
        set
        {
            EnsureNotDestroyed();
            _ = X11.XMoveWindow(_app.Display, _window, value.X, value.Y);
            _ = X11.XFlush(_app.Display);
        }
    }

    /// <inheritdoc />
    public override Size Size
    {
        get
        {
            EnsureNotDestroyed();
            _ = X11.XGetWindowAttributes(_app.Display, _window, out var attrs);
            return new(attrs.Width, attrs.Height);
        }
        set
        {
            EnsureNotDestroyed();
            _ = X11.XResizeWindow(_app.Display, _window, (uint)value.Width, (uint)value.Height);
            _ = X11.XFlush(_app.Display);
        }
    }

    /// <inheritdoc />
    public override bool IsVisible => _window is not 0 && _isVisible;

    /// <inheritdoc />
    public override WindowState WindowState
    {
        get
        {
            EnsureNotDestroyed();
            return _state;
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
        _ = X11.XMapWindow(_app.Display, _window);
        _ = X11.XFlush(_app.Display);
    }

    /// <inheritdoc />
    public override void Hide()
    {
        EnsureNotDestroyed();
        _ = X11.XUnmapWindow(_app.Display, _window);
        _ = X11.XFlush(_app.Display);
    }

    /// <inheritdoc />
    public override void Minimize()
    {
        EnsureNotDestroyed();
        int screen = X11.XDefaultScreen(_app.Display);
        _ = X11.XIconifyWindow(_app.Display, _window, screen);
        _ = X11.XFlush(_app.Display);
        SetState(WindowState.Minimized);
    }

    /// <inheritdoc />
    public override void Maximize()
    {
        EnsureNotDestroyed();
        SendNetWmState(1, "_NET_WM_STATE_MAXIMIZED_HORZ", "_NET_WM_STATE_MAXIMIZED_VERT");
        SetState(WindowState.Maximized);
    }

    /// <inheritdoc />
    public override void Restore()
    {
        EnsureNotDestroyed();
        if (_state is WindowState.Minimized)
            Show();
        else if (_state is WindowState.Maximized)
            SendNetWmState(0, "_NET_WM_STATE_MAXIMIZED_HORZ", "_NET_WM_STATE_MAXIMIZED_VERT");

        SetState(WindowState.Normal);
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (_window is 0)
            return;

        CancelEventArgs args = new();
        OnClosing(args);
        if (!args.Cancel)
            Dispose();
    }

    internal void ProcessEvent(in X11.XEvent xevent)
    {
        switch (xevent.Type)
        {
            case X11.MapNotify:
                _isVisible = true;
                break;

            case X11.UnmapNotify:
                _isVisible = false;
                break;

            case X11.ConfigureNotify:
                Point location = new(xevent.Configure.X, xevent.Configure.Y);
                if (location != _lastLocation)
                {
                    _lastLocation = location;
                    OnLocationChanged(new(location));
                }

                Size size = new(xevent.Configure.Width, xevent.Configure.Height);
                if (size != _lastSize)
                {
                    _lastSize = size;
                    OnSizeChanged(new(size));
                }
                break;

            case X11.ClientMessage:
                if ((nuint)xevent.ClientMessageEvent.Data0 == _wmDeleteWindow)
                    Close();
                break;

            case X11.KeyPress:
                {
                    var keyEvent = xevent.Key;
                    var key = XInput.MapKeySym(X11.XLookupKeysym(ref keyEvent, 0));
                    OnKeyDown(new(key, XInput.MapModifiers(keyEvent.State)));
                    break;
                }

            case X11.KeyRelease:
                {
                    var keyEvent = xevent.Key;
                    var key = XInput.MapKeySym(X11.XLookupKeysym(ref keyEvent, 0));
                    OnKeyUp(new(key, XInput.MapModifiers(keyEvent.State)));
                    break;
                }

            case X11.ButtonPress:
                {
                    var btn = xevent.Button;
                    Point pos = new(btn.X, btn.Y);
                    var mods = XInput.MapModifiers(btn.State);
                    if (btn.Button is 4)
                        OnMouseWheel(new(pos, 0, 1f, mods));
                    else if (btn.Button is 5)
                        OnMouseWheel(new(pos, 0, -1f, mods));
                    else if (btn.Button is 6)
                        OnMouseWheel(new(pos, -1f, 0, mods));
                    else if (btn.Button is 7)
                        OnMouseWheel(new(pos, 1f, 0, mods));
                    else
                        OnMouseDown(new(XInput.MapMouseButton(btn.Button), pos, mods));
                    break;
                }

            case X11.ButtonRelease:
                {
                    var btn = xevent.Button;
                    if (btn.Button is >= 4 and <= 7)
                        break;

                    OnMouseUp(new(XInput.MapMouseButton(btn.Button), new(btn.X, btn.Y), XInput.MapModifiers(btn.State)));
                    break;
                }

            case X11.MotionNotify:
                OnMouseMove(new(new(xevent.Motion.X, xevent.Motion.Y), XInput.MapModifiers(xevent.Motion.State)));
                break;

            case X11.DestroyNotify:
                _app.Windows.TryRemove(_window, out _);
                _window = 0;
                _isVisible = false;
                OnClosed(EventArgs.Empty);
                break;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_window is not 0)
        {
            _app.Windows.TryRemove(_window, out _);
            _ = X11.XDestroyWindow(_app.Display, _window);
            _ = X11.XFlush(_app.Display);
            _window = 0;
            _isVisible = false;
            OnClosed(EventArgs.Empty);
        }

        base.Dispose(disposing);
    }

    private void SetState(WindowState newState)
    {
        if (_state == newState)
            return;

        _state = newState;
        OnStateChanged(new WindowStateChangedEventArgs(newState));
    }

    private void SendNetWmState(nint action, string atom1Name, string atom2Name)
    {
        nuint wmState = X11.XInternAtom(_app.Display, "_NET_WM_STATE", false);
        nuint atom1 = X11.XInternAtom(_app.Display, atom1Name, false);
        nuint atom2 = X11.XInternAtom(_app.Display, atom2Name, false);

        X11.XEvent xevent = new()
        {
            Type = X11.ClientMessage,
            ClientMessageEvent = new()
            {
                Type = X11.ClientMessage,
                Display = _app.Display,
                Window = _window,
                MessageType = wmState,
                Format = 32,
                Data0 = action,
                Data1 = (nint)atom1,
                Data2 = (nint)atom2,
                Data3 = 1,
            },
        };

        int screen = X11.XDefaultScreen(_app.Display);
        nuint root = X11.XRootWindow(_app.Display, screen);
        _ = X11.XSendEvent(_app.Display, root, false, (1L << 20) | (1L << 19), ref xevent);
        _ = X11.XFlush(_app.Display);
    }

    private void EnsureNotDestroyed()
        => ObjectDisposedException.ThrowIf(_window is 0, this);
}
