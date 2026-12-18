namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 指定鼠标光标的显示样式。
/// </summary>
public enum CursorType : byte
{
    /// <summary>
    /// 默认箭头光标。
    /// </summary>
    Arrow = 0x00,

    /// <summary>
    /// 文本输入 I 型光标。
    /// </summary>
    IBeam = 0x01,

    /// <summary>
    /// 等待/沙漏光标。
    /// </summary>
    Wait = 0x02,

    /// <summary>
    /// 十字准星光标。
    /// </summary>
    Crosshair = 0x03,

    /// <summary>
    /// 手型链接光标。
    /// </summary>
    Hand = 0x04,

    /// <summary>
    /// 垂直调整大小光标。
    /// </summary>
    SizeNS = 0x05,

    /// <summary>
    /// 水平调整大小光标。
    /// </summary>
    SizeWE = 0x06,

    /// <summary>
    /// 对角线调整大小光标（左上-右下）。
    /// </summary>
    SizeNWSE = 0x07,

    /// <summary>
    /// 对角线调整大小光标（右上-左下）。
    /// </summary>
    SizeNESW = 0x08,

    /// <summary>
    /// 四向移动光标。
    /// </summary>
    SizeAll = 0x09,

    /// <summary>
    /// 禁止操作光标。
    /// </summary>
    No = 0x0A,

    /// <summary>
    /// 隐藏光标。
    /// </summary>
    None = 0xFF,
}
