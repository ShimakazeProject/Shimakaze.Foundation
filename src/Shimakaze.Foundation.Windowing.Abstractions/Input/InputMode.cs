namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 指定窗口的输入事件采集模式。
/// </summary>
public enum InputMode : byte
{
    /// <summary>
    /// 标准模式：通过平台窗口消息/事件队列接收输入（受系统指针加速与输入法集成影响）。
    /// </summary>
    Standard = 0x00,

    /// <summary>
    /// 原始输入模式：直接接收底层 HID 原始输入（无系统指针加速，支持未映射的扩展鼠标按键与高精度相对位移）。
    /// </summary>
    Raw = 0x01,
}
