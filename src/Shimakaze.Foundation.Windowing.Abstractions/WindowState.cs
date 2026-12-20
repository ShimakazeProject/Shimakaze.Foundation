namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 指定窗口的显示状态。
/// </summary>
public enum WindowState : byte
{
    /// <summary>
    /// 窗口处于常规大小和位置。
    /// </summary>
    Normal,

    /// <summary>
    /// 窗口处于最小化状态。
    /// </summary>
    Minimized,

    /// <summary>
    /// 窗口处于最大化状态。
    /// </summary>
    Maximized,
}