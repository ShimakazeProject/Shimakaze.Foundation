using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示 Win11 Fluent 风格的可折叠侧边导航壳层控件，包含顶部汉堡折叠按钮、可滚动主导航列表、底部页脚导航项与右侧内容区。
/// </summary>
public class NavigationView : ContentElement, IDisposable
{
    private const double PanePadding = 4;
    private const double ToggleButtonHeight = 38;
    private const double FooterSeparatorHeight = 9;
    private const double HeaderPaddingHorizontal = 20;
    private const double HeaderPaddingVertical = 14;
    private const double ContentEntranceOffsetY = 16;

    private static readonly TimeSpan PaneToggleDuration = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan ContentEntranceDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>
    /// 标识 <see cref="IsPaneOpen"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        FoundationProperty.Register<NavigationView, bool>(
            nameof(IsPaneOpen),
            true,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="OpenPaneLength"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> OpenPaneLengthProperty =
        FoundationProperty.Register<NavigationView, double>(
            nameof(OpenPaneLength),
            240,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(48, value));

    /// <summary>
    /// 标识 <see cref="CompactPaneLength"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        FoundationProperty.Register<NavigationView, double>(
            nameof(CompactPaneLength),
            48,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(32, value));

    /// <summary>
    /// 标识 <see cref="PaneBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> PaneBackgroundProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(PaneBackground),
            Color.FromUInt32(0xFF1C1C1C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ContentBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ContentBackgroundProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(ContentBackground),
            Color.FromUInt32(0xFF202020),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedItemBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SelectedItemBackgroundProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(SelectedItemBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverItemBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverItemBackgroundProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(HoverItemBackground),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ActiveIndicatorBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ActiveIndicatorBrushProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(ActiveIndicatorBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<NavigationView, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<NavigationView, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedItem"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<NavigationViewItem?> SelectedItemProperty =
        FoundationProperty.Register<NavigationView, NavigationViewItem?>(
            nameof(SelectedItem),
            null,
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> AnimatedPaneWidthProperty =
        FoundationProperty.Register<NavigationView, double>(
            "AnimatedPaneWidth",
            240,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    private readonly PaneToggleButton _toggleButton;
    private readonly StackPanel _menuItemsPanel;
    private readonly ScrollViewer _menuScrollViewer;
    private readonly StackPanel _footerItemsPanel;
    private readonly NavigationItemCollection _menuItems;
    private readonly NavigationItemCollection _footerMenuItems;
    private NavigationViewItem? _currentSelectedItem;
    private PropertyAnimation<double>? _paneWidthAnimation;
    private PropertyAnimation<double>? _contentOpacityAnimation;
    private PropertyAnimation<double>? _contentOffsetAnimation;
    private bool _isSyncingSelection;
    private bool _hasArranged;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="NavigationView"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public NavigationView()
    {
        ClipToBounds = true;

        _toggleButton = new(this);

        _menuItemsPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
        };

        _menuScrollViewer = new()
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _menuItemsPanel,
        };

        _footerItemsPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
        };

        AddVisualChild(_toggleButton);
        AddVisualChild(_menuScrollViewer);
        AddVisualChild(_footerItemsPanel);

        _menuItems = new(this, _menuItemsPanel);
        _footerMenuItems = new(this, _footerItemsPanel);
    }

    /// <summary>
    /// 当当前选中的导航项发生变化时发生。
    /// </summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

    /// <summary>
    /// 获取或设置一个值，指示左侧导航面板当前是否处于展开状态。
    /// </summary>
    public bool IsPaneOpen
    {
        get => GetValue(IsPaneOpenProperty);
        set => SetValue(IsPaneOpenProperty, value);
    }

    /// <summary>
    /// 获取或设置导航面板展开时的逻辑宽度（默认 240）。
    /// </summary>
    public double OpenPaneLength
    {
        get => GetValue(OpenPaneLengthProperty);
        set => SetValue(OpenPaneLengthProperty, value);
    }

    /// <summary>
    /// 获取或设置导航面板折叠为紧凑模式时的逻辑宽度（默认 48）。
    /// </summary>
    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    /// <summary>
    /// 获取或设置左侧导航面板的背景颜色。
    /// </summary>
    public Color PaneBackground
    {
        get => GetValue(PaneBackgroundProperty);
        set => SetValue(PaneBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置右侧主内容区域的背景颜色。
    /// </summary>
    public Color ContentBackground
    {
        get => GetValue(ContentBackgroundProperty);
        set => SetValue(ContentBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中导航项的背景颜色。
    /// </summary>
    public Color SelectedItemBackground
    {
        get => GetValue(SelectedItemBackgroundProperty);
        set => SetValue(SelectedItemBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停在导航项上时的背景颜色。
    /// </summary>
    public Color HoverItemBackground
    {
        get => GetValue(HoverItemBackgroundProperty);
        set => SetValue(HoverItemBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中导航项左侧 Fluent 激活指示条的强调色。
    /// </summary>
    public Color ActiveIndicatorBrush
    {
        get => GetValue(ActiveIndicatorBrushProperty);
        set => SetValue(ActiveIndicatorBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置导航项图标、文本及汉堡按钮的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置导航面板与内容区之间的分隔线颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置显示在右侧内容区顶部的可选标题元素。
    /// </summary>
    public UIElement? Header
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            if (field is not null)
                RemoveVisualChild(field);

            field = value;
            if (field is not null)
                AddVisualChild(field);

            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnContentChanged(UIElement? oldContent, UIElement? newContent)
    {
        StopContentAnimations();
        base.OnContentChanged(oldContent, newContent);

        if (newContent is not null)
            StartContentEntranceAnimation(newContent);

        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// 获取主导航菜单项集合（显示在可滚动列表中）。
    /// </summary>
    public IList<NavigationViewItem> MenuItems => _menuItems;

    /// <summary>
    /// 获取固定显示在导航面板底部的页脚菜单项集合。
    /// </summary>
    public IList<NavigationViewItem> FooterMenuItems => _footerMenuItems;

    /// <summary>
    /// 获取或设置当前选中的导航项。
    /// </summary>
    public NavigationViewItem? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    private double TargetPaneWidth => IsPaneOpen ? OpenPaneLength : CompactPaneLength;

    private double CurrentPaneWidth => GetValue(AnimatedPaneWidthProperty);

    internal void TogglePane()
        => SetBindingValue(IsPaneOpenProperty, !IsPaneOpen, BindingPriority.LocalValue);

    internal void NotifyItemClicked(NavigationViewItem item)
        => ApplySelection(item, raiseEvent: true);

    internal void MoveFocusFromItem(NavigationViewItem current, int delta, bool jumpToEdge = false)
    {
        List<NavigationViewItem> all = [.. _menuItems, .. _footerMenuItems];
        if (all.Count is 0)
            return;

        int startIndex = all.IndexOf(current);
        int targetIndex = jumpToEdge
            ? (delta < 0 ? 0 : all.Count - 1)
            : startIndex < 0
                ? 0
                : Math.Clamp(startIndex + delta, 0, all.Count - 1);

        int step = delta >= 0 ? 1 : -1;
        for (int i = targetIndex; i >= 0 && i < all.Count; i += step)
        {
            var candidate = all[i];
            if (candidate.IsVisible
                && candidate.IsEnabled
                && candidate.Focusable)
            {
                _ = candidate.Focus();
                return;
            }
        }
    }

    internal void NotifyItemIsSelectedChanged(NavigationViewItem item)
    {
        if (_isSyncingSelection)
            return;

        if (item.IsSelected)
            ApplySelection(item, raiseEvent: true);
        else if (ReferenceEquals(_currentSelectedItem, item))
            ApplySelection(null, raiseEvent: true);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, SelectedItemProperty))
        {
            if (!_isSyncingSelection)
            {
                var requested = SelectedItem;
                bool isOwned = requested is not null
                    && (_menuItems.Contains(requested) || _footerMenuItems.Contains(requested));
                ApplySelection(isOwned ? requested : null, raiseEvent: true);
            }
        }
        else if (ReferenceEquals(change.Property, IsPaneOpenProperty))
        {
            AnimatePaneWidth(TargetPaneWidth);
            SyncAllItemsVisualState();
            _toggleButton.InvalidateVisual();
        }
        else if (ReferenceEquals(change.Property, OpenPaneLengthProperty)
            || ReferenceEquals(change.Property, CompactPaneLengthProperty))
        {
            SetPaneWidthImmediate(TargetPaneWidth);
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty)
            || ReferenceEquals(change.Property, SelectedItemBackgroundProperty)
            || ReferenceEquals(change.Property, HoverItemBackgroundProperty)
            || ReferenceEquals(change.Property, ActiveIndicatorBrushProperty))
        {
            SyncAllItemsVisualState();
            _toggleButton.InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double paneW = CurrentPaneWidth;
        double dividerW = BorderBrush is not null ? 1 : 0;
        double innerPaneW = Math.Max(0, paneW - (PanePadding * 2));

        _toggleButton.Measure(new(innerPaneW, ToggleButtonHeight));

        double footerH = 0;
        if (_footerMenuItems.Count > 0)
        {
            _footerItemsPanel.Measure(new(innerPaneW, availableSize.Height));
            footerH = _footerItemsPanel.DesiredSize.Height + FooterSeparatorHeight;
        }

        double menuAvailH = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - (PanePadding * 2) - ToggleButtonHeight - 4 - footerH);
        _menuScrollViewer.Measure(new(innerPaneW, menuAvailH));

        double contentAvailW = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - paneW - dividerW);
        double headerH = 0;
        double rightDesiredW = 0;

        if (Header is not null && Header.IsVisible)
        {
            double headerW = double.IsInfinity(contentAvailW)
                ? double.PositiveInfinity
                : Math.Max(0, contentAvailW - (HeaderPaddingHorizontal * 2));
            Header.Measure(new(headerW, double.PositiveInfinity));
            headerH = Header.DesiredSize.Height + (HeaderPaddingVertical * 2);
            rightDesiredW = Math.Max(rightDesiredW, Header.DesiredSize.Width + (HeaderPaddingHorizontal * 2));
        }

        double contentDesiredH = 0;
        if (Content is not null && Content.IsVisible)
        {
            double contentAvailH = double.IsInfinity(availableSize.Height)
                ? double.PositiveInfinity
                : Math.Max(0, availableSize.Height - headerH);
            Content.Measure(new(contentAvailW, contentAvailH));
            rightDesiredW = Math.Max(rightDesiredW, Content.DesiredSize.Width);
            contentDesiredH = Content.DesiredSize.Height;
        }

        double paneDesiredH = (PanePadding * 2) + ToggleButtonHeight + 4 + _menuScrollViewer.DesiredSize.Height + footerH;
        double totalW = paneW + dividerW + rightDesiredW;
        double totalH = Math.Max(paneDesiredH, headerH + contentDesiredH);
        return new(totalW, totalH);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double paneW = Math.Min(CurrentPaneWidth, finalSize.Width);
        double dividerW = BorderBrush is not null ? 1 : 0;
        double innerPaneW = Math.Max(0, paneW - (PanePadding * 2));

        _toggleButton.Arrange(new(PanePadding, PanePadding, Math.Min(40, innerPaneW), ToggleButtonHeight));

        double footerH = 0;
        if (_footerMenuItems.Count > 0)
        {
            footerH = _footerItemsPanel.DesiredSize.Height;
            double footerY = Math.Max(
                PanePadding + ToggleButtonHeight + 4,
                finalSize.Height - PanePadding - footerH);
            _footerItemsPanel.Arrange(new(PanePadding, footerY, innerPaneW, footerH));
            footerH += FooterSeparatorHeight;
        }

        double menuTop = PanePadding + ToggleButtonHeight + 4;
        double menuH = Math.Max(0, finalSize.Height - menuTop - PanePadding - footerH);
        _menuScrollViewer.Arrange(new(PanePadding, menuTop, innerPaneW, menuH));

        double contentX = paneW + dividerW;
        double contentW = Math.Max(0, finalSize.Width - contentX);
        double headerH = 0;

        if (Header is not null && Header.IsVisible)
        {
            double h = Header.DesiredSize.Height;
            Header.Arrange(new(
                contentX + HeaderPaddingHorizontal,
                HeaderPaddingVertical,
                Math.Max(0, contentW - (HeaderPaddingHorizontal * 2)),
                h));
            headerH = h + (HeaderPaddingVertical * 2);
        }

        if (Content is not null && Content.IsVisible)
        {
            double contentH = Math.Max(0, finalSize.Height - headerH);
            Content.Arrange(new(contentX, headerH, contentW, contentH));
        }

        _hasArranged = true;
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double paneW = Math.Min(CurrentPaneWidth, Bounds.Width);
        double dividerW = BorderBrush is not null ? 1 : 0;

        context.FillRectangle(new(0, 0, paneW, Bounds.Height), PaneBackground);
        context.FillRectangle(
            new(paneW + dividerW, 0, Math.Max(0, Bounds.Width - paneW - dividerW), Bounds.Height),
            ContentBackground);

        if (BorderBrush is { } borderColor)
        {
            context.FillRectangle(new(paneW, 0, 1, Bounds.Height), borderColor);

            if (_footerMenuItems.Count > 0)
            {
                double sepY = Math.Max(
                    PanePadding + ToggleButtonHeight + 4,
                    Bounds.Height - PanePadding - _footerItemsPanel.DesiredSize.Height - (FooterSeparatorHeight * 0.5));
                context.FillRectangle(
                    new(PanePadding + 6, Math.Floor(sepY), Math.Max(0, paneW - ((PanePadding + 6) * 2)), 1),
                    borderColor);
            }
        }
    }

    private void OnItemAdded(NavigationViewItem item, StackPanel panel, int index)
    {
        item.OwnerNavigationView = this;
        panel.Children.Insert(index, item);

        if (item.IsSelected)
            ApplySelection(item, raiseEvent: true);

        InvalidateMeasure();
    }

    private void OnItemRemoved(NavigationViewItem item, StackPanel panel)
    {
        item.OwnerNavigationView = null;
        panel.Children.Remove(item);

        if (ReferenceEquals(_currentSelectedItem, item))
            ApplySelection(null, raiseEvent: true);

        InvalidateMeasure();
    }

    private void OnItemsCleared(StackPanel panel)
    {
        bool clearedSelected = false;
        foreach (var child in panel.Children)
        {
            if (child is NavigationViewItem item)
            {
                item.OwnerNavigationView = null;
                if (ReferenceEquals(_currentSelectedItem, item))
                    clearedSelected = true;
            }
        }

        panel.Children.Clear();
        if (clearedSelected)
            ApplySelection(null, raiseEvent: true);

        InvalidateMeasure();
    }

    private void ApplySelection(NavigationViewItem? targetItem, bool raiseEvent)
    {
        var oldItem = _currentSelectedItem;
        int oldIndex = GetCombinedIndex(oldItem);
        int newIndex = GetCombinedIndex(targetItem);

        _isSyncingSelection = true;
        try
        {
            _currentSelectedItem = targetItem;
            SetBindingValue(SelectedItemProperty, targetItem, BindingPriority.LocalValue);

            foreach (var item in _menuItems)
                item.IsSelected = ReferenceEquals(item, targetItem);

            foreach (var item in _footerMenuItems)
                item.IsSelected = ReferenceEquals(item, targetItem);
        }
        finally
        {
            _isSyncingSelection = false;
        }

        if (raiseEvent && !ReferenceEquals(oldItem, targetItem))
            SelectionChanged?.Invoke(this, new(oldIndex, newIndex, oldItem, targetItem));
    }

    private int GetCombinedIndex(NavigationViewItem? item)
    {
        if (item is null)
            return -1;

        int menuIndex = _menuItems.IndexOf(item);
        if (menuIndex >= 0)
            return menuIndex;

        int footerIndex = _footerMenuItems.IndexOf(item);
        return footerIndex >= 0 ? _menuItems.Count + footerIndex : -1;
    }

    private void SyncAllItemsVisualState()
    {
        foreach (var item in _menuItems)
            item.SyncVisualState();

        foreach (var item in _footerMenuItems)
            item.SyncVisualState();
    }

    private void AnimatePaneWidth(double targetWidth)
    {
        if (VisualRoot is null)
        {
            SetPaneWidthImmediate(targetWidth);
            return;
        }

        double currentWidth = CurrentPaneWidth;
        _paneWidthAnimation?.Stop(clearAnimationValue: false);
        _paneWidthAnimation?.Dispose();
        SetValue(AnimatedPaneWidthProperty, targetWidth);

        if (Math.Abs(currentWidth - targetWidth) < 0.5)
        {
            _paneWidthAnimation = null;
            return;
        }

        _paneWidthAnimation = new(
            this,
            AnimatedPaneWidthProperty,
            currentWidth,
            targetWidth,
            PaneToggleDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _paneWidthAnimation.Start();
    }

    private void SetPaneWidthImmediate(double targetWidth)
    {
        _paneWidthAnimation?.Stop(clearAnimationValue: true);
        _paneWidthAnimation?.Dispose();
        _paneWidthAnimation = null;
        SetValue(AnimatedPaneWidthProperty, targetWidth);
    }

    private void StartContentEntranceAnimation(UIElement content)
    {
        if (VisualRoot is null
            || !_hasArranged)
        {
            content.Opacity = 1.0;
            content.RenderOffsetY = 0.0;
            return;
        }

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
            RenderOffsetYProperty,
            ContentEntranceOffsetY,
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
    /// 释放 <see cref="NavigationView"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _paneWidthAnimation?.Stop(clearAnimationValue: true);
            _paneWidthAnimation?.Dispose();
            _paneWidthAnimation = null;
            StopContentAnimations();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private sealed class NavigationItemCollection(NavigationView owner, StackPanel panel) : Collection<NavigationViewItem>
    {
        protected override void InsertItem(int index, NavigationViewItem item)
        {
            base.InsertItem(index, item);
            owner.OnItemAdded(item, panel, index);
        }

        protected override void RemoveItem(int index)
        {
            var removed = this[index];
            base.RemoveItem(index);
            owner.OnItemRemoved(removed, panel);
        }

        protected override void SetItem(int index, NavigationViewItem item)
        {
            var previous = this[index];
            base.SetItem(index, item);
            owner.OnItemRemoved(previous, panel);
            owner.OnItemAdded(item, panel, index);
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            owner.OnItemsCleared(panel);
        }
    }

    private sealed class PaneToggleButton : UIElement
    {
        private readonly NavigationView _owner;
        private bool _isPressed;

        public PaneToggleButton(NavigationView owner)
        {
            _owner = owner;
            Focusable = true;
            ClipToBounds = true;
            SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
        }

        protected override Size MeasureOverride(Size availableSize) => new(40, ToggleButtonHeight);

        protected override Size ArrangeOverride(Size finalSize) => finalSize;

        protected override void OnRender(DrawingContext context)
        {
            Rect rect = new(Bounds.Size);
            if (_isPressed || IsPointerOver)
                context.FillRoundedRectangle(rect, new(6), _owner.HoverItemBackground);

            SolidColorBrush lineBrush = new(_owner.Foreground);
            double lineW = 14;
            double x1 = (rect.Width - lineW) * 0.5;
            double x2 = x1 + lineW;
            double cy = rect.Height * 0.5;

            context.DrawLine(new(x1, cy - 4.5), new(x2, cy - 4.5), lineBrush, 1.5);
            context.DrawLine(new(x1, cy), new(x2, cy), lineBrush, 1.5);
            context.DrawLine(new(x1, cy + 4.5), new(x2, cy + 4.5), lineBrush, 1.5);
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            InvalidateVisual();
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerButtonEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Button is not MouseButton.Left)
                return;

            _isPressed = true;
            CapturePointer();
            InvalidateVisual();
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerButtonEventArgs e)
        {
            base.OnPointerReleased(e);
            if (e.Button is not MouseButton.Left || !_isPressed)
                return;

            _isPressed = false;
            ReleasePointerCapture();
            InvalidateVisual();

            if (new Rect(Bounds.Size).Contains(e.LocalPosition))
                _owner.TogglePane();

            e.Handled = true;
        }

        protected override void OnRenderOverlay(DrawingContext context)
            => DrawFocusVisual(context, new(Bounds.Size), new(6));

        protected override void OnKeyDown(UiKeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!IsEnabled)
                return;

            if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
            {
                _owner.TogglePane();
                e.Handled = true;
            }
        }
    }
}