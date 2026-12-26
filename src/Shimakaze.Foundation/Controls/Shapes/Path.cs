using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls.Shapes;

/// <summary>
/// 绘制由 <see cref="PathGeometry"/> 定义的任意矢量路径图形（如 SVG 图标）的控件。
/// </summary>
public sealed class Path : Shape
{
    /// <summary>
    /// 标识 <see cref="Data"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<PathGeometry?> DataProperty =
        FoundationProperty.Register<Path, PathGeometry?>(
            nameof(Data),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Stretch"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Stretch> StretchProperty =
        FoundationProperty.Register<Path, Stretch>(
            nameof(Stretch),
            Stretch.Uniform,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 获取或设置矢量路径几何数据。
    /// </summary>
    public PathGeometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>
    /// 获取或设置路径在目标边界内的缩放模式（默认 <see cref="Stretch.Uniform"/>）。
    /// </summary>
    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var data = Data;
        if (data is null)
            return Size.Empty;

        var geomBounds = data.Bounds;
        double pad = Stroke is not null ? StrokeThickness : 0;
        Size natural = new(Math.Max(0, geomBounds.Width + pad), Math.Max(0, geomBounds.Height + pad));
        var (scaleX, scaleY) = Image.ComputeScaleFactor(availableSize, natural, Stretch, StretchDirection.Both);
        return new(natural.Width * scaleX, natural.Height * scaleY);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        var data = Data;
        if (data is null)
            return;

        var geomBounds = data.Bounds;
        if (geomBounds.Width <= 0 && geomBounds.Height <= 0)
            return;

        double pad = Stroke is not null ? StrokeThickness : 0;
        double availW = Math.Max(0, Bounds.Width - pad);
        double availH = Math.Max(0, Bounds.Height - pad);

        var (scaleX, scaleY) = Image.ComputeScaleFactor(
            new(availW, availH),
            new(Math.Max(1, geomBounds.Width), Math.Max(1, geomBounds.Height)),
            Stretch,
            StretchDirection.Both);

        double drawnW = geomBounds.Width * scaleX;
        double drawnH = geomBounds.Height * scaleY;
        double offsetX = ((Bounds.Width - drawnW) * 0.5) - (geomBounds.X * scaleX);
        double offsetY = ((Bounds.Height - drawnH) * 0.5) - (geomBounds.Y * scaleY);

        using var transformScope = context.PushTransform(offsetX, offsetY, scaleX, scaleY);
        double adjustedStroke = StrokeThickness / Math.Max(0.001, Math.Min(scaleX, scaleY));
        context.DrawGeometry(data, Fill, Stroke, adjustedStroke, geomBounds);
    }
}