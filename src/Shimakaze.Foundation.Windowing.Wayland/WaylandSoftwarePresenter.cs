using System;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 使用 Wayland <c>wl_shm</c> 双缓冲共享内存将 BGRA8888 像素缓冲区提交到 <c>wl_surface</c> 的软件呈现器。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed unsafe class WaylandSoftwarePresenter : ISoftwareWindowPresenter
{
    private const uint WlShmFormatArgb8888 = 0;
    private const int ProtReadWrite = 0x3;
    private const int MapShared = 0x1;

    private readonly nint _display;
    private readonly nint _shm;
    private readonly nint _surface;

    private nint _shmPool;
    private nint _shmMap;
    private int _shmFd = -1;
    private int _shmCapacity;
    private int _bufferWidth;
    private int _bufferHeight;
    private nint _buffer0;
    private nint _buffer1;
    private int _bufferSlot;
    private bool _disposed;

    public WaylandSoftwarePresenter(nint display, nint shm, nint surface)
    {
        if (display is 0
            || surface is 0)
        {
            throw new InvalidOperationException("Wayland 原生窗口句柄无效。");
        }

        if (shm is 0)
            throw new InvalidOperationException("当前 Wayland 合成器未提供 wl_shm 全局接口。");

        _display = display;
        _shm = shm;
        _surface = surface;
    }

    public void PresentBgra8888(nint pixels, int width, int height, int rowBytes)
    {
        if (_disposed
            || pixels is 0
            || width is <= 0
            || height is <= 0)
        {
            return;
        }

        if (!EnsureShmBuffers(width, height))
            return;

        int stride = width * 4;
        int frameBytes = stride * height;
        byte* dstBase = (byte*)_shmMap + (_bufferSlot * frameBytes);
        byte* srcBase = (byte*)pixels;

        if (rowBytes == stride)
        {
            Buffer.MemoryCopy(srcBase, dstBase, frameBytes, frameBytes);
        }
        else
        {
            for (int y = 0; y < height; y++)
            {
                Buffer.MemoryCopy(
                    srcBase + ((nint)y * rowBytes),
                    dstBase + ((nint)y * stride),
                    stride,
                    stride);
            }
        }

        nint buffer = _bufferSlot is 0 ? _buffer0 : _buffer1;
        _bufferSlot ^= 1;

        uint surfaceVersion = WaylandClient.wl_proxy_get_version(_surface);
        _ = WaylandClient.wl_proxy_marshal_flags(_surface, 1, null, surfaceVersion, 0, buffer, 0, 0);
        _ = WaylandClient.wl_proxy_marshal_flags(_surface, 2, null, surfaceVersion, 0, 0, 0, width, height);
        _ = WaylandClient.wl_proxy_marshal_flags(_surface, 6, null, surfaceVersion, 0);
        _ = WaylandClient.wl_display_flush(_display);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        DestroyShmResources();

        if (_display is not 0)
            _ = WaylandClient.wl_display_flush(_display);
    }

    private bool EnsureShmBuffers(int width, int height)
    {
        if (_shmPool is not 0
            && _buffer0 is not 0
            && _buffer1 is not 0
            && _bufferWidth == width
            && _bufferHeight == height)
        {
            return true;
        }

        int stride = width * 4;
        int frameBytes = stride * height;
        int totalBytes = frameBytes * 2;

        if (!EnsureShmPool(totalBytes))
            return false;

        DestroyBuffersOnly();

        uint poolVersion = WaylandClient.wl_proxy_get_version(_shmPool);
        nint buffer0 = WaylandClient.wl_proxy_marshal_flags(
            _shmPool,
            0,
            WaylandInterfaces.WlBuffer,
            poolVersion,
            0,
            0,
            0,
            width,
            height,
            stride,
            WlShmFormatArgb8888);
        nint buffer1 = WaylandClient.wl_proxy_marshal_flags(
            _shmPool,
            0,
            WaylandInterfaces.WlBuffer,
            poolVersion,
            0,
            0,
            frameBytes,
            width,
            height,
            stride,
            WlShmFormatArgb8888);

        if (buffer0 is 0
            || buffer1 is 0)
        {
            if (buffer0 is not 0)
                _ = WaylandClient.wl_proxy_marshal_flags(buffer0, 0, null, WaylandClient.wl_proxy_get_version(buffer0), WaylandClient.WlMarshalFlagDestroy);
            if (buffer1 is not 0)
                _ = WaylandClient.wl_proxy_marshal_flags(buffer1, 0, null, WaylandClient.wl_proxy_get_version(buffer1), WaylandClient.WlMarshalFlagDestroy);

            return false;
        }

        _buffer0 = buffer0;
        _buffer1 = buffer1;
        _bufferWidth = width;
        _bufferHeight = height;
        _bufferSlot = 0;
        return true;
    }

    private bool EnsureShmPool(int size)
    {
        if (_shmPool is 0)
        {
            int fd = WaylandClient.memfd_create("shimakaze_cpu", 0);
            if (fd < 0)
                return false;

            if (WaylandClient.ftruncate(fd, size) is not 0)
            {
                _ = WaylandClient.Close(fd);
                return false;
            }

            nint mapped = WaylandClient.mmap(0, (nuint)size, ProtReadWrite, MapShared, fd, 0);
            if (mapped == -1)
            {
                _ = WaylandClient.Close(fd);
                return false;
            }

            nint pool = WaylandClient.wl_proxy_marshal_flags(
                _shm,
                0,
                WaylandInterfaces.WlShmPool,
                WaylandClient.wl_proxy_get_version(_shm),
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

        // 按约 2 倍容量增长，拖动缩放窗口时避免每帧重新创建 memfd 与共享内存池。
        int capacity = _shmCapacity <= int.MaxValue / 2
            ? Math.Max(size, _shmCapacity * 2)
            : size;
        if (WaylandClient.ftruncate(_shmFd, capacity) is not 0)
            return false;

        nint mapped2 = WaylandClient.mmap(0, (nuint)capacity, ProtReadWrite, MapShared, _shmFd, 0);
        if (mapped2 == -1)
            return false;

        _ = WaylandClient.munmap(_shmMap, (nuint)_shmCapacity);
        _shmMap = mapped2;
        _ = WaylandClient.wl_proxy_marshal_flags(
            _shmPool,
            2,
            null,
            WaylandClient.wl_proxy_get_version(_shmPool),
            0,
            capacity);
        _shmCapacity = capacity;
        return true;
    }

    private void DestroyBuffersOnly()
    {
        if (_buffer0 is not 0)
        {
            _ = WaylandClient.wl_proxy_marshal_flags(_buffer0, 0, null, WaylandClient.wl_proxy_get_version(_buffer0), WaylandClient.WlMarshalFlagDestroy);
            _buffer0 = 0;
        }

        if (_buffer1 is not 0)
        {
            _ = WaylandClient.wl_proxy_marshal_flags(_buffer1, 0, null, WaylandClient.wl_proxy_get_version(_buffer1), WaylandClient.WlMarshalFlagDestroy);
            _buffer1 = 0;
        }

        _bufferWidth = 0;
        _bufferHeight = 0;
    }

    private void DestroyShmResources()
    {
        DestroyBuffersOnly();

        if (_shmPool is not 0)
        {
            _ = WaylandClient.wl_proxy_marshal_flags(_shmPool, 1, null, WaylandClient.wl_proxy_get_version(_shmPool), WaylandClient.WlMarshalFlagDestroy);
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
    }
}