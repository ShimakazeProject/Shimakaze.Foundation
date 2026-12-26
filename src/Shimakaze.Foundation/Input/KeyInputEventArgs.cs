using System;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Input;

/// <summary>
/// 指定输入法（IME）组合输入事件的生命周期阶段。
/// </summary>
public enum ImeCompositionState : byte
{
    /// <summary>
    /// 组合输入开始。
    /// </summary>
    Start,

    /// <summary>
    /// 组合输入内容或光标位置更新。
    /// </summary>
    Update,

    /// <summary>
    /// 组合输入结束。
    /// </summary>
    End,
}

/// <summary>
/// 为 UI 元素的键盘按键按下与释放事件提供数据。
/// </summary>
/// <param name="key">触发事件的按键。</param>
/// <param name="modifiers">事件发生时按下的键盘修饰键组合。</param>
/// <param name="isRepeat">指示是否为按住不放产生的重复触发。</param>
public sealed class KeyEventArgs(Key key, KeyModifiers modifiers, bool isRepeat = false) : EventArgs
{
    /// <summary>
    /// 获取触发事件的按键。
    /// </summary>
    public Key Key { get; } = key;

    /// <summary>
    /// 获取事件发生时按下的键盘修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取一个值，指示是否为按住不放产生的重复触发。
    /// </summary>
    public bool IsRepeat { get; } = isRepeat;

    /// <summary>
    /// 获取或设置一个值，指示该事件是否已被处理。
    /// </summary>
    public bool Handled { get; set; }
}

/// <summary>
/// 为 UI 元素的文本字符输入事件提供数据。
/// </summary>
/// <param name="text">输入的文本内容。</param>
public sealed class TextInputEventArgs(string text) : EventArgs
{
    /// <summary>
    /// 获取输入的文本内容。
    /// </summary>
    public string Text { get; } = text;

    /// <summary>
    /// 获取或设置一个值，指示该事件是否已被处理。
    /// </summary>
    public bool Handled { get; set; }
}

/// <summary>
/// 为 UI 元素的输入法（IME）组合输入事件提供数据。
/// </summary>
/// <param name="text">当前正在组合输入的预编辑文本（Preedit）。</param>
/// <param name="cursorPosition">光标在预编辑文本中的字符偏移位置。</param>
/// <param name="state">当前组合输入事件的阶段。</param>
public sealed class ImeCompositionEventArgs(
    string text,
    int cursorPosition,
    ImeCompositionState state = ImeCompositionState.Update) : EventArgs
{
    /// <summary>
    /// 获取当前正在组合输入的预编辑文本（Preedit）。
    /// </summary>
    public string Text { get; } = text;

    /// <summary>
    /// 获取光标在预编辑文本中的字符偏移位置。
    /// </summary>
    public int CursorPosition { get; } = cursorPosition;

    /// <summary>
    /// 获取当前组合输入事件的阶段。
    /// </summary>
    public ImeCompositionState State { get; } = state;

    /// <summary>
    /// 获取或设置一个值，指示该事件是否已被处理。
    /// </summary>
    public bool Handled { get; set; }
}