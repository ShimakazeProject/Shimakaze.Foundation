using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可切换勾选状态的复选框控件，支持指针点击、键盘空格/回车切换与双向数据绑定。
/// </summary>
public class CheckBox : ContentElement
{
    private const double FocusPadding = 3.0;

    /// <summary>
    /// 标识 <see cref="IsChecked"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsCheckedProperty =
        FoundationProperty.Register<CheckBox, bool>(
            nameof(IsChecked),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BoxSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BoxSizeProperty =
        FoundationProperty.Register<CheckBox, double>(
            nameof(BoxSize),
            18,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(8, value));

    /// <summary>
    /// 标识 <see cref="Spacing"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        FoundationProperty.Register<CheckBox, double>(
            nameof(Spacing),
            8,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CheckBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CheckBrushProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(CheckBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BoxBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BoxBackgroundProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(BoxBackground),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BorderBrushProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF767676),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBorderBrushProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(HoverBorderBrush),
            Color.FromUInt32(0xFF4CC2FF),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CheckMarkBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CheckMarkBrushProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(CheckMarkBrush),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DisabledBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DisabledBrushProperty =
        FoundationProperty.Register<CheckBox, Color>(
            nameof(DisabledBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    private bool _isPressed;

    /// <summary>
    /// 初始化 <see cref="CheckBox"/> 类的新实例。
    /// </summary>
    public CheckBox()
    {
        Focusable = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
    }

    /// <summary>
    /// 当复选框变为勾选状态时发生。
    /// </summary>
    public event EventHandler? Checked;

    /// <summary>
    /// 当复选框变为未勾选状态时发生。
    /// </summary>
    public event EventHandler? Unchecked;

    /// <summary>
    /// 当复选框的勾选状态发生任意变更时发生。
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 获取或设置一个值，指示复选框当前是否处于勾选状态。
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// 获取或设置勾选方框的逻辑边长。
    /// </summary>
    public double BoxSize
    {
        get => GetValue(BoxSizeProperty);
        set => SetValue(BoxSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置勾选方框与内容元素之间的水平间距。
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// 获取或设置勾选状态下勾选框的填充色。
    /// </summary>
    public Color CheckBrush
    {
        get => GetValue(CheckBrushProperty);
        set => SetValue(CheckBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置未勾选状态下勾选框的背景色。
    /// </summary>
    public Color BoxBackground
    {
        get => GetValue(BoxBackgroundProperty);
        set => SetValue(BoxBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置勾选框的默认边框色。
    /// </summary>
    public Color BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停或聚焦时的边框色。
    /// </summary>
    public Color HoverBorderBrush
    {
        get => GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置勾选符号（对勾）的颜色。
    /// </summary>
    public Color CheckMarkBrush
    {
        get => GetValue(CheckMarkBrushProperty);
        set => SetValue(CheckMarkBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置禁用状态下的前景色/边框色。
    /// </summary>
    public Color DisabledBrush
    {
        get => GetValue(DisabledBrushProperty);
        set => SetValue(DisabledBrushProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsCheckedProperty))
        {
            if (IsChecked)
                Checked?.Invoke(this, EventArgs.Empty);
            else
                Unchecked?.Invoke(this, EventArgs.Empty);

            Changed?.Invoke(this, EventArgs.Empty);
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled
            && _isPressed)
        {
            _isPressed = false;
            ReleasePointerCapture();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double boxSize = BoxSize;
        double padding = FocusPadding * 2;
        if (Content is null
            || !Content.IsVisible)
        {
            return new(boxSize + padding, boxSize + padding);
        }

        double spacing = Spacing;
        double remainingWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - boxSize - spacing - padding);
        double remainingHeight = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - padding);
        Content.Measure(new(remainingWidth, remainingHeight));
        return new(
            boxSize + spacing + Content.DesiredSize.Width + padding,
            Math.Max(boxSize, Content.DesiredSize.Height) + padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Content is not null
            && Content.IsVisible)
        {
            double offsetX = FocusPadding + BoxSize + Spacing;
            double contentWidth = Math.Max(0, finalSize.Width - offsetX - FocusPadding);
            double innerHeight = Math.Max(0, finalSize.Height - (FocusPadding * 2));
            double contentHeight = Math.Min(Content.DesiredSize.Height, innerHeight);
            double offsetY = FocusPadding + Math.Max(0, (innerHeight - contentHeight) * 0.5);
            Content.Arrange(new(offsetX, offsetY, contentWidth, contentHeight));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double boxSize = BoxSize;
        double boxX = FocusPadding;
        double innerHeight = Math.Max(boxSize, Bounds.Height - (FocusPadding * 2));
        double boxY = FocusPadding + Math.Max(0, (innerHeight - boxSize) * 0.5);
        Rect boxRect = new(boxX, boxY, boxSize, boxSize);
        CornerRadius cornerRadius = new(4);

        bool enabled = IsEnabled;
        bool isChecked = IsChecked;

        if (IsFocused
            && enabled)
        {
            Rect focusRect = new(boxX - 2, boxY - 2, boxSize + 4, boxSize + 4);
            context.DrawRoundedRectangle(focusRect, new(6), HoverBorderBrush, 1.5);
        }

        var fill = !enabled
            ? (isChecked ? DisabledBrush : BoxBackground)
            : isChecked
                ? CheckBrush
                : BoxBackground;
        var border = !enabled
            ? DisabledBrush
            : isChecked
                ? CheckBrush
                : IsPointerOver
                    ? HoverBorderBrush
                    : BorderBrush;

        context.FillRoundedRectangle(boxRect, cornerRadius, fill);
        context.DrawRoundedRectangle(boxRect, cornerRadius, border, 1.5);

        if (isChecked)
        {
            SolidColorBrush markBrush = new(CheckMarkBrush);
            Point p1 = new(boxRect.X + (boxSize * 0.24), boxRect.Y + (boxSize * 0.52));
            Point p2 = new(boxRect.X + (boxSize * 0.44), boxRect.Y + (boxSize * 0.72));
            Point p3 = new(boxRect.X + (boxSize * 0.78), boxRect.Y + (boxSize * 0.30));
            context.DrawLine(p1, p2, markBrush, 2.0);
            context.DrawLine(p2, p3, markBrush, 2.0);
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
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left
            || !_isPressed)
        {
            return;
        }

        _isPressed = false;
        ReleasePointerCapture();

        if (new Rect(Bounds.Size).Contains(e.LocalPosition)
            && IsEnabled)
        {
            Toggle();
        }

        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
        {
            Toggle();
            e.Handled = true;
        }
    }

    private void Toggle()
        => SetBindingValue(IsCheckedProperty, !IsChecked, BindingPriority.LocalValue);
}