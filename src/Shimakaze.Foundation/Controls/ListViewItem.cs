using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示 <see cref="ListView"/> 中的可选项容器，提供悬停/选中视觉反馈并将点击交互通知所属列表。
/// </summary>
public class ListViewItem : ContentElement
{
    /// <summary>
    /// 标识 <see cref="IsSelected"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        FoundationProperty.Register<ListViewItem, bool>(
            nameof(IsSelected),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BackgroundProperty =
        FoundationProperty.Register<ListViewItem, Color?>(
            nameof(Background),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<ListViewItem, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0x33A0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SelectedBackgroundProperty =
        FoundationProperty.Register<ListViewItem, Color>(
            nameof(SelectedBackground),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedHoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SelectedHoverBackgroundProperty =
        FoundationProperty.Register<ListViewItem, Color>(
            nameof(SelectedHoverBackground),
            Color.FromUInt32(0xFF1A86D9),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<ListViewItem, Color?>(
            nameof(BorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectedBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> SelectedBorderBrushProperty =
        FoundationProperty.Register<ListViewItem, Color?>(
            nameof(SelectedBorderBrush),
            Color.FromUInt32(0x884CC2FF),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<ListViewItem, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<ListViewItem, CornerRadius>(
            nameof(CornerRadius),
            new(6),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<ListViewItem, Thickness>(
            nameof(Padding),
            new(12, 8),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 初始化 <see cref="ListViewItem"/> 类的新实例，默认启用边界裁剪、键盘焦点并设置手型指针光标。
    /// </summary>
    public ListViewItem()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
    }

    /// <summary>
    /// 获取或设置所属的 <see cref="ListView"/> 实例。
    /// </summary>
    internal ListView? OwnerListView { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示当前列表项是否处于选中状态。
    /// </summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// 获取或设置未选中且未悬停时的背景颜色。
    /// </summary>
    public Color? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置未选中且指针悬停时的背景颜色。
    /// </summary>
    public Color HoverBackground
    {
        get => GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中状态下的背景颜色。
    /// </summary>
    public Color SelectedBackground
    {
        get => GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中且指针悬停时的背景颜色。
    /// </summary>
    public Color SelectedHoverBackground
    {
        get => GetValue(SelectedHoverBackgroundProperty);
        set => SetValue(SelectedHoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置常规状态下的边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置选中状态下的边框颜色。
    /// </summary>
    public Color? SelectedBorderBrush
    {
        get => GetValue(SelectedBorderBrushProperty);
        set => SetValue(SelectedBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置边框线宽（逻辑像素）。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置容器圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置容器内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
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

        if (ReferenceEquals(change.Property, IsSelectedProperty))
            ResolveOwnerListView()?.NotifyItemIsSelectedChanged(this);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var inset = TotalInset;
        if (Content is null
            || !Content.IsVisible)
        {
            return new(inset.Horizontal, inset.Vertical);
        }

        Content.Measure(availableSize.Deflate(inset));
        return Content.DesiredSize.Inflate(inset);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Content is not null
            && Content.IsVisible)
        {
            Content.Arrange(new Rect(finalSize).Deflate(TotalInset));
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
        => context.PushInsetRoundedClip(Bounds.Size, CornerRadius, BorderThickness);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        var background = IsSelected
            ? IsPointerOver
                ? SelectedHoverBackground
                : SelectedBackground
            : IsPointerOver
                ? HoverBackground
                : Background;

        if (background is { } fill)
            context.FillRoundedRectangle(rect, CornerRadius, fill);

        var borderBrush = IsSelected
            ? SelectedBorderBrush ?? BorderBrush
            : BorderBrush;
        if (borderBrush is { } stroke
            && BorderThickness > 0)
        {
            context.DrawRoundedRectangle(rect, CornerRadius, stroke, BorderThickness);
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

        if (ResolveOwnerListView() is { } owner)
        {
            owner.NotifyItemPressed(this);
            e.Handled = true;
        }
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
                ResolveOwnerListView()?.NotifyItemPressed(this);
                e.Handled = true;
                break;

            case Key.Up:
            case Key.Left:
                ResolveOwnerListView()?.MoveFocusFromItem(this, -1);
                e.Handled = true;
                break;

            case Key.Down:
            case Key.Right:
                ResolveOwnerListView()?.MoveFocusFromItem(this, 1);
                e.Handled = true;
                break;

            case Key.Home:
                ResolveOwnerListView()?.MoveFocusFromItem(this, -1, jumpToEdge: true);
                e.Handled = true;
                break;

            case Key.End:
                ResolveOwnerListView()?.MoveFocusFromItem(this, 1, jumpToEdge: true);
                e.Handled = true;
                break;
        }
    }

    private ListView? ResolveOwnerListView()
    {
        if (OwnerListView is not null)
            return OwnerListView;

        for (var current = VisualParent; current is not null; current = current.VisualParent)
        {
            if (current is ListView listView)
                return listView;
        }

        return null;
    }
}