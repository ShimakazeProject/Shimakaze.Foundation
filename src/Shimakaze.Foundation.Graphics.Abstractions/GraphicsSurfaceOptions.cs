namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 表示创建图形表面时的配置选项。
/// </summary>
public sealed class GraphicsSurfaceOptions
{
    /// <summary>
    /// 获取或设置期望的帧呈现模式。
    /// </summary>
    public GraphicsPresentMode PresentMode { get; init; } = GraphicsPresentMode.Fifo;

    /// <summary>
    /// 获取或设置首选的图形渲染后端；<see cref="GraphicsBackendKind.Unknown"/> 表示由系统自动选择。
    /// </summary>
    public GraphicsBackendKind PreferredBackend { get; init; } = GraphicsBackendKind.Unknown;

    /// <summary>
    /// 获取或设置一个值，指示当 GPU 后端不可用或仅检测到软件模拟适配器时是否自动回退到 CPU 渲染。
    /// </summary>
    public bool AllowCpuFallback { get; init; } = true;
}