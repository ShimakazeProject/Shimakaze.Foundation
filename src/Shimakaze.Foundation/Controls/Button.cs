using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可响应指针悬停、按下捕获与点击交互的基础按钮控件。
/// </summary>
public class Button : ContentElement
{
    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<Button, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<Button, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0xFF1A86D9),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="PressedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> PressedBackgroundProperty =
        FoundationProperty.Register<Button, Color>(
            nameof(PressedBackground),
            Color.FromUInt32(0xFF005A9E),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DisabledBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DisabledBackgroundProperty =
        FoundationProperty.Register<Button, Color>(
            nameof(DisabledBackground),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<Button, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0x55FFFFFF),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<Button, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<Button, CornerRadius>(
            nameof(CornerRadius),
            new(8),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<Button, Thickness>(
            nameof(Padding),
            new(16, 10),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="ElevationBorderBrush"/> 样式属性（设置后优先于纯色 <see cref="BorderBrush"/> 绘制立体/渐变边框）。
    /// </summary>
    public static readonly StyledProperty<Brush?> ElevationBorderBrushProperty =
        FoundationProperty.Register<Button, Brush?>(
            nameof(ElevationBorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    private bool _isKeyboardPressed;

    /// <summary>
    /// 初始化 <see cref="Button"/> 类的新实例，默认启用边界裁剪、键盘焦点并设置手型指针光标。
    /// </summary>
    public Button()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
    }

    /// <summary>
    /// 在按钮被完整点击（在按钮范围内按下并在范围内释放左键）时发生。
    /// </summary>
    public event EventHandler? Click;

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
    /// 获取或设置按下状态下的背景颜色。
    /// </summary>
    public Color PressedBackground
    {
        get => GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置禁用状态下的背景颜色。
    /// </summary>
    public Color DisabledBackground
    {
        get => GetValue(DisabledBackgroundProperty);
        set => SetValue(DisabledBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置按钮边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置按钮边框线宽。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置按钮圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置按钮内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置按钮立体/渐变边框画刷；为 <see langword="null"/> 时回退到 <see cref="BorderBrush"/>。
    /// </summary>
    public Brush? ElevationBorderBrush
    {
        get => GetValue(ElevationBorderBrushProperty);
        set => SetValue(ElevationBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取一个值，指示按钮当前是否处于按下状态。
    /// </summary>
    public bool IsPressed { get; private set; }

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

        if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled
            && (IsPressed || _isKeyboardPressed))
        {
            _isKeyboardPressed = false;
            IsPressed = false;
            ReleasePointerCapture();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var inset = TotalInset;
        if (Content is null || !Content.IsVisible)
            return new(inset.Horizontal, inset.Vertical);

        Content.Measure(availableSize.Deflate(inset));
        return Content.DesiredSize.Inflate(inset);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Content is not null && Content.IsVisible)
            Content.Arrange(new Rect(finalSize).Deflate(TotalInset));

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
        var currentBackground = !IsEnabled
            ? DisabledBackground
            : IsPressed
                ? PressedBackground
                : IsPointerOver
                    ? HoverBackground
                    : Background;

        context.FillRoundedRectangle(rect, CornerRadius, currentBackground);

        if (BorderThickness > 0)
        {
            if (ElevationBorderBrush is { } elevationBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, elevationBrush, BorderThickness);
            else if (BorderBrush is { } borderBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, borderBrush, BorderThickness);
        }
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
        => DrawFocusVisual(context, new(Bounds.Size), CornerRadius);

    /// <inheritdoc />
    protected override void OnLostFocus()
    {
        base.OnLostFocus();
        if (_isKeyboardPressed)
        {
            _isKeyboardPressed = false;
            IsPressed = false;
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled)
            return;

        if (e.Key is Key.Enter or Key.KeypadEnter)
        {
            if (!e.IsRepeat)
                Click?.Invoke(this, EventArgs.Empty);

            e.Handled = true;
        }
        else if (e.Key is Key.Space)
        {
            if (!e.IsRepeat)
            {
                _isKeyboardPressed = true;
                IsPressed = true;
                InvalidateVisual();
            }

            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyUp(UiKeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key is Key.Space
            && _isKeyboardPressed)
        {
            _isKeyboardPressed = false;
            IsPressed = false;
            InvalidateVisual();

            if (IsEnabled)
                Click?.Invoke(this, EventArgs.Empty);

            e.Handled = true;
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

        IsPressed = true;
        CapturePointer();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || !IsPressed)
            return;

        IsPressed = false;
        ReleasePointerCapture();
        InvalidateVisual();

        bool isInside = new Rect(Bounds.Size).Contains(e.LocalPosition);
        if (isInside && IsEnabled)
            Click?.Invoke(this, EventArgs.Empty);

        e.Handled = true;
    }
}