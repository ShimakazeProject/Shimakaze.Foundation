namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示原生窗口句柄所属的平台后端类型。
/// </summary>
public enum NativeWindowBackendKind : byte
{
    /// <summary>
    /// Windows Win32 后端。
    /// </summary>
    Win32,

    /// <summary>
    /// Linux X11 后端。
    /// </summary>
    X11,

    /// <summary>
    /// Linux Wayland 后端。
    /// </summary>
    Wayland,

    /// <summary>
    /// macOS Cocoa 后端。
    /// </summary>
    Cocoa
}