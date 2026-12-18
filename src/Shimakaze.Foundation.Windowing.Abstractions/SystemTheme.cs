using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示系统的颜色主题模式。
/// </summary>
public enum SystemTheme : byte
{
    /// <summary>
    /// 未知或无法确定系统主题。
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// 浅色主题。
    /// </summary>
    Light = 1,

    /// <summary>
    /// 深色主题。
    /// </summary>
    Dark = 2,
}

/// <summary>
/// 为 <see cref="Application.SystemThemeChanged"/> 事件提供数据。
/// </summary>
public sealed class SystemThemeChangedEventArgs(SystemTheme theme) : EventArgs
{
    /// <summary>
    /// 获取变更后的系统主题。
    /// </summary>
    public SystemTheme Theme { get; } = theme;
}
