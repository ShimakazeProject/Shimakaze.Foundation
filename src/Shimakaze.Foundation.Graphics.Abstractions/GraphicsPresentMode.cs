namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 表示图形表面向显示设备呈现帧的同步模式。
/// </summary>
public enum GraphicsPresentMode : byte
{
    /// <summary>
    /// 垂直同步（先进先出队列），避免画面撕裂且在所有平台保证可用。
    /// </summary>
    Fifo = 0,

    /// <summary>
    /// 立即呈现，不等待垂直消隐，延迟最低但可能产生画面撕裂。
    /// </summary>
    Immediate = 1,

    /// <summary>
    /// 三重缓冲风格的无撕裂低延迟模式；若当前后端不支持则自动回退到 <see cref="Fifo"/>。
    /// </summary>
    Mailbox = 2,
}