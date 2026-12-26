using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示 <see cref="TabControl"/> 中的单个选项卡项，包含选项卡标题、选中状态及关联的页面内容。
/// </summary>
public class TabItem : ContentElement
{
    private const double IndicatorHeight = 3;
    private const double IndicatorHorizontalInset = 10;

    /// <summary>
    /// 标识 <see cref="Header"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> HeaderProperty =
        FoundationProperty.Register<TabItem, string>(
            nameof(Header),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IsSelected"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        FoundationProperty.Register<TabItem, bool>(
            nameof(IsSelected),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<TabItem, double>(
            nameof(FontSize),
            13,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<TabItem, Thickness>(
            nameof(Padding),
            new(14, 9),
            PropertyMetadataOptions.AffectsMeasure);

    private readonly TextBlock _headerText;
    private bool _isPressed;

    /// <summary>
    /// 初始化 <see cref="TabItem"/> 类的新实例。
    /// </summary>
    public TabItem()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);

        _headerText = new()
        {
            FontSize = FontSize,
            Foreground = Color.White,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap,
        };
        AddVisualChild(_headerText);
    }

    internal TabControl? OwnerTabControl
    {
        get;
        set
        {
            field = value;
            SyncVisualAppearance();
        }
    }

    /// <summary>
    /// 获取或设置选项卡标题栏中显示的文本。
    /// </summary>
    public string Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc />
    protected override void OnContentChanged(UIElement? oldContent, UIElement? newContent)
        => OwnerTabControl?.NotifyTabItemContentChanged(this);

    /// <summary>
    /// 获取或设置一个值，指示该选项卡当前是否处于选中状态。
    /// </summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// 获取或设置选项卡标题字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置选项卡标题按钮的内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    internal void SyncVisualAppearance()
    {
        var baseForeground = OwnerTabControl?.Foreground ?? Color.White;
        _headerText.Foreground = !IsEnabled
            ? Color.FromArgb(110, baseForeground.R, baseForeground.G, baseForeground.B)
            : IsSelected || IsPointerOver
                ? baseForeground
                : Color.FromArgb(185, baseForeground.R, baseForeground.G, baseForeground.B);

        SetValue(CursorProperty, IsEnabled ? CursorType.Hand : null, BindingPriority.Template);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, HeaderProperty))
        {
            _headerText.Text = Header;
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty))
        {
            _headerText.FontSize = FontSize;
        }
        else if (ReferenceEquals(change.Property, IsSelectedProperty))
        {
            SyncVisualAppearance();
            OwnerTabControl?.NotifyTabItemIsSelectedChanged(this);
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty))
        {
            if (!IsEnabled && _isPressed)
            {
                _isPressed = false;
                ReleasePointerCapture();
            }

            SyncVisualAppearance();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var padding = Padding;
        _headerText.Measure(availableSize.Deflate(padding));
        return _headerText.DesiredSize.Inflate(padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var inner = new Rect(finalSize).Deflate(Padding);
        double textH = Math.Min(_headerText.DesiredSize.Height, inner.Height);
        double textY = inner.Y + Math.Max(0, (inner.Height - textH) * 0.5);
        _headerText.Arrange(new(inner.X, textY, inner.Width, textH));
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        CornerRadius tabRadius = new(6, 6, 0, 0);

        if (IsSelected)
        {
            var selectedBg = OwnerTabControl?.SelectedTabBackground ?? Color.FromUInt32(0xFF2C2C2C);
            context.FillRoundedRectangle(rect, tabRadius, selectedBg);

            double indicatorW = Math.Max(12, rect.Width - (IndicatorHorizontalInset * 2));
            double indicatorX = (rect.Width - indicatorW) * 0.5;
            double indicatorY = Math.Max(0, rect.Height - IndicatorHeight);
            var accent = OwnerTabControl?.AccentBrush ?? Color.FromUInt32(0xFF0078D4);
            context.FillRoundedRectangle(
                new(indicatorX, indicatorY, indicatorW, IndicatorHeight),
                new(IndicatorHeight * 0.5),
                accent);
        }
        else if (IsEnabled && IsPointerOver)
        {
            var baseBg = OwnerTabControl?.SelectedTabBackground ?? Color.FromUInt32(0xFF2C2C2C);
            var hoverBg = Color.FromArgb(140, baseBg.R, baseBg.G, baseBg.B);
            context.FillRoundedRectangle(rect, tabRadius, hoverBg);
        }
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        SyncVisualAppearance();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SyncVisualAppearance();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left || !IsEnabled)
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

        if (IsEnabled && new Rect(Bounds.Size).Contains(e.LocalPosition))
            OwnerTabControl?.NotifyTabItemClicked(this);

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
        => DrawFocusVisual(context, new(Bounds.Size), new(6, 6, 0, 0));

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
                OwnerTabControl?.NotifyTabItemClicked(this);
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Up:
                OwnerTabControl?.MoveFocusFromTabItem(this, -1);
                e.Handled = true;
                break;

            case Key.Right:
            case Key.Down:
                OwnerTabControl?.MoveFocusFromTabItem(this, 1);
                e.Handled = true;
                break;

            case Key.Home:
                OwnerTabControl?.MoveFocusFromTabItem(this, -1, jumpToEdge: true);
                e.Handled = true;
                break;

            case Key.End:
                OwnerTabControl?.MoveFocusFromTabItem(this, 1, jumpToEdge: true);
                e.Handled = true;
                break;
        }
    }
}