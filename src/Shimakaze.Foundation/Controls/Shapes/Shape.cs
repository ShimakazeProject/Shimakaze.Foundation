using System;

using Shimakaze.Foundation.Media;

namespace Shimakaze.Foundation.Controls.Shapes;

/// <summary>
/// 表示具备填充画刷（<see cref="Fill"/>）与描边画刷（<see cref="Stroke"/>）的矢量图形控件基类。
/// </summary>
public abstract class Shape : UIElement
{
    /// <summary>
    /// 标识 <see cref="Fill"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Brush?> FillProperty =
        FoundationProperty.Register<Shape, Brush?>(
            nameof(Fill),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Stroke"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Brush?> StrokeProperty =
        FoundationProperty.Register<Shape, Brush?>(
            nameof(Stroke),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="StrokeThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> StrokeThicknessProperty =
        FoundationProperty.Register<Shape, double>(
            nameof(StrokeThickness),
            1.0,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 获取或设置图形内部填充画刷。
    /// </summary>
    public Brush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>
    /// 获取或设置图形轮廓描边画刷。
    /// </summary>
    public Brush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>
    /// 获取或设置描边逻辑线宽。
    /// </summary>
    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }
}