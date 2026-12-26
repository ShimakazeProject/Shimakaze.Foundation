namespace Shimakaze.Foundation;

/// <summary>
/// 指定元素在其父容器可用水平空间内的对齐方式。
/// </summary>
public enum HorizontalAlignment : byte
{
    /// <summary>
    /// 左对齐。
    /// </summary>
    Left,

    /// <summary>
    /// 水平居中。
    /// </summary>
    Center,

    /// <summary>
    /// 右对齐。
    /// </summary>
    Right,

    /// <summary>
    /// 拉伸以填满可用水平空间。
    /// </summary>
    Stretch,
}

/// <summary>
/// 指定元素在其父容器可用垂直空间内的对齐方式。
/// </summary>
public enum VerticalAlignment : byte
{
    /// <summary>
    /// 顶部对齐。
    /// </summary>
    Top,

    /// <summary>
    /// 垂直居中。
    /// </summary>
    Center,

    /// <summary>
    /// 底部对齐。
    /// </summary>
    Bottom,

    /// <summary>
    /// 拉伸以填满可用垂直空间。
    /// </summary>
    Stretch,
}

/// <summary>
/// 指定布局容器排列子元素的方向。
/// </summary>
public enum Orientation : byte
{
    /// <summary>
    /// 水平方向（从左到右）。
    /// </summary>
    Horizontal,

    /// <summary>
    /// 垂直方向（从上到下）。
    /// </summary>
    Vertical,
}

/// <summary>
/// 指定文本在其布局边界内的水平对齐方式。
/// </summary>
public enum TextAlignment : byte
{
    /// <summary>
    /// 左对齐。
    /// </summary>
    Left,

    /// <summary>
    /// 居中对齐。
    /// </summary>
    Center,

    /// <summary>
    /// 右对齐。
    /// </summary>
    Right,
}

/// <summary>
/// 指定文本超出可用宽度时的换行策略。
/// </summary>
public enum TextWrapping : byte
{
    /// <summary>
    /// 不自动换行，仅在显式换行符处断行。
    /// </summary>
    NoWrap,

    /// <summary>
    /// 在超出可用宽度时自动换行。
    /// </summary>
    Wrap,
}

/// <summary>
/// 指定单行文本超出可用宽度时的截断省略策略。
/// </summary>
public enum TextTrimming : byte
{
    /// <summary>
    /// 不进行截断省略。
    /// </summary>
    None,

    /// <summary>
    /// 在字符边界处截断并追加省略号（<c>...</c>）。
    /// </summary>
    CharacterEllipsis,
}