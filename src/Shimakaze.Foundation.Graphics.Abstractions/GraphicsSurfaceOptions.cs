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
}