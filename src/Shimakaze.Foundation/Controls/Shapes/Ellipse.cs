using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls.Shapes;

/// <summary>
/// 绘制椭圆或正圆的矢量图形控件。
/// </summary>
public sealed class Ellipse : Shape
{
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
        if (Fill is { } fill)
            context.FillEllipse(rect, fill);

        if (Stroke is { } stroke && StrokeThickness > 0)
            context.DrawEllipse(rect, stroke, StrokeThickness);
    }
}