using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 为 <see cref="Application.HotkeyPressed"/> 事件提供数据。
/// </summary>
/// <param name="hotkey">触发的全局热键实例。</param>
public sealed class GlobalHotkeyEventArgs(GlobalHotkey hotkey) : EventArgs
{
    /// <summary>
    /// 获取触发事件的全局热键实例。
    /// </summary>
    public GlobalHotkey Hotkey { get; } = hotkey ?? throw new ArgumentNullException(nameof(hotkey));
}