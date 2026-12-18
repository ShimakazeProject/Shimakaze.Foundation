using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 为 <see cref="Window.ImeCompositionUpdate"/> 事件提供数据。
/// </summary>
public sealed class ImeCompositionEventArgs(string text, int cursorPosition) : EventArgs
{
    /// <summary>
    /// 获取当前正在组合输入的预编辑文本（Preedit）。
    /// </summary>
    public string Text { get; } = text;

    /// <summary>
    /// 获取光标在预编辑文本中的字符偏移位置。
    /// </summary>
    public int CursorPosition { get; } = cursorPosition;
}
