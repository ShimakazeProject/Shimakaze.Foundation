using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

using CursorType = Shimakaze.Foundation.Windowing.Input.CursorType;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示具备尺寸约束、边距、对齐方式与基础指针交互能力的 UI 元素基类。
/// </summary>
public abstract class UIElement : Visual
{
    /// <summary>
    /// 标识 <see cref="Width"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> WidthProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(Width),
            double.NaN,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="Height"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> HeightProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(Height),
            double.NaN,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="MinWidth"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinWidthProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(MinWidth),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="MinHeight"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinHeightProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(MinHeight),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="MaxWidth"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaxWidthProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(MaxWidth),
            double.PositiveInfinity,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="MaxHeight"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaxHeightProperty =
        FoundationProperty.Register<UIElement, double>(
            nameof(MaxHeight),
            double.PositiveInfinity,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="Margin"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> MarginProperty =
        FoundationProperty.Register<UIElement, Thickness>(
            nameof(Margin),
            Thickness.Zero,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="HorizontalAlignment"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<HorizontalAlignment> HorizontalAlignmentProperty =
        FoundationProperty.Register<UIElement, HorizontalAlignment>(
            nameof(HorizontalAlignment),
            HorizontalAlignment.Stretch,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 标识 <see cref="VerticalAlignment"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<VerticalAlignment> VerticalAlignmentProperty =
        FoundationProperty.Register<UIElement, VerticalAlignment>(
            nameof(VerticalAlignment),
            VerticalAlignment.Stretch,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 标识 <see cref="IsVisible"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsVisibleProperty =
        FoundationProperty.Register<UIElement, bool>(
            nameof(IsVisible),
            true,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsEnabled"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsEnabledProperty =
        FoundationProperty.Register<UIElement, bool>(
            nameof(IsEnabled),
            true,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Focusable"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> FocusableProperty =
        FoundationProperty.Register<UIElement, bool>(
            nameof(Focusable),
            false,
            PropertyMetadataOptions.None);

    /// <summary>
    /// 标识 <see cref="TabIndex"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<int> TabIndexProperty =
        FoundationProperty.Register<UIElement, int>(
            nameof(TabIndex),
            int.MaxValue,
            PropertyMetadataOptions.None);

    /// <summary>
    /// 标识 <see cref="Cursor"/> 样式属性（为 <see langword="null"/> 时继承父级或使用默认箭头光标）。
    /// </summary>
    public static readonly StyledProperty<CursorType?> CursorProperty =
        FoundationProperty.Register<UIElement, CursorType?>(
            nameof(Cursor),
            null,
            PropertyMetadataOptions.None);

    /// <summary>
    /// 标识 <see cref="FocusBorderBrush"/> 样式属性（控件获得键盘焦点时绘制的焦点指示框颜色）。
    /// </summary>
    public static readonly StyledProperty<Color> FocusBorderBrushProperty =
        FoundationProperty.Register<UIElement, Color>(
            nameof(FocusBorderBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 获取或设置元素的显式逻辑宽度；<see cref="double.NaN"/> 表示自动尺寸。
    /// </summary>
    public double Width
    {
        get => GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的显式逻辑高度；<see cref="double.NaN"/> 表示自动尺寸。
    /// </summary>
    public double Height
    {
        get => GetValue(HeightProperty);
        set => SetValue(HeightProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的最小逻辑宽度。
    /// </summary>
    public double MinWidth
    {
        get => GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的最小逻辑高度。
    /// </summary>
    public double MinHeight
    {
        get => GetValue(MinHeightProperty);
        set => SetValue(MinHeightProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的最大逻辑宽度。
    /// </summary>
    public double MaxWidth
    {
        get => GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的最大逻辑高度。
    /// </summary>
    public double MaxHeight
    {
        get => GetValue(MaxHeightProperty);
        set => SetValue(MaxHeightProperty, value);
    }

    /// <summary>
    /// 获取或设置元素的外边距。
    /// </summary>
    public Thickness Margin
    {
        get => GetValue(MarginProperty);
        set => SetValue(MarginProperty, value);
    }

    /// <summary>
    /// 获取或设置元素在其父容器分配空间内的水平对齐方式。
    /// </summary>
    public HorizontalAlignment HorizontalAlignment
    {
        get => GetValue(HorizontalAlignmentProperty);
        set => SetValue(HorizontalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取或设置元素在其父容器分配空间内的垂直对齐方式。
    /// </summary>
    public VerticalAlignment VerticalAlignment
    {
        get => GetValue(VerticalAlignmentProperty);
        set => SetValue(VerticalAlignmentProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示该元素是否可见（不可见时不参与布局、渲染与命中测试）。
    /// </summary>
    public bool IsVisible
    {
        get => GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示该元素及其子树是否参与指针命中测试。
    /// </summary>
    public bool IsHitTestVisible { get; set; } = true;

    /// <summary>
    /// 获取或设置一个值，指示该元素是否启用用户交互。
    /// </summary>
    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示该元素是否可以接收键盘焦点。
    /// </summary>
    public bool Focusable
    {
        get => GetValue(FocusableProperty);
        set => SetValue(FocusableProperty, value);
    }

    /// <summary>
    /// 获取或设置使用 Tab 键在视觉树中切换焦点时的排序索引（值越小越靠前）。
    /// </summary>
    public int TabIndex
    {
        get => GetValue(TabIndexProperty);
        set => SetValue(TabIndexProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停在该元素上时显示的鼠标光标类型；为 <see langword="null"/> 时自动回退到父元素或默认光标。
    /// </summary>
    public CursorType? Cursor
    {
        get => GetValue(CursorProperty);
        set => SetValue(CursorProperty, value);
    }

    /// <summary>
    /// 获取或设置元素拥有键盘焦点时焦点指示框的描边颜色。
    /// </summary>
    public Color FocusBorderBrush
    {
        get => GetValue(FocusBorderBrushProperty);
        set => SetValue(FocusBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取一个值，指示在通过 Tab 键收集可聚焦元素时是否应继续遍历当前元素的视觉子树。
    /// </summary>
    protected internal virtual bool ShouldTraverseChildrenForFocus => true;

    /// <summary>
    /// 获取一个值，指示当前元素是否拥有键盘焦点。
    /// </summary>
    public bool IsFocused { get; private set; }

    /// <summary>
    /// 获取一个值，指示鼠标指针当前是否悬停在当前元素或其子树之上。
    /// </summary>
    public bool IsPointerOver { get; private set; }

    /// <summary>
    /// 当当前元素获得键盘焦点时发生。
    /// </summary>
    public event EventHandler? GotFocus;

    /// <summary>
    /// 当当前元素失去键盘焦点时发生。
    /// </summary>
    public event EventHandler? LostFocus;

    /// <summary>
    /// 当指针进入该元素区域时发生。
    /// </summary>
    public event EventHandler<PointerEventArgs>? PointerEntered;

    /// <summary>
    /// 当指针离开该元素区域时发生。
    /// </summary>
    public event EventHandler<PointerEventArgs>? PointerExited;

    /// <summary>
    /// 当指针在该元素区域内移动时发生。
    /// </summary>
    public event EventHandler<PointerEventArgs>? PointerMoved;

    /// <summary>
    /// 当鼠标按键在该元素上按下时发生。
    /// </summary>
    public event EventHandler<PointerButtonEventArgs>? PointerPressed;

    /// <summary>
    /// 当鼠标按键在该元素上释放时发生。
    /// </summary>
    public event EventHandler<PointerButtonEventArgs>? PointerReleased;

    /// <summary>
    /// 当鼠标滚轮在该元素上滚动时发生。
    /// </summary>
    public event EventHandler<PointerWheelEventArgs>? PointerWheelChanged;

    /// <summary>
    /// 当该元素拥有键盘焦点且按下键盘按键时发生。
    /// </summary>
    public event EventHandler<KeyEventArgs>? KeyDown;

    /// <summary>
    /// 当该元素拥有键盘焦点且释放键盘按键时发生。
    /// </summary>
    public event EventHandler<KeyEventArgs>? KeyUp;

    /// <summary>
    /// 当该元素拥有键盘焦点并接收到文本输入时发生。
    /// </summary>
    public event EventHandler<TextInputEventArgs>? TextInput;

    /// <summary>
    /// 当该元素拥有键盘焦点并接收到输入法（IME）组合输入事件时发生。
    /// </summary>
    public event EventHandler<ImeCompositionEventArgs>? ImeComposition;

    /// <summary>
    /// 尝试将键盘焦点设置到当前元素。
    /// </summary>
    /// <returns>若成功获得焦点则返回 <see langword="true"/>，否则返回 <see langword="false"/>。</returns>
    public bool Focus() => VisualRoot?.SetFocus(this) ?? false;

    /// <summary>
    /// 将当前元素局部坐标转换为窗口客户区逻辑坐标。
    /// </summary>
    public Point PointToWindow(Point localPoint)
    {
        double x = localPoint.X;
        double y = localPoint.Y;
        for (var current = (Visual?)this; current is not null; current = current.VisualParent)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return new(x, y);
    }

    /// <summary>
    /// 将指针输入捕获到当前元素，使指针移出元素边界后仍能接收指针事件。
    /// </summary>
    protected void CapturePointer() => VisualRoot?.CapturePointer(this);

    /// <summary>
    /// 释放当前元素持有的指针输入捕获。
    /// </summary>
    protected void ReleasePointerCapture() => VisualRoot?.ReleasePointerCapture(this);

    /// <summary>
    /// 将当前元素局部坐标系中的位置同步为输入法（IME）候选框参考位置。
    /// </summary>
    protected void UpdateImePosition(Point localPosition)
        => VisualRoot?.UpdateImePosition(PointToWindow(localPosition));

    /// <summary>
    /// 设置宿主窗口的输入法（IME）启用状态。
    /// </summary>
    protected void SetImeEnabled(bool enabled) => VisualRoot?.SetImeEnabled(enabled);

    /// <summary>
    /// 在指定矩形边界内绘制高对比度的双层焦点指示框（完全位于边界内部，不会被父容器裁剪）。
    /// </summary>
    protected void DrawFocusVisual(DrawingContext context, Rect rect, CornerRadius cornerRadius)
    {
        if (!IsFocused
            || !IsEnabled
            || rect.Width <= 2
            || rect.Height <= 2)
        {
            return;
        }

        var outerColor = FocusBorderBrush;
        if (outerColor.A is 0)
            return;

        context.DrawRoundedRectangle(rect, cornerRadius, outerColor, 2.0);

        if (rect.Width > 6
            && rect.Height > 6)
        {
            double luminance = (0.299 * outerColor.R) + (0.587 * outerColor.G) + (0.114 * outerColor.B);
            var innerColor = luminance >= 128
                ? Color.FromArgb(180, 0, 0, 0)
                : Color.FromArgb(200, 255, 255, 255);
            var innerRect = rect.Deflate(new(2));
            CornerRadius innerRadius = new(
                Math.Max(0, cornerRadius.TopLeft - 2),
                Math.Max(0, cornerRadius.TopRight - 2),
                Math.Max(0, cornerRadius.BottomRight - 2),
                Math.Max(0, cornerRadius.BottomLeft - 2));
            context.DrawRoundedRectangle(innerRect, innerRadius, innerColor, 1.0);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (IsFocused
            && (ReferenceEquals(change.Property, IsEnabledProperty)
                || ReferenceEquals(change.Property, IsVisibleProperty)
                || ReferenceEquals(change.Property, FocusableProperty))
            && (!IsEnabled
                || !IsVisible
                || !Focusable))
        {
            VisualRoot?.SetFocus(null);
        }
    }

    /// <inheritdoc />
    protected override bool ShouldRender() => IsVisible;

    /// <inheritdoc />
    protected override bool ShouldHitTest() => IsVisible && IsHitTestVisible;

    /// <inheritdoc />
    protected sealed override Size MeasureCore(Size availableSize)
    {
        if (!IsVisible)
            return Size.Empty;

        var deflated = availableSize.Deflate(Margin);
        var (minW, maxW) = ComputeMinMax(Width, MinWidth, MaxWidth);
        var (minH, maxH) = ComputeMinMax(Height, MinHeight, MaxHeight);

        Size constraint = new(
            Math.Clamp(deflated.Width, minW, maxW),
            Math.Clamp(deflated.Height, minH, maxH));

        var measured = MeasureOverride(constraint);

        double finalWidth = Math.Clamp(
            double.IsNaN(Width) ? measured.Width : Width,
            minW,
            maxW);
        double finalHeight = Math.Clamp(
            double.IsNaN(Height) ? measured.Height : Height,
            minH,
            maxH);

        return new Size(finalWidth, finalHeight).Inflate(Margin);
    }

    /// <inheritdoc />
    protected sealed override Rect ArrangeCore(Rect finalRect)
    {
        if (!IsVisible)
            return Rect.Empty;

        var slot = finalRect.Deflate(Margin);
        var (minW, maxW) = ComputeMinMax(Width, MinWidth, MaxWidth);
        var (minH, maxH) = ComputeMinMax(Height, MinHeight, MaxHeight);

        var desiredWithoutMargin = DesiredSize.Deflate(Margin);

        double targetWidth = double.IsNaN(Width)
            ? HorizontalAlignment is HorizontalAlignment.Stretch
                ? slot.Width
                : Math.Min(desiredWithoutMargin.Width, slot.Width)
            : Width;

        double targetHeight = double.IsNaN(Height)
            ? VerticalAlignment is VerticalAlignment.Stretch
                ? slot.Height
                : Math.Min(desiredWithoutMargin.Height, slot.Height)
            : Height;

        double arrangeWidth = Math.Clamp(targetWidth, minW, maxW);
        double arrangeHeight = Math.Clamp(targetHeight, minH, maxH);

        var arrangedSize = ArrangeOverride(new(arrangeWidth, arrangeHeight));
        double finalWidth = Math.Clamp(arrangedSize.Width, minW, maxW);
        double finalHeight = Math.Clamp(arrangedSize.Height, minH, maxH);

        double offsetX = HorizontalAlignment switch
        {
            HorizontalAlignment.Center => Math.Max(0, (slot.Width - finalWidth) * 0.5),
            HorizontalAlignment.Right => Math.Max(0, slot.Width - finalWidth),
            _ => 0,
        };

        double offsetY = VerticalAlignment switch
        {
            VerticalAlignment.Center => Math.Max(0, (slot.Height - finalHeight) * 0.5),
            VerticalAlignment.Bottom => Math.Max(0, slot.Height - finalHeight),
            _ => 0,
        };

        return new(slot.X + offsetX, slot.Y + offsetY, finalWidth, finalHeight);
    }

    /// <summary>
    /// 由派生类重写以测量其内容所需尺寸（已扣除 <see cref="Margin"/> 并应用尺寸约束）。
    /// </summary>
    protected virtual Size MeasureOverride(Size availableSize) => Size.Empty;

    /// <summary>
    /// 由派生类重写以排列其子元素并返回自身最终渲染尺寸。
    /// </summary>
    protected virtual Size ArrangeOverride(Size finalSize) => finalSize;

    internal void RaisePointerEntered(PointerEventArgs e)
    {
        IsPointerOver = true;
        OnPointerEntered(e);
        PointerEntered?.Invoke(this, e);
    }

    internal void RaisePointerExited(PointerEventArgs e)
    {
        IsPointerOver = false;
        OnPointerExited(e);
        PointerExited?.Invoke(this, e);
    }

    internal void RaisePointerMoved(PointerEventArgs e)
    {
        OnPointerMoved(e);
        PointerMoved?.Invoke(this, e);
    }

    internal void RaisePointerPressed(PointerButtonEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnPointerPressed(e);
        PointerPressed?.Invoke(this, e);
    }

    internal void RaisePointerReleased(PointerButtonEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnPointerReleased(e);
        PointerReleased?.Invoke(this, e);
    }

    internal void RaisePointerWheelChanged(PointerWheelEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnPointerWheelChanged(e);
        PointerWheelChanged?.Invoke(this, e);
    }

    internal void RaiseGotFocus()
    {
        IsFocused = true;
        OnGotFocus();
        GotFocus?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }

    internal void RaiseLostFocus()
    {
        IsFocused = false;
        OnLostFocus();
        LostFocus?.Invoke(this, EventArgs.Empty);
        InvalidateVisual();
    }

    internal void RaiseKeyDown(KeyEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnKeyDown(e);
        KeyDown?.Invoke(this, e);
    }

    internal void RaiseKeyUp(KeyEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnKeyUp(e);
        KeyUp?.Invoke(this, e);
    }

    internal void RaiseTextInput(TextInputEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnTextInput(e);
        TextInput?.Invoke(this, e);
    }

    internal void RaiseImeComposition(ImeCompositionEventArgs e)
    {
        if (!IsEnabled)
            return;

        OnImeComposition(e);
        ImeComposition?.Invoke(this, e);
    }

    /// <summary>
    /// 在当前元素获得键盘焦点时调用。
    /// </summary>
    protected virtual void OnGotFocus()
    {
    }

    /// <summary>
    /// 在当前元素失去键盘焦点时调用。
    /// </summary>
    protected virtual void OnLostFocus()
    {
    }

    /// <summary>
    /// 在指针进入元素区域时调用。
    /// </summary>
    protected virtual void OnPointerEntered(PointerEventArgs e)
    {
    }

    /// <summary>
    /// 在指针离开元素区域时调用。
    /// </summary>
    protected virtual void OnPointerExited(PointerEventArgs e)
    {
    }

    /// <summary>
    /// 在指针于元素区域内移动时调用。
    /// </summary>
    protected virtual void OnPointerMoved(PointerEventArgs e)
    {
    }

    /// <summary>
    /// 在鼠标按键于元素上按下时调用。
    /// </summary>
    protected virtual void OnPointerPressed(PointerButtonEventArgs e)
    {
    }

    /// <summary>
    /// 在鼠标按键于元素上释放时调用。
    /// </summary>
    protected virtual void OnPointerReleased(PointerButtonEventArgs e)
    {
    }

    /// <summary>
    /// 在鼠标滚轮于元素上滚动时调用。
    /// </summary>
    protected virtual void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
    }

    /// <summary>
    /// 在元素拥有键盘焦点且按下键盘按键时调用。
    /// </summary>
    protected virtual void OnKeyDown(KeyEventArgs e)
    {
    }

    /// <summary>
    /// 在元素拥有键盘焦点且释放键盘按键时调用。
    /// </summary>
    protected virtual void OnKeyUp(KeyEventArgs e)
    {
    }

    /// <summary>
    /// 在元素拥有键盘焦点并接收到文本输入时调用。
    /// </summary>
    protected virtual void OnTextInput(TextInputEventArgs e)
    {
    }

    /// <summary>
    /// 在元素拥有键盘焦点并接收到输入法（IME）组合输入事件时调用。
    /// </summary>
    protected virtual void OnImeComposition(ImeCompositionEventArgs e)
    {
    }

    private static (double Min, double Max) ComputeMinMax(double explicitValue, double min, double max)
    {
        double resolvedMax = Math.Max(min, max);
        if (!double.IsNaN(explicitValue))
        {
            double clamped = Math.Clamp(explicitValue, min, resolvedMax);
            return (clamped, clamped);
        }

        return (min, resolvedMax);
    }
}