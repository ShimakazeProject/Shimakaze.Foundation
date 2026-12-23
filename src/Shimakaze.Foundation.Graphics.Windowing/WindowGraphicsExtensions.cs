using System;
using System.Diagnostics;

using Shimakaze.Foundation.Windowing;

namespace Shimakaze.Foundation.Graphics.Windowing;

/// <summary>
/// 提供从 <see cref="Window"/> 创建图形渲染表面的扩展方法。
/// </summary>
public static class WindowGraphicsExtensions
{
    /// <summary>
    /// 控制是否强制使用 CPU 软件渲染后端的环境变量名称；当其值为 <c>"1"</c> 时强制使用 CPU 绘图。
    /// </summary>
    public const string ForceCpuEnvironmentVariable = "SHIMAKAZE_FOUNDATION_GRAPHICS_CPU";

    /// <summary>
    /// 为指定窗口创建基于 Google Dawn（WebGPU）的图形渲染表面。
    /// </summary>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的表面配置选项。</param>
    /// <returns>绑定到该窗口的 <see cref="DawnWindowSurface"/> 实例。</returns>
    public static DawnWindowSurface CreateDawnSurface(
        this Window window,
        GraphicsSurfaceOptions? options = null) =>
        new(window, options);

    /// <summary>
    /// 为指定窗口创建基于 CPU 软件光栅化的图形渲染表面。
    /// </summary>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的表面配置选项。</param>
    /// <returns>绑定到该窗口的 <see cref="CpuWindowSurface"/> 实例。</returns>
    public static CpuWindowSurface CreateCpuSurface(
        this Window window,
        GraphicsSurfaceOptions? options = null) =>
        new(window, options);

    /// <summary>
    /// 为指定窗口创建默认的跨平台图形渲染表面。
    /// </summary>
    /// <remarks>
    /// 默认优先使用 Google Dawn（GPU）后端；当环境变量 <see cref="ForceCpuEnvironmentVariable"/> 的值为 <c>"1"</c>
    /// 或 <see cref="GraphicsSurfaceOptions.PreferredBackend"/> 指定为 <see cref="GraphicsBackendKind.Cpu"/> 时直接使用 CPU 后端；
    /// 当允许回退且 GPU 或 Dawn 后端不可用时自动回退到 CPU 软件光栅渲染。
    /// </remarks>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的表面配置选项。</param>
    /// <returns>绑定到该窗口的 <see cref="IGraphicsSurface"/> 实例。</returns>
    public static IGraphicsSurface CreateGraphicsSurface(
        this Window window,
        GraphicsSurfaceOptions? options = null)
    {
        var effectiveOptions = options ?? new GraphicsSurfaceOptions();
        if (IsCpuForcedByEnvironment())
        {
            Debug.WriteLine("CPU rendering forced by environment variable.");
            return window.CreateCpuSurface(effectiveOptions);
        }

        if (effectiveOptions.PreferredBackend is GraphicsBackendKind.Cpu)
        {
            Debug.WriteLine("CPU rendering selected via GraphicsSurfaceOptions.PreferredBackend.");
            return window.CreateCpuSurface(effectiveOptions);
        }

        if (!effectiveOptions.AllowCpuFallback)
            return window.CreateDawnSurface(effectiveOptions);

        try
        {
            return new DawnWindowSurface(window, effectiveOptions, rejectSoftwareAdapter: true);
        }
        catch (Exception ex) when (IsGpuFallbackException(ex))
        {
            Debug.WriteLine("Falling back to CPU rendering due to GPU exception.");
            Debug.WriteLine(ex);
            return window.CreateCpuSurface(effectiveOptions);
        }
    }

    private static bool IsCpuForcedByEnvironment()
        => string.Equals(
            Environment.GetEnvironmentVariable(ForceCpuEnvironmentVariable)?.Trim(),
            "1",
            StringComparison.Ordinal);

    private static bool IsGpuFallbackException(Exception exception)
        => exception is not ArgumentException
            and not ObjectDisposedException;
}