using System;
using System.Collections.ObjectModel;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示右键触发或手动弹出的上下文菜单控件，内部以 <see cref="Popup"/> 承载一组 <see cref="MenuItem"/> 与分隔线。
/// </summary>
public class ContextMenu : ShimakazeObject
{
    /// <summary>
    /// 标识附加到任意元素上的右键上下文菜单属性。
    /// </summary>
    public static readonly AttachedProperty<ContextMenu?> MenuProperty =
        FoundationProperty.RegisterAttached<ContextMenu, ContextMenu?>(
            "Menu",
            null);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<ContextMenu, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF2C2C2C));

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<ContextMenu, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<ContextMenu, CornerRadius>(
            nameof(CornerRadius),
            new(8));

    /// <summary>
    /// 标识 <see cref="MinWidth"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinWidthProperty =
        FoundationProperty.Register<ContextMenu, double>(
            nameof(MinWidth),
            160,
            coerce: static (_, value) => Math.Max(0, value));

    private readonly Border _container;
    private readonly StackPanel _itemsPanel;
    private readonly Popup _popup;

    /// <summary>
    /// 初始化 <see cref="ContextMenu"/> 类的新实例。
    /// </summary>
    public ContextMenu()
    {
        _itemsPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
        };

        _container = new()
        {
            Padding = new(4),
            MinWidth = MinWidth,
            Child = _itemsPanel,
        };
        _container.SetValue(Border.BackgroundProperty, Background, BindingPriority.Template);
        _container.SetValue(Border.BorderBrushProperty, BorderBrush, BindingPriority.Template);
        _container.SetValue(Border.BorderThicknessProperty, 1.0, BindingPriority.Template);
        _container.SetValue(Border.CornerRadiusProperty, CornerRadius, BindingPriority.Template);
        Style.SetStyleClass(_container, "flyout");

        _popup = new()
        {
            Child = _container,
            PlacementMode = PlacementMode.Bottom,
            IsLightDismissEnabled = true,
        };

        _popup.Opened += (_, _) => Opened?.Invoke(this, EventArgs.Empty);
        _popup.Closed += (_, _) => Closed?.Invoke(this, EventArgs.Empty);

        Items = [with(this)];
    }

    /// <summary>
    /// 在上下文菜单打开后发生。
    /// </summary>
    public event EventHandler? Opened;

    /// <summary>
    /// 在上下文菜单关闭后发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 获取菜单包含的 <see cref="MenuItem"/> 集合。
    /// </summary>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// 获取一个值，指示上下文菜单当前是否处于打开状态。
    /// </summary>
    public bool IsOpen => _popup.IsOpen;

    /// <summary>
    /// 获取或设置菜单面板的背景颜色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单面板的边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单面板的圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单面板的最小逻辑宽度。
    /// </summary>
    public double MinWidth
    {
        get => GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <summary>
    /// 读取指定元素附加的 <see cref="ContextMenu"/>。
    /// </summary>
    public static ContextMenu? GetMenu(ShimakazeObject element) => element.GetValue(MenuProperty);

    /// <summary>
    /// 为指定元素附加一个 <see cref="ContextMenu"/>。
    /// </summary>
    public static void SetMenu(ShimakazeObject element, ContextMenu? value) => element.SetValue(MenuProperty, value);

    /// <summary>
    /// 在指定目标元素关联的窗口中打开上下文菜单。
    /// </summary>
    /// <param name="target">触发菜单的目标视觉元素。</param>
    /// <param name="windowPosition">可选的窗口坐标系弹出点；为 <see langword="null"/> 时紧贴目标元素下方弹出。</param>
    public void Open(Visual target, Point? windowPosition = null)
    {
        if (Items.Count is 0)
            return;

        _popup.PlacementTarget = target;
        _popup.PlacementRect = windowPosition is { } pos ? new Rect(pos, Size.Empty) : null;
        _popup.PlacementMode = PlacementMode.Bottom;
        _popup.IsOpen = true;
        if (_popup.IsOpen)
        {
            foreach (var child in _itemsPanel.Children)
            {
                if (child is MenuItem item
                    && !item.IsSeparator
                    && item.IsVisible
                    && item.IsEnabled
                    && item.Focusable)
                {
                    _ = item.Focus();
                    break;
                }
            }
        }
    }

    /// <summary>
    /// 关闭当前打开的上下文菜单。
    /// </summary>
    public void Close() => _popup.IsOpen = false;

    internal static bool TryOpenForElement(UIElement target, Point windowPosition)
    {
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            var menu = GetMenu(current);
            if (menu is not null)
            {
                menu.Open(current, windowPosition);
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, BackgroundProperty))
            _container.SetValue(Border.BackgroundProperty, Background, BindingPriority.Template);
        else if (ReferenceEquals(change.Property, BorderBrushProperty))
            _container.SetValue(Border.BorderBrushProperty, BorderBrush, BindingPriority.Template);
        else if (ReferenceEquals(change.Property, CornerRadiusProperty))
            _container.SetValue(Border.CornerRadiusProperty, CornerRadius, BindingPriority.Template);
        else if (ReferenceEquals(change.Property, MinWidthProperty))
            _container.MinWidth = MinWidth;
    }

    private void OnItemAdded(MenuItem item)
    {
        item.InvokedCallback = Close;
        _itemsPanel.Children.Add(item);
    }

    private void OnItemRemoved(MenuItem item)
    {
        item.InvokedCallback = null;
        _itemsPanel.Children.Remove(item);
    }

    private void OnItemsCleared()
    {
        foreach (var child in _itemsPanel.Children)
        {
            if (child is MenuItem item)
                item.InvokedCallback = null;
        }

        _itemsPanel.Children.Clear();
    }

    /// <summary>
    /// 表示 <see cref="ContextMenu"/> 的菜单项集合，在增删项时自动同步底层视觉树。
    /// </summary>
    public sealed class MenuItemCollection : Collection<MenuItem>
    {
        private readonly ContextMenu _owner;

        internal MenuItemCollection(ContextMenu owner) => _owner = owner;

        /// <inheritdoc />
        protected override void InsertItem(int index, MenuItem item)
        {
            base.InsertItem(index, item);
            _owner.OnItemAdded(item);
        }

        /// <inheritdoc />
        protected override void RemoveItem(int index)
        {
            var removed = this[index];
            base.RemoveItem(index);
            _owner.OnItemRemoved(removed);
        }

        /// <inheritdoc />
        protected override void SetItem(int index, MenuItem item)
        {
            var previous = this[index];
            base.SetItem(index, item);
            _owner.OnItemRemoved(previous);
            _owner.OnItemAdded(item);
        }

        /// <inheritdoc />
        protected override void ClearItems()
        {
            base.ClearItems();
            _owner.OnItemsCleared();
        }
    }
}