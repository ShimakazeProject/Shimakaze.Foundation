using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 Wayland (xdg-shell) 的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe partial class WaylandWindow : Window
{
    private const int ClientDecorationTitleBarHeight = 30;
    private const int ClientDecorationBorderWidth = 1;
    private const int ClientDecorationButtonWidth = 46;
    private const int ClientDecorationEdgeSize = 8;

    private readonly WaylandApplication _app;
    private GCHandle _selfHandle;
    private readonly nint* _xdgSurfaceListener;
    private readonly nint* _xdgToplevelListener;

    private nint _surface;
    private nint _xdgSurface;
    private nint _xdgToplevel;
    private nint _decoration;
    private readonly nint* _decorationListener;
    private nint _cursorSurface;
    private nint _cursorPool;
    private nint _cursorBuffer;
    private readonly nint* _bufferListener;
    private readonly HashSet<nint> _retiredBuffers = [];
    private nint _shmPool;
    private nint _shmBuffer;
    private nint _shmMap;
    private int _shmFd = -1;
    private int _shmCapacity;
    private int _bufferWidth;
    private int _bufferHeight;
    private int _bufferSlot;
    private bool _bufferReleased;
    private bool _bufferAttached;
    private bool _configured;
    private bool _inConfigure;
    private bool _disposed;
    private bool _isFocused;
    private string _title;
    private LogicalSize _size;
    private LogicalSize _minSize;
    private LogicalSize _maxSize;
    private bool _isVisible;
    private bool _isBorderless;
    private bool _isFullscreen;
    private bool _isImeEnabled = true;
    private double _opacity = 1.0;
    private WindowState _state = WindowState.Normal;
    private bool _bufferDirty;
    private bool _decorationDirty = true;
    private bool _hasExternalSurface;
    private uint _decorationMode;
    private WaylandTitleText? _titleText;
    private DecorationSubsurface? _topDecoration;
    private DecorationSubsurface? _leftDecoration;
    private DecorationSubsurface? _rightDecoration;
    private DecorationSubsurface? _bottomDecoration;
    private int _hoveredButton; // 0=None, 1=Minimize, 2=Maximize, 3=Close
    private long _lastTitleBarClickTicks;

    /// <summary>
    /// 初始化 <see cref="WaylandWindow"/> 类的新实例并创建底层 Wayland 表面与 <c>xdg_toplevel</c>。
    /// </summary>
    /// <param name="title">窗口标题。</param>
    /// <param name="width">窗口初始宽度（以像素为单位）。</param>
    /// <param name="height">窗口初始高度（以像素为单位）。</param>
    public WaylandWindow(string title = "Shimakaze Window", int width = 800, int height = 600)
    {
        if (Application.Current is not WaylandApplication app)
            throw new InvalidOperationException("当前应用程序不是 WaylandApplication 实例。");

        _app = app;
        _title = title;
        _size = new(width, height);
        _selfHandle = GCHandle.Alloc(this);

        _surface = WaylandClient.wl_proxy_marshal_flags(
            _app.Compositor,
            0,
            WaylandInterfaces.WlSurface,
            WaylandClient.wl_proxy_get_version(_app.Compositor),
            0,
            0);

        _xdgSurface = WaylandClient.wl_proxy_marshal_flags(
            _app.XdgWmBase,
            2,
            WaylandInterfaces.XdgSurface,
            WaylandClient.wl_proxy_get_version(_app.XdgWmBase),
            0,
            0,
            _surface);

        _xdgSurfaceListener = (nint*)NativeMemory.AllocZeroed((nuint)sizeof(nint));
        _xdgSurfaceListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnXdgSurfaceConfigure;
        _ = WaylandClient.wl_proxy_add_listener(_xdgSurface, _xdgSurfaceListener, GCHandle.ToIntPtr(_selfHandle));

        _xdgToplevel = WaylandClient.wl_proxy_marshal_flags(
            _xdgSurface,
            1,
            WaylandInterfaces.XdgToplevel,
            WaylandClient.wl_proxy_get_version(_xdgSurface),
            0,
            0);

        _xdgToplevelListener = (nint*)NativeMemory.AllocZeroed((nuint)(2 * sizeof(nint)));
        _xdgToplevelListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, int, int, nint, void>)&OnXdgToplevelConfigure;
        _xdgToplevelListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnXdgToplevelClose;
        _ = WaylandClient.wl_proxy_add_listener(_xdgToplevel, _xdgToplevelListener, GCHandle.ToIntPtr(_selfHandle));

        if (_app.DecorationManager is not 0)
        {
            _decoration = WaylandClient.wl_proxy_marshal_flags(
                _app.DecorationManager,
                1,
                WaylandInterfaces.ZxdgToplevelDecorationV1,
                WaylandClient.wl_proxy_get_version(_app.DecorationManager),
                0,
                0,
                _xdgToplevel);
            if (_decoration is not 0)
            {
                _decorationListener = (nint*)NativeMemory.AllocZeroed((nuint)sizeof(nint));
                _decorationListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnDecorationConfigure;
                _ = WaylandClient.wl_proxy_add_listener(_decoration, _decorationListener, GCHandle.ToIntPtr(_selfHandle));

                // 本库不绘制客户端装饰，默认请求合成器提供服务器端标题栏/最小化/最大化/关闭按钮。
                WaylandClient.wl_proxy_marshal_flags(_decoration, 1, null, WaylandClient.wl_proxy_get_version(_decoration), 0, 2u);
            }
        }

        _bufferListener = (nint*)NativeMemory.AllocZeroed((nuint)sizeof(nint));
        _bufferListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnBufferRelease;

        _app.Windows[_surface] = this;
        Title = title;
        CommitSurface();
    }

    /// <inheritdoc />
    public override IWindowNativeHandle NativeHandle
    {
        get
        {
            _hasExternalSurface = true;
            return new WaylandNativeHandle(_app.Display, _surface);
        }
    }

    /// <inheritdoc />
    public override ISoftwareWindowPresenter CreateSoftwarePresenter()
    {
        _hasExternalSurface = true;
        return new WaylandSoftwarePresenter(_app.Display, _app.Shm, _surface);
    }

    /// <inheritdoc />
    public override string Title
    {
        get => _title;
        set
        {
            EnsureNotDestroyed();
            _title = value;
            WaylandClient.wl_proxy_marshal_flags(
                _xdgToplevel,
                2,
                null,
                WaylandClient.wl_proxy_get_version(_xdgToplevel),
                0,
                value);
            InvalidateDecorations();
        }
    }

    /// <inheritdoc />
    public override WindowCapabilities Capabilities => _app.WindowCapabilities;

    /// <inheritdoc />
    /// <remarks>Wayland 协议不允许客户端主动查询或设置顶级窗口的屏幕坐标，因此始终返回 <see langword="default"/>。</remarks>
    public override LogicalPoint Location
    {
        get => default;
        set { }
    }

    /// <inheritdoc />
    public override LogicalSize Size
    {
        get => _size;
        set
        {
            EnsureNotDestroyed();
            if (_size == value)
                return;

            _size = value;
            OnSizeChanged(new(value));
            if (_isVisible && !_inConfigure)
                CommitSurface();
        }
    }

    /// <inheritdoc />
    public override bool IsVisible => _surface is not 0 && _isVisible;

    /// <inheritdoc />
    public override bool IsFocused => _isFocused;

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
    public override bool IsBorderless
    {
        get
        {
            EnsureNotDestroyed();
            return _isBorderless;
        }
        set
        {
            EnsureNotDestroyed();
            if (_isBorderless == value)
                return;

            _isBorderless = value;
            // 1 = client_side（不请求服务器端装饰，由本库自行绘制或保持无边框），2 = server_side。
            if (_decoration is not 0)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _decoration,
                    1,
                    null,
                    WaylandClient.wl_proxy_get_version(_decoration),
                    0,
                    value ? 1u : 2u);
                _ = WaylandClient.wl_display_flush(_app.Display);
            }

            ApplyMinMaxSize();
            UpdateDecorationsAndGeometry();
        }
    }

    /// <inheritdoc />
    /// <remarks>Wayland 的普通 xdg_toplevel 窗口没有置顶协议，始终返回 <see langword="false"/> 且设置无效。</remarks>
    public override bool IsTopMost
    {
        get
        {
            EnsureNotDestroyed();
            return false;
        }

        set => EnsureNotDestroyed();
    }

    /// <inheritdoc />
    public override double Opacity
    {
        get
        {
            EnsureNotDestroyed();
            return _opacity;
        }
        set
        {
            EnsureNotDestroyed();
            _opacity = Math.Clamp(value, 0.0, 1.0);
        }
    }

    /// <inheritdoc />
    public override LogicalSize MinSize
    {
        get
        {
            EnsureNotDestroyed();
            return _minSize;
        }
        set
        {
            EnsureNotDestroyed();
            _minSize = value;
            ApplyMinMaxSize();
        }
    }

    /// <inheritdoc />
    public override LogicalSize MaxSize
    {
        get
        {
            EnsureNotDestroyed();
            return _maxSize;
        }
        set
        {
            EnsureNotDestroyed();
            _maxSize = value;
            ApplyMinMaxSize();
        }
    }

    /// <inheritdoc />
    public override bool IsFullscreen
    {
        get
        {
            EnsureNotDestroyed();
            return _isFullscreen;
        }
        set
        {
            EnsureNotDestroyed();
            if (_isFullscreen == value)
                return;

            _isFullscreen = value;
            DestroyCustomCursor();

            if (_xdgToplevel is not 0)
            {
                uint version = WaylandClient.wl_proxy_get_version(_xdgToplevel);
                if (value)
                    WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 11, null, version, 0, 0);
                else
                    WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 12, null, version, 0);

                _ = WaylandClient.wl_display_flush(_app.Display);
            }
        }
    }

    /// <inheritdoc />
    public override void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
    }

    /// <inheritdoc />
    public override void SetCustomCursor(ReadOnlySpan<byte> rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
        EnsureNotDestroyed();
        DestroyCustomCursor();

        if (rgbaData.IsEmpty || width <= 0 || height <= 0)
        {
            if (_app.Pointer is not 0)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _app.Pointer,
                    0,
                    null,
                    WaylandClient.wl_proxy_get_version(_app.Pointer),
                    0,
                    _app.LastSerial,
                    0,
                    0,
                    0);
                _ = WaylandClient.wl_display_flush(_app.Display);
            }

            return;
        }

        if (_app.Compositor is 0 || _app.Shm is 0 || _app.Pointer is 0)
            return;

        int stride = width * 4;
        int size = stride * height;
        if (rgbaData.Length < size)
            return;

        int fd = memfd_create("shimakaze_cursor", 0);
        if (fd < 0)
            return;

        if (ftruncate(fd, size) is not 0)
        {
            _ = close(fd);
            return;
        }

        nint mapped = mmap(0, (nuint)size, 3, 1, fd, 0);
        if (mapped == -1)
        {
            _ = close(fd);
            return;
        }

        byte* dst = (byte*)mapped;
        for (int i = 0; i < size; i += 4)
        {
            dst[i] = rgbaData[i + 2];
            dst[i + 1] = rgbaData[i + 1];
            dst[i + 2] = rgbaData[i];
            dst[i + 3] = rgbaData[i + 3];
        }

        _ = munmap(mapped, (nuint)size);

        _cursorPool = WaylandClient.wl_proxy_marshal_flags(
            _app.Shm,
            0,
            WaylandInterfaces.WlShmPool,
            WaylandClient.wl_proxy_get_version(_app.Shm),
            0,
            0,
            fd,
            (uint)size);
        _ = close(fd);
        if (_cursorPool is 0)
            return;

        _cursorBuffer = WaylandClient.wl_proxy_marshal_flags(
            _cursorPool,
            0,
            WaylandInterfaces.WlBuffer,
            WaylandClient.wl_proxy_get_version(_cursorPool),
            0,
            0,
            0,
            width,
            height,
            stride,
            0u);
        _cursorSurface = WaylandClient.wl_proxy_marshal_flags(
            _app.Compositor,
            0,
            WaylandInterfaces.WlSurface,
            WaylandClient.wl_proxy_get_version(_app.Compositor),
            0,
            0);
        if (_cursorBuffer is 0 || _cursorSurface is 0)
        {
            DestroyCustomCursor();
            return;
        }

        uint surfaceVersion = WaylandClient.wl_proxy_get_version(_cursorSurface);
        WaylandClient.wl_proxy_marshal_flags(_cursorSurface, 1, null, surfaceVersion, 0, _cursorBuffer, 0, 0);
        WaylandClient.wl_proxy_marshal_flags(_cursorSurface, 2, null, surfaceVersion, 0, 0, 0, width, height);
        WaylandClient.wl_proxy_marshal_flags(_cursorSurface, 6, null, surfaceVersion, 0);

        WaylandClient.wl_proxy_marshal_flags(
            _app.Pointer,
            0,
            null,
            WaylandClient.wl_proxy_get_version(_app.Pointer),
            0,
            _app.LastSerial,
            _cursorSurface,
            hotX,
            hotY);
        _ = WaylandClient.wl_display_flush(_app.Display);
    }

    /// <inheritdoc />
    public override bool IsImeEnabled
    {
        get
        {
            EnsureNotDestroyed();
            return _isImeEnabled;
        }
        set
        {
            EnsureNotDestroyed();
            if (_isImeEnabled == value)
                return;

            _isImeEnabled = value;
            _app.SetImeEnabled(value);
        }
    }

    /// <inheritdoc />
    public override void SetImePosition(LogicalPoint position)
    {
        EnsureNotDestroyed();
        _app.SetImeCursorRectangle((int)Math.Round(position.X), (int)Math.Round(position.Y), 1, 20);
    }

    /// <inheritdoc />
    public override void Show()
    {
        EnsureNotDestroyed();
        _isVisible = true;
        CommitSurface();
    }

    /// <inheritdoc />
    public override void Hide()
    {
        EnsureNotDestroyed();
        _isVisible = false;
        HideDecorations();
        if (!_hasExternalSurface)
        {
            WaylandClient.wl_proxy_marshal_flags(_surface, 1, null, WaylandClient.wl_proxy_get_version(_surface), 0, 0, 0, 0);
            _bufferAttached = false;
        }

        CommitSurface();
    }

    /// <inheritdoc />
    public override void Minimize()
    {
        EnsureNotDestroyed();
        WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 13, null, WaylandClient.wl_proxy_get_version(_xdgToplevel), 0);
        SetState(WindowState.Minimized);
    }

    /// <inheritdoc />
    public override void Maximize()
    {
        EnsureNotDestroyed();
        WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 9, null, WaylandClient.wl_proxy_get_version(_xdgToplevel), 0);
        SetState(WindowState.Maximized);
    }

    /// <inheritdoc />
    public override void Restore()
    {
        EnsureNotDestroyed();
        if (_state is WindowState.Maximized)
            WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 10, null, WaylandClient.wl_proxy_get_version(_xdgToplevel), 0);

        SetState(WindowState.Normal);
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (_surface is 0)
            return;

        CancelEventArgs args = new();
        OnClosing(args);
        if (!args.Cancel)
            Dispose();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        DestroyDecorations();
        _titleText?.Dispose();
        DestroyCustomCursor();
        DestroyBuffer();

        if (_decoration is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(_decoration, 0, null, WaylandClient.wl_proxy_get_version(_decoration), WaylandClient.WlMarshalFlagDestroy);
            _decoration = 0;
        }

        if (_xdgToplevel is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(_xdgToplevel, 0, null, WaylandClient.wl_proxy_get_version(_xdgToplevel), WaylandClient.WlMarshalFlagDestroy);
            _xdgToplevel = 0;
        }

        if (_xdgSurface is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(_xdgSurface, 0, null, WaylandClient.wl_proxy_get_version(_xdgSurface), WaylandClient.WlMarshalFlagDestroy);
            _xdgSurface = 0;
        }

        if (_surface is not 0)
        {
            _app.Windows.TryRemove(_surface, out _);
            WaylandClient.wl_proxy_marshal_flags(_surface, 0, null, WaylandClient.wl_proxy_get_version(_surface), WaylandClient.WlMarshalFlagDestroy);
            _surface = 0;
            _isVisible = false;
            OnClosed(EventArgs.Empty);
        }

        NativeMemory.Free(_xdgSurfaceListener);
        NativeMemory.Free(_xdgToplevelListener);
        NativeMemory.Free(_bufferListener);
        if (_decorationListener != null)
            NativeMemory.Free(_decorationListener);

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
            _selfHandle = default;
        }

        base.Dispose(disposing);
    }

    private void DestroyCustomCursor()
    {
        if (_cursorBuffer is not 0)
        {
            WaylandClient.wl_proxy_destroy(_cursorBuffer);
            _cursorBuffer = 0;
        }

        if (_cursorPool is not 0)
        {
            WaylandClient.wl_proxy_destroy(_cursorPool);
            _cursorPool = 0;
        }

        if (_cursorSurface is not 0)
        {
            WaylandClient.wl_proxy_destroy(_cursorSurface);
            _cursorSurface = 0;
        }
    }

    private void CommitSurface()
    {
        uint version = WaylandClient.wl_proxy_get_version(_surface);
        if (_isVisible && _configured)
        {
            UpdateWindowGeometry();
            UpdateDecorations();

            if (!_hasExternalSurface)
            {
                bool newBuffer = EnsureBuffer();
                if (_shmBuffer is not 0 && (newBuffer || !_bufferAttached))
                {
                    WaylandClient.wl_proxy_marshal_flags(_surface, 1, null, version, 0, _shmBuffer, 0, 0);
                    WaylandClient.wl_proxy_marshal_flags(_surface, 2, null, version, 0, 0, 0, _bufferWidth, _bufferHeight);
                    _bufferAttached = true;
                }
            }
        }

        WaylandClient.wl_proxy_marshal_flags(_surface, 6, null, version, 0);
        _ = WaylandClient.wl_display_flush(_app.Display);
    }

    private bool EnsureBuffer()
    {
        if (_app.Shm is 0 || _surface is 0)
            return false;

        int width = Math.Max(1, (int)Math.Round(_size.Width));
        int height = Math.Max(1, (int)Math.Round(_size.Height));
        if (_shmBuffer is not 0 && _bufferWidth == width && _bufferHeight == height && !_bufferDirty)
            return false;

        int stride = width * 4;
        int size = stride * height;
        if (!EnsureShmPool(size * 2))
            return false;

        int offset = _bufferSlot * size;
        DrawWindowContent(width, height, offset);

        nint buffer = WaylandClient.wl_proxy_marshal_flags(
            _shmPool,
            0,
            WaylandInterfaces.WlBuffer,
            WaylandClient.wl_proxy_get_version(_shmPool),
            0,
            0,
            offset,
            width,
            height,
            stride,
            0u);
        if (buffer is 0)
            return false;

        _bufferSlot ^= 1;

        _ = WaylandClient.wl_proxy_add_listener(buffer, _bufferListener, GCHandle.ToIntPtr(_selfHandle));
        if (_shmBuffer is not 0)
        {
            if (_bufferReleased)
                DestroyBufferObject(_shmBuffer);
            else
                _retiredBuffers.Add(_shmBuffer);
        }

        _shmBuffer = buffer;
        _bufferWidth = width;
        _bufferHeight = height;
        _bufferReleased = false;
        _bufferDirty = false;
        return true;
    }

    private bool EnsureShmPool(int size)
    {
        if (_shmPool is 0)
        {
            int fd = memfd_create("shimakaze_window", 0);
            if (fd < 0)
                return false;

            if (ftruncate(fd, size) is not 0)
            {
                _ = close(fd);
                return false;
            }

            nint mapped = mmap(0, (nuint)size, 3, 1, fd, 0);
            if (mapped == -1)
            {
                _ = close(fd);
                return false;
            }

            nint pool = WaylandClient.wl_proxy_marshal_flags(
                _app.Shm,
                0,
                WaylandInterfaces.WlShmPool,
                WaylandClient.wl_proxy_get_version(_app.Shm),
                0,
                0,
                fd,
                size);
            if (pool is 0)
            {
                _ = munmap(mapped, (nuint)size);
                _ = close(fd);
                return false;
            }

            _shmFd = fd;
            _shmMap = mapped;
            _shmCapacity = size;
            _shmPool = pool;
            return true;
        }

        if (size <= _shmCapacity)
            return true;

        // 按约 2 倍容量增长，拖动缩放时避免每帧重新 ftruncate/mmap。
        int capacity = _shmCapacity <= int.MaxValue / 2 ? Math.Max(size, _shmCapacity * 2) : size;
        if (ftruncate(_shmFd, capacity) is not 0)
            return false;

        nint mapped2 = mmap(0, (nuint)capacity, 3, 1, _shmFd, 0);
        if (mapped2 == -1)
            return false;

        _ = munmap(_shmMap, (nuint)_shmCapacity);
        _shmMap = mapped2;
        WaylandClient.wl_proxy_marshal_flags(
            _shmPool,
            2,
            null,
            WaylandClient.wl_proxy_get_version(_shmPool),
            0,
            capacity);
        _shmCapacity = capacity;
        return true;
    }

    private void DestroyBuffer()
    {
        if (_shmBuffer is not 0)
        {
            DestroyBufferObject(_shmBuffer);
            _shmBuffer = 0;
        }

        foreach (nint buffer in _retiredBuffers)
            DestroyBufferObject(buffer);

        _retiredBuffers.Clear();

        if (_shmPool is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(
                _shmPool,
                1,
                null,
                WaylandClient.wl_proxy_get_version(_shmPool),
                WaylandClient.WlMarshalFlagDestroy);
            _shmPool = 0;
        }

        if (_shmMap is not 0)
        {
            _ = munmap(_shmMap, (nuint)_shmCapacity);
            _shmMap = 0;
        }

        if (_shmFd >= 0)
        {
            _ = close(_shmFd);
            _shmFd = -1;
        }

        _shmCapacity = 0;
        _bufferWidth = 0;
        _bufferHeight = 0;
        _bufferReleased = false;
        _bufferAttached = false;
    }

    private static void DestroyBufferObject(nint buffer)
    {
        WaylandClient.wl_proxy_marshal_flags(
            buffer,
            0,
            null,
            WaylandClient.wl_proxy_get_version(buffer),
            WaylandClient.WlMarshalFlagDestroy);
    }

    private void SetState(WindowState newState)
    {
        if (_state == newState)
            return;

        _state = newState;
        OnStateChanged(new(newState));
    }

    private void ApplyConfigureStates(bool maximized, bool fullscreen, bool activated)
    {
        if (_isFullscreen != fullscreen)
        {
            _isFullscreen = fullscreen;
            ApplyMinMaxSize();
            UpdateDecorationsAndGeometry();
        }

        var previousState = _state;
        if (maximized)
            SetState(WindowState.Maximized);
        else if (_state is WindowState.Maximized)
            SetState(WindowState.Normal);

        if (previousState != _state)
            InvalidateDecorations();

        if (_isFocused != activated)
        {
            _isFocused = activated;
            InvalidateDecorations();
            if (activated)
                RaiseGotFocus();
            else
                RaiseLostFocus();
        }
    }

    internal void RaiseKeyDown(KeyEventArgs e) => OnKeyDown(e);
    internal void RaiseKeyUp(KeyEventArgs e) => OnKeyUp(e);
    internal void RaiseMouseDown(MouseButtonEventArgs e) => OnMouseDown(e);
    internal void RaiseMouseUp(MouseButtonEventArgs e) => OnMouseUp(e);
    internal void RaiseMouseMove(MouseMoveEventArgs e) => OnMouseMove(e);
    internal void RaiseMouseWheel(MouseWheelEventArgs e) => OnMouseWheel(e);
    internal void RaiseMouseEnter() => OnMouseEnter(EventArgs.Empty);
    internal void RaiseMouseLeave() => OnMouseLeave(EventArgs.Empty);
    internal void RaiseGotFocus() => OnGotFocus(EventArgs.Empty);
    internal void RaiseLostFocus() => OnLostFocus(EventArgs.Empty);
    internal void RaiseTextInput(TextInputEventArgs e) => OnTextInput(e);
    internal void RaiseImeCompositionStart() => OnImeCompositionStart();
    internal void RaiseImeCompositionUpdate(string text, int cursorPosition) => OnImeCompositionUpdate(new(text, cursorPosition));
    internal void RaiseImeCompositionEnd() => OnImeCompositionEnd();
    internal void RaiseFileDrop(IReadOnlyList<string> files, LogicalPoint location) => OnFileDrop(new(files, location));

    private void EnsureNotDestroyed()
        => ObjectDisposedException.ThrowIf(_surface is 0, this);

    private bool UseClientDecorations
        => !_isBorderless
        && !_isFullscreen
        && _app.Subcompositor is not 0
        && (_decoration is 0 || _decorationMode is 1u);

    private int DecorationExtraWidth
        => UseClientDecorations ? ClientDecorationBorderWidth * 2 : 0;

    private int DecorationExtraHeight
        => UseClientDecorations ? ClientDecorationTitleBarHeight + ClientDecorationBorderWidth : 0;

    private void ApplyMinMaxSize()
    {
        if (_xdgToplevel is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(_xdgToplevel);
        int extraWidth = DecorationExtraWidth;
        int extraHeight = DecorationExtraHeight;

        int minWidth = (int)Math.Round(_minSize.Width);
        int minHeight = (int)Math.Round(_minSize.Height);
        WaylandClient.wl_proxy_marshal_flags(
            _xdgToplevel,
            8,
            null,
            version,
            0,
            minWidth > 0 ? minWidth + extraWidth : 0,
            minHeight > 0 ? minHeight + extraHeight : 0);

        int maxWidth = (int)Math.Round(_maxSize.Width);
        int maxHeight = (int)Math.Round(_maxSize.Height);
        WaylandClient.wl_proxy_marshal_flags(
            _xdgToplevel,
            7,
            null,
            version,
            0,
            maxWidth > 0 ? maxWidth + extraWidth : 0,
            maxHeight > 0 ? maxHeight + extraHeight : 0);

        _ = WaylandClient.wl_display_flush(_app.Display);
    }

    private void UpdateWindowGeometry()
    {
        if (_xdgSurface is 0)
            return;

        int width = Math.Max(1, (int)Math.Round(_size.Width));
        int height = Math.Max(1, (int)Math.Round(_size.Height));
        uint xdgVersion = WaylandClient.wl_proxy_get_version(_xdgSurface);

        if (UseClientDecorations)
        {
            WaylandClient.wl_proxy_marshal_flags(
                _xdgSurface,
                3,
                null,
                xdgVersion,
                0,
                -ClientDecorationBorderWidth,
                -ClientDecorationTitleBarHeight,
                width + (ClientDecorationBorderWidth * 2),
                height + ClientDecorationTitleBarHeight + ClientDecorationBorderWidth);
        }
        else
        {
            WaylandClient.wl_proxy_marshal_flags(
                _xdgSurface,
                3,
                null,
                xdgVersion,
                0,
                0,
                0,
                width,
                height);
        }
    }

    private void InvalidateDecorations()
    {
        if (_surface is 0)
            return;

        _decorationDirty = true;
        if (_isVisible && _configured)
        {
            UpdateDecorations();
            _ = WaylandClient.wl_display_flush(_app.Display);
        }
    }

    private void UpdateDecorationsAndGeometry()
    {
        if (_surface is 0)
            return;

        _decorationDirty = true;
        if (_isVisible && _configured)
            CommitSurface();
    }

    [LibraryImport("libc", EntryPoint = "memfd_create", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int memfd_create(string name, uint flags);

    [LibraryImport("libc", EntryPoint = "ftruncate")]
    private static partial int ftruncate(int fd, nint length);

    [LibraryImport("libc", EntryPoint = "mmap")]
    private static partial nint mmap(nint addr, nuint length, int prot, int flags, int fd, nint offset);

    [LibraryImport("libc", EntryPoint = "munmap")]
    private static partial int munmap(nint addr, nuint length);

    [LibraryImport("libc", EntryPoint = "close")]
    private static partial int close(int fd);
}