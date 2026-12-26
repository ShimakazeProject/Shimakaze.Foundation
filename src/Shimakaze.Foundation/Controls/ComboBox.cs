using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 为 <see cref="ComboBox.SelectionChanged"/> 事件提供旧/新选中项与索引数据。
/// </summary>
/// <param name="oldIndex">变更前的选中索引（未选中为 -1）。</param>
/// <param name="newIndex">变更后的选中索引（未选中为 -1）。</param>
/// <param name="oldItem">变更前的选中项。</param>
/// <param name="newItem">变更后的选中项。</param>
public sealed class ComboBoxSelectionChangedEventArgs(
    int oldIndex,
    int newIndex,
    object? oldItem,
    object? newItem) : EventArgs
{
    /// <summary>
    /// 获取变更前的选中索引（未选中时为 -1）。
    /// </summary>
    public int OldIndex { get; } = oldIndex;

    /// <summary>
    /// 获取变更后的选中索引（未选中时为 -1）。
    /// </summary>
    public int NewIndex { get; } = newIndex;

    /// <summary>
    /// 获取变更前的选中项。
    /// </summary>
    public object? OldItem { get; } = oldItem;

    /// <summary>
    /// 获取变更后的选中项。
    /// </summary>
    public object? NewItem { get; } = newItem;
}

/// <summary>
/// 表示下拉选择框控件，由选择按钮与依托 <see cref="Popup"/> 弹出的可滚动选项列表组成，
/// 支持 <see cref="ItemsSource"/>、<see cref="SelectedIndex"/> 与 <see cref="SelectedItem"/> 的双向数据绑定。
/// </summary>
public class ComboBox : UIElement
{
    private const double ChevronAreaWidth = 24;

    /// <summary>
    /// 标识 <see cref="ItemsSource"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        FoundationProperty.Register<ComboBox, IEnumerable?>(
            nameof(ItemsSource),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedIndex"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<int> SelectedIndexProperty =
        FoundationProperty.Register<ComboBox, int>(
            nameof(SelectedIndex),
            -1,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedItem"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<object?> SelectedItemProperty =
        FoundationProperty.Register<ComboBox, object?>(
            nameof(SelectedItem),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsDropDownOpen"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        FoundationProperty.Register<ComboBox, bool>(
            nameof(IsDropDownOpen),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="PlaceholderText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> PlaceholderTextProperty =
        FoundationProperty.Register<ComboBox, string>(
            nameof(PlaceholderText),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="MaxDropDownHeight"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaxDropDownHeightProperty =
        FoundationProperty.Register<ComboBox, double>(
            nameof(MaxDropDownHeight),
            240,
            coerce: static (_, value) => Math.Max(40, value));

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<ComboBox, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FocusedBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> FocusedBorderBrushProperty =
        FoundationProperty.Register<ComboBox, Color?>(
            nameof(FocusedBorderBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ItemHoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ItemHoverBackgroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(ItemHoverBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ItemSelectedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ItemSelectedBackgroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(ItemSelectedBackground),
            Color.FromUInt32(0xFF404040),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="AccentBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> AccentBrushProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(AccentBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<ComboBox, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="PlaceholderForeground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> PlaceholderForegroundProperty =
        FoundationProperty.Register<ComboBox, Color>(
            nameof(PlaceholderForeground),
            Color.FromUInt32(0xFFA0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<ComboBox, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<ComboBox, CornerRadius>(
            nameof(CornerRadius),
            new(6),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<ComboBox, Thickness>(
            nameof(Padding),
            new(12, 8),
            PropertyMetadataOptions.AffectsMeasure);

    private readonly List<object?> _items = [];
    private readonly TextBlock _displayText;
    private readonly StackPanel _dropDownPanel;
    private readonly ScrollViewer _dropDownScrollViewer;
    private readonly Border _dropDownBorder;
    private readonly Popup _popup;
    private INotifyCollectionChanged? _subscribedCollection;
    private bool _isSyncingSelection;
    private bool _isPressed;

    /// <summary>
    /// 初始化 <see cref="ComboBox"/> 类的新实例。
    /// </summary>
    public ComboBox()
    {
        Focusable = true;
        ClipToBounds = true;
        MinWidth = 140;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);

        _displayText = new()
        {
            FontSize = FontSize,
            Foreground = PlaceholderForeground,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AddVisualChild(_displayText);

        _dropDownPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 2,
        };

        _dropDownScrollViewer = new()
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = MaxDropDownHeight,
            Content = _dropDownPanel,
        };

        _dropDownBorder = new()
        {
            Padding = new(4),
            Child = _dropDownScrollViewer,
        };
        _dropDownBorder.SetValue(Border.BackgroundProperty, Color.FromUInt32(0xFF2C2C2C), BindingPriority.Template);
        _dropDownBorder.SetValue(Border.BorderBrushProperty, Color.FromUInt32(0xFF484848), BindingPriority.Template);
        _dropDownBorder.SetValue(Border.BorderThicknessProperty, 1.0, BindingPriority.Template);
        _dropDownBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(8), BindingPriority.Template);
        Style.SetStyleClass(_dropDownBorder, "flyout");

        _popup = new()
        {
            PlacementTarget = this,
            PlacementMode = PlacementMode.Bottom,
            VerticalOffset = 4,
            IsLightDismissEnabled = true,
            Child = _dropDownBorder,
        };
        _popup.Closed += OnPopupClosed;

        UpdateDisplayText();
    }

    /// <summary>
    /// 在选中项或选中索引发生变更时发生。
    /// </summary>
    public event EventHandler<ComboBoxSelectionChangedEventArgs>? SelectionChanged;

    /// <summary>
    /// 获取或设置下拉列表的数据源集合。
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// 获取或设置当前选中项的从零开始的索引（未选中时为 -1）。
    /// </summary>
    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>
    /// 获取或设置当前选中的项对象。
    /// </summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示下拉列表弹出层当前是否已展开。
    /// </summary>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>
    /// 获取或设置未选中任何项时显示的占位提示文本。
    /// </summary>
    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>
    /// 获取或设置下拉弹出列表的最大逻辑高度。
    /// </summary>
    public double MaxDropDownHeight
    {
        get => GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    /// <summary>
    /// 获取或设置默认状态下的背景颜色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停时的背景颜色。
    /// </summary>
    public Color HoverBackground
    {
        get => GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置边框描边颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置下拉框展开或聚焦时的边框描边颜色。
    /// </summary>
    public Color? FocusedBorderBrush
    {
        get => GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置下拉选项悬停时的背景颜色。
    /// </summary>
    public Color ItemHoverBackground
    {
        get => GetValue(ItemHoverBackgroundProperty);
        set => SetValue(ItemHoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置下拉选项选中时的背景颜色。
    /// </summary>
    public Color ItemSelectedBackground
    {
        get => GetValue(ItemSelectedBackgroundProperty);
        set => SetValue(ItemSelectedBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置下拉选中项左侧激活指示条的强调色。
    /// </summary>
    public Color AccentBrush
    {
        get => GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置边框线宽。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置选中文本的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置占位文本的前景色。
    /// </summary>
    public Color PlaceholderForeground
    {
        get => GetValue(PlaceholderForegroundProperty);
        set => SetValue(PlaceholderForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置将项对象格式化为显示文本的委托（默认调用 <see cref="object.ToString"/>）。
    /// </summary>
    public Func<object?, string>? ItemFormatter
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            UpdateDisplayText();
            if (IsDropDownOpen)
                RebuildDropDownItems();
        }
    }

    private Thickness TotalInset
    {
        get
        {
            var padding = Padding;
            double thickness = BorderThickness;
            return new(
                padding.Left + thickness,
                padding.Top + thickness,
                padding.Right + thickness,
                padding.Bottom + thickness);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ItemsSourceProperty))
        {
            AttachItemsSource(ItemsSource);
        }
        else if (ReferenceEquals(change.Property, SelectedIndexProperty))
        {
            if (!_isSyncingSelection)
                SyncFromSelectedIndex((int)(change.OldValue ?? -1), SelectedIndex);
        }
        else if (ReferenceEquals(change.Property, SelectedItemProperty))
        {
            if (!_isSyncingSelection)
                SyncFromSelectedItem(change.OldValue, SelectedItem);
        }
        else if (ReferenceEquals(change.Property, IsDropDownOpenProperty))
        {
            if (IsDropDownOpen)
                OpenDropDown();
            else
                _popup.IsOpen = false;
        }
        else if (ReferenceEquals(change.Property, PlaceholderTextProperty)
            || ReferenceEquals(change.Property, ForegroundProperty)
            || ReferenceEquals(change.Property, PlaceholderForegroundProperty))
        {
            UpdateDisplayText();
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty))
        {
            _displayText.FontSize = FontSize;
        }
        else if (ReferenceEquals(change.Property, MaxDropDownHeightProperty))
        {
            _dropDownScrollViewer.MaxHeight = MaxDropDownHeight;
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled)
        {
            _isPressed = false;
            ReleasePointerCapture();
            IsDropDownOpen = false;
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var inset = TotalInset;
        var inner = availableSize.Deflate(inset);
        double textAvailableWidth = Math.Max(0, inner.Width - ChevronAreaWidth);
        _displayText.Measure(new(textAvailableWidth, inner.Height));

        double desiredWidth = _displayText.DesiredSize.Width + ChevronAreaWidth;
        double desiredHeight = Math.Max(_displayText.DesiredSize.Height, FontSize * 1.3);
        return new Size(desiredWidth, desiredHeight).Inflate(inset);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var inner = new Rect(finalSize).Deflate(TotalInset);
        double textWidth = Math.Max(0, inner.Width - ChevronAreaWidth);
        double textHeight = Math.Min(_displayText.DesiredSize.Height, inner.Height);
        double textY = inner.Y + Math.Max(0, (inner.Height - textHeight) * 0.5);
        _displayText.Arrange(new(inner.X, textY, textWidth, textHeight));
        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushChildClip(DrawingContext context)
        => context.PushInsetRoundedClip(Bounds.Size, CornerRadius, BorderThickness);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        var background = IsPointerOver || IsDropDownOpen ? HoverBackground : Background;
        context.FillRoundedRectangle(rect, CornerRadius, background);

        if (BorderBrush is { } borderBrush && BorderThickness > 0)
        {
            var effectiveBorder = (IsDropDownOpen || IsFocused) && FocusedBorderBrush is { } focusedBorder
                ? focusedBorder
                : borderBrush;
            context.DrawRoundedRectangle(rect, CornerRadius, effectiveBorder, BorderThickness);
        }

        // 在右侧绘制下拉指示箭头
        SolidColorBrush chevronBrush = new(Foreground);
        double cx = Bounds.Width - Padding.Right - BorderThickness - (ChevronAreaWidth * 0.35);
        double cy = Bounds.Height * 0.5;
        double halfW = 4.0;
        double halfH = 2.2;
        if (IsDropDownOpen)
        {
            context.DrawLine(new(cx - halfW, cy + halfH), new(cx, cy - halfH), chevronBrush, 1.5);
            context.DrawLine(new(cx, cy - halfH), new(cx + halfW, cy + halfH), chevronBrush, 1.5);
        }
        else
        {
            context.DrawLine(new(cx - halfW, cy - halfH), new(cx, cy + halfH), chevronBrush, 1.5);
            context.DrawLine(new(cx, cy + halfH), new(cx + halfW, cy - halfH), chevronBrush, 1.5);
        }
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        _isPressed = true;
        CapturePointer();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || !_isPressed)
            return;

        _isPressed = false;
        ReleasePointerCapture();

        if (new Rect(Bounds.Size).Contains(e.LocalPosition) && IsEnabled)
            IsDropDownOpen = !IsDropDownOpen;

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
        => DrawFocusVisual(context, new(Bounds.Size), CornerRadius);

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled)
            return;

        switch (e.Key)
        {
            case Key.Space:
            case Key.Enter:
            case Key.KeypadEnter:
            case Key.F4:
                IsDropDownOpen = !IsDropDownOpen;
                e.Handled = true;
                break;

            case Key.Escape:
                if (IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }

                break;

            case Key.Down:
                if ((e.Modifiers & KeyModifiers.Alt) is not 0)
                {
                    IsDropDownOpen = !IsDropDownOpen;
                }
                else if (_items.Count > 0)
                {
                    int next = SelectedIndex < 0 ? 0 : Math.Min(_items.Count - 1, SelectedIndex + 1);
                    SetBindingValue(SelectedIndexProperty, next, BindingPriority.LocalValue);
                }

                e.Handled = true;
                break;

            case Key.Right:
                if (_items.Count > 0)
                {
                    int next = SelectedIndex < 0 ? 0 : Math.Min(_items.Count - 1, SelectedIndex + 1);
                    SetBindingValue(SelectedIndexProperty, next, BindingPriority.LocalValue);
                }

                e.Handled = true;
                break;

            case Key.Up:
            case Key.Left:
                if (_items.Count > 0)
                {
                    int prev = SelectedIndex < 0 ? _items.Count - 1 : Math.Max(0, SelectedIndex - 1);
                    SetBindingValue(SelectedIndexProperty, prev, BindingPriority.LocalValue);
                }

                e.Handled = true;
                break;

            case Key.Home:
                if (_items.Count > 0)
                    SetBindingValue(SelectedIndexProperty, 0, BindingPriority.LocalValue);

                e.Handled = true;
                break;

            case Key.End:
                if (_items.Count > 0)
                    SetBindingValue(SelectedIndexProperty, _items.Count - 1, BindingPriority.LocalValue);

                e.Handled = true;
                break;
        }
    }

    private void AttachItemsSource(IEnumerable? source)
    {
        _subscribedCollection?.CollectionChanged -= OnSourceCollectionChanged;
        _subscribedCollection = null;

        if (source is INotifyCollectionChanged observable)
        {
            _subscribedCollection = observable;
            _subscribedCollection.CollectionChanged += OnSourceCollectionChanged;
        }

        ReloadItems();
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => ReloadItems();

    private void ReloadItems()
    {
        _items.Clear();
        if (ItemsSource is not null)
        {
            foreach (object? item in ItemsSource)
                _items.Add(item);
        }

        int currentIndex = SelectedIndex;
        object? currentItem = SelectedItem;
        if (currentIndex >= 0
            && currentIndex < _items.Count)
        {
            if (!EqualityComparer<object?>.Default.Equals(_items[currentIndex], currentItem))
                SyncFromSelectedIndex(currentIndex, currentIndex);
        }
        else if (currentItem is not null)
        {
            int found = IndexOfItem(currentItem);
            if (found >= 0)
                SyncFromSelectedIndex(currentIndex, found);
            else
                SyncFromSelectedIndex(currentIndex, -1);
        }
        else if (currentIndex is not -1)
        {
            SyncFromSelectedIndex(currentIndex, -1);
        }

        UpdateDisplayText();
        if (IsDropDownOpen)
            RebuildDropDownItems();
    }

    private void SyncFromSelectedIndex(int oldIndex, int requestedIndex)
    {
        int clampedIndex = requestedIndex >= 0 && requestedIndex < _items.Count ? requestedIndex : -1;
        object? oldItem = SelectedItem;
        object? newItem = clampedIndex >= 0 ? _items[clampedIndex] : null;

        _isSyncingSelection = true;
        try
        {
            if (SelectedIndex != clampedIndex)
                SetBindingValue(SelectedIndexProperty, clampedIndex, BindingPriority.LocalValue);

            if (!EqualityComparer<object?>.Default.Equals(SelectedItem, newItem))
                SetBindingValue(SelectedItemProperty, newItem, BindingPriority.LocalValue);
        }
        finally
        {
            _isSyncingSelection = false;
        }

        UpdateDisplayText();
        if (oldIndex != clampedIndex
            || !EqualityComparer<object?>.Default.Equals(oldItem, newItem))
        {
            SelectionChanged?.Invoke(this, new(oldIndex, clampedIndex, oldItem, newItem));
        }
    }

    private void SyncFromSelectedItem(object? oldItem, object? newItem)
    {
        int oldIndex = SelectedIndex;
        int newIndex = newItem is not null ? IndexOfItem(newItem) : -1;
        object? resolvedItem = newIndex >= 0 ? _items[newIndex] : null;

        _isSyncingSelection = true;
        try
        {
            if (SelectedIndex != newIndex)
                SetBindingValue(SelectedIndexProperty, newIndex, BindingPriority.LocalValue);

            if (!EqualityComparer<object?>.Default.Equals(SelectedItem, resolvedItem))
                SetBindingValue(SelectedItemProperty, resolvedItem, BindingPriority.LocalValue);
        }
        finally
        {
            _isSyncingSelection = false;
        }

        UpdateDisplayText();
        if (oldIndex != newIndex
            || !EqualityComparer<object?>.Default.Equals(oldItem, resolvedItem))
        {
            SelectionChanged?.Invoke(this, new(oldIndex, newIndex, oldItem, resolvedItem));
        }
    }

    private int IndexOfItem(object? item)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (EqualityComparer<object?>.Default.Equals(_items[i], item))
                return i;
        }

        return -1;
    }

    private string FormatItem(object? item)
        => ItemFormatter is not null
            ? ItemFormatter(item)
            : item?.ToString() ?? string.Empty;

    private void UpdateDisplayText()
    {
        if (SelectedIndex >= 0
            && SelectedIndex < _items.Count)
        {
            _displayText.Text = FormatItem(_items[SelectedIndex]);
            _displayText.Foreground = Foreground;
        }
        else
        {
            _displayText.Text = PlaceholderText;
            _displayText.Foreground = PlaceholderForeground;
        }
    }

    private void OpenDropDown()
    {
        if (_items.Count is 0)
        {
            IsDropDownOpen = false;
            return;
        }

        _dropDownBorder.MinWidth = Math.Max(MinWidth, Bounds.Width);
        RebuildDropDownItems();
        _popup.IsOpen = true;
        if (!_popup.IsOpen)
        {
            IsDropDownOpen = false;
            return;
        }

        int focusIndex = SelectedIndex >= 0 && SelectedIndex < _dropDownPanel.Children.Count
            ? SelectedIndex
            : 0;
        if (focusIndex < _dropDownPanel.Children.Count)
            _ = _dropDownPanel.Children[focusIndex].Focus();
    }

    private void RebuildDropDownItems()
    {
        _dropDownPanel.Children.Clear();
        int selectedIndex = SelectedIndex;

        for (int i = 0; i < _items.Count; i++)
        {
            int itemIndex = i;
            string text = FormatItem(_items[i]);
            ComboBoxItem row = new(
                this,
                itemIndex,
                text,
                FontSize,
                Foreground,
                ItemHoverBackground,
                ItemSelectedBackground,
                AccentBrush,
                isSelected: itemIndex == selectedIndex,
                onSelect: () => SelectItemFromDropDown(itemIndex));
            _dropDownPanel.Children.Add(row);
        }
    }

    private void SelectItemFromDropDown(int index)
    {
        SetBindingValue(SelectedIndexProperty, index, BindingPriority.LocalValue);
        IsDropDownOpen = false;
        _ = Focus();
    }

    private void MoveDropDownFocus(int currentIndex, int delta)
    {
        int count = _dropDownPanel.Children.Count;
        if (count is 0)
            return;

        int nextIndex = Math.Clamp(currentIndex + delta, 0, count - 1);
        _ = _dropDownPanel.Children[nextIndex].Focus();
    }

    private void CloseDropDownAndFocus()
    {
        IsDropDownOpen = false;
        _ = Focus();
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (IsDropDownOpen)
            IsDropDownOpen = false;
    }

    private sealed class ComboBoxItem : UIElement
    {
        private const double IndicatorWidth = 3;
        private const double IndicatorHeight = 16;

        private static readonly Thickness ItemPadding = new(12, 7, 10, 7);
        private static readonly CornerRadius ItemCornerRadius = new(5);

        private readonly ComboBox _owner;
        private readonly int _index;
        private readonly TextBlock _textBlock;
        private readonly Color _hoverBackground;
        private readonly Color _selectedBackground;
        private readonly Color _accentBrush;
        private readonly bool _isSelected;
        private readonly Action _onSelect;
        private bool _isPressed;

        public ComboBoxItem(
            ComboBox owner,
            int index,
            string text,
            double fontSize,
            Color foreground,
            Color hoverBackground,
            Color selectedBackground,
            Color accentBrush,
            bool isSelected,
            Action onSelect)
        {
            Focusable = true;
            ClipToBounds = true;
            SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
            _owner = owner;
            _index = index;
            _hoverBackground = hoverBackground;
            _selectedBackground = selectedBackground;
            _accentBrush = accentBrush;
            _isSelected = isSelected;
            _onSelect = onSelect;
            _textBlock = new()
            {
                Text = text,
                FontSize = fontSize,
                Foreground = foreground,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
            };
            AddVisualChild(_textBlock);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _textBlock.Measure(availableSize.Deflate(ItemPadding));
            return _textBlock.DesiredSize.Inflate(ItemPadding);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var inner = new Rect(finalSize).Deflate(ItemPadding);
            double textH = Math.Min(_textBlock.DesiredSize.Height, inner.Height);
            double textY = inner.Y + Math.Max(0, (inner.Height - textH) * 0.5);
            _textBlock.Arrange(new(inner.X, textY, inner.Width, textH));
            return finalSize;
        }

        protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
            => context.PushRoundedClip(new(Bounds.Size), ItemCornerRadius);

        protected override void OnRender(DrawingContext context)
        {
            Rect rect = new(Bounds.Size);
            if (_isSelected)
            {
                context.FillRoundedRectangle(rect, ItemCornerRadius, _selectedBackground);
                double indicatorH = Math.Min(IndicatorHeight, Math.Max(4, rect.Height - 8));
                double indicatorY = (rect.Height - indicatorH) * 0.5;
                context.FillRoundedRectangle(
                    new(2, indicatorY, IndicatorWidth, indicatorH),
                    new(IndicatorWidth * 0.5),
                    _accentBrush);
            }
            else if (IsPointerOver)
            {
                context.FillRoundedRectangle(rect, ItemCornerRadius, _hoverBackground);
            }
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
            e.Handled = true;
        }

        protected override void OnPointerReleased(PointerButtonEventArgs e)
        {
            base.OnPointerReleased(e);
            if (e.Button is not MouseButton.Left || !_isPressed)
                return;

            _isPressed = false;
            ReleasePointerCapture();

            if (new Rect(Bounds.Size).Contains(e.LocalPosition))
                _onSelect();

            e.Handled = true;
        }

        protected override void OnRenderOverlay(DrawingContext context)
            => DrawFocusVisual(context, new(Bounds.Size), ItemCornerRadius);

        protected override void OnKeyDown(UiKeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.Key)
            {
                case Key.Space:
                case Key.Enter:
                case Key.KeypadEnter:
                    _onSelect();
                    e.Handled = true;
                    break;

                case Key.Escape:
                    _owner.CloseDropDownAndFocus();
                    e.Handled = true;
                    break;

                case Key.Down:
                    _owner.MoveDropDownFocus(_index, 1);
                    e.Handled = true;
                    break;

                case Key.Up:
                    _owner.MoveDropDownFocus(_index, -1);
                    e.Handled = true;
                    break;

                case Key.Home:
                    _owner.MoveDropDownFocus(0, 0);
                    e.Handled = true;
                    break;

                case Key.End:
                    _owner.MoveDropDownFocus(int.MaxValue, 0);
                    e.Handled = true;
                    break;
            }
        }
    }
}