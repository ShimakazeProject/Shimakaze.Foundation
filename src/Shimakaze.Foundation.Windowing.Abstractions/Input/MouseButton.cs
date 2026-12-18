namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 表示鼠标按键。支持通过强制转换表示任意编号的扩展鼠标按键。
/// </summary>
public enum MouseButton : byte
{
    /// <summary>
    /// 无按键。
    /// </summary>
    None = 0x00,

    /// <summary>
    /// 鼠标左键。
    /// </summary>
    Left = 0x01,

    /// <summary>
    /// 鼠标中键（滚轮按下）。
    /// </summary>
    Middle = 0x02,

    /// <summary>
    /// 鼠标右键。
    /// </summary>
    Right = 0x03,

    /// <summary>
    /// 第 1 个扩展侧键（通常为后退）。
    /// </summary>
    XButton1 = 0x04,

    /// <summary>
    /// 第 2 个扩展侧键（通常为前进）。
    /// </summary>
    XButton2 = 0x05,
}
