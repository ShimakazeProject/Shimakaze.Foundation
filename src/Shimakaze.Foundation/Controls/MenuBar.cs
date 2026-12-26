using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可携带子菜单列表的顶级菜单栏项，供 <see cref="MenuBar"/> 承载并展开下拉子菜单。
/// </summary>
public class MenuBarItem : MenuItem
{
    /// <summary>
    /// 获取点击该顶级菜单项时在下拉弹出层中显示的子 <see cref="MenuItem"/> 集合。
    /// </summary>
    public IList<MenuItem> Items { get; } = [];
}

/// <summary>
/// 表示位于窗口顶部的水平菜单栏容器，将顶级 <see cref="MenuItem"/> 渲染为横向按钮并通过 <see cref="Popup"/> 展开其下拉子菜单列表。
/// </summary>
public class MenuBar : UIElement
{
    private const double BarPaddingX = 6;
    private const double BarPaddingY = 4;
    private const double ItemSpacing = 2;

    /// <summary>
    /// 标识附加到任意 <see cref="MenuItem"/> 上的子菜单项集合属性，供普通 <see cref="MenuItem"/> 在 <see cref="MenuBar"/> 中携带下拉子项。
    /// </summary>
    public static readonly AttachedProperty<IList<MenuItem>?> SubItemsProperty =
        FoundationProperty.RegisterAttached<MenuBar, IList<MenuItem>?>(
            "SubItems",
            null);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<MenuBar, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF1C1C1C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<MenuBar, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<MenuBar, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<MenuBar, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    private readonly MenuBarItemCollection _items;
    private readonly StackPanel _barPanel;
    private readonly StackPanel _popupItemsPanel;
    private readonly Border _popupContainer;
    private readonly Popup _popup;
    private MenuBarButton? _activeButton;

    /// <summary>
    /// 初始化 <see cref="MenuBar"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public MenuBar()
    {
        ClipToBounds = true;

        _barPanel = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = ItemSpacing,
        };
        AddVisualChild(_barPanel);

        _popupItemsPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
        };

        _popupContainer = new()
        {
            Padding = new(4),
            MinWidth = 170,
            Child = _popupItemsPanel,
        };
        _popupContainer.SetValue(Border.BackgroundProperty, Color.FromUInt32(0xFF2C2C2C), BindingPriority.Template);
        _popupContainer.SetValue(Border.BorderBrushProperty, Color.FromUInt32(0xFF484848), BindingPriority.Template);
        _popupContainer.SetValue(Border.BorderThicknessProperty, 1.0, BindingPriority.Template);
        _popupContainer.SetValue(Border.CornerRadiusProperty, new CornerRadius(8), BindingPriority.Template);
        Style.SetStyleClass(_popupContainer, "flyout");

        _popup = new()
        {
            Child = _popupContainer,
            PlacementMode = PlacementMode.Bottom,
            VerticalOffset = 2,
            IsLightDismissEnabled = true,
        };
        _popup.Closed += OnPopupClosed;

        _items = new(this);
    }

    /// <summary>
    /// 获取顶级菜单项集合（支持 <see cref="MenuBarItem"/> 以及附加了 <see cref="SubItemsProperty"/> 或 <see cref="ContextMenu.MenuProperty"/> 的 <see cref="MenuItem"/>）。
    /// </summary>
    public IList<MenuItem> Items => _items;

    /// <summary>
    /// 获取或设置菜单栏的背景颜色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置顶级菜单按钮悬停或展开时的背景颜色。
    /// </summary>
    public Color HoverBackground
    {
        get => GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单栏按钮文本的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单栏底部分隔线的边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 读取指定 <see cref="MenuItem"/> 附加的子菜单项集合。
    /// </summary>
    public static IList<MenuItem>? GetSubItems(ShimakazeObject element) => element.GetValue(SubItemsProperty);

    /// <summary>
    /// 为指定 <see cref="MenuItem"/> 设置子菜单项集合。
    /// </summary>
    public static void SetSubItems(ShimakazeObject element, IList<MenuItem>? value) => element.SetValue(SubItemsProperty, value);

    /// <summary>
    /// 关闭当前处于打开状态的下拉子菜单弹出层。
    /// </summary>
    public void CloseMenu() => _popup.IsOpen = false;

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ForegroundProperty)
            || ReferenceEquals(change.Property, HoverBackgroundProperty))
        {
            foreach (var child in _barPanel.Children)
            {
                if (child is MenuBarButton button)
                    button.SyncAppearance();
            }
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double borderBottom = BorderBrush is not null ? 1 : 0;
        double innerAvailW = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - (BarPaddingX * 2));
        double innerAvailH = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - (BarPaddingY * 2) - borderBottom);

        _barPanel.Measure(new(innerAvailW, innerAvailH));
        double desiredW = _barPanel.DesiredSize.Width + (BarPaddingX * 2);
        double desiredH = Math.Max(32, _barPanel.DesiredSize.Height + (BarPaddingY * 2)) + borderBottom;
        return new(desiredW, desiredH);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double borderBottom = BorderBrush is not null ? 1 : 0;
        double innerH = Math.Max(0, finalSize.Height - (BarPaddingY * 2) - borderBottom);
        _barPanel.Arrange(new(
            BarPaddingX,
            BarPaddingY,
            Math.Max(0, finalSize.Width - (BarPaddingX * 2)),
            innerH));
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        context.FillRectangle(rect, Background);

        if (BorderBrush is { } borderColor && rect.Height >= 1)
            context.FillRectangle(new(0, rect.Height - 1, rect.Width, 1), borderColor);
    }

    private void OnTopItemAdded(MenuItem item, int index)
    {
        MenuBarButton button = new(this, item);
        _barPanel.Children.Insert(index, button);
        InvalidateMeasure();
    }

    private void OnTopItemRemoved(int index)
    {
        if (index >= 0 && index < _barPanel.Children.Count)
        {
            if (ReferenceEquals(_barPanel.Children[index], _activeButton))
                CloseMenu();

            _barPanel.Children.RemoveAt(index);
        }

        InvalidateMeasure();
    }

    private void OnTopItemsCleared()
    {
        CloseMenu();
        _barPanel.Children.Clear();
        InvalidateMeasure();
    }

    private void OnButtonClicked(MenuBarButton button)
    {
        if (ReferenceEquals(_activeButton, button) && _popup.IsOpen)
        {
            CloseMenu();
            return;
        }

        OpenForButton(button);
    }

    private void OnButtonHovered(MenuBarButton button)
    {
        if (_popup.IsOpen && !ReferenceEquals(_activeButton, button))
            OpenForButton(button);
    }

    private void OpenForButton(MenuBarButton button, bool focusFirstItem = false)
    {
        var subItems = ResolveSubItems(button.SourceItem);
        if (subItems is null || subItems.Count is 0)
        {
            CloseMenu();
            return;
        }

        DetachPopupItems();

        var previousActive = _activeButton;
        _activeButton = button;
        previousActive?.InvalidateVisual();
        button.InvalidateVisual();

        foreach (var child in subItems)
        {
            child.InvokedCallback = CloseMenu;
            child.EscapeCallback = CloseMenuAndFocusActiveButton;
            _popupItemsPanel.Children.Add(child);
        }

        _popup.PlacementTarget = button;
        _popup.PlacementMode = PlacementMode.Bottom;

        if (_popup.IsOpen)
        {
            _popup.IsOpen = false;
            _activeButton = button;
            foreach (var child in subItems)
            {
                child.InvokedCallback = CloseMenu;
                child.EscapeCallback = CloseMenuAndFocusActiveButton;
                _popupItemsPanel.Children.Add(child);
            }
        }

        _popup.IsOpen = true;
        if (!_popup.IsOpen)
        {
            DetachPopupItems();
            _activeButton = null;
            button.InvalidateVisual();
            return;
        }

        if (focusFirstItem)
        {
            foreach (var child in _popupItemsPanel.Children)
            {
                if (child is MenuItem menuItem
                    && !menuItem.IsSeparator
                    && menuItem.IsVisible
                    && menuItem.IsEnabled
                    && menuItem.Focusable)
                {
                    _ = menuItem.Focus();
                    break;
                }
            }
        }
    }

    private void CloseMenuAndFocusActiveButton()
    {
        var button = _activeButton;
        CloseMenu();
        _ = button?.Focus();
    }

    private void MoveButtonFocus(MenuBarButton current, int delta)
    {
        int count = _barPanel.Children.Count;
        if (count <= 1)
            return;

        int index = _barPanel.Children.IndexOf(current);
        if (index < 0)
            return;

        bool wasOpen = _popup.IsOpen;
        for (int visited = 1; visited <= count; visited++)
        {
            int nextIndex = (index + (visited * delta) + count) % count;
            if (_barPanel.Children[nextIndex] is MenuBarButton candidate
                && candidate.IsVisible
                && candidate.IsEnabled
                && candidate.SourceItem.IsEnabled
                && candidate.Focusable)
            {
                _ = candidate.Focus();
                if (wasOpen)
                    OpenForButton(candidate, focusFirstItem: true);

                return;
            }
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        DetachPopupItems();
        var previous = _activeButton;
        _activeButton = null;
        previous?.InvalidateVisual();
    }

    private void DetachPopupItems()
    {
        foreach (var child in _popupItemsPanel.Children)
        {
            if (child is MenuItem menuItem)
            {
                menuItem.InvokedCallback = null;
                menuItem.EscapeCallback = null;
            }
        }

        _popupItemsPanel.Children.Clear();
    }

    private static IList<MenuItem>? ResolveSubItems(MenuItem item)
    {
        if (item is MenuBarItem barItem && barItem.Items.Count > 0)
            return barItem.Items;

        var attached = GetSubItems(item);
        if (attached is { Count: > 0 })
            return attached;

        var contextMenu = ContextMenu.GetMenu(item);
        return contextMenu is { Items.Count: > 0 } ? contextMenu.Items : null;
    }

    private sealed class MenuBarItemCollection(MenuBar owner) : Collection<MenuItem>
    {
        protected override void InsertItem(int index, MenuItem item)
        {
            base.InsertItem(index, item);
            owner.OnTopItemAdded(item, index);
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            owner.OnTopItemRemoved(index);
        }

        protected override void SetItem(int index, MenuItem item)
        {
            base.SetItem(index, item);
            owner.OnTopItemRemoved(index);
            owner.OnTopItemAdded(item, index);
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            owner.OnTopItemsCleared();
        }
    }

    private sealed class MenuBarButton : UIElement
    {
        private static readonly Thickness ButtonPadding = new(10, 5);
        private static readonly CornerRadius ButtonRadius = new(5);

        private readonly MenuBar _owner;
        private readonly TextBlock _textBlock;
        private bool _isPressed;

        public MenuBarButton(MenuBar owner, MenuItem sourceItem)
        {
            _owner = owner;
            SourceItem = sourceItem;
            Focusable = true;
            ClipToBounds = true;
            SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);

            _textBlock = new()
            {
                Text = sourceItem.Header,
                FontSize = sourceItem.FontSize,
                Foreground = owner.Foreground,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
            };
            AddVisualChild(_textBlock);
        }

        public MenuItem SourceItem { get; }

        public void SyncAppearance()
        {
            _textBlock.Text = SourceItem.Header;
            _textBlock.FontSize = SourceItem.FontSize;
            _textBlock.Foreground = SourceItem.IsEnabled
                ? _owner.Foreground
                : Color.FromArgb(110, _owner.Foreground.R, _owner.Foreground.G, _owner.Foreground.B);
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _textBlock.Text = SourceItem.Header;
            _textBlock.Measure(availableSize.Deflate(ButtonPadding));
            return _textBlock.DesiredSize.Inflate(ButtonPadding);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var inner = new Rect(finalSize).Deflate(ButtonPadding);
            double textH = Math.Min(_textBlock.DesiredSize.Height, inner.Height);
            double textY = inner.Y + Math.Max(0, (inner.Height - textH) * 0.5);
            _textBlock.Arrange(new(inner.X, textY, inner.Width, textH));
            return finalSize;
        }

        protected override void OnRender(DrawingContext context)
        {
            bool isActive = ReferenceEquals(_owner._activeButton, this) && _owner._popup.IsOpen;
            if (SourceItem.IsEnabled && (isActive || _isPressed || IsPointerOver))
                context.FillRoundedRectangle(new(Bounds.Size), ButtonRadius, _owner.HoverBackground);
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            InvalidateVisual();
            if (SourceItem.IsEnabled)
                _owner.OnButtonHovered(this);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            InvalidateVisual();
        }

        protected override void OnPointerPressed(PointerButtonEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.Button is not MouseButton.Left || !SourceItem.IsEnabled)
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

            if (SourceItem.IsEnabled && new Rect(Bounds.Size).Contains(e.LocalPosition))
                _owner.OnButtonClicked(this);

            e.Handled = true;
        }

        protected override void OnRenderOverlay(DrawingContext context)
            => DrawFocusVisual(context, new(Bounds.Size), ButtonRadius);

        protected override void OnKeyDown(UiKeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!SourceItem.IsEnabled)
                return;

            switch (e.Key)
            {
                case Key.Space:
                case Key.Enter:
                case Key.KeypadEnter:
                case Key.Down:
                    _owner.OpenForButton(this, focusFirstItem: true);
                    e.Handled = true;
                    break;

                case Key.Left:
                    _owner.MoveButtonFocus(this, -1);
                    e.Handled = true;
                    break;

                case Key.Right:
                    _owner.MoveButtonFocus(this, 1);
                    e.Handled = true;
                    break;

                case Key.Escape:
                    if (_owner._popup.IsOpen)
                    {
                        _owner.CloseMenu();
                        e.Handled = true;
                    }

                    break;
            }
        }
    }
}