using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示平台应用程序支持的功能集合。
/// </summary>
[Flags]
public enum ApplicationCapabilities
{
    /// <summary>
    /// 无特殊能力。
    /// </summary>
    None = 0,

    /// <summary>
    /// 支持系统剪贴板。
    /// </summary>
    Clipboard = 1 << 0,

    /// <summary>
    /// 支持原生文件对话框。
    /// </summary>
    FileDialog = 1 << 1,

    /// <summary>
    /// 支持原生消息框。
    /// </summary>
    MessageBox = 1 << 2,

    /// <summary>
    /// 支持系统托盘图标。
    /// </summary>
    TrayIcon = 1 << 3,

    /// <summary>
    /// 支持全局热键。
    /// </summary>
    GlobalHotkey = 1 << 4,

    /// <summary>
    /// 支持系统深浅色主题检测与变更通知。
    /// </summary>
    SystemTheme = 1 << 5,

    /// <summary>
    /// 支持显示器信息枚举。
    /// </summary>
    Monitors = 1 << 6,
}