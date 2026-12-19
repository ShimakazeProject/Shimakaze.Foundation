using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示平台窗口支持的功能集合。
/// </summary>
[Flags]
public enum WindowCapabilities
{
    /// <summary>
    /// 无特殊能力。
    /// </summary>
    None = 0,

    /// <summary>
    /// 支持读取或设置窗口位置。
    /// </summary>
    Location = 1 << 0,

    /// <summary>
    /// 支持设置窗口透明度。
    /// </summary>
    Opacity = 1 << 1,

    /// <summary>
    /// 支持置顶窗口。
    /// </summary>
    TopMost = 1 << 2,

    /// <summary>
    /// 支持无边框窗口。
    /// </summary>
    Borderless = 1 << 3,

    /// <summary>
    /// 支持全屏模式。
    /// </summary>
    Fullscreen = 1 << 4,

    /// <summary>
    /// 支持最小/最大窗口尺寸限制。
    /// </summary>
    MinMaxSize = 1 << 5,

    /// <summary>
    /// 支持设置窗口图标。
    /// </summary>
    Icon = 1 << 6,

    /// <summary>
    /// 支持设置自定义鼠标光标。
    /// </summary>
    CustomCursor = 1 << 7,

    /// <summary>
    /// 支持鼠标捕获。
    /// </summary>
    MouseCapture = 1 << 8,

    /// <summary>
    /// 支持输入法（IME）。
    /// </summary>
    Ime = 1 << 9,

    /// <summary>
    /// 支持文件拖放。
    /// </summary>
    FileDrop = 1 << 10,
}