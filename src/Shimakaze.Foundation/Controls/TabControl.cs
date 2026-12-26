using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示带顶部选项卡栏与圆角激活指示条的多页签切换容器控件。
/// </summary>
public class TabControl : UIElement, IDisposable
{
    private const double TabStripPaddingX = 6;
    private const double TabStripPaddingTop = 6;
    private const double TabSpacing = 4;
    private const double IndicatorHeight = 3;
    private const double IndicatorHorizontalInset = 10;
    private const double ContentSlideOffset = 10;

    private static readonly TimeSpan IndicatorSlideDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan ContentEntranceDuration = TimeSpan.FromMilliseconds(150);

    /// <summary>
    /// 标识 <see cref="SelectedIndex"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<int> SelectedIndexProperty =
        FoundationProperty.Register<TabControl, int>(
            nameof(SelectedIndex),
            -1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value < -1 ? -1 : value);

    /// <summary>
    /// 标识 <see cref="SelectedItem"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<TabItem?> SelectedItemProperty =
        FoundationProperty.Register<TabControl, TabItem?>(
            nameof(SelectedItem),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TabStripBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TabStripBackgroundProperty =
        FoundationProperty.Register<TabControl, Color>(
            nameof(TabStripBackground),
            Color.FromUInt32(0xFF1C1C1C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedTabBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SelectedTabBackgroundProperty =
        FoundationProperty.Register<TabControl, Color>(
            nameof(SelectedTabBackground),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="AccentBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> AccentBrushProperty =
        FoundationProperty.Register<TabControl, Color>(
            nameof(AccentBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<TabControl, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<TabControl, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<TabControl, CornerRadius>(
            nameof(CornerRadius),
            new(8),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<TabControl, Thickness>(
            nameof(Padding),
            new(12),
            PropertyMetadataOptions.AffectsMeasure);

    private static readonly StyledProperty<double> IndicatorOffsetXProperty =
        FoundationProperty.Register<TabControl, double>(
            "IndicatorOffsetX",
            0.0,
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> IndicatorWidthProperty =
        FoundationProperty.Register<TabControl, double>(
            "IndicatorWidth",
            0.0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0.0, value));

    private readonly TabItemCollection _items;
    private readonly StackPanel _tabStripPanel;
    private UIElement? _activeContent;
    private int _currentSelectedIndex = -1;
    private TabItem? _currentSelectedItem;
    private double _stripHeight;
    private bool _isSyncingSelection;
    private bool _hasArranged;
    private bool _disposed;
    private PropertyAnimation<double>? _indicatorOffsetAnimation;
    private PropertyAnimation<double>? _indicatorWidthAnimation;
    private PropertyAnimation<double>? _contentOpacityAnimation;
    private PropertyAnimation<double>? _contentOffsetAnimation;

    /// <summary>
    /// 初始化 <see cref="TabControl"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public TabControl()
    {
        ClipToBounds = true;
        _tabStripPanel = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = TabSpacing,
        };
        AddVisualChild(_tabStripPanel);

        _items = new(this);
    }

    /// <summary>
    /// 当选中的选项卡发生变化时发生。
    /// </summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

    /// <summary>
    /// 获取选项卡项集合。
    /// </summary>
    public IList<TabItem> Items => _items;

    /// <summary>
    /// 获取或设置当前选中选项卡的从零开始的索引（未选中时为 -1）。
    /// </summary>
    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>
    /// 获取或设置当前选中的 <see cref="TabItem"/>；未选中时为 <see langword="null"/>。
    /// </summary>
    public TabItem? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>
    /// 获取或设置顶部选项卡栏区域的背景颜色。
    /// </summary>
    public Color TabStripBackground
    {
        get => GetValue(TabStripBackgroundProperty);
        set => SetValue(TabStripBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置当前选中选项卡与下方内容区的背景颜色。
    /// </summary>
    public Color SelectedTabBackground
    {
        get => GetValue(SelectedTabBackgroundProperty);
        set => SetValue(SelectedTabBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置激活选项卡底部圆角指示条的强调色。
    /// </summary>
    public Color AccentBrush
    {
        get => GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置选项卡标题的默认前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置控件外框与选项卡栏底部分隔线的边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置控件外框圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置内容区域的内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    internal void NotifyTabItemClicked(TabItem item)
    {
        int index = _items.IndexOf(item);
        if (index >= 0)
            ApplySelection(index, item, raiseEvent: true);
    }

    internal void MoveFocusFromTabItem(TabItem current, int delta, bool jumpToEdge = false)
    {
        int count = _items.Count;
        if (count is 0)
            return;

        int startIndex = _items.IndexOf(current);
        int targetIndex = jumpToEdge
            ? (delta < 0 ? 0 : count - 1)
            : startIndex < 0
                ? 0
                : (startIndex + delta + count) % count;

        int step = delta >= 0 ? 1 : -1;
        for (int visited = 0; visited < count; visited++)
        {
            int candidateIndex = (targetIndex + (visited * step) + count) % count;
            var candidate = _items[candidateIndex];
            if (candidate.IsVisible
                && candidate.IsEnabled
                && candidate.Focusable)
            {
                ApplySelection(candidateIndex, candidate, raiseEvent: true);
                _ = candidate.Focus();
                return;
            }
        }
    }

    internal void NotifyTabItemIsSelectedChanged(TabItem item)
    {
        if (_isSyncingSelection)
            return;

        int index = _items.IndexOf(item);
        if (index < 0)
            return;

        if (item.IsSelected)
            ApplySelection(index, item, raiseEvent: true);
        else if (_currentSelectedIndex == index)
            ApplySelection(-1, null, raiseEvent: true);
    }

    private double IndicatorOffsetX => GetValue(IndicatorOffsetXProperty);

    private double IndicatorWidth => GetValue(IndicatorWidthProperty);

    private bool IsIndicatorAnimating =>
        _indicatorOffsetAnimation is { IsRunning: true }
        || _indicatorWidthAnimation is { IsRunning: true };

    internal void NotifyTabItemContentChanged(TabItem item)
    {
        if (ReferenceEquals(item, _currentSelectedItem))
            UpdateActiveContent(item.Content, _currentSelectedIndex, _currentSelectedIndex);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, SelectedIndexProperty))
        {
            if (!_isSyncingSelection)
            {
                int requested = SelectedIndex;
                if (requested >= 0 && requested < _items.Count)
                    ApplySelection(requested, _items[requested], raiseEvent: true);
                else
                    ApplySelection(-1, null, raiseEvent: true);
            }
        }
        else if (ReferenceEquals(change.Property, SelectedItemProperty))
        {
            if (!_isSyncingSelection)
            {
                var requested = SelectedItem;
                int index = requested is not null ? _items.IndexOf(requested) : -1;
                if (index >= 0)
                    ApplySelection(index, _items[index], raiseEvent: true);
                else
                    ApplySelection(-1, null, raiseEvent: true);
            }
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty)
            || ReferenceEquals(change.Property, SelectedTabBackgroundProperty)
            || ReferenceEquals(change.Property, AccentBrushProperty))
        {
            foreach (var item in _items)
                item.SyncVisualAppearance();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double border = BorderBrush is not null ? 1 : 0;
        var innerAvailable = availableSize.Deflate(new(border));

        double stripAvailableW = Math.Max(0, innerAvailable.Width - (TabStripPaddingX * 2));
        _tabStripPanel.Measure(new(stripAvailableW, innerAvailable.Height));
        double stripW = _tabStripPanel.DesiredSize.Width + (TabStripPaddingX * 2);
        double stripH = _tabStripPanel.DesiredSize.Height + TabStripPaddingTop;
        _stripHeight = stripH;

        double divider = BorderBrush is not null ? 1 : 0;
        double desiredW = stripW;
        double desiredH = stripH + divider;

        if (_activeContent is not null && _activeContent.IsVisible)
        {
            var padding = Padding;
            double remainingH = double.IsInfinity(innerAvailable.Height)
                ? double.PositiveInfinity
                : Math.Max(0, innerAvailable.Height - stripH - divider);
            _activeContent.Measure(new Size(innerAvailable.Width, remainingH).Deflate(padding));

            desiredW = Math.Max(desiredW, _activeContent.DesiredSize.Width + padding.Horizontal);
            desiredH += _activeContent.DesiredSize.Height + padding.Vertical;
        }

        return new Size(desiredW, desiredH).Inflate(new(border));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double border = BorderBrush is not null ? 1 : 0;
        var inner = new Rect(finalSize).Deflate(new(border));

        double stripH = Math.Min(_stripHeight, inner.Height);
        double tabTop = inner.Y + TabStripPaddingTop;
        double tabH = Math.Max(0, stripH - TabStripPaddingTop);
        _tabStripPanel.Arrange(new(
            inner.X + TabStripPaddingX,
            tabTop,
            Math.Max(0, inner.Width - (TabStripPaddingX * 2)),
            tabH));

        if (_activeContent is not null && _activeContent.IsVisible)
        {
            double divider = BorderBrush is not null ? 1 : 0;
            double contentTop = inner.Y + stripH + divider;
            double contentH = Math.Max(0, inner.Bottom - contentTop);
            _activeContent.Arrange(new Rect(inner.X, contentTop, inner.Width, contentH).Deflate(Padding));
        }

        _hasArranged = true;
        if (_currentSelectedItem is not null
            && !IsIndicatorAnimating
            && TryGetIndicatorMetrics(_currentSelectedItem, out double indicatorX, out double indicatorW))
        {
            SetValue(IndicatorOffsetXProperty, indicatorX);
            SetValue(IndicatorWidthProperty, indicatorW);
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushChildClip(DrawingContext context)
        => BorderBrush is not null
            ? context.PushInsetRoundedClip(Bounds.Size, CornerRadius, 1)
            : base.PushChildClip(context);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        double border = BorderBrush is not null ? 1 : 0;
        var inner = rect.Deflate(new(border));
        double stripH = Math.Min(_stripHeight, inner.Height);

        context.FillRoundedRectangle(rect, CornerRadius, SelectedTabBackground);
        context.FillRectangle(new(inner.X, inner.Y, inner.Width, stripH), TabStripBackground);

        if (BorderBrush is { } borderColor)
        {
            context.FillRectangle(new(inner.X, inner.Y + stripH, inner.Width, 1), borderColor);
            context.DrawRoundedRectangle(rect, CornerRadius, borderColor, 1);
        }
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        if (_currentSelectedItem is null)
            return;

        double indicatorW = IndicatorWidth;
        if (indicatorW <= 0)
            return;

        double itemH = _currentSelectedItem.Bounds.Height;
        if (itemH <= 0)
            return;

        double itemY = _tabStripPanel.Bounds.Y + _currentSelectedItem.Bounds.Y;
        double indicatorY = itemY + Math.Max(0, itemH - IndicatorHeight);

        if (IsIndicatorAnimating
            && TryGetIndicatorMetrics(_currentSelectedItem, out double destX, out double destW))
        {
            context.FillRectangle(
                new(destX - 0.5, indicatorY - 0.5, destW + 1.0, IndicatorHeight + 0.5),
                SelectedTabBackground);
        }

        context.FillRoundedRectangle(
            new(IndicatorOffsetX, indicatorY, indicatorW, IndicatorHeight),
            new(IndicatorHeight * 0.5),
            AccentBrush);
    }

    private void OnItemAdded(TabItem item, int index)
    {
        item.OwnerTabControl = this;
        _tabStripPanel.Children.Insert(index, item);

        if (item.IsSelected)
        {
            ApplySelection(index, item, raiseEvent: true);
        }
        else if (_currentSelectedIndex >= 0 && index <= _currentSelectedIndex)
        {
            int shifted = _currentSelectedIndex + 1;
            ApplySelection(shifted, _items[shifted], raiseEvent: false);
        }

        InvalidateMeasure();
    }

    private void OnItemRemoved(TabItem item, int removedIndex)
    {
        item.OwnerTabControl = null;
        _tabStripPanel.Children.Remove(item);

        if (_currentSelectedIndex == removedIndex)
        {
            if (_items.Count > 0)
            {
                int nextIndex = Math.Min(removedIndex, _items.Count - 1);
                ApplySelection(nextIndex, _items[nextIndex], raiseEvent: true);
            }
            else
            {
                ApplySelection(-1, null, raiseEvent: true);
            }
        }
        else if (_currentSelectedIndex > removedIndex)
        {
            int shifted = _currentSelectedIndex - 1;
            ApplySelection(shifted, _items[shifted], raiseEvent: false);
        }

        InvalidateMeasure();
    }

    private void OnItemsCleared()
    {
        foreach (var child in _tabStripPanel.Children)
        {
            if (child is TabItem tabItem)
                tabItem.OwnerTabControl = null;
        }

        _tabStripPanel.Children.Clear();
        ApplySelection(-1, null, raiseEvent: true);
        InvalidateMeasure();
    }

    private void ApplySelection(int targetIndex, TabItem? targetItem, bool raiseEvent)
    {
        int oldIndex = _currentSelectedIndex;
        var oldItem = _currentSelectedItem;

        _isSyncingSelection = true;
        try
        {
            _currentSelectedIndex = targetIndex;
            _currentSelectedItem = targetItem;

            SetBindingValue(SelectedIndexProperty, targetIndex, BindingPriority.LocalValue);
            SetBindingValue(SelectedItemProperty, targetItem, BindingPriority.LocalValue);

            for (int i = 0; i < _items.Count; i++)
                _items[i].IsSelected = i == targetIndex;

            UpdateIndicatorAnimation(oldIndex, targetIndex, targetItem);
            UpdateActiveContent(targetItem?.Content, oldIndex, targetIndex);
        }
        finally
        {
            _isSyncingSelection = false;
        }

        if (raiseEvent
            && (oldIndex != targetIndex || !ReferenceEquals(oldItem, targetItem)))
        {
            SelectionChanged?.Invoke(this, new(oldIndex, targetIndex, oldItem, targetItem));
        }
    }

    private void UpdateActiveContent(UIElement? nextContent, int oldIndex, int newIndex)
    {
        if (ReferenceEquals(_activeContent, nextContent))
            return;

        StopContentAnimations();

        if (_activeContent is not null)
            RemoveVisualChild(_activeContent);

        _activeContent = nextContent;
        if (_activeContent is not null)
        {
            AddVisualChild(_activeContent);
            StartContentEntranceAnimation(_activeContent, oldIndex, newIndex);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    private bool TryGetIndicatorMetrics(TabItem item, out double offsetX, out double width)
    {
        double itemW = item.Bounds.Width;
        if (itemW <= 0)
        {
            offsetX = 0;
            width = 0;
            return false;
        }

        double itemX = _tabStripPanel.Bounds.X + item.Bounds.X;
        width = Math.Max(12, itemW - (IndicatorHorizontalInset * 2));
        offsetX = itemX + ((itemW - width) * 0.5);
        return true;
    }

    private void UpdateIndicatorAnimation(int oldIndex, int targetIndex, TabItem? targetItem)
    {
        if (targetItem is null)
        {
            StopIndicatorAnimations(clearAnimationValue: true);
            SetValue(IndicatorOffsetXProperty, 0.0);
            SetValue(IndicatorWidthProperty, 0.0);
            return;
        }

        if (!TryGetIndicatorMetrics(targetItem, out double targetX, out double targetW))
            return;

        if (VisualRoot is null
            || !_hasArranged
            || oldIndex < 0
            || oldIndex == targetIndex
            || IndicatorWidth <= 0)
        {
            StopIndicatorAnimations(clearAnimationValue: true);
            SetValue(IndicatorOffsetXProperty, targetX);
            SetValue(IndicatorWidthProperty, targetW);
            return;
        }

        double currentX = IndicatorOffsetX;
        double currentW = IndicatorWidth;
        StopIndicatorAnimations(clearAnimationValue: false);
        SetValue(IndicatorOffsetXProperty, targetX);
        SetValue(IndicatorWidthProperty, targetW);

        _indicatorOffsetAnimation = new(
            this,
            IndicatorOffsetXProperty,
            currentX,
            targetX,
            IndicatorSlideDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _indicatorWidthAnimation = new(
            this,
            IndicatorWidthProperty,
            currentW,
            targetW,
            IndicatorSlideDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _indicatorOffsetAnimation.Start();
        _indicatorWidthAnimation.Start();
    }

    private void StopIndicatorAnimations(bool clearAnimationValue)
    {
        _indicatorOffsetAnimation?.Stop(clearAnimationValue);
        _indicatorOffsetAnimation?.Dispose();
        _indicatorOffsetAnimation = null;

        _indicatorWidthAnimation?.Stop(clearAnimationValue);
        _indicatorWidthAnimation?.Dispose();
        _indicatorWidthAnimation = null;
    }

    private void StartContentEntranceAnimation(UIElement content, int oldIndex, int newIndex)
    {
        if (VisualRoot is null
            || !_hasArranged)
        {
            content.Opacity = 1.0;
            content.RenderOffsetX = 0.0;
            return;
        }

        double startOffsetX = oldIndex >= 0
            && newIndex >= 0
            && newIndex < oldIndex
            ? -ContentSlideOffset
            : ContentSlideOffset;

        _contentOpacityAnimation = new(
            content,
            OpacityProperty,
            0.0,
            1.0,
            ContentEntranceDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _contentOffsetAnimation = new(
            content,
            RenderOffsetXProperty,
            startOffsetX,
            0.0,
            ContentEntranceDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _contentOpacityAnimation.Start();
        _contentOffsetAnimation.Start();
    }

    private void StopContentAnimations()
    {
        _contentOpacityAnimation?.Stop(clearAnimationValue: true);
        _contentOpacityAnimation?.Dispose();
        _contentOpacityAnimation = null;

        _contentOffsetAnimation?.Stop(clearAnimationValue: true);
        _contentOffsetAnimation?.Dispose();
        _contentOffsetAnimation = null;
    }

    /// <summary>
    /// 释放 <see cref="TabControl"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            StopIndicatorAnimations(clearAnimationValue: true);
            StopContentAnimations();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private sealed class TabItemCollection(TabControl owner) : Collection<TabItem>
    {
        protected override void InsertItem(int index, TabItem item)
        {
            base.InsertItem(index, item);
            owner.OnItemAdded(item, index);
        }

        protected override void RemoveItem(int index)
        {
            var removed = this[index];
            base.RemoveItem(index);
            owner.OnItemRemoved(removed, index);
        }

        protected override void SetItem(int index, TabItem item)
        {
            var previous = this[index];
            base.SetItem(index, item);
            owner.OnItemRemoved(previous, index);
            owner.OnItemAdded(item, index);
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            owner.OnItemsCleared();
        }
    }
}