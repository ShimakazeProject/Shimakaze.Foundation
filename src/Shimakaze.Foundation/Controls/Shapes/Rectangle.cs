using System;

using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls.Shapes;

/// <summary>
/// 绘制矩形或圆角矩形的矢量图形控件。
/// </summary>
public sealed class Rectangle : Shape
{
    /// <summary>
    /// 标识 <see cref="Radius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> RadiusProperty =
        FoundationProperty.Register<Rectangle, double>(
            nameof(Radius),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 获取或设置统一圆角半径（DIP）。
    /// </summary>
    public double Radius
    {
        get => GetValue(RadiusProperty);
        set => SetValue(RadiusProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        double h = double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height;
        return new(w, h);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        CornerRadius cornerRadius = new(Radius);

        if (Fill is { } fill)
            context.FillRoundedRectangle(rect, cornerRadius, fill);

        if (Stroke is { } stroke && StrokeThickness > 0)
            context.DrawRoundedRectangle(rect, cornerRadius, stroke, StrokeThickness);
    }
}