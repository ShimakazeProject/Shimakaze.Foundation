using Shimakaze.Foundation.Windowing;

namespace Shimakaze.Foundation.Graphics.Windowing;

/// <summary>
/// 提供从 <see cref="Window"/> 创建图形渲染表面的扩展方法。
/// </summary>
public static class WindowGraphicsExtensions
{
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
    /// 为指定窗口创建默认的跨平台图形渲染表面（当前默认使用 Dawn 后端）。
    /// </summary>
    /// <param name="window">目标窗口。</param>
    /// <param name="options">可选的表面配置选项。</param>
    /// <returns>绑定到该窗口的 <see cref="IGraphicsSurface"/> 实例。</returns>
    public static IGraphicsSurface CreateGraphicsSurface(
        this Window window,
        GraphicsSurfaceOptions? options = null) =>
        window.CreateDawnSurface(options);
}