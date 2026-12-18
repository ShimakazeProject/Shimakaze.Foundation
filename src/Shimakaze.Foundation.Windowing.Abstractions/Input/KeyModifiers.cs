using System;

namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 指定键盘修饰键的组合。
/// </summary>
[Flags]
public enum KeyModifiers : byte
{
    /// <summary>
    /// 无修饰键。
    /// </summary>
    None = 0x00,

    /// <summary>
    /// Shift 键。
    /// </summary>
    Shift = 0x01,

    /// <summary>
    /// Control (Ctrl) 键。
    /// </summary>
    Control = 0x02,

    /// <summary>
    /// Alt / Option 键。
    /// </summary>
    Alt = 0x04,

    /// <summary>
    /// Super / Windows / Command 键。
    /// </summary>
    Super = 0x08,
}
