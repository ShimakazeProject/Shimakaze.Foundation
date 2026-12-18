using System;
using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 为 <see cref="Application.HotkeyPressed"/> 事件提供数据。
/// </summary>
public sealed class GlobalHotkeyEventArgs(int id, Key key, KeyModifiers modifiers) : EventArgs
{
    /// <summary>
    /// 获取触发的全局热键标识符。
    /// </summary>
    public int Id { get; } = id;

    /// <summary>
    /// 获取热键的主按键。
    /// </summary>
    public Key Key { get; } = key;

    /// <summary>
    /// 获取热键的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;
}
