namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 指定 Windows 11 窗口的系统背景材质（DWM System Backdrop）。
/// </summary>
public enum Win32SystemBackdrop : byte
{
    /// <summary>
    /// 由系统自动决定背景材质。
    /// </summary>
    Auto = 0,

    /// <summary>
    /// 不使用透明材质（纯色）。
    /// </summary>
    None = 1,

    /// <summary>
    /// Mica 材质（主窗口）。
    /// </summary>
    Mica = 2,

    /// <summary>
    /// Acrylic 亚克力材质（瞬态/弹出窗口）。
    /// </summary>
    Acrylic = 3,

    /// <summary>
    /// Tabbed（Mica Alt）材质（标签页窗口）。
    /// </summary>
    Tabbed = 4,
}
