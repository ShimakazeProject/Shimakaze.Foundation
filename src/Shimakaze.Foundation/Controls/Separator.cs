using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于在布局或菜单中分隔相邻内容区域的水平或垂直分割线控件。
/// </summary>
public class Separator : UIElement
{
    /// <summary>
    /// 标识 <see cref="Orientation"/> 样式属性（未显式设置且位于水平 <see cref="StackPanel"/> 中时自动切换为垂直方向）。
    /// </summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        FoundationProperty.Register<Separator, Orientation>(
            nameof(Orientation),
            Orientation.Horizontal,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Stroke"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> StrokeProperty =
        FoundationProperty.Register<Separator, Color>(
            nameof(Stroke),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Thickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ThicknessProperty =
        FoundationProperty.Register<Separator, double>(
            nameof(Thickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    private bool _hasExplicitOrientation;

    /// <summary>
    /// 初始化 <see cref="Separator"/> 类的新实例。
    /// </summary>
    public Separator() => IsHitTestVisible = false;

    /// <summary>
    /// 获取或设置分割线的绘制方向，默认为 <see cref="Orientation.Horizontal"/>。
    /// </summary>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set
        {
            _hasExplicitOrientation = true;
            SetValue(OrientationProperty, value);
        }
    }

    /// <summary>
    /// 获取或设置分割线的颜色。
    /// </summary>
    public Color Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>
    /// 获取或设置分割线的逻辑线宽（单位为 DIP），默认 1。
    /// </summary>
    public double Thickness
    {
        get => GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        if (ReferenceEquals(change.Property, OrientationProperty))
            _hasExplicitOrientation = change.Priority is not BindingPriority.Unset;

        base.OnPropertyChanged(change);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double thickness = Thickness;
        return ResolveOrientation() is Orientation.Vertical
            ? new(thickness, 0)
            : new(0, thickness);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double thickness = Thickness;
        var stroke = Stroke;
        if (thickness <= 0
            || stroke.A is 0)
        {
            return;
        }

        if (ResolveOrientation() is Orientation.Vertical)
        {
            double x = Math.Max(0, (Bounds.Width - thickness) * 0.5);
            context.FillRectangle(new(x, 0, thickness, Bounds.Height), stroke);
        }
        else
        {
            double y = Math.Max(0, (Bounds.Height - thickness) * 0.5);
            context.FillRectangle(new(0, y, Bounds.Width, thickness), stroke);
        }
    }

    private Orientation ResolveOrientation()
        => !_hasExplicitOrientation
            && VisualParent is StackPanel { Orientation: Orientation.Horizontal }
            ? Orientation.Vertical
            : Orientation;
}