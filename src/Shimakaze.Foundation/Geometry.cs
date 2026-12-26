using System;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示二维逻辑坐标系中的点（单位为设备无关像素 DIP）。
/// </summary>
/// <param name="X">水平坐标。</param>
/// <param name="Y">垂直坐标。</param>
public readonly record struct Point(double X, double Y)
{
    /// <summary>
    /// 表示坐标原点 <c>(0, 0)</c>。
    /// </summary>
    public static readonly Point Zero = new(0, 0);

    /// <summary>
    /// 返回按指定偏移量平移后的新点。
    /// </summary>
    public Point Offset(double dx, double dy) => new(X + dx, Y + dy);
}

/// <summary>
/// 表示二维逻辑尺寸（单位为设备无关像素 DIP）。
/// </summary>
/// <param name="Width">宽度。</param>
/// <param name="Height">高度。</param>
public readonly record struct Size(double Width, double Height)
{
    /// <summary>
    /// 表示宽高均为 0 的空尺寸。
    /// </summary>
    public static readonly Size Empty = new(0, 0);

    /// <summary>
    /// 表示宽高均为正无穷的无约束尺寸。
    /// </summary>
    public static readonly Size Infinity = new(double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>
    /// 返回在宽和高上分别不小于指定值的尺寸。
    /// </summary>
    public Size Max(Size other) => new(Math.Max(Width, other.Width), Math.Max(Height, other.Height));

    /// <summary>
    /// 返回扣除指定边距厚度后的可用尺寸（保证不为负）。
    /// </summary>
    public Size Deflate(Thickness thickness)
        => new(
            Math.Max(0, Width - thickness.Horizontal),
            Math.Max(0, Height - thickness.Vertical));

    /// <summary>
    /// 返回叠加指定边距厚度后的尺寸。
    /// </summary>
    public Size Inflate(Thickness thickness)
        => new(
            Math.Max(0, Width + thickness.Horizontal),
            Math.Max(0, Height + thickness.Vertical));
}

/// <summary>
/// 表示二维逻辑矩形区域（单位为设备无关像素 DIP）。
/// </summary>
/// <param name="X">左上角 X 坐标。</param>
/// <param name="Y">左上角 Y 坐标。</param>
/// <param name="Width">矩形宽度。</param>
/// <param name="Height">矩形高度。</param>
public readonly record struct Rect(double X, double Y, double Width, double Height)
{
    /// <summary>
    /// 表示位于原点且宽高为 0 的空矩形。
    /// </summary>
    public static readonly Rect Empty = new(0, 0, 0, 0);

    /// <summary>
    /// 使用指定位置与尺寸构造矩形。
    /// </summary>
    public Rect(Point location, Size size)
        : this(location.X, location.Y, size.Width, size.Height)
    {
    }

    /// <summary>
    /// 使用原点位置与指定尺寸构造矩形。
    /// </summary>
    public Rect(Size size)
        : this(0, 0, size.Width, size.Height)
    {
    }

    /// <summary>
    /// 获取矩形右边界 X 坐标。
    /// </summary>
    public double Right => X + Width;

    /// <summary>
    /// 获取矩形下边界 Y 坐标。
    /// </summary>
    public double Bottom => Y + Height;

    /// <summary>
    /// 获取矩形左上角位置。
    /// </summary>
    public Point Position => new(X, Y);

    /// <summary>
    /// 获取矩形尺寸。
    /// </summary>
    public Size Size => new(Width, Height);

    /// <summary>
    /// 获取一个值，指示指定点是否位于矩形区域内（左闭右开、上闭下开）。
    /// </summary>
    public bool Contains(Point point)
        => point.X >= X
            && point.X < Right
            && point.Y >= Y
            && point.Y < Bottom;

    /// <summary>
    /// 返回向内收缩指定边距厚度后的矩形（宽高不小于 0）。
    /// </summary>
    public Rect Deflate(Thickness thickness)
        => new(
            X + thickness.Left,
            Y + thickness.Top,
            Math.Max(0, Width - thickness.Horizontal),
            Math.Max(0, Height - thickness.Vertical));
}

/// <summary>
/// 表示矩形四条边的厚度，用于外边距（Margin）、内边距（Padding）与边框宽度。
/// </summary>
/// <param name="Left">左边缘厚度。</param>
/// <param name="Top">上边缘厚度。</param>
/// <param name="Right">右边缘厚度。</param>
/// <param name="Bottom">下边缘厚度。</param>
public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
{
    /// <summary>
    /// 表示四边均为 0 的厚度。
    /// </summary>
    public static readonly Thickness Zero = new(0);

    /// <summary>
    /// 使用统一厚度构造四边相等的 <see cref="Thickness"/>。
    /// </summary>
    public Thickness(double uniformLength)
        : this(uniformLength, uniformLength, uniformLength, uniformLength)
    {
    }

    /// <summary>
    /// 使用水平与垂直厚度构造对称的 <see cref="Thickness"/>。
    /// </summary>
    public Thickness(double horizontal, double vertical)
        : this(horizontal, vertical, horizontal, vertical)
    {
    }

    /// <summary>
    /// 获取左右边缘厚度之和。
    /// </summary>
    public double Horizontal => Left + Right;

    /// <summary>
    /// 获取上下边缘厚度之和。
    /// </summary>
    public double Vertical => Top + Bottom;

    /// <summary>
    /// 获取一个值，指示四边厚度是否完全相等。
    /// </summary>
    public bool IsUniform
        => Left == Top
            && Top == Right
            && Right == Bottom;
}

/// <summary>
/// 表示矩形四个角的圆角半径。
/// </summary>
/// <param name="TopLeft">左上角圆角半径。</param>
/// <param name="TopRight">右上角圆角半径。</param>
/// <param name="BottomRight">右下角圆角半径。</param>
/// <param name="BottomLeft">左下角圆角半径。</param>
public readonly record struct CornerRadius(double TopLeft, double TopRight, double BottomRight, double BottomLeft)
{
    /// <summary>
    /// 表示无圆角（四角半径均为 0）。
    /// </summary>
    public static readonly CornerRadius Zero = new(0);

    /// <summary>
    /// 使用统一半径构造四角相等的 <see cref="CornerRadius"/>。
    /// </summary>
    public CornerRadius(double uniformRadius)
        : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius)
    {
    }

    /// <summary>
    /// 获取一个值，指示是否存在任意大于 0 的圆角半径。
    /// </summary>
    public bool HasRadius
        => TopLeft > 0
            || TopRight > 0
            || BottomRight > 0
            || BottomLeft > 0;
}