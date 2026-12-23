using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandWindow
{
    private const int DecorationPartTop = 1;
    private const int DecorationPartLeft = 2;
    private const int DecorationPartRight = 3;
    private const int DecorationPartBottom = 4;

    /// <summary>
    /// 仅在无外部图形渲染表面时填充主客户区背景，避免覆盖外部 GPU/Skia 帧缓冲。
    /// </summary>
    private void DrawWindowContent(int width, int height, int offset = 0)
    {
        Span<uint> pixels = new((byte*)_shmMap + offset, width * height);
        pixels.Fill(0xFFF0F0F0u);
    }

    private void UpdateDecorations()
    {
        if (!UseClientDecorations
            || !_isVisible
            || !_configured
            || _app.Shm is 0
            || _app.Subcompositor is 0)
        {
            HideDecorations();
            return;
        }

        int width = Math.Max(1, (int)Math.Round(_size.Width));
        int height = Math.Max(1, (int)Math.Round(_size.Height));
        int border = ClientDecorationBorderWidth;
        int titleHeight = ClientDecorationTitleBarHeight;
        int edge = ClientDecorationEdgeSize;

        _topDecoration ??= new(this, DecorationPartTop);
        _leftDecoration ??= new(this, DecorationPartLeft);
        _rightDecoration ??= new(this, DecorationPartRight);
        _bottomDecoration ??= new(this, DecorationPartBottom);

        bool forceRedraw = _decorationDirty;
        _decorationDirty = false;

        _topDecoration.Update(-border, -titleHeight, width + (border * 2), titleHeight, forceRedraw, DrawTopDecoration);
        _leftDecoration.Update(-edge, 0, edge, height, forceRedraw, DrawLeftDecoration);
        _rightDecoration.Update(width, 0, edge, height, forceRedraw, DrawRightDecoration);
        _bottomDecoration.Update(-edge, height, width + (edge * 2), edge, forceRedraw, DrawBottomDecoration);
    }

    private void HideDecorations()
    {
        _topDecoration?.Hide();
        _leftDecoration?.Hide();
        _rightDecoration?.Hide();
        _bottomDecoration?.Hide();
    }

    private void DestroyDecorations()
    {
        _topDecoration?.Dispose();
        _topDecoration = null;
        _leftDecoration?.Dispose();
        _leftDecoration = null;
        _rightDecoration?.Dispose();
        _rightDecoration = null;
        _bottomDecoration?.Dispose();
        _bottomDecoration = null;
    }

    private void HandleDecorationBufferRelease(nint buffer)
    {
        if (_topDecoration?.TryReleaseBuffer(buffer) is true)
            return;
        if (_leftDecoration?.TryReleaseBuffer(buffer) is true)
            return;
        if (_rightDecoration?.TryReleaseBuffer(buffer) is true)
            return;
        _ = _bottomDecoration?.TryReleaseBuffer(buffer);
    }

    private void DrawTopDecoration(Span<uint> pixels, int width, int height)
    {
        // Windows 10 浅色窗口样式：白色标题栏、中性灰 1px 外边框、底部分隔线与左对齐标题。
        uint borderColor = _isFocused ? 0xFF707070u : 0xFFAAAAAAu;
        const uint titleBackground = 0xFFFFFFFFu;
        const uint titleSeparator = 0xFFE5E5E5u;
        uint symbolColor = _isFocused ? 0xFF000000u : 0xFF999999u;

        pixels.Fill(titleBackground);
        pixels[..width].Fill(borderColor);
        if (height > 1)
            pixels[((height - 1) * width)..].Fill(titleSeparator);

        for (int y = 0; y < height; y++)
        {
            pixels[y * width] = borderColor;
            pixels[(y * width) + width - 1] = borderColor;
        }

        if (height < 15 || width < (ClientDecorationButtonWidth * 3) + 2)
            return;

        int closeX = width - 1 - ClientDecorationButtonWidth;
        int maximizeX = closeX - ClientDecorationButtonWidth;
        int minimizeX = maximizeX - ClientDecorationButtonWidth;
        int centerY = height / 2;

        if (_hoveredButton is 3)
            FillRect(pixels, width, closeX, 1, ClientDecorationButtonWidth, height - 2, 0xFFE81123u);
        else if (_hoveredButton is 2)
            FillRect(pixels, width, maximizeX, 1, ClientDecorationButtonWidth, height - 2, 0xFFE5E5E5u);
        else if (_hoveredButton is 1)
            FillRect(pixels, width, minimizeX, 1, ClientDecorationButtonWidth, height - 2, 0xFFE5E5E5u);

        uint closeColor = _hoveredButton is 3 ? 0xFFFFFFFFu : symbolColor;
        DrawCloseIcon(pixels, width, closeX + (ClientDecorationButtonWidth / 2), centerY, closeColor);
        if (_state is WindowState.Maximized)
            DrawRestoreIcon(pixels, width, maximizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);
        else
            DrawMaximizeIcon(pixels, width, maximizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);
        DrawMinimizeIcon(pixels, width, minimizeX + (ClientDecorationButtonWidth / 2), centerY, symbolColor);

        _titleText ??= new WaylandTitleText();
        _titleText.Draw(pixels, width, height, minimizeX - 4, _title, symbolColor);
    }

    private void DrawLeftDecoration(Span<uint> pixels, int width, int height)
    {
        uint borderColor = _isFocused ? 0xFF707070u : 0xFFAAAAAAu;
        pixels.Clear();

        // 仅最右 1px 为可见边框，其余为透明拖拽缩放热区。
        int visibleX = width - 1;
        for (int y = 0; y < height; y++)
            pixels[(y * width) + visibleX] = borderColor;
    }

    private void DrawRightDecoration(Span<uint> pixels, int width, int height)
    {
        uint borderColor = _isFocused ? 0xFF707070u : 0xFFAAAAAAu;
        pixels.Clear();

        // 仅最左 1px 为可见边框，其余为透明拖拽缩放热区。
        for (int y = 0; y < height; y++)
            pixels[y * width] = borderColor;
    }

    private void DrawBottomDecoration(Span<uint> pixels, int width, int height)
    {
        uint borderColor = _isFocused ? 0xFF707070u : 0xFFAAAAAAu;
        pixels.Clear();

        // 仅首行中间对应可见窗口宽度的区域为 1px 可见底边，衔接左右边框。
        int startX = ClientDecorationEdgeSize - ClientDecorationBorderWidth;
        int visibleWidth = width - (startX * 2);
        if (visibleWidth > 0 && startX >= 0 && startX + visibleWidth <= width)
            pixels.Slice(startX, visibleWidth).Fill(borderColor);
    }

    internal void UpdateClientSideHover(int part, LogicalPoint position)
    {
        if (!UseClientDecorations
            || !_isVisible
            || part is not DecorationPartTop)
        {
            ClearClientSideHover();
            return;
        }

        int totalWidth = Math.Max(1, (int)Math.Round(_size.Width)) + (ClientDecorationBorderWidth * 2);
        int x = (int)Math.Floor(position.X);
        int y = (int)Math.Floor(position.Y);

        int button = 0;
        if (y >= 0 && y < ClientDecorationTitleBarHeight && x >= 0 && x < totalWidth)
        {
            int rightEdge = totalWidth - ClientDecorationBorderWidth;
            if (x >= rightEdge - ClientDecorationButtonWidth && x < rightEdge)
                button = 3;
            else if (x >= rightEdge - (ClientDecorationButtonWidth * 2) && x < rightEdge - ClientDecorationButtonWidth)
                button = 2;
            else if (x >= rightEdge - (ClientDecorationButtonWidth * 3) && x < rightEdge - (ClientDecorationButtonWidth * 2))
                button = 1;
        }

        if (_hoveredButton != button)
        {
            _hoveredButton = button;
            InvalidateDecorations();
        }
    }

    internal void ClearClientSideHover()
    {
        if (_hoveredButton is not 0)
        {
            _hoveredButton = 0;
            InvalidateDecorations();
        }
    }

    internal bool HandleClientSidePointerButton(int part, MouseButton button, LogicalPoint position, uint serial)
    {
        if (button is not MouseButton.Left
            || !UseClientDecorations
            || !_isVisible)
        {
            return false;
        }

        int clientWidth = Math.Max(1, (int)Math.Round(_size.Width));
        int clientHeight = Math.Max(1, (int)Math.Round(_size.Height));
        int x = (int)Math.Floor(position.X);
        int y = (int)Math.Floor(position.Y);

        if (part is DecorationPartLeft)
        {
            uint edges = 4u; // left
            if (y >= clientHeight - ClientDecorationEdgeSize)
                edges |= 2u; // bottom
            StartInteractiveResize(serial, edges);
            return true;
        }

        if (part is DecorationPartRight)
        {
            uint edges = 8u; // right
            if (y >= clientHeight - ClientDecorationEdgeSize)
                edges |= 2u; // bottom
            StartInteractiveResize(serial, edges);
            return true;
        }

        if (part is DecorationPartBottom)
        {
            uint edges = 2u; // bottom
            int totalBottomWidth = clientWidth + (ClientDecorationEdgeSize * 2);
            if (x < ClientDecorationEdgeSize * 2)
                edges |= 4u; // left
            else if (x >= totalBottomWidth - (ClientDecorationEdgeSize * 2))
                edges |= 8u; // right
            StartInteractiveResize(serial, edges);
            return true;
        }

        if (part is not DecorationPartTop)
            return false;

        int totalTopWidth = clientWidth + (ClientDecorationBorderWidth * 2);
        if (x < 0 || y < 0 || x >= totalTopWidth || y >= ClientDecorationTitleBarHeight)
            return false;

        const int topResizeEdge = 5;
        uint topEdges = 0;
        if (y < topResizeEdge)
            topEdges |= 1u; // top
        if (x < ClientDecorationEdgeSize)
            topEdges |= 4u; // left
        if (x >= totalTopWidth - ClientDecorationEdgeSize)
            topEdges |= 8u; // right

        if (topEdges is not 0)
        {
            StartInteractiveResize(serial, topEdges);
            return true;
        }

        int rightEdge = totalTopWidth - ClientDecorationBorderWidth;
        if (x >= rightEdge - ClientDecorationButtonWidth)
        {
            Close();
            return true;
        }

        if (x >= rightEdge - (ClientDecorationButtonWidth * 2))
        {
            if (_state is WindowState.Maximized)
                Restore();
            else
                Maximize();
            return true;
        }

        if (x >= rightEdge - (ClientDecorationButtonWidth * 3))
        {
            Minimize();
            return true;
        }

        long now = Environment.TickCount64;
        if (now - _lastTitleBarClickTicks <= 500)
        {
            _lastTitleBarClickTicks = 0;
            if (_state is WindowState.Maximized)
                Restore();
            else
                Maximize();
            return true;
        }

        _lastTitleBarClickTicks = now;

        if (_app.Seat is not 0)
        {
            WaylandClient.wl_proxy_marshal_flags(
                _xdgToplevel,
                5,
                null,
                WaylandClient.wl_proxy_get_version(_xdgToplevel),
                0,
                _app.Seat,
                serial);
            _ = WaylandClient.wl_display_flush(_app.Display);
        }

        return true;
    }

    private void StartInteractiveResize(uint serial, uint edges)
    {
        if (_app.Seat is 0)
            return;

        WaylandClient.wl_proxy_marshal_flags(
            _xdgToplevel,
            6,
            null,
            WaylandClient.wl_proxy_get_version(_xdgToplevel),
            0,
            _app.Seat,
            serial,
            edges);
        _ = WaylandClient.wl_display_flush(_app.Display);
    }

    private sealed class DecorationSubsurface(WaylandWindow owner, int part) : IDisposable
    {
        private readonly WaylandWindow _owner = owner;
        private readonly int _part = part;
        private readonly HashSet<nint> _retiredBuffers = [];
        private nint _surface;
        private nint _subsurface;
        private nint _shmPool;
        private nint _shmBuffer;
        private nint _shmMap;
        private int _shmFd = -1;
        private int _shmCapacity;
        private int _width;
        private int _height;
        private int _posX;
        private int _posY;
        private int _bufferSlot;
        private bool _hasPosition;
        private bool _bufferReleased;
        private bool _bufferAttached;
        private bool _disposed;

        public void Update(int posX, int posY, int width, int height, bool forceRedraw, Action<Span<uint>, int, int> draw)
        {
            if (_disposed || width <= 0 || height <= 0)
                return;

            if (!EnsureSurface())
                return;

            bool positionChanged = !_hasPosition || _posX != posX || _posY != posY;
            if (positionChanged)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _subsurface,
                    1,
                    null,
                    WaylandClient.wl_proxy_get_version(_subsurface),
                    0,
                    posX,
                    posY);
                _posX = posX;
                _posY = posY;
                _hasPosition = true;
            }

            bool needBuffer = forceRedraw || !_bufferAttached || _shmBuffer is 0 || _width != width || _height != height;
            if (needBuffer)
            {
                if (!RenderNewBuffer(width, height, draw))
                    return;

                uint surfaceVersion = WaylandClient.wl_proxy_get_version(_surface);
                WaylandClient.wl_proxy_marshal_flags(_surface, 1, null, surfaceVersion, 0, _shmBuffer, 0, 0);
                WaylandClient.wl_proxy_marshal_flags(_surface, 2, null, surfaceVersion, 0, 0, 0, width, height);
                WaylandClient.wl_proxy_marshal_flags(_surface, 6, null, surfaceVersion, 0);
                _bufferAttached = true;
            }
            else if (positionChanged)
            {
                WaylandClient.wl_proxy_marshal_flags(_surface, 6, null, WaylandClient.wl_proxy_get_version(_surface), 0);
            }
        }

        public void Hide()
        {
            if (_disposed || _surface is 0 || !_bufferAttached)
                return;

            uint surfaceVersion = WaylandClient.wl_proxy_get_version(_surface);
            WaylandClient.wl_proxy_marshal_flags(_surface, 1, null, surfaceVersion, 0, 0, 0, 0);
            WaylandClient.wl_proxy_marshal_flags(_surface, 6, null, surfaceVersion, 0);
            _bufferAttached = false;
        }

        public bool TryReleaseBuffer(nint buffer)
        {
            if (buffer == _shmBuffer)
            {
                _bufferReleased = true;
                return true;
            }

            if (_retiredBuffers.Remove(buffer))
            {
                DestroyBufferObject(buffer);
                return true;
            }

            return false;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            DestroyBuffers();

            if (_subsurface is not 0)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _subsurface,
                    0,
                    null,
                    WaylandClient.wl_proxy_get_version(_subsurface),
                    WaylandClient.WlMarshalFlagDestroy);
                _subsurface = 0;
            }

            if (_surface is not 0)
            {
                _owner._app.DecorationSurfaces.TryRemove(_surface, out _);
                WaylandClient.wl_proxy_marshal_flags(
                    _surface,
                    0,
                    null,
                    WaylandClient.wl_proxy_get_version(_surface),
                    WaylandClient.WlMarshalFlagDestroy);
                _surface = 0;
            }
        }

        private bool EnsureSurface()
        {
            if (_surface is not 0 && _subsurface is not 0)
                return true;

            if (_owner._app.Compositor is 0
                || _owner._app.Subcompositor is 0
                || _owner._surface is 0)
            {
                return false;
            }

            _surface = WaylandClient.wl_proxy_marshal_flags(
                _owner._app.Compositor,
                0,
                WaylandInterfaces.WlSurface,
                WaylandClient.wl_proxy_get_version(_owner._app.Compositor),
                0,
                0);
            if (_surface is 0)
                return false;

            _subsurface = WaylandClient.wl_proxy_marshal_flags(
                _owner._app.Subcompositor,
                1,
                WaylandInterfaces.WlSubsurface,
                WaylandClient.wl_proxy_get_version(_owner._app.Subcompositor),
                0,
                0,
                _surface,
                _owner._surface);
            if (_subsurface is 0)
            {
                WaylandClient.wl_proxy_marshal_flags(
                    _surface,
                    0,
                    null,
                    WaylandClient.wl_proxy_get_version(_surface),
                    WaylandClient.WlMarshalFlagDestroy);
                _surface = 0;
                return false;
            }

            // 设为 desync 模式，使标题栏悬停/标题更新可独立提交，不干扰主客户区渲染线程。
            WaylandClient.wl_proxy_marshal_flags(
                _subsurface,
                5,
                null,
                WaylandClient.wl_proxy_get_version(_subsurface),
                0);

            _owner._app.DecorationSurfaces[_surface] = (_owner, _part);
            return true;
        }

        private bool RenderNewBuffer(int width, int height, Action<Span<uint>, int, int> draw)
        {
            int stride = width * 4;
            int size = stride * height;
            if (!EnsureShmPool(size * 2))
                return false;

            int offset = _bufferSlot * size;
            Span<uint> pixels = new((byte*)_shmMap + offset, width * height);
            draw(pixels, width, height);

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
            _ = WaylandClient.wl_proxy_add_listener(buffer, _owner._bufferListener, GCHandle.ToIntPtr(_owner._selfHandle));

            if (_shmBuffer is not 0)
            {
                if (_bufferReleased)
                    DestroyBufferObject(_shmBuffer);
                else
                    _retiredBuffers.Add(_shmBuffer);
            }

            _shmBuffer = buffer;
            _width = width;
            _height = height;
            _bufferReleased = false;
            return true;
        }

        private bool EnsureShmPool(int size)
        {
            if (_shmPool is 0)
            {
                int fd = WaylandClient.memfd_create("shimakaze_csd", 0);
                if (fd < 0)
                    return false;

                if (WaylandClient.ftruncate(fd, size) is not 0)
                {
                    _ = WaylandClient.Close(fd);
                    return false;
                }

                nint mapped = WaylandClient.mmap(0, (nuint)size, 3, 1, fd, 0);
                if (mapped == -1)
                {
                    _ = WaylandClient.Close(fd);
                    return false;
                }

                nint pool = WaylandClient.wl_proxy_marshal_flags(
                    _owner._app.Shm,
                    0,
                    WaylandInterfaces.WlShmPool,
                    WaylandClient.wl_proxy_get_version(_owner._app.Shm),
                    0,
                    0,
                    fd,
                    size);
                if (pool is 0)
                {
                    _ = WaylandClient.munmap(mapped, (nuint)size);
                    _ = WaylandClient.Close(fd);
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

            int capacity = _shmCapacity <= int.MaxValue / 2 ? Math.Max(size, _shmCapacity * 2) : size;
            if (WaylandClient.ftruncate(_shmFd, capacity) is not 0)
                return false;

            nint mapped2 = WaylandClient.mmap(0, (nuint)capacity, 3, 1, _shmFd, 0);
            if (mapped2 == -1)
                return false;

            _ = WaylandClient.munmap(_shmMap, (nuint)_shmCapacity);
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

        private void DestroyBuffers()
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
                _ = WaylandClient.munmap(_shmMap, (nuint)_shmCapacity);
                _shmMap = 0;
            }

            if (_shmFd >= 0)
            {
                _ = WaylandClient.Close(_shmFd);
                _shmFd = -1;
            }

            _shmCapacity = 0;
            _width = 0;
            _height = 0;
            _bufferReleased = false;
            _bufferAttached = false;
        }
    }

    private static void DrawCloseIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY + i, color);
            SetPixel(pixels, width, centerX + i, centerY - i, color);
        }
    }

    private static void DrawMaximizeIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY - 5, color);
            SetPixel(pixels, width, centerX + i, centerY + 5, color);
            SetPixel(pixels, width, centerX - 5, centerY + i, color);
            SetPixel(pixels, width, centerX + 5, centerY + i, color);
        }
    }

    private static void DrawRestoreIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        // 前景小方框（左下）
        for (int i = -5; i <= 3; i++)
        {
            SetPixel(pixels, width, centerX + i, centerY - 3, color);
            SetPixel(pixels, width, centerX + i, centerY + 5, color);
            SetPixel(pixels, width, centerX - 5, centerY + i + 2, color);
            SetPixel(pixels, width, centerX + 3, centerY + i + 2, color);
        }

        // 背景小方框（右上露出的顶边与右边）
        for (int i = -3; i <= 5; i++)
            SetPixel(pixels, width, centerX + i, centerY - 5, color);
        for (int i = -5; i <= 3; i++)
            SetPixel(pixels, width, centerX + 5, centerY + i, color);
    }

    private static void DrawMinimizeIcon(Span<uint> pixels, int width, int centerX, int centerY, uint color)
    {
        for (int i = -5; i <= 5; i++)
            SetPixel(pixels, width, centerX + i, centerY, color);
    }

    private static void FillRect(Span<uint> pixels, int stride, int x, int y, int rectWidth, int rectHeight, uint color)
    {
        int maxY = y + rectHeight;
        for (int row = Math.Max(0, y); row < maxY; row++)
        {
            int rowStart = (row * stride) + x;
            if (rowStart < 0 || rowStart + rectWidth > pixels.Length)
                continue;
            pixels.Slice(rowStart, rectWidth).Fill(color);
        }
    }

    private static void SetPixel(Span<uint> pixels, int width, int x, int y, uint color)
    {
        if (x < 0 || x >= width || y < 0)
            return;

        int index = (y * width) + x;
        if ((uint)index < (uint)pixels.Length)
            pixels[index] = color;
    }
}