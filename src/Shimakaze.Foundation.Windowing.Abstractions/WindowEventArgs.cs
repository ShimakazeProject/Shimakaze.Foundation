using System;
using System.Drawing;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 为 <see cref="Window.LocationChanged"/> 事件提供数据。
/// </summary>
/// <param name="location">窗口的新位置（以像素为单位）。</param>
public sealed class WindowLocationChangedEventArgs(Point location) : EventArgs
{
    /// <summary>
    /// 获取窗口的新位置（以像素为单位）。
    /// </summary>
    public Point Location { get; } = location;
}

/// <summary>
/// 为 <see cref="Window.SizeChanged"/> 事件提供数据。
/// </summary>
/// <param name="size">窗口的新尺寸（以像素为单位）。</param>
public sealed class WindowSizeChangedEventArgs(Size size) : EventArgs
{
    /// <summary>
    /// 获取窗口的新尺寸（以像素为单位）。
    /// </summary>
    public Size Size { get; } = size;
}

/// <summary>
/// 为 <see cref="Window.StateChanged"/> 事件提供数据。
/// </summary>
/// <param name="state">窗口的新显示状态。</param>
public sealed class WindowStateChangedEventArgs(WindowState state) : EventArgs
{
    /// <summary>
    /// 获取窗口的新显示状态。
    /// </summary>
    public WindowState State { get; } = state;
}

/// <summary>
/// 为 <see cref="Window.DpiChanged"/> 事件提供数据。
/// </summary>
/// <param name="scaleFactor">窗口的新 DPI 缩放比例（1.0 表示 100%）。</param>
public sealed class DpiChangedEventArgs(float scaleFactor) : EventArgs
{
    /// <summary>
    /// 获取窗口的新 DPI 缩放比例（1.0 表示 100%）。
    /// </summary>
    public float ScaleFactor { get; } = scaleFactor;
}
