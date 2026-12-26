using System;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 按水平或垂直方向依次堆叠排列子元素的布局面板。
/// </summary>
public class StackPanel : Panel
{
    /// <summary>
    /// 标识 <see cref="Orientation"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        FoundationProperty.Register<StackPanel, Orientation>(
            nameof(Orientation),
            Orientation.Vertical,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="Spacing"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        FoundationProperty.Register<StackPanel, double>(
            nameof(Spacing),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 获取或设置子元素的排列方向，默认为 <see cref="Orientation.Vertical"/>。
    /// </summary>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// 获取或设置相邻可见子元素之间的逻辑间距。
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        bool isVertical = Orientation is Orientation.Vertical;
        Size childConstraint = isVertical
            ? new(availableSize.Width, double.PositiveInfinity)
            : new(double.PositiveInfinity, availableSize.Height);

        double mainAxis = 0;
        double crossAxis = 0;
        int visibleCount = 0;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            child.Measure(childConstraint);
            var desired = child.DesiredSize;
            visibleCount++;

            if (isVertical)
            {
                mainAxis += desired.Height;
                crossAxis = Math.Max(crossAxis, desired.Width);
            }
            else
            {
                mainAxis += desired.Width;
                crossAxis = Math.Max(crossAxis, desired.Height);
            }
        }

        if (visibleCount > 1)
            mainAxis += Spacing * (visibleCount - 1);

        return isVertical
            ? new(crossAxis, mainAxis)
            : new(mainAxis, crossAxis);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        bool isVertical = Orientation is Orientation.Vertical;
        double offset = 0;
        bool hasPrevious = false;
        double spacing = Spacing;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            if (hasPrevious)
                offset += spacing;

            var desired = child.DesiredSize;
            if (isVertical)
            {
                child.Arrange(new(0, offset, finalSize.Width, desired.Height));
                offset += desired.Height;
            }
            else
            {
                child.Arrange(new(offset, 0, desired.Width, finalSize.Height));
                offset += desired.Width;
            }

            hasPrevious = true;
        }

        return finalSize;
    }
}