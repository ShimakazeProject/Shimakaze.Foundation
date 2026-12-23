using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;


using Shimakaze.Foundation.Windowing.Linux.Common;
using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 X11 原生窗口的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe class XWindow : Window
{
    private readonly XApplication _app;
    private readonly int _screen;
    private readonly nuint _wmDeleteWindow;
    private readonly nuint _wmStateAtom;
    private readonly nuint _wmStateHidden;
    private readonly nuint _wmStateMaximizedHorz;
    private readonly nuint _wmStateMaximizedVert;
    private readonly nuint _xdndAware;
    private readonly nuint _xdndEnter;
    private readonly nuint _xdndPosition;
    private readonly nuint _xdndStatus;
    private readonly nuint _xdndDrop;
    private readonly nuint _xdndFinished;
    private readonly nuint _xdndSelection;
    private readonly nuint _xdndActionCopy;
    private readonly nuint _textUriList;
    private readonly nuint _xdndProperty;
    private nuint _xdndSourceWindow;
    private LogicalPoint _xdndDropLocation;
    private bool _isBorderless;
    private bool _isTopMost;
    private double _opacity = 1.0;
    private LogicalSize _minSize;
    private LogicalSize _maxSize;
    private bool _isFullscreen;
    private bool _isImeEnabled = true;
    private XdgInputContext? _dbusIme;
    private nint _xic;
    private nuint _window;
    private bool _isVisible;
    private WindowState _state = WindowState.Normal;
    private LogicalPoint _lastLocation;
    private LogicalSize _lastSize;
    private readonly HashSet<uint> _pressedKeycodes = [];
    private uint _pendingRepeatKeycode;
    private nuint _pendingRepeatTime;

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
        _screen = screen;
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
            | X11.EnterWindowMask
            | X11.LeaveWindowMask
            | X11.FocusChangeMask
            | X11.StructureNotifyMask
            | X11.PropertyChangeMask);

        _wmDeleteWindow = X11.XInternAtom(_app.Display, "WM_DELETE_WINDOW", false);
        _wmStateAtom = X11.XInternAtom(_app.Display, "_NET_WM_STATE", false);
        _wmStateHidden = X11.XInternAtom(_app.Display, "_NET_WM_STATE_HIDDEN", false);
        _wmStateMaximizedHorz = X11.XInternAtom(_app.Display, "_NET_WM_STATE_MAXIMIZED_HORZ", false);
        _wmStateMaximizedVert = X11.XInternAtom(_app.Display, "_NET_WM_STATE_MAXIMIZED_VERT", false);
        nuint protocol = _wmDeleteWindow;
        _ = X11.XSetWMProtocols(_app.Display, _window, &protocol, 1);

        _xdndAware = X11.XInternAtom(_app.Display, "XdndAware", false);
        _xdndEnter = X11.XInternAtom(_app.Display, "XdndEnter", false);
        _xdndPosition = X11.XInternAtom(_app.Display, "XdndPosition", false);
        _xdndStatus = X11.XInternAtom(_app.Display, "XdndStatus", false);
        _xdndDrop = X11.XInternAtom(_app.Display, "XdndDrop", false);
        _xdndFinished = X11.XInternAtom(_app.Display, "XdndFinished", false);
        _xdndSelection = X11.XInternAtom(_app.Display, "XdndSelection", false);
        _xdndActionCopy = X11.XInternAtom(_app.Display, "XdndActionCopy", false);
        _textUriList = X11.XInternAtom(_app.Display, "text/uri-list", false);
        _xdndProperty = X11.XInternAtom(_app.Display, "SHIMAKAZE_XDND", false);

        int xdndVersion = 5;
        _ = X11.XChangeProperty(
            _app.Display,
            _window,
            _xdndAware,
            X11.XA_ATOM,
            32,
            X11.PropModeReplace,
            (byte*)&xdndVersion,
            1);

        _app.Windows[_window] = this;
        Title = title;

        _dbusIme = XdgInputContext.TryCreate();
        if (_dbusIme is not null)
        {
            _dbusIme.TextCommitted += (_, text) => OnTextInput(new(text));
            _dbusIme.CompositionStarted += (_, _) => OnImeCompositionStart();
            _dbusIme.CompositionUpdated += (_, e) => OnImeCompositionUpdate(e);
            _dbusIme.CompositionEnded += (_, _) => OnImeCompositionEnd();
        }
        else if (_app.InputMethod is not 0)
        {
            _xic = X11.XCreateIC(
                _app.InputMethod,
                "inputStyle",
                0x0008u | 0x0400u,
                "clientWindow",
                _window,
                "focusWindow",
                _window,
                0);
        }
    }

    /// <inheritdoc />
    public override IWindowNativeHandle NativeHandle => new X11NativeHandle(_app.Display, (nint)_window, _screen);

    /// <inheritdoc />
    public override ISoftwareWindowPresenter CreateSoftwarePresenter()
        => new XSoftwarePresenter(_window, _screen);

    /// <inheritdoc />
    public override bool IsBorderless
    {
        get => _isBorderless;
        set
        {
            if (_isBorderless == value)
                return;

            _isBorderless = value;
            EnsureNotDestroyed();

            nuint motifHintsAtom = X11.XInternAtom(_app.Display, "_MOTIF_WM_HINTS", false);
            MotifWmHints hints = new()
            {
                Flags = 2, // MWM_HINTS_DECORATIONS
                Decorations = value ? 0u : 1u
            };
            _ = X11.XChangeProperty(
                _app.Display,
                _window,
                motifHintsAtom,
                motifHintsAtom,
                32,
                X11.PropModeReplace,
                (byte*)&hints,
                5);
            _ = X11.XFlush(_app.Display);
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
            EnsureNotDestroyed();
            SendNetWmState(value ? 1 : 0, "_NET_WM_STATE_ABOVE", string.Empty);
        }
    }

    /// <inheritdoc />
    public override double Opacity
    {
        get => _opacity;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            if (Math.Abs(_opacity - clamped) < double.Epsilon)
                return;

            _opacity = clamped;
            EnsureNotDestroyed();

            nuint opacityAtom = X11.XInternAtom(_app.Display, "_NET_WM_WINDOW_OPACITY", false);
            if (clamped >= 1.0)
            {
                _ = X11.XDeleteProperty(_app.Display, _window, opacityAtom);
            }
            else
            {
                uint cardinal = (uint)(clamped * uint.MaxValue);
                _ = X11.XChangeProperty(
                    _app.Display,
                    _window,
                    opacityAtom,
                    X11.XA_CARDINAL,
                    32,
                    X11.PropModeReplace,
                    (byte*)&cardinal,
                    1);
            }

            _ = X11.XFlush(_app.Display);
        }
    }

    /// <inheritdoc />
    public override LogicalSize MinSize
    {
        get => _minSize;
        set
        {
            if (_minSize == value)
                return;

            _minSize = value;
            UpdateSizeHints();
        }
    }

    /// <inheritdoc />
    public override LogicalSize MaxSize
    {
        get => _maxSize;
        set
        {
            if (_maxSize == value)
                return;

            _maxSize = value;
            UpdateSizeHints();
        }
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
            EnsureNotDestroyed();
            SendNetWmState(value ? 1 : 0, "_NET_WM_STATE_FULLSCREEN", string.Empty);
        }
    }

    /// <inheritdoc />
    public override string Title
    {
        get
        {
            EnsureNotDestroyed();
            nuint netWmName = X11.XInternAtom(_app.Display, "_NET_WM_NAME", false);
            nuint utf8String = X11.XInternAtom(_app.Display, "UTF8_STRING", false);
            if (X11.XGetWindowProperty(
                _app.Display,
                _window,
                netWmName,
                0,
                long.MaxValue / 4,
                false,
                utf8String,
                out _,
                out int actualFormat,
                out nuint nitems,
                out _,
                out nint propData) is 0
                && propData is not 0)
            {
                try
                {
                    if (actualFormat is 8 && nitems > 0)
                        return Marshal.PtrToStringUTF8(propData, (int)nitems) ?? string.Empty;
                }
                finally
                {
                    _ = X11.XFree(propData);
                }
            }

            if (X11.XFetchName(_app.Display, _window, out nint namePtr) is 0 || namePtr is 0)
                return string.Empty;

            try
            {
                return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
            }
            finally
            {
                _ = X11.XFree(namePtr);
            }
        }
        set
        {
            EnsureNotDestroyed();
            string title = value ?? string.Empty;
            X11.XStoreName(_app.Display, _window, title);

            nuint netWmName = X11.XInternAtom(_app.Display, "_NET_WM_NAME", false);
            nuint utf8String = X11.XInternAtom(_app.Display, "UTF8_STRING", false);
            byte[] utf8Bytes = System.Text.Encoding.UTF8.GetBytes(title);
            fixed (byte* ptr = utf8Bytes)
            {
                _ = X11.XChangeProperty(
                    _app.Display,
                    _window,
                    netWmName,
                    utf8String,
                    8,
                    X11.PropModeReplace,
                    ptr,
                    utf8Bytes.Length);
            }

            _ = X11.XFlush(_app.Display);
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
            X11.XGetWindowAttributes(_app.Display, _window, out var attrs);
            return new(attrs.X, attrs.Y);
        }
        set
        {
            EnsureNotDestroyed();
            _ = X11.XMoveWindow(_app.Display, _window, (int)Math.Round(value.X), (int)Math.Round(value.Y));
            _ = X11.XFlush(_app.Display);
        }
    }

    /// <inheritdoc />
    public override LogicalSize Size
    {
        get
        {
            EnsureNotDestroyed();
            X11.XGetWindowAttributes(_app.Display, _window, out var attrs);
            return new(attrs.Width, attrs.Height);
        }
        set
        {
            EnsureNotDestroyed();
            _ = X11.XResizeWindow(_app.Display, _window, (uint)Math.Round(value.Width), (uint)Math.Round(value.Height));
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

    internal void ProcessEvent(in XEvent xevent)
    {
        switch (xevent.Type)
        {
            case XEventType.MapNotify:
                _isVisible = true;
                break;

            case XEventType.UnmapNotify:
                _isVisible = false;
                break;

            case XEventType.ConfigureNotify:
                LogicalPoint location = new(xevent.Configure.X, xevent.Configure.Y);
                if (location != _lastLocation)
                {
                    _lastLocation = location;
                    OnLocationChanged(new(location));
                }

                LogicalSize size = new(xevent.Configure.Width, xevent.Configure.Height);
                if (size != _lastSize)
                {
                    _lastSize = size;
                    OnSizeChanged(new(size));
                }
                break;

            case XEventType.ClientMessage:
                HandleClientMessage(in xevent.ClientMessageEvent);
                break;

            case XEventType.SelectionNotify:
                if (xevent.Selection.Selection == _xdndSelection)
                    HandleXdndSelectionNotify(in xevent.Selection);
                break;

            case XEventType.KeyPress:
                {
                    var keyEvent = xevent.Key;
                    bool isRepeat = (_pendingRepeatKeycode == keyEvent.Keycode && _pendingRepeatTime == keyEvent.Time)
                        || !_pressedKeycodes.Add(keyEvent.Keycode);
                    if (_pendingRepeatKeycode == keyEvent.Keycode && _pendingRepeatTime == keyEvent.Time)
                        _pendingRepeatKeycode = 0;

                    nuint keySym = X11.XLookupKeysym(ref keyEvent, 0);
                    var key = XInput.MapKeySym(keySym);
                    OnKeyDown(new(key, XInput.MapModifiers(keyEvent.State), isRepeat));
                    if (_isImeEnabled)
                    {
                        if (_dbusIme is not null)
                        {
                            _dbusIme.ProcessKeyEvent((uint)keySym, keyEvent.Keycode, keyEvent.State, isRelease: false);
                        }
                        else if (_xic is not 0)
                        {
                            byte* buffer = stackalloc byte[128];
                            int len = X11.Xutf8LookupString(_xic, ref keyEvent, buffer, 128, out _, out int status);
                            if (len > 0 && (status is 2 || status is 4))
                            {
                                string text = System.Text.Encoding.UTF8.GetString(buffer, len);
                                if (!string.IsNullOrEmpty(text))
                                    OnTextInput(new(text));
                            }
                        }
                    }
                    break;
                }

            case XEventType.KeyRelease:
                {
                    var keyEvent = xevent.Key;
                    if (X11.XPending(_app.Display) > 0)
                    {
                        X11.XPeekEvent(_app.Display, out var next);
                        if (next.Type is XEventType.KeyPress
                            && next.Key.Keycode == keyEvent.Keycode
                            && next.Key.Time == keyEvent.Time)
                        {
                            _pendingRepeatKeycode = keyEvent.Keycode;
                            _pendingRepeatTime = keyEvent.Time;
                            break;
                        }
                    }

                    _pressedKeycodes.Remove(keyEvent.Keycode);

                    nuint keySym = X11.XLookupKeysym(ref keyEvent, 0);
                    if (_isImeEnabled && _dbusIme is not null)
                        _dbusIme.ProcessKeyEvent((uint)keySym, keyEvent.Keycode, keyEvent.State, isRelease: true);

                    var key = XInput.MapKeySym(keySym);
                    OnKeyUp(new(key, XInput.MapModifiers(keyEvent.State)));
                    break;
                }

            case XEventType.ButtonPress:
                {
                    var btn = xevent.Button;
                    LogicalPoint pos = new(btn.X, btn.Y);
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

            case XEventType.ButtonRelease:
                {
                    var btn = xevent.Button;
                    if (btn.Button is >= 4 and <= 7)
                        break;

                    OnMouseUp(new(XInput.MapMouseButton(btn.Button), new(btn.X, btn.Y), XInput.MapModifiers(btn.State)));
                    break;
                }

            case XEventType.MotionNotify:
                OnMouseMove(new(new(xevent.Motion.X, xevent.Motion.Y), XInput.MapModifiers(xevent.Motion.State)));
                break;

            case XEventType.EnterNotify:
                OnMouseEnter(EventArgs.Empty);
                break;

            case XEventType.LeaveNotify:
                OnMouseLeave(EventArgs.Empty);
                break;

            case XEventType.FocusIn:
                if (_isImeEnabled)
                {
                    if (_dbusIme is not null)
                        _dbusIme.FocusIn();
                    else if (_xic is not 0)
                        X11.XSetICFocus(_xic);
                }
                OnGotFocus(EventArgs.Empty);
                break;

            case XEventType.FocusOut:
                _pressedKeycodes.Clear();
                _pendingRepeatKeycode = 0;
                if (_dbusIme is not null)
                    _dbusIme.FocusOut();
                else if (_xic is not 0)
                    X11.XUnsetICFocus(_xic);
                OnLostFocus(EventArgs.Empty);
                break;

            case XEventType.PropertyNotify:
                if (xevent.Property.Atom == _wmStateAtom)
                    UpdateStateFromWmState();
                break;

            case XEventType.DestroyNotify:
                _app.Windows.TryRemove(_window, out _);
                _window = 0;
                _isVisible = false;
                OnClosed(EventArgs.Empty);
                break;
            case XEventType.SelectionRequest:
            default:
                break;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _dbusIme is not null)
        {
            _dbusIme.Dispose();
            _dbusIme = null;
        }

        if (_xic is not 0)
        {
            X11.XDestroyIC(_xic);
            _xic = 0;
        }

        if (_window is not 0)
        {
            _app.Windows.TryRemove(_window, out _);
            if (_app.Display is not 0)
            {
                _ = X11.XDestroyWindow(_app.Display, _window);
                _ = X11.XFlush(_app.Display);
            }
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

    private void UpdateStateFromWmState()
    {
        if (_window is 0 || _app.Display is 0)
            return;

        if (X11.XGetWindowProperty(
            _app.Display,
            _window,
            _wmStateAtom,
            0,
            64,
            false,
            X11.XA_ATOM,
            out _,
            out int actualFormat,
            out nuint nitems,
            out _,
            out nint propData) is not 0
            || propData is 0)
        {
            return;
        }

        try
        {
            if (actualFormat is not 32)
                return;

            bool hidden = false;
            bool maxHorz = false;
            bool maxVert = false;
            nuint* atoms = (nuint*)propData;
            for (nuint i = 0; i < nitems; i++)
            {
                nuint atom = atoms[i];
                if (atom == _wmStateHidden)
                    hidden = true;
                else if (atom == _wmStateMaximizedHorz)
                    maxHorz = true;
                else if (atom == _wmStateMaximizedVert)
                    maxVert = true;
            }

            if (hidden)
                SetState(WindowState.Minimized);
            else if (maxHorz && maxVert)
                SetState(WindowState.Maximized);
            else
                SetState(WindowState.Normal);
        }
        finally
        {
            _ = X11.XFree(propData);
        }
    }

    private void SendNetWmState(nint action, string atom1Name, string atom2Name)
    {
        nuint wmState = X11.XInternAtom(_app.Display, "_NET_WM_STATE", false);
        nuint atom1 = X11.XInternAtom(_app.Display, atom1Name, false);
        nuint atom2 = X11.XInternAtom(_app.Display, atom2Name, false);

        XEvent xevent = new()
        {
            Type = XEventType.ClientMessage,
            ClientMessageEvent = new()
            {
                Type = (int)XEventType.ClientMessage,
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
        X11.XSendEvent(_app.Display, root, false, (1L << 20) | (1L << 19), ref xevent);
        _ = X11.XFlush(_app.Display);
    }

    private void HandleClientMessage(in XClientMessageEvent message)
    {
        if ((nuint)message.Data0 == _wmDeleteWindow)
        {
            Close();
            return;
        }

        if (message.MessageType == _xdndEnter)
        {
            _xdndSourceWindow = (nuint)message.Data0;
            return;
        }

        if (message.MessageType == _xdndPosition)
        {
            _xdndSourceWindow = (nuint)message.Data0;
            long packedPos = message.Data2;
            int rootX = (short)((packedPos >> 16) & 0xFFFF);
            int rootY = (short)(packedPos & 0xFFFF);
            _xdndDropLocation = new(rootX - Location.X, rootY - Location.Y);

            SendXdndClientMessage(_xdndSourceWindow, _xdndStatus, (nint)_window, 1, 0, 0, (nint)_xdndActionCopy);
            return;
        }

        if (message.MessageType == _xdndDrop)
        {
            _xdndSourceWindow = (nuint)message.Data0;
            nuint time = (nuint)message.Data2;
            _ = X11.XConvertSelection(_app.Display, _xdndSelection, _textUriList, _xdndProperty, _window, time);
            _ = X11.XFlush(_app.Display);
        }
    }

    private void HandleXdndSelectionNotify(in XSelectionEvent selection)
    {
        bool accepted = false;
        if (selection.Property is not 0)
        {
            X11.XGetWindowProperty(
                _app.Display,
                _window,
                selection.Property,
                0,
                long.MaxValue / 4,
                true,
                0,
                out _,
                out int actualFormat,
                out nuint nitems,
                out _,
                out nint propData);

            if (propData is not 0)
            {
                if (actualFormat is 8 && nitems > 0)
                {
                    string? raw = Marshal.PtrToStringUTF8(propData, (int)nitems);
                    if (!string.IsNullOrEmpty(raw))
                    {
                        List<string> files = [];
                        foreach (string line in raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
                        {
                            if (line.StartsWith('#'))
                                continue;

                            if (Uri.TryCreate(line, UriKind.Absolute, out var uri)
                                && uri.IsFile)
                            {
                                files.Add(uri.LocalPath);
                            }
                        }

                        if (files.Count is not 0)
                        {
                            accepted = true;
                            OnFileDrop(new(files, _xdndDropLocation));
                        }
                    }
                }

                _ = X11.XFree(propData);
            }
        }

        if (_xdndSourceWindow is not 0)
        {
            SendXdndClientMessage(
                _xdndSourceWindow,
                _xdndFinished,
                (nint)_window,
                accepted ? 1 : 0,
                accepted ? (nint)_xdndActionCopy : 0,
                0,
                0);
            _xdndSourceWindow = 0;
        }
    }

    private void SendXdndClientMessage(
        nuint targetWindow,
        nuint messageType,
        nint data0,
        nint data1,
        nint data2,
        nint data3,
        nint data4)
    {
        XEvent xevent = new()
        {
            Type = XEventType.ClientMessage,
            ClientMessageEvent = new()
            {
                Type = (int)XEventType.ClientMessage,
                Display = _app.Display,
                Window = targetWindow,
                MessageType = messageType,
                Format = 32,
                Data0 = data0,
                Data1 = data1,
                Data2 = data2,
                Data3 = data3,
                Data4 = data4,
            },
        };

        X11.XSendEvent(_app.Display, targetWindow, false, 0, ref xevent);
        _ = X11.XFlush(_app.Display);
    }

    private void UpdateSizeHints()
    {
        EnsureNotDestroyed();
        XSizeHints hints = default;
        if (_minSize.Width > 0 || _minSize.Height > 0)
        {
            hints.Flags |= X11.PMinSize;
            hints.MinWidth = (int)Math.Round(_minSize.Width);
            hints.MinHeight = (int)Math.Round(_minSize.Height);
        }

        if (_maxSize.Width > 0 || _maxSize.Height > 0)
        {
            hints.Flags |= X11.PMaxSize;
            hints.MaxWidth = (int)Math.Round(_maxSize.Width);
            hints.MaxHeight = (int)Math.Round(_maxSize.Height);
        }

        X11.XSetWMNormalHints(_app.Display, _window, &hints);
        _ = X11.XFlush(_app.Display);
    }

    /// <inheritdoc />
    public override void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        EnsureNotDestroyed();

        if (width <= 0 || height <= 0 || (long)width * height * 4 > rgbaData.Length)
            throw new ArgumentException("RGBA 数据长度不足或尺寸无效。", nameof(rgbaData));

        int pixelCount = width * height;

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

        nuint netWmIcon = X11.XInternAtom(_app.Display, "_NET_WM_ICON", false);
        fixed (nuint* ptr = iconData)
        {
            _ = X11.XChangeProperty(
                _app.Display,
                _window,
                netWmIcon,
                X11.XA_CARDINAL,
                32,
                X11.PropModeReplace,
                (byte*)ptr,
                iconData.Length);
        }

        _ = X11.XFlush(_app.Display);
    }

    /// <inheritdoc />
    public override void SetCustomCursor(ReadOnlySpan<byte> rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
        EnsureNotDestroyed();

        if (width <= 0 || height <= 0 || (long)width * height * 4 > rgbaData.Length)
            throw new ArgumentException("RGBA 数据长度不足或尺寸无效。", nameof(rgbaData));

        int pixelCount = width * height;

        var image = X11.XcursorImageCreate(width, height);
        if (image is null)
            return;

        image->Xhot = (uint)hotX;
        image->Yhot = (uint)hotY;
        for (int i = 0; i < pixelCount; i++)
        {
            int offset = i * 4;
            byte r = rgbaData[offset];
            byte g = rgbaData[offset + 1];
            byte b = rgbaData[offset + 2];
            byte a = rgbaData[offset + 3];
            image->Pixels[i] = ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
        }

        nuint cursor = X11.XcursorImageLoadCursor(_app.Display, image);
        X11.XcursorImageDestroy(image);
        if (cursor is 0)
            return;

        _ = X11.XDefineCursor(_app.Display, _window, cursor);
        _ = X11.XFreeCursor(_app.Display, cursor);
        _ = X11.XFlush(_app.Display);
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
            if (_dbusIme is not null)
            {
                if (value)
                    _dbusIme.FocusIn();
                else
                    _dbusIme.FocusOut();
                return;
            }

            if (_xic is 0)
                return;

            if (value)
                X11.XSetICFocus(_xic);
            else
                X11.XUnsetICFocus(_xic);
        }
    }

    /// <inheritdoc />
    public override void SetImePosition(LogicalPoint position)
    {
        EnsureNotDestroyed();
        if (_dbusIme is not null)
        {
            _dbusIme.SetCursorRect((int)Math.Round(position.X), (int)Math.Round(position.Y));
            return;
        }

        if (_xic is 0)
            return;

        XPoint spot = new()
        {
            X = (short)Math.Round(position.X),
            Y = (short)Math.Round(position.Y)
        };
        nint list = X11.XVaCreateNestedList(0, "spotLocation", ref spot, 0);
        if (list is not 0)
        {
            X11.XSetICValues(_xic, "preeditAttributes", list, 0);
            _ = X11.XFree(list);
        }
    }

    private void EnsureNotDestroyed()
        => ObjectDisposedException.ThrowIf(_window is 0, this);
}