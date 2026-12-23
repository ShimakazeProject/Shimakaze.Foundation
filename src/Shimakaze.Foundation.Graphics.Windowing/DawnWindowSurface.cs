using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

using Shimakaze.Foundation.Windowing;

using SkiaSharp;

using WebGpuSharp;
using WebGpuSharp.FFI;
using WebGpuSharp.Marshalling;

namespace Shimakaze.Foundation.Graphics.Windowing;

/// <summary>
/// 基于 Google Dawn（WebGPU）绑定到 <see cref="Window"/> 的图形渲染表面实现。
/// </summary>
/// <remarks>
/// <para>
/// 若当前 <c>libSkiaSharp</c> 编译了 Graphite Dawn 后端，将直接把 Skia Graphite 渲染到 Dawn 交换链纹理；
/// 否则使用 Skia 光栅画布绘制，并通过 Dawn 纹理上传与全屏着色器管线提交到窗口交换链。
/// </para>
/// <para>
/// 调用方必须在销毁所属 <see cref="Window"/> 之前释放本实例，以确保 Dawn 表面在原生窗口句柄失效前完成解绑。
/// </para>
/// </remarks>
public sealed class DawnWindowSurface : IGraphicsSurface
{
    private const string BlitShaderSource =
        """
        struct VertexOutput {
            @builtin(position) position: vec4f,
            @location(0) uv: vec2f,
        };

        @vertex
        fn vs_main(@builtin(vertex_index) vertex_index: u32) -> VertexOutput {
            var pos = array<vec2f, 3>(
                vec2f(-1.0, -1.0),
                vec2f(3.0, -1.0),
                vec2f(-1.0, 3.0),
            );
            var uv = array<vec2f, 3>(
                vec2f(0.0, 1.0),
                vec2f(2.0, 1.0),
                vec2f(0.0, -1.0),
            );

            var output: VertexOutput;
            output.position = vec4f(pos[vertex_index], 0.0, 1.0);
            output.uv = uv[vertex_index];
            return output;
        }

        @group(0) @binding(0) var blit_sampler: sampler;
        @group(0) @binding(1) var blit_texture: texture_2d<f32>;

        @fragment
        fn fs_main(input: VertexOutput) -> @location(0) vec4f {
            return textureSample(blit_texture, blit_sampler, input.uv);
        }
        """;

    private readonly Window _window;
    private readonly Instance _instance;
    private readonly Surface _surface;
    private readonly Adapter _adapter;
    private readonly Device _device;
    private readonly Queue _queue;
    private readonly TextureFormat _surfaceFormat;
    private readonly TextureFormat _uploadFormat;
    private readonly SKColorType _skColorType;
    private readonly PresentMode[] _supportedPresentModes;

    private readonly SKGraphiteContext? _graphiteContext;
    private readonly SKGraphiteRecorder? _graphiteRecorder;

    private readonly Sampler? _blitSampler;
    private readonly RenderPipeline? _blitPipeline;
    private readonly RenderPassColorAttachment[] _colorAttachments = new RenderPassColorAttachment[1];

    private Texture? _uploadTexture;
    private TextureView? _uploadTextureView;
    private BindGroup? _blitBindGroup;
    private SKSurface? _rasterSurface;

    private GraphicsPresentMode _requestedPresentMode;
    private PresentMode _presentMode;
    private PresentMode _configuredPresentMode;
    private long _pendingSize;
    private bool _isConfigured;
    private bool _needsReconfigure;
    private bool _hasActiveFrame;
    private bool _disposed;

    /// <summary>
    /// 初始化绑定到指定窗口的 Dawn 图形渲染表面。
    /// </summary>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的图形表面配置选项。</param>
    public DawnWindowSurface(Window window, GraphicsSurfaceOptions? options = null)
        : this(window, options, rejectSoftwareAdapter: false)
    {
    }

    internal DawnWindowSurface(Window window, GraphicsSurfaceOptions? options, bool rejectSoftwareAdapter)
    {
        _window = window;
        var effectiveOptions = options ?? new GraphicsSurfaceOptions();

        _instance = WebGPU.CreateInstance()
            ?? throw new InvalidOperationException("无法创建 Dawn WebGPU 实例。");

        try
        {
            _surface = CreateSurfaceFromWindow(_instance, window);

            _adapter = _instance.RequestAdapterSync(new()
            {
                CompatibleSurface = _surface,
            }) ?? throw new InvalidOperationException("无法为目标窗口请求兼容的 Dawn GPU 适配器。");

            var adapterInfo = _adapter.GetInfo();
            IsSoftwareAdapter = adapterInfo.AdapterType is AdapterType.CPU;
            if (rejectSoftwareAdapter
                && IsSoftwareAdapter)
            {
                throw new InvalidOperationException("当前 Dawn 仅检测到 CPU 软件模拟适配器，已放弃创建以避免双重软件渲染。");
            }

            _device = _adapter.RequestDeviceSync()
                ?? throw new InvalidOperationException("无法创建 Dawn GPU 设备。");

            _queue = _device.GetQueue();

            var capabilities = _surface.GetCapabilities(_adapter);
            var supportedFormats = capabilities is not null ? capabilities.Formats : [];
            var supportedPresentModes = capabilities is not null ? capabilities.PresentModes : [];
            (_surfaceFormat, _uploadFormat, _skColorType) = SelectFormats(supportedFormats);
            _supportedPresentModes = supportedPresentModes.ToArray();
            _requestedPresentMode = effectiveOptions.PresentMode;
            _presentMode = SelectPresentMode(_supportedPresentModes, effectiveOptions.PresentMode);

            if (SKGraphiteContext.IsBackendAvailable(SKGraphiteBackend.Dawn))
            {
                using SKGraphiteDawnBackendContext dawnContext = new()
                {
                    WgpuInstance = (nint)WebGPUMarshal.GetHandle(_instance).GetAddress(),
                    WgpuDevice = (nint)WebGPUMarshal.GetHandle(_device).GetAddress(),
                    WgpuQueue = (nint)WebGPUMarshal.GetHandle(_queue).GetAddress(),
                };

                _graphiteContext = SKGraphiteContext.CreateDawn(dawnContext);
                if (_graphiteContext is not null)
                    _graphiteRecorder = _graphiteContext.CreateRecorder();
            }

            if (_graphiteRecorder is null)
            {
                _blitSampler = _device.CreateSampler(new()
                {
                    AddressModeU = AddressMode.ClampToEdge,
                    AddressModeV = AddressMode.ClampToEdge,
                    AddressModeW = AddressMode.ClampToEdge,
                    MagFilter = FilterMode.Nearest,
                    MinFilter = FilterMode.Nearest,
                    MipmapFilter = MipmapFilterMode.Nearest,
                });

                var shaderModule = _device.CreateShaderModuleWGSL(new()
                {
                    Code = BlitShaderSource,
                });

                _blitPipeline = _device.CreateRenderPipelineSync(new()
                {
                    Layout = null,
                    Vertex = new()
                    {
                        Module = shaderModule,
                        EntryPoint = "vs_main",
                    },
                    Fragment = new()
                    {
                        Module = shaderModule,
                        EntryPoint = "fs_main",
                        Targets =
                        [
                            new()
                            {
                                Format = _surfaceFormat,
                            },
                        ],
                    },
                    Primitive = new()
                    {
                        Topology = PrimitiveTopology.TriangleList,
                    },
                }) ?? throw new InvalidOperationException("无法创建 Dawn 全屏呈现渲染管线。");
            }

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
    public GraphicsBackendKind BackendKind => GraphicsBackendKind.Dawn;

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
            if (Interlocked.Exchange(ref _requestedPresentMode, value) == value)
                return;

            var nextMode = SelectPresentMode(_supportedPresentModes, value);
            if (Interlocked.Exchange(ref _presentMode, nextMode) != nextMode)
                Volatile.Write(ref _needsReconfigure, true);
        }
    }

    /// <summary>
    /// 获取底层 Dawn 表面实际生效的呈现模式（当请求的模式不受当前驱动支持时可能回退到 <see cref="GraphicsPresentMode.Fifo"/>）。
    /// </summary>
    public GraphicsPresentMode ActualPresentMode => ReadPresentMode() switch
    {
        WebGpuSharp.PresentMode.Immediate => GraphicsPresentMode.Immediate,
        WebGpuSharp.PresentMode.Mailbox => GraphicsPresentMode.Mailbox,
        _ => GraphicsPresentMode.Fifo,
    };

    /// <summary>
    /// 获取一个值，指示当前表面是否正在直接使用 Skia Graphite Dawn 渲染管线。
    /// </summary>
    public bool IsGraphiteDawnActive => _graphiteRecorder is not null;

    /// <summary>
    /// 获取一个值，指示当前 Dawn 适配器是否为软件（CPU 模拟）适配器。
    /// </summary>
    public bool IsSoftwareAdapter { get; }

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

        if (!_isConfigured
            || Width is <= 0
            || Height is <= 0)
        {
            return null;
        }

        var surfaceTexture = _surface.GetCurrentTexture();
        if (surfaceTexture.Status is SurfaceGetCurrentTextureStatus.Outdated
            or SurfaceGetCurrentTextureStatus.Lost)
        {
            Volatile.Write(ref _needsReconfigure, false);
            var (targetWidth, targetHeight) = UnpackSize(Interlocked.Read(ref _pendingSize));

            ConfigureSurface(targetWidth, targetHeight);
            if (!_isConfigured)
                return null;

            surfaceTexture = _surface.GetCurrentTexture();
        }

        if (surfaceTexture.Status is SurfaceGetCurrentTextureStatus.SuccessSuboptimal)
            Volatile.Write(ref _needsReconfigure, true);
        else if (surfaceTexture.Status is not SurfaceGetCurrentTextureStatus.SuccessOptimal)
            return null;

        var texture = surfaceTexture.Texture;
        if (texture is null)
            return null;

        if (_graphiteRecorder is not null)
        {
            var backendTexture = SKGraphiteBackendTexture.CreateDawn(
                (nint)WebGPUMarshal.GetHandle(texture).GetAddress());
            var skSurface = SKSurface.Create(_graphiteRecorder, backendTexture, _skColorType);
            if (skSurface is null)
            {
                backendTexture.Dispose();
                return null;
            }

            _hasActiveFrame = true;
            return new DawnGraphicsFrame(this, texture, skSurface, backendTexture, Width, Height);
        }

        Debug.Assert(_rasterSurface is not null);
        _hasActiveFrame = true;
        return new DawnGraphicsFrame(this, texture, _rasterSurface, null, Width, Height);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _window.SizeChanged -= OnWindowSizeOrDpiChanged;
        _window.DpiChanged -= OnWindowSizeOrDpiChanged;

        DisposeRasterResources();

        _graphiteRecorder?.Dispose();
        _graphiteContext?.Dispose();

        if (_isConfigured)
        {
            _surface?.Unconfigure();
            _isConfigured = false;
        }
    }

    private void PresentFrame(Texture swapChainTexture, SKSurface frameSurface, bool isGraphiteFrame)
    {
        if (isGraphiteFrame)
        {
            Debug.Assert(_graphiteContext is not null);
            Debug.Assert(_graphiteRecorder is not null);

            frameSurface.Canvas.Flush();
            using var recording = _graphiteRecorder.Snap();
            if (recording is not null)
            {
                _ = _graphiteContext.InsertRecording(recording);
                _ = _graphiteContext.Submit();
            }

            _surface.Present();
            return;
        }

        Debug.Assert(_uploadTexture is not null);
        Debug.Assert(_blitPipeline is not null);
        Debug.Assert(_blitBindGroup is not null);

        frameSurface.Canvas.Flush();
        UploadRasterSurface(frameSurface);

        var targetView = swapChainTexture.CreateView();
        _colorAttachments[0] = new()
        {
            View = targetView,
            LoadOp = LoadOp.Clear,
            StoreOp = StoreOp.Store,
            ClearValue = new(0, 0, 0, 1),
        };
        try
        {
            var commandEncoder = _device.CreateCommandEncoder(new());
            var passEncoder = commandEncoder.BeginRenderPass(new()
            {
                ColorAttachments = _colorAttachments,
            });

            passEncoder.SetPipeline(_blitPipeline);
            passEncoder.SetBindGroup(0, _blitBindGroup);
            passEncoder.Draw(3);
            passEncoder.End();

            var commandBuffer = commandEncoder.Finish();
            _queue.Submit(commandBuffer);
            _surface.Present();
        }
        finally
        {
            _colorAttachments[0] = default;
        }
    }

    private unsafe void UploadRasterSurface(SKSurface rasterSurface)
    {
        Debug.Assert(_uploadTexture is not null);

        using var pixmap = rasterSurface.PeekPixels();
        nint pixelsPtr = pixmap.GetPixels();
        if (pixelsPtr is 0)
            return;

        ReadOnlySpan<byte> pixels = new((void*)pixelsPtr, pixmap.BytesSize);
        TexelCopyTextureInfo destination = new()
        {
            Texture = _uploadTexture,
            MipLevel = 0,
            Origin = default,
            Aspect = TextureAspect.All,
        };
        TexelCopyBufferLayout dataLayout = new()
        {
            Offset = 0,
            BytesPerRow = (uint)pixmap.RowBytes,
            RowsPerImage = (uint)Height,
        };
        Extent3D writeSize = new((uint)Width, (uint)Height, 1);

        _queue.WriteTexture(in destination, pixels, in dataLayout, in writeSize);
    }

    private void EndFrame() => _hasActiveFrame = false;

    private void ConfigureSurface(int width, int height)
    {
        if (width is <= 0
            || height is <= 0)
        {
            if (_isConfigured)
            {
                _surface.Unconfigure();
                _isConfigured = false;
            }

            Width = 0;
            Height = 0;
            return;
        }

        var presentMode = ReadPresentMode();

        bool sizeChanged = Width != width
            || Height != height;
        if (_isConfigured
            && !sizeChanged
            && _configuredPresentMode == presentMode)
        {
            return;
        }

        SurfaceConfiguration config = new()
        {
            Device = _device,
            Format = _surfaceFormat,
            Usage = TextureUsage.RenderAttachment,
            Width = (uint)width,
            Height = (uint)height,
            PresentMode = presentMode,
            AlphaMode = CompositeAlphaMode.Auto,
        };

        _surface.Configure(in config);
        _isConfigured = true;
        _configuredPresentMode = presentMode;
        Width = width;
        Height = height;

        if (_graphiteRecorder is null
            && (sizeChanged
                || _rasterSurface is null))
        {
            RecreateRasterResources(width, height);
        }
    }

    private void RecreateRasterResources(int width, int height)
    {
        Debug.Assert(_blitPipeline is not null);
        Debug.Assert(_blitSampler is not null);

        DisposeRasterResources();

        SKImageInfo imageInfo = new(width, height, _skColorType, SKAlphaType.Premul);
        _rasterSurface = SKSurface.Create(imageInfo)
            ?? throw new InvalidOperationException($"无法创建 {width}x{height} 的 Skia 光栅表面。");

        _uploadTexture = _device.CreateTexture(new()
        {
            Size = new((uint)width, (uint)height, 1),
            Format = _uploadFormat,
            Usage = TextureUsage.TextureBinding | TextureUsage.CopyDst,
            Dimension = TextureDimension.D2,
            MipLevelCount = 1,
            SampleCount = 1,
        });

        _uploadTextureView = _uploadTexture.CreateView();

        var bindGroupLayout = _blitPipeline.GetBindGroupLayout(0);
        _blitBindGroup = _device.CreateBindGroup(new()
        {
            Layout = bindGroupLayout,
            Entries =
            [
                new()
                {
                    Binding = 0,
                    Sampler = _blitSampler,
                },
                new()
                {
                    Binding = 1,
                    TextureView = _uploadTextureView,
                },
            ],
        });
    }

    private void DisposeRasterResources()
    {
        _blitBindGroup = null;
        _uploadTextureView = null;

        _uploadTexture?.Destroy();
        _uploadTexture = null;

        _rasterSurface?.Dispose();
        _rasterSurface = null;
    }

    private void OnWindowSizeOrDpiChanged(object? sender, EventArgs e)
    {
        if (_disposed)
            return;

        var pixelSize = _window.ClientPixelSize;
        _ = Interlocked.Exchange(ref _pendingSize, PackSize(pixelSize.Width, pixelSize.Height));
        Volatile.Write(ref _needsReconfigure, true);
    }

    private PresentMode ReadPresentMode()
        => (PresentMode)Volatile.Read(ref Unsafe.As<PresentMode, uint>(ref _presentMode));

    private static long PackSize(int width, int height)
        => ((long)(uint)width << 32) | (uint)height;

    private static (int Width, int Height) UnpackSize(long packed)
        => ((int)(uint)(packed >>> 32), (int)(uint)packed);

    private static unsafe Surface CreateSurfaceFromWindow(Instance instance, Window window)
    {
        var nativeHandle = window.NativeHandle;
        Surface? surface;

        if (nativeHandle is Win32NativeHandle win32)
        {
            if (win32.Hwnd is 0)
                throw new InvalidOperationException("Win32 窗口句柄（HWND）无效。");

            SurfaceSourceWindowsHWNDFFI source = new()
            {
                Chain = new()
                {
                    SType = SType.SurfaceSourceWindowsHWND,
                },
                Hinstance = (void*)win32.Hinstance,
                Hwnd = (void*)win32.Hwnd,
            };
            SurfaceDescriptor descriptor = new(ref source);
            surface = instance.CreateSurface(descriptor);
        }
        else if (nativeHandle is WaylandNativeHandle wayland)
        {
            if (wayland.Display is 0
                || wayland.Surface is 0)
            {
                throw new InvalidOperationException("Wayland 原生窗口句柄无效。");
            }

            SurfaceSourceWaylandSurfaceFFI source = new()
            {
                Chain = new()
                {
                    SType = SType.SurfaceSourceWaylandSurface,
                },
                Display = (void*)wayland.Display,
                Surface = (void*)wayland.Surface,
            };
            SurfaceDescriptor descriptor = new(ref source);
            surface = instance.CreateSurface(descriptor);
        }
        else if (nativeHandle is X11NativeHandle x11)
        {
            if (x11.Display is 0
                || x11.Window is 0)
            {
                throw new InvalidOperationException("X11 原生窗口句柄无效。");
            }

            SurfaceSourceXlibWindowFFI source = new()
            {
                Chain = new()
                {
                    SType = SType.SurfaceSourceXlibWindow,
                },
                Display = (void*)x11.Display,
                Window = (ulong)x11.Window,
            };
            SurfaceDescriptor descriptor = new(ref source);
            surface = instance.CreateSurface(descriptor);
        }
        else if (nativeHandle is CocoaNativeHandle cocoa)
        {
            if (cocoa.MetalLayer is 0)
                throw new InvalidOperationException("Cocoa CAMetalLayer 句柄无效。");

            SurfaceSourceMetalLayerFFI source = new()
            {
                Chain = new()
                {
                    SType = SType.SurfaceSourceMetalLayer,
                },
                Layer = (void*)cocoa.MetalLayer,
            };
            SurfaceDescriptor descriptor = new(ref source);
            surface = instance.CreateSurface(descriptor);
        }
        else
        {
            throw new PlatformNotSupportedException($"不支持从窗口后端 {nativeHandle.BackendKind} 创建 Dawn 表面。");
        }

        return surface ?? throw new InvalidOperationException("Dawn 创建窗口表面失败。");
    }

    private static (TextureFormat SurfaceFormat, TextureFormat UploadFormat, SKColorType ColorType) SelectFormats(
        ReadOnlySpan<TextureFormat> supportedFormats)
    {
        if (supportedFormats.Length is 0)
            return (TextureFormat.BGRA8Unorm, TextureFormat.BGRA8Unorm, SKColorType.Bgra8888);

        if (Contains(supportedFormats, TextureFormat.BGRA8Unorm))
            return (TextureFormat.BGRA8Unorm, TextureFormat.BGRA8Unorm, SKColorType.Bgra8888);

        if (Contains(supportedFormats, TextureFormat.RGBA8Unorm))
            return (TextureFormat.RGBA8Unorm, TextureFormat.RGBA8Unorm, SKColorType.Rgba8888);

        if (Contains(supportedFormats, TextureFormat.BGRA8UnormSrgb))
            return (TextureFormat.BGRA8UnormSrgb, TextureFormat.BGRA8UnormSrgb, SKColorType.Bgra8888);

        if (Contains(supportedFormats, TextureFormat.RGBA8UnormSrgb))
            return (TextureFormat.RGBA8UnormSrgb, TextureFormat.RGBA8UnormSrgb, SKColorType.Rgba8888);

        return (supportedFormats[0], TextureFormat.BGRA8Unorm, SKColorType.Bgra8888);
    }

    private static PresentMode SelectPresentMode(
        ReadOnlySpan<PresentMode> supportedModes,
        GraphicsPresentMode requested)
    {
        var preferred = requested switch
        {
            GraphicsPresentMode.Immediate => WebGpuSharp.PresentMode.Immediate,
            GraphicsPresentMode.Mailbox => WebGpuSharp.PresentMode.Mailbox,
            _ => WebGpuSharp.PresentMode.Fifo,
        };

        if (Contains(supportedModes, preferred))
            return preferred;

        if (Contains(supportedModes, WebGpuSharp.PresentMode.Fifo))
            return WebGpuSharp.PresentMode.Fifo;

        return supportedModes.Length > 0 ? supportedModes[0] : WebGpuSharp.PresentMode.Fifo;
    }

    private static bool Contains<T>(ReadOnlySpan<T> span, T value)
        where T : struct, Enum
    {
        foreach (var item in span)
        {
            if (item.Equals(value))
                return true;
        }

        return false;
    }

    private sealed class DawnGraphicsFrame(
        DawnWindowSurface owner,
        Texture swapChainTexture,
        SKSurface skSurface,
        SKGraphiteBackendTexture? graphiteBackendTexture,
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
            owner.PresentFrame(swapChainTexture, skSurface, graphiteBackendTexture is not null);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            if (graphiteBackendTexture is not null)
            {
                skSurface.Dispose();
                graphiteBackendTexture.Dispose();
            }

            owner.EndFrame();
        }
    }
}