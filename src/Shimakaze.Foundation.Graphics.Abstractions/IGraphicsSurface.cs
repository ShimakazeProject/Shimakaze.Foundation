using System;

namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 表示可绑定到窗口或其他输出目标的图形渲染表面。
/// </summary>
public interface IGraphicsSurface : IDisposable
{
    /// <summary>
    /// 获取当前表面使用的底层图形后端类型。
    /// </summary>
    GraphicsBackendKind BackendKind { get; }

    /// <summary>
    /// 获取当前表面配置的物理像素宽度。
    /// </summary>
    int Width { get; }

    /// <summary>
    /// 获取当前表面配置的物理像素高度。
    /// </summary>
    int Height { get; }

    /// <summary>
    /// 获取或设置期望的帧呈现模式。
    /// </summary>
    GraphicsPresentMode PresentMode { get; set; }

    /// <summary>
    /// 获取当前后端实际生效的帧呈现模式。
    /// </summary>
    GraphicsPresentMode ActualPresentMode { get; }

    /// <summary>
    /// 将图形表面调整为指定的物理像素尺寸。
    /// </summary>
    /// <param name="width">目标物理像素宽度。</param>
    /// <param name="height">目标物理像素高度。</param>
    void Resize(int width, int height);

    /// <summary>
    /// 开始新的一帧绘制并返回帧上下文；若当前表面不可绘制（例如窗口已最小化或尺寸为 0）则返回 <see langword="null"/>。
    /// </summary>
    /// <returns>
    /// 可用于绘制与呈现的 <see cref="IGraphicsFrame"/>；若当前帧被跳过则为 <see langword="null"/>。
    /// </returns>
    IGraphicsFrame? BeginFrame();
}