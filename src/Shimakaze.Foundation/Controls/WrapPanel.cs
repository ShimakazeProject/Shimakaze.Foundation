using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Animation;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 按水平或垂直方向顺序排列子元素，在到达容器边缘时自动换行或换列的流式布局面板。
/// </summary>
public class WrapPanel : Panel
{
    private const double ReflowPositionThreshold = 0.5;

    private static readonly TimeSpan ReflowAnimationDuration = TimeSpan.FromMilliseconds(220);
    /// <summary>
    /// 标识 <see cref="Orientation"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        FoundationProperty.Register<WrapPanel, Orientation>(
            nameof(Orientation),
            Orientation.Horizontal,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="ItemWidth"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ItemWidthProperty =
        FoundationProperty.Register<WrapPanel, double>(
            nameof(ItemWidth),
            double.NaN,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="ItemHeight"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ItemHeightProperty =
        FoundationProperty.Register<WrapPanel, double>(
            nameof(ItemHeight),
            double.NaN,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="HorizontalSpacing"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> HorizontalSpacingProperty =
        FoundationProperty.Register<WrapPanel, double>(
            nameof(HorizontalSpacing),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="VerticalSpacing"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> VerticalSpacingProperty =
        FoundationProperty.Register<WrapPanel, double>(
            nameof(VerticalSpacing),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="AnimateLayoutChanges"/> 样式属性（启用后在子元素重排换行时播放 FLIP 平滑位移动画）。
    /// </summary>
    public static readonly StyledProperty<bool> AnimateLayoutChangesProperty =
        FoundationProperty.Register<WrapPanel, bool>(
            nameof(AnimateLayoutChanges),
            true);

    private readonly Dictionary<UIElement, Point> _previousPositions = [];
    private readonly Dictionary<UIElement, (PropertyAnimation<double>? OffsetX, PropertyAnimation<double>? OffsetY)> _childAnimations = [];
    private readonly HashSet<UIElement> _visibleChildrenScratch = [];
    private readonly List<UIElement> _staleChildrenScratch = [];

    /// <summary>
    /// 获取或设置子元素排列方向（默认为 <see cref="Orientation.Horizontal"/>，满行自动换行）。
    /// </summary>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// 获取或设置所有子项的统一宽度；<see cref="double.NaN"/> 表示使用各自期望宽度。
    /// </summary>
    public double ItemWidth
    {
        get => GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }

    /// <summary>
    /// 获取或设置所有子项的统一高度；<see cref="double.NaN"/> 表示使用各自期望高度。
    /// </summary>
    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    /// <summary>
    /// 获取或设置子项之间的水平间距。
    /// </summary>
    public double HorizontalSpacing
    {
        get => GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    /// <summary>
    /// 获取或设置子项之间的垂直间距。
    /// </summary>
    public double VerticalSpacing
    {
        get => GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示子元素因容器尺寸或集合变化而重排时是否播放 FLIP 位移动画，默认为 <see langword="true"/>。
    /// </summary>
    public bool AnimateLayoutChanges
    {
        get => GetValue(AnimateLayoutChangesProperty);
        set => SetValue(AnimateLayoutChangesProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, AnimateLayoutChangesProperty)
            && !AnimateLayoutChanges)
        {
            StopAllChildAnimations();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        bool isHorizontal = Orientation is Orientation.Horizontal;
        double itemW = ItemWidth;
        double itemH = ItemHeight;
        bool hasItemW = !double.IsNaN(itemW);
        bool hasItemH = !double.IsNaN(itemH);
        double uSpacing = isHorizontal ? HorizontalSpacing : VerticalSpacing;
        double vSpacing = isHorizontal ? VerticalSpacing : HorizontalSpacing;

        double maxU = isHorizontal ? availableSize.Width : availableSize.Height;
        Size childConstraint = new(
            hasItemW ? itemW : availableSize.Width,
            hasItemH ? itemH : availableSize.Height);

        double curLineU = 0;
        double curLineV = 0;
        double panelU = 0;
        double panelV = 0;
        int lineCount = 0;
        int curLineItems = 0;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            child.Measure(childConstraint);
            double childU = isHorizontal
                ? (hasItemW ? itemW : child.DesiredSize.Width)
                : (hasItemH ? itemH : child.DesiredSize.Height);
            double childV = isHorizontal
                ? (hasItemH ? itemH : child.DesiredSize.Height)
                : (hasItemW ? itemW : child.DesiredSize.Width);

            double neededU = curLineItems > 0 ? curLineU + uSpacing + childU : childU;
            if (curLineItems > 0 && neededU > maxU)
            {
                panelU = Math.Max(panelU, curLineU);
                panelV += (lineCount > 0 ? vSpacing : 0) + curLineV;
                lineCount++;

                curLineU = childU;
                curLineV = childV;
                curLineItems = 1;
            }
            else
            {
                curLineU = neededU;
                curLineV = Math.Max(curLineV, childV);
                curLineItems++;
            }
        }

        if (curLineItems > 0)
        {
            panelU = Math.Max(panelU, curLineU);
            panelV += (lineCount > 0 ? vSpacing : 0) + curLineV;
        }

        return isHorizontal ? new(panelU, panelV) : new(panelV, panelU);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        bool isHorizontal = Orientation is Orientation.Horizontal;
        double itemW = ItemWidth;
        double itemH = ItemHeight;
        bool hasItemW = !double.IsNaN(itemW);
        bool hasItemH = !double.IsNaN(itemH);
        double uSpacing = isHorizontal ? HorizontalSpacing : VerticalSpacing;
        double vSpacing = isHorizontal ? VerticalSpacing : HorizontalSpacing;
        double maxU = isHorizontal ? finalSize.Width : finalSize.Height;

        int firstInLine = 0;
        double curLineU = 0;
        double curLineV = 0;
        double accumulatedV = 0;
        int curLineItems = 0;

        for (int i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (!child.IsVisible)
                continue;

            double childU = isHorizontal
                ? (hasItemW ? itemW : child.DesiredSize.Width)
                : (hasItemH ? itemH : child.DesiredSize.Height);
            double childV = isHorizontal
                ? (hasItemH ? itemH : child.DesiredSize.Height)
                : (hasItemW ? itemW : child.DesiredSize.Width);

            double neededU = curLineItems > 0 ? curLineU + uSpacing + childU : childU;
            if (curLineItems > 0 && neededU > maxU)
            {
                ArrangeLine(accumulatedV, curLineV, firstInLine, i, isHorizontal, hasItemW, itemW, hasItemH, itemH, uSpacing);
                accumulatedV += curLineV + vSpacing;
                firstInLine = i;
                curLineU = childU;
                curLineV = childV;
                curLineItems = 1;
            }
            else
            {
                curLineU = neededU;
                curLineV = Math.Max(curLineV, childV);
                curLineItems++;
            }
        }

        if (curLineItems > 0)
            ArrangeLine(accumulatedV, curLineV, firstInLine, Children.Count, isHorizontal, hasItemW, itemW, hasItemH, itemH, uSpacing);

        CleanupRemovedChildren();
        return finalSize;
    }

    private void ArrangeLine(
        double vOffset,
        double lineV,
        int start,
        int end,
        bool isHorizontal,
        bool hasItemW,
        double itemW,
        bool hasItemH,
        double itemH,
        double uSpacing)
    {
        double uOffset = 0;
        bool hasPrevious = false;
        bool canAnimate = AnimateLayoutChanges && VisualRoot is not null;

        for (int i = start; i < end; i++)
        {
            var child = Children[i];
            if (!child.IsVisible)
                continue;

            if (hasPrevious)
                uOffset += uSpacing;

            double childU = isHorizontal
                ? (hasItemW ? itemW : child.DesiredSize.Width)
                : (hasItemH ? itemH : child.DesiredSize.Height);

            double newX = isHorizontal ? uOffset : vOffset;
            double newY = isHorizontal ? vOffset : uOffset;
            double newW = isHorizontal ? childU : lineV;
            double newH = isHorizontal ? lineV : childU;

            child.Arrange(new(newX, newY, newW, newH));

            if (canAnimate
                && _previousPositions.TryGetValue(child, out var prev))
            {
                double dx = prev.X - newX;
                double dy = prev.Y - newY;
                if (Math.Abs(dx) > ReflowPositionThreshold
                    || Math.Abs(dy) > ReflowPositionThreshold)
                {
                    StartChildReflowAnimation(child, dx, dy);
                }
            }

            _previousPositions[child] = new(newX, newY);
            uOffset += childU;
            hasPrevious = true;
        }
    }

    private void StartChildReflowAnimation(UIElement child, double dx, double dy)
    {
        double startOffsetX = child.RenderOffsetX + dx;
        double startOffsetY = child.RenderOffsetY + dy;

        StopChildAnimation(child, clearAnimationValue: false);

        PropertyAnimation<double>? offsetXAnimation = null;
        if (Math.Abs(startOffsetX) > 0.01)
        {
            offsetXAnimation = new(
                child,
                RenderOffsetXProperty,
                startOffsetX,
                0.0,
                ReflowAnimationDuration,
                CubicEaseOut.Instance)
            {
                FillBehavior = FillBehavior.Stop,
            };
        }
        else
        {
            child.ClearValue(RenderOffsetXProperty, BindingPriority.Animation);
        }

        PropertyAnimation<double>? offsetYAnimation = null;
        if (Math.Abs(startOffsetY) > 0.01)
        {
            offsetYAnimation = new(
                child,
                RenderOffsetYProperty,
                startOffsetY,
                0.0,
                ReflowAnimationDuration,
                CubicEaseOut.Instance)
            {
                FillBehavior = FillBehavior.Stop,
            };
        }
        else
        {
            child.ClearValue(RenderOffsetYProperty, BindingPriority.Animation);
        }

        if (offsetXAnimation is not null
            || offsetYAnimation is not null)
        {
            _childAnimations[child] = (offsetXAnimation, offsetYAnimation);
            offsetXAnimation?.Start();
            offsetYAnimation?.Start();
        }
    }

    private void StopChildAnimation(UIElement child, bool clearAnimationValue)
    {
        if (!_childAnimations.Remove(child, out var pair))
            return;

        pair.OffsetX?.Stop(clearAnimationValue);
        pair.OffsetX?.Dispose();
        pair.OffsetY?.Stop(clearAnimationValue);
        pair.OffsetY?.Dispose();
    }

    private void StopAllChildAnimations()
    {
        foreach (var (offsetX, offsetY) in _childAnimations.Values)
        {
            offsetX?.Stop(clearAnimationValue: true);
            offsetX?.Dispose();
            offsetY?.Stop(clearAnimationValue: true);
            offsetY?.Dispose();
        }

        _childAnimations.Clear();
    }

    private void CleanupRemovedChildren()
    {
        if (_previousPositions.Count is 0
            && _childAnimations.Count is 0)
        {
            return;
        }

        _visibleChildrenScratch.Clear();
        foreach (var child in Children)
        {
            if (child.IsVisible)
                _visibleChildrenScratch.Add(child);
        }

        _staleChildrenScratch.Clear();
        foreach (var tracked in _previousPositions.Keys)
        {
            if (!_visibleChildrenScratch.Contains(tracked))
                _staleChildrenScratch.Add(tracked);
        }

        foreach (var stale in _staleChildrenScratch)
        {
            _previousPositions.Remove(stale);
            StopChildAnimation(stale, clearAnimationValue: true);
        }

        _staleChildrenScratch.Clear();
        foreach (var animated in _childAnimations.Keys)
        {
            if (!_visibleChildrenScratch.Contains(animated))
                _staleChildrenScratch.Add(animated);
        }

        foreach (var stale in _staleChildrenScratch)
            StopChildAnimation(stale, clearAnimationValue: true);

        _visibleChildrenScratch.Clear();
        _staleChildrenScratch.Clear();
    }
}