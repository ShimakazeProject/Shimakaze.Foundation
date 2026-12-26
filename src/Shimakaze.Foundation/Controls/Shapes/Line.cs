using System;

using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls.Shapes;

/// <summary>
/// 在两个局部坐标点之间绘制直线的矢量图形控件。
/// </summary>
public sealed class Line : Shape
{
    /// <summary>
    /// 标识 <see cref="StartPoint"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Point> StartPointProperty =
        FoundationProperty.Register<Line, Point>(
            nameof(StartPoint),
            Point.Zero,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="EndPoint"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Point> EndPointProperty =
        FoundationProperty.Register<Line, Point>(
            nameof(EndPoint),
            Point.Zero,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 获取或设置线段起点坐标。
    /// </summary>
    public Point StartPoint
    {
        get => GetValue(StartPointProperty);
        set => SetValue(StartPointProperty, value);
    }

    /// <summary>
    /// 获取或设置线段终点坐标。
    /// </summary>
    public Point EndPoint
    {
        get => GetValue(EndPointProperty);
        set => SetValue(EndPointProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double pad = StrokeThickness * 0.5;
        double maxX = Math.Max(StartPoint.X, EndPoint.X) + pad;
        double maxY = Math.Max(StartPoint.Y, EndPoint.Y) + pad;
        return new(Math.Max(0, maxX), Math.Max(0, maxY));
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        if (Stroke is { } stroke && StrokeThickness > 0)
            context.DrawLine(StartPoint, EndPoint, stroke, StrokeThickness);
    }
}