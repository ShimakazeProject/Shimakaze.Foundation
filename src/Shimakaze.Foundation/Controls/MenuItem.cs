using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示 <see cref="ContextMenu"/> 中的单个可点击菜单项或分隔线。
/// </summary>
public class MenuItem : UIElement
{
    private const double SeparatorHeight = 9;
    private const double SeparatorHorizontalInset = 8;

    /// <summary>
    /// 标识 <see cref="Header"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> HeaderProperty =
        FoundationProperty.Register<MenuItem, string>(
            nameof(Header),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="InputGestureText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string?> InputGestureTextProperty =
        FoundationProperty.Register<MenuItem, string?>(
            nameof(InputGestureText),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsSeparator"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsSeparatorProperty =
        FoundationProperty.Register<MenuItem, bool>(
            nameof(IsSeparator),
            false,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(Background),
            Color.Transparent,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="PressedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> PressedBackgroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(PressedBackground),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DisabledForeground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DisabledForegroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(DisabledForeground),
            Color.FromUInt32(0xFF767676),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="InputGestureForeground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> InputGestureForegroundProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(InputGestureForeground),
            Color.FromUInt32(0xFFA0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SeparatorBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SeparatorBrushProperty =
        FoundationProperty.Register<MenuItem, Color>(
            nameof(SeparatorBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<MenuItem, double>(
            nameof(FontSize),
            13,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<MenuItem, Thickness>(
            nameof(Padding),
            new(12, 7),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<MenuItem, CornerRadius>(
            nameof(CornerRadius),
            new(5),
            PropertyMetadataOptions.AffectsRender);

    private readonly TextBlock _headerText;
    private readonly TextBlock _gestureText;
    private bool _isPressed;

    /// <summary>
    /// 初始化 <see cref="MenuItem"/> 类的新实例。
    /// </summary>
    public MenuItem()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
        _headerText = new()
        {
            FontSize = FontSize,
            Foreground = Foreground,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _gestureText = new()
        {
            FontSize = Math.Max(11, FontSize - 1),
            Foreground = InputGestureForeground,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = false,
        };

        AddVisualChild(_headerText);
        AddVisualChild(_gestureText);
    }

    /// <summary>
    /// 当菜单项被点击时发生。
    /// </summary>
    public event EventHandler? Click;

    internal Action? InvokedCallback { get; set; }

    internal Action? EscapeCallback { get; set; }

    /// <summary>
    /// 获取或设置菜单项显示的标题文本。
    /// </summary>
    public string Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>
    /// 获取或设置可选的快捷键提示文本（显示在右侧）。
    /// </summary>
    public string? InputGestureText
    {
        get => GetValue(InputGestureTextProperty);
        set => SetValue(InputGestureTextProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示该菜单项是否作为视觉分隔线渲染。
    /// </summary>
    public bool IsSeparator
    {
        get => GetValue(IsSeparatorProperty);
        set => SetValue(IsSeparatorProperty, value);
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
    /// 获取或设置按下状态下的背景颜色。
    /// </summary>
    public Color PressedBackground
    {
        get => GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置文本前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置禁用状态下的文本前景色。
    /// </summary>
    public Color DisabledForeground
    {
        get => GetValue(DisabledForegroundProperty);
        set => SetValue(DisabledForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置快捷键提示文本的前景色。
    /// </summary>
    public Color InputGestureForeground
    {
        get => GetValue(InputGestureForegroundProperty);
        set => SetValue(InputGestureForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置分隔线颜色。
    /// </summary>
    public Color SeparatorBrush
    {
        get => GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单项标题字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单项内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置菜单项高亮背景的圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 创建一个菜单分隔线实例。
    /// </summary>
    public static MenuItem Separator() => new() { IsSeparator = true };

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, HeaderProperty))
        {
            _headerText.Text = Header;
        }
        else if (ReferenceEquals(change.Property, InputGestureTextProperty))
        {
            string? gesture = InputGestureText;
            _gestureText.Text = gesture ?? string.Empty;
            _gestureText.IsVisible = !IsSeparator
                && !string.IsNullOrEmpty(gesture);
        }
        else if (ReferenceEquals(change.Property, IsSeparatorProperty))
        {
            bool separator = IsSeparator;
            Focusable = !separator;
            SetValue(CursorProperty, separator ? null : CursorType.Hand, BindingPriority.Template);
            _headerText.IsVisible = !separator;
            _gestureText.IsVisible = !separator
                && !string.IsNullOrEmpty(InputGestureText);
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty))
        {
            _headerText.FontSize = FontSize;
            _gestureText.FontSize = Math.Max(11, FontSize - 1);
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty)
            || ReferenceEquals(change.Property, DisabledForegroundProperty)
            || ReferenceEquals(change.Property, InputGestureForegroundProperty)
            || ReferenceEquals(change.Property, IsEnabledProperty))
        {
            _headerText.Foreground = IsEnabled ? Foreground : DisabledForeground;
            _gestureText.Foreground = IsEnabled ? InputGestureForeground : DisabledForeground;
            if (!IsEnabled && _isPressed)
            {
                _isPressed = false;
                ReleasePointerCapture();
            }
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (IsSeparator)
            return new(0, SeparatorHeight);

        var padding = Padding;
        var innerAvailable = availableSize.Deflate(padding);
        _headerText.Measure(innerAvailable);

        double width = _headerText.DesiredSize.Width;
        double height = _headerText.DesiredSize.Height;

        if (_gestureText.IsVisible)
        {
            _gestureText.Measure(innerAvailable);
            width += 24 + _gestureText.DesiredSize.Width;
            height = Math.Max(height, _gestureText.DesiredSize.Height);
        }

        return new Size(width, height).Inflate(padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (IsSeparator)
            return finalSize;

        var inner = new Rect(finalSize).Deflate(Padding);
        if (_gestureText.IsVisible)
        {
            double gestureW = Math.Min(_gestureText.DesiredSize.Width, inner.Width);
            double gestureH = Math.Min(_gestureText.DesiredSize.Height, inner.Height);
            double gestureY = inner.Y + Math.Max(0, (inner.Height - gestureH) * 0.5);
            _gestureText.Arrange(new(Math.Max(inner.X, inner.Right - gestureW), gestureY, gestureW, gestureH));

            double headerW = Math.Max(0, inner.Width - gestureW - 12);
            double headerH = Math.Min(_headerText.DesiredSize.Height, inner.Height);
            double headerY = inner.Y + Math.Max(0, (inner.Height - headerH) * 0.5);
            _headerText.Arrange(new(inner.X, headerY, headerW, headerH));
        }
        else
        {
            double headerH = Math.Min(_headerText.DesiredSize.Height, inner.Height);
            double headerY = inner.Y + Math.Max(0, (inner.Height - headerH) * 0.5);
            _headerText.Arrange(new(inner.X, headerY, inner.Width, headerH));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        if (IsSeparator)
        {
            double y = Math.Floor(Bounds.Height * 0.5);
            double lineWidth = Math.Max(0, Bounds.Width - (SeparatorHorizontalInset * 2));
            context.FillRectangle(
                new(SeparatorHorizontalInset, y, lineWidth, 1),
                SeparatorBrush);
            return;
        }

        var background = !IsEnabled
            ? Background
            : _isPressed
                ? PressedBackground
                : IsPointerOver
                    ? HoverBackground
                    : Background;

        if (background.A > 0)
            context.FillRoundedRectangle(new(Bounds.Size), CornerRadius, background);
    }

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint)
        => !IsSeparator
            && base.HitTestCore(localPoint);

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (!IsSeparator)
            InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!IsSeparator)
            InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (IsSeparator || e.Button is not MouseButton.Left)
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
        if (e.Button is not MouseButton.Left || !_isPressed)
            return;

        _isPressed = false;
        ReleasePointerCapture();
        InvalidateVisual();

        bool isInside = new Rect(Bounds.Size).Contains(e.LocalPosition);
        if (isInside && IsEnabled && !IsSeparator)
        {
            InvokedCallback?.Invoke();
            Click?.Invoke(this, EventArgs.Empty);
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        if (!IsSeparator)
            DrawFocusVisual(context, new(Bounds.Size), CornerRadius);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsSeparator
            || !IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Space:
            case Key.Enter:
            case Key.KeypadEnter:
                InvokedCallback?.Invoke();
                Click?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;

            case Key.Escape:
                if (EscapeCallback is not null)
                    EscapeCallback();
                else
                    InvokedCallback?.Invoke();

                e.Handled = true;
                break;

            case Key.Up:
                MoveSiblingFocus(-1);
                e.Handled = true;
                break;

            case Key.Down:
                MoveSiblingFocus(1);
                e.Handled = true;
                break;

            case Key.Home:
                MoveSiblingFocus(-1, jumpToEdge: true);
                e.Handled = true;
                break;

            case Key.End:
                MoveSiblingFocus(1, jumpToEdge: true);
                e.Handled = true;
                break;
        }
    }

    private void MoveSiblingFocus(int delta, bool jumpToEdge = false)
    {
        var parent = VisualParent;
        if (parent is null)
            return;

        System.Collections.Generic.List<MenuItem> siblings = [];
        foreach (var child in parent.VisualChildren)
        {
            if (child is MenuItem item
                && !item.IsSeparator
                && item.IsVisible
                && item.IsEnabled
                && item.Focusable)
            {
                siblings.Add(item);
            }
        }

        if (siblings.Count is 0)
            return;

        if (jumpToEdge)
        {
            _ = (delta < 0 ? siblings[0] : siblings[^1]).Focus();
            return;
        }

        int index = siblings.IndexOf(this);
        if (index < 0)
            return;

        int nextIndex = (index + delta + siblings.Count) % siblings.Count;
        _ = siblings[nextIndex].Focus();
    }
}