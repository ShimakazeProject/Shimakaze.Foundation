namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示窗口平台后端类型。
/// </summary>
public enum WindowingBackend : byte
{
    /// <summary>
    /// 按当前操作系统自动选择默认后端。
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Windows Win32 后端。
    /// </summary>
    Win32,

    /// <summary>
    /// macOS Cocoa (AppKit) 后端。
    /// </summary>
    Cocoa,

    /// <summary>
    /// Linux Wayland 后端。
    /// </summary>
    Wayland,

    /// <summary>
    /// Linux X11 (Xlib) 后端。
    /// </summary>
    X11,
}