using System;
using System.Collections.Generic;
using System.Drawing;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 为 <see cref="Window.FileDrop"/> 事件提供数据。
/// </summary>
public sealed class FileDropEventArgs(IReadOnlyList<string> files, Point location) : EventArgs
{
    /// <summary>
    /// 获取拖放到窗口中的文件路径列表。
    /// </summary>
    public IReadOnlyList<string> Files { get; } = files;

    /// <summary>
    /// 获取拖放发生时指针在窗口客户区内的位置。
    /// </summary>
    public Point Location { get; } = location;
}
