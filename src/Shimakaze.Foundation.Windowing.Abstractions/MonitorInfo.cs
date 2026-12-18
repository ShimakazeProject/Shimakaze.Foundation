using System.Drawing;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示系统显示器的信息。
/// </summary>
public sealed class MonitorInfo
{
    /// <summary>
    /// 获取显示器的原生句柄或标识符。
    /// </summary>
    public nint Handle { get; init; }

    /// <summary>
    /// 获取显示器的名称。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 获取显示器的完整边界矩形（物理像素或逻辑坐标，取决于平台）。
    /// </summary>
    public Rectangle Bounds { get; init; }

    /// <summary>
    /// 获取显示器的工作区矩形（排除任务栏、Dock 等系统区域）。
    /// </summary>
    public Rectangle WorkingArea { get; init; }

    /// <summary>
    /// 获取显示器的 DPI 缩放比例（1.0 表示 100%）。
    /// </summary>
    public double ScaleFactor { get; init; } = 1.0;

    /// <summary>
    /// 获取显示器的刷新率（Hz）。
    /// </summary>
    public int RefreshRate { get; init; }

    /// <summary>
    /// 获取一个值，指示该显示器是否为主显示器。
    /// </summary>
    public bool IsPrimary { get; init; }
}
