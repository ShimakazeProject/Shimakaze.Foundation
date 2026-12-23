using System;
using System.Runtime.CompilerServices;
using System.Threading;

using Shimakaze.Foundation.Windowing;

using SkiaSharp;

namespace Shimakaze.Foundation.Graphics.Windowing;

/// <summary>
/// 基于 CPU 软件光栅化绑定到 <see cref="Window"/> 的图形渲染表面实现。
/// </summary>
/// <remarks>
/// <para>
/// 本实现使用 Skia CPU 光栅画布进行离屏绘制，并通过目标窗口后端提供的 <see cref="ISoftwareWindowPresenter"/>
/// 将像素缓冲区提交到窗口，无需 GPU 或 Dawn 驱动支持。
/// </para>
/// <para>
/// 调用方必须在销毁所属 <see cref="Window"/> 之前释放本实例，以确保原生呈现资源在窗口句柄失效前完成释放。
/// </para>
/// </remarks>
public sealed class CpuWindowSurface : IGraphicsSurface
{
    private readonly Window _window;
    private readonly ISoftwareWindowPresenter _presenter;

    private SKSurface? _rasterSurface;
    private GraphicsPresentMode _requestedPresentMode;
    private long _pendingSize;
    private bool _needsReconfigure;
    private bool _hasActiveFrame;
    private bool _disposed;

    /// <summary>
    /// 初始化绑定到指定窗口的 CPU 软件光栅图形渲染表面。
    /// </summary>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的图形表面配置选项。</param>
    public CpuWindowSurface(Window window, GraphicsSurfaceOptions? options = null)
    {
        _window = window;
        var effectiveOptions = options ?? new GraphicsSurfaceOptions();
        _requestedPresentMode = effectiveOptions.PresentMode;

        _presenter = window.CreateSoftwarePresenter();

        try
        {
            _window.SizeChanged += OnWindowSizeOrDpiChanged;
            _window.DpiChanged += OnWindowSizeOrDpiChanged;

            var pixelSize = _window.ClientPixelSize;
            _pendingSize = PackSize(pixelSize.Width, pixelSize.Height);
            ConfigureSurface(pixelSize.Width, pixelSize.Height);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public GraphicsBackendKind BackendKind => GraphicsBackendKind.Cpu;

    /// <inheritdoc />
    public int Width { get; private set; }

    /// <inheritdoc />
    public int Height { get; private set; }

    /// <inheritdoc />
    public GraphicsPresentMode PresentMode
    {
        get => (GraphicsPresentMode)Volatile.Read(ref Unsafe.As<GraphicsPresentMode, byte>(ref _requestedPresentMode));
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _ = Interlocked.Exchange(ref _requestedPresentMode, value);
        }
    }

    /// <inheritdoc />
    public GraphicsPresentMode ActualPresentMode => GraphicsPresentMode.Immediate;

    /// <inheritdoc />
    public void Resize(int width, int height)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_hasActiveFrame)
            throw new InvalidOperationException("不能在帧绘制进行期间调整表面尺寸。");

        _ = Interlocked.Exchange(ref _pendingSize, PackSize(width, height));
        Volatile.Write(ref _needsReconfigure, false);

        ConfigureSurface(width, height);
    }

    /// <inheritdoc />
    public IGraphicsFrame? BeginFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_hasActiveFrame)
            throw new InvalidOperationException("上一帧尚未结束或释放，不能重复调用 BeginFrame。");

        if (Interlocked.Exchange(ref _needsReconfigure, false))
        {
            var (targetWidth, targetHeight) = UnpackSize(Interlocked.Read(ref _pendingSize));
            ConfigureSurface(targetWidth, targetHeight);
        }

        if (Width is <= 0
            || Height is <= 0
            || _rasterSurface is null)
        {
            return null;
        }

        _hasActiveFrame = true;
        return new CpuGraphicsFrame(this, _rasterSurface, Width, Height);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _window.SizeChanged -= OnWindowSizeOrDpiChanged;
        _window.DpiChanged -= OnWindowSizeOrDpiChanged;

        _rasterSurface?.Dispose();
        _rasterSurface = null;

        _presenter.Dispose();
    }

    private void PresentFrame(SKSurface frameSurface)
    {
        frameSurface.Canvas.Flush();

        using var pixmap = frameSurface.PeekPixels();
        nint pixelsPtr = pixmap.GetPixels();
        if (pixelsPtr is 0)
            return;

        _presenter.PresentBgra8888(pixelsPtr, pixmap.Width, pixmap.Height, pixmap.RowBytes);
    }

    private void EndFrame() => _hasActiveFrame = false;

    private void ConfigureSurface(int width, int height)
    {
        if (width is <= 0
            || height is <= 0)
        {
            Width = 0;
            Height = 0;
            return;
        }

        bool sizeChanged = Width != width
            || Height != height;
        if (!sizeChanged
            && _rasterSurface is not null)
        {
            return;
        }

        _rasterSurface?.Dispose();
        _rasterSurface = null;

        SKImageInfo imageInfo = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        _rasterSurface = SKSurface.Create(imageInfo)
            ?? throw new InvalidOperationException($"无法创建 {width}x{height} 的 Skia CPU 光栅表面。");

        Width = width;
        Height = height;
    }

    private void OnWindowSizeOrDpiChanged(object? sender, EventArgs e)
    {
        if (_disposed)
            return;

        var pixelSize = _window.ClientPixelSize;
        _ = Interlocked.Exchange(ref _pendingSize, PackSize(pixelSize.Width, pixelSize.Height));
        Volatile.Write(ref _needsReconfigure, true);
    }

    private static long PackSize(int width, int height)
        => ((long)(uint)width << 32) | (uint)height;

    private static (int Width, int Height) UnpackSize(long packed)
        => ((int)(uint)(packed >>> 32), (int)(uint)packed);

    private sealed class CpuGraphicsFrame(
        CpuWindowSurface owner,
        SKSurface skSurface,
        int width,
        int height) : IGraphicsFrame
    {
        private bool _presented;
        private bool _disposed;

        public int Width { get; } = width;

        public int Height { get; } = height;

        public SKCanvas Canvas
        {
            get
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return skSurface.Canvas;
            }
        }

        public void Present()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_presented)
                throw new InvalidOperationException("当前帧已经提交，不能重复调用 Present。");

            _presented = true;
            owner.PresentFrame(skSurface);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            owner.EndFrame();
        }
    }
}