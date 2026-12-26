using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示带有可点击标题栏与可折叠内容区域的展开器容器控件。
/// </summary>
public class Expander : ContentElement, IDisposable
{
    private const double ChevronAreaWidth = 28;
    private const double MinHeaderHeight = 36;
    private const double ContentEntranceOffsetY = -8;
    private const double ProgressEpsilon = 0.001;

    private static readonly TimeSpan ExpandAnimationDuration = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// 标识 <see cref="Header"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> HeaderProperty =
        FoundationProperty.Register<Expander, string>(
            nameof(Header),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IsExpanded"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsExpandedProperty =
        FoundationProperty.Register<Expander, bool>(
            nameof(IsExpanded),
            false,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HeaderBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HeaderBackgroundProperty =
        FoundationProperty.Register<Expander, Color>(
            nameof(HeaderBackground),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HeaderHoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HeaderHoverBackgroundProperty =
        FoundationProperty.Register<Expander, Color>(
            nameof(HeaderHoverBackground),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ContentBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ContentBackgroundProperty =
        FoundationProperty.Register<Expander, Color>(
            nameof(ContentBackground),
            Color.FromUInt32(0xFF242424),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<Expander, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ElevationBorderBrush"/> 样式属性（设置后优先于纯色 <see cref="BorderBrush"/> 绘制立体/渐变边框）。
    /// </summary>
    public static readonly StyledProperty<Brush?> ElevationBorderBrushProperty =
        FoundationProperty.Register<Expander, Brush?>(
            nameof(ElevationBorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<Expander, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<Expander, CornerRadius>(
            nameof(CornerRadius),
            new(8),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<Expander, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<Expander, Thickness>(
            nameof(Padding),
            new(14, 12),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<Expander, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    internal static readonly StyledProperty<double> ExpandProgressProperty =
        FoundationProperty.Register<Expander, double>(
            "ExpandProgress",
            0.0,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Clamp(value, 0.0, 1.0));

    private readonly TextBlock _headerText;
    private double _headerHeight;
    private bool _isHeaderHovered;
    private bool _isHeaderPressed;
    private bool _disposed;
    private PropertyAnimation<double>? _expandProgressAnimation;
    private PropertyAnimation<double>? _contentOpacityAnimation;
    private PropertyAnimation<double>? _contentOffsetAnimation;

    /// <summary>
    /// 初始化 <see cref="Expander"/> 类的新实例，默认启用边界裁剪与键盘焦点。
    /// </summary>
    public Expander()
    {
        Focusable = true;
        ClipToBounds = true;
        _headerText = new()
        {
            FontSize = FontSize,
            Foreground = Foreground,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.NoWrap,
        };
        AddVisualChild(_headerText);
    }

    /// <summary>
    /// 当展开器由折叠状态切换为展开状态时发生。
    /// </summary>
    public event EventHandler? Expanded;

    /// <summary>
    /// 当展开器由展开状态切换为折叠状态时发生。
    /// </summary>
    public event EventHandler? Collapsed;

    /// <summary>
    /// 获取或设置标题栏显示的文本；当设置 <see cref="HeaderContent"/> 时优先显示自定义标题元素。
    /// </summary>
    public string Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>
    /// 获取或设置标题栏的自定义内容元素；为 <see langword="null"/> 时回退显示 <see cref="Header"/> 文本。
    /// </summary>
    public UIElement? HeaderContent
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            if (field is not null)
                RemoveVisualChild(field);

            field = value;
            _headerText.IsVisible = field is null;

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
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// 获取或设置一个值，指示内容区域当前是否处于展开状态。
    /// </summary>
    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>
    /// 获取或设置标题栏默认状态下的背景颜色。
    /// </summary>
    public Color HeaderBackground
    {
        get => GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停在标题栏上时的背景颜色。
    /// </summary>
    public Color HeaderHoverBackground
    {
        get => GetValue(HeaderHoverBackgroundProperty);
        set => SetValue(HeaderHoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置展开内容区域的背景颜色。
    /// </summary>
    public Color ContentBackground
    {
        get => GetValue(ContentBackgroundProperty);
        set => SetValue(ContentBackgroundProperty, value);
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
    /// 获取或设置立体/渐变边框画刷；为 <see langword="null"/> 时回退到 <see cref="BorderBrush"/>。
    /// </summary>
    public Brush? ElevationBorderBrush
    {
        get => GetValue(ElevationBorderBrushProperty);
        set => SetValue(ElevationBorderBrushProperty, value);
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
    /// 获取或设置控件外框圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置标题文本与展开箭头的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置内容区域的内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置标题文本字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    private double ExpandProgress => GetValue(ExpandProgressProperty);

    /// <inheritdoc />
    protected internal override bool ShouldTraverseChildrenForFocus => IsExpanded;

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, HeaderProperty))
        {
            _headerText.Text = Header;
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty))
        {
            _headerText.Foreground = Foreground;
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty))
        {
            _headerText.FontSize = FontSize;
        }
        else if (ReferenceEquals(change.Property, IsExpandedProperty))
        {
            if (IsExpanded)
            {
                StartExpandAnimation(expanding: true);
                Expanded?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StartExpandAnimation(expanding: false);
                Collapsed?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled
            && _isHeaderPressed)
        {
            _isHeaderPressed = false;
            ReleasePointerCapture();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double border = BorderThickness;
        var innerAvailable = availableSize.Deflate(new(border));
        var padding = Padding;

        var activeHeader = GetActiveHeaderElement();
        double headerContentAvailableW = Math.Max(0, innerAvailable.Width - padding.Horizontal - ChevronAreaWidth);
        double headerContentW = 0;
        double headerContentH = 0;

        if (activeHeader is not null && activeHeader.IsVisible)
        {
            activeHeader.Measure(new(headerContentAvailableW, innerAvailable.Height));
            headerContentW = activeHeader.DesiredSize.Width;
            headerContentH = activeHeader.DesiredSize.Height;
        }

        double headerH = Math.Max(MinHeaderHeight, headerContentH + padding.Vertical);
        double desiredInnerW = headerContentW + padding.Horizontal + ChevronAreaWidth;
        double desiredInnerH = headerH;
        double progress = ExpandProgress;

        if (progress > ProgressEpsilon
            && Content is not null
            && Content.IsVisible)
        {
            double divider = border > 0 ? 1 : 0;
            double remainingH = double.IsInfinity(innerAvailable.Height)
                ? double.PositiveInfinity
                : Math.Max(0, innerAvailable.Height - headerH - divider);
            var contentAvailable = new Size(innerAvailable.Width, remainingH).Deflate(padding);
            Content.Measure(contentAvailable);

            double contentHeight = Content.DesiredSize.Height + padding.Vertical;
            desiredInnerW = Math.Max(desiredInnerW, Content.DesiredSize.Width + padding.Horizontal);
            desiredInnerH += divider + Math.Round(contentHeight * progress);
        }

        _headerHeight = headerH;
        return new Size(desiredInnerW, desiredInnerH).Inflate(new(border));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double border = BorderThickness;
        var innerRect = new Rect(finalSize).Deflate(new(border));
        var padding = Padding;

        double headerH = Math.Min(_headerHeight, innerRect.Height);
        var activeHeader = GetActiveHeaderElement();
        if (activeHeader is not null
            && activeHeader.IsVisible)
        {
            double contentW = Math.Max(0, innerRect.Width - padding.Horizontal - ChevronAreaWidth);
            double contentH = Math.Min(activeHeader.DesiredSize.Height, Math.Max(0, headerH - padding.Vertical));
            double contentY = innerRect.Y + Math.Max(0, (headerH - contentH) * 0.5);
            activeHeader.Arrange(new(innerRect.X + padding.Left, contentY, contentW, contentH));
        }

        if (Content is not null)
        {
            double progress = ExpandProgress;
            if (progress > ProgressEpsilon
                && Content.IsVisible)
            {
                double divider = border > 0 ? 1 : 0;
                double contentTop = innerRect.Y + headerH + divider;
                double availableContentHeight = Math.Max(0, innerRect.Bottom - contentTop);
                double layoutHeight = Math.Max(availableContentHeight, Content.DesiredSize.Height + padding.Vertical);
                var contentRect = new Rect(innerRect.X, contentTop, innerRect.Width, layoutHeight).Deflate(padding);
                Content.Arrange(contentRect);
            }
            else
            {
                Content.Arrange(Rect.Empty);
            }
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
        double border = BorderThickness;
        var innerRect = rect.Deflate(new(border));
        double headerH = Math.Min(_headerHeight, innerRect.Height);

        double progress = ExpandProgress;
        bool showContent = progress > ProgressEpsilon;

        if (showContent)
            context.FillRoundedRectangle(rect, CornerRadius, ContentBackground);

        var headerBg = _isHeaderHovered && IsEnabled ? HeaderHoverBackground : HeaderBackground;
        Rect headerRect = new(innerRect.X, innerRect.Y, innerRect.Width, headerH);
        if (showContent)
            context.FillRectangle(headerRect, headerBg);
        else
            context.FillRoundedRectangle(rect, CornerRadius, headerBg);

        if (showContent
            && border > 0
            && BorderBrush is { } dividerColor)
        {
            double dividerY = innerRect.Y + headerH;
            context.FillRectangle(new(innerRect.X, dividerY, innerRect.Width, 1), dividerColor);
        }

        // 在标题栏右侧绘制随展开进度平滑旋转的指示箭头
        double cx = innerRect.Right - Padding.Right - (ChevronAreaWidth * 0.35);
        double cy = innerRect.Y + (headerH * 0.5);
        double halfW = 4.5;
        double halfH = 2.5;
        double angle = progress * Math.PI;
        double cos = Math.Cos(angle);
        double sin = Math.Sin(angle);
        Point p0 = new(cx + (-halfW * cos) - (-halfH * sin), cy + (-halfW * sin) + (-halfH * cos));
        Point p1 = new(cx - (halfH * sin), cy + (halfH * cos));
        Point p2 = new(cx + (halfW * cos) - (-halfH * sin), cy + (halfW * sin) + (-halfH * cos));
        SolidColorBrush chevronBrush = new(Foreground);
        context.DrawLine(p0, p1, chevronBrush, 1.5);
        context.DrawLine(p1, p2, chevronBrush, 1.5);

        if (border > 0)
        {
            if (ElevationBorderBrush is { } elevationBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, elevationBrush, border);
            else if (BorderBrush is { } borderBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, borderBrush, border);
        }
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        UpdateHeaderHoverState(IsInHeader(e.LocalPosition));
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        UpdateHeaderHoverState(false);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left || !IsEnabled)
            return;

        if (!IsInHeader(e.LocalPosition))
            return;

        _isHeaderPressed = true;
        CapturePointer();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || !_isHeaderPressed)
            return;

        _isHeaderPressed = false;
        ReleasePointerCapture();

        if (IsEnabled && IsInHeader(e.LocalPosition))
            SetBindingValue(IsExpandedProperty, !IsExpanded, BindingPriority.LocalValue);

        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        if (!IsFocused
            || !IsEnabled)
        {
            return;
        }

        double border = BorderThickness;
        double headerTotalHeight = Math.Min(Bounds.Height, _headerHeight + (border * 2));
        bool showContent = ExpandProgress > ProgressEpsilon;
        var focusRadius = showContent
            ? new CornerRadius(CornerRadius.TopLeft, CornerRadius.TopRight, 0, 0)
            : CornerRadius;
        DrawFocusVisual(context, new(0, 0, Bounds.Width, headerTotalHeight), focusRadius);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsFocused
            || !IsEnabled)
        {
            return;
        }

        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
        {
            SetBindingValue(IsExpandedProperty, !IsExpanded, BindingPriority.LocalValue);
            e.Handled = true;
        }
    }

    private UIElement? GetActiveHeaderElement() => HeaderContent ?? _headerText;

    private bool IsInHeader(Point localPoint)
    {
        double border = BorderThickness;
        return localPoint.X >= 0
            && localPoint.X <= Bounds.Width
            && localPoint.Y >= 0
            && localPoint.Y <= border + _headerHeight;
    }

    private void UpdateHeaderHoverState(bool hovered)
    {
        if (_isHeaderHovered == hovered)
            return;

        _isHeaderHovered = hovered;
        SetValue(CursorProperty, hovered && IsEnabled ? CursorType.Hand : null, BindingPriority.Template);
        InvalidateVisual();
    }

    private void StartExpandAnimation(bool expanding)
    {
        double targetProgress = expanding ? 1.0 : 0.0;
        double currentProgress = ExpandProgress;

        if (VisualRoot is null)
        {
            StopContentAnimations();
            SetValue(ExpandProgressProperty, targetProgress, BindingPriority.LocalValue);
            if (Content is not null)
            {
                Content.Opacity = 1.0;
                Content.RenderOffsetY = 0.0;
            }

            return;
        }

        double startOpacity = Content?.Opacity ?? (expanding ? 0.0 : 1.0);
        double startOffsetY = Content?.RenderOffsetY ?? (expanding ? ContentEntranceOffsetY : 0.0);
        if (expanding
            && currentProgress <= ProgressEpsilon)
        {
            startOpacity = 0.0;
            startOffsetY = ContentEntranceOffsetY;
        }

        StopContentAnimations(clearAnimationValue: false);
        SetValue(ExpandProgressProperty, targetProgress, BindingPriority.LocalValue);

        _expandProgressAnimation = new(
            this,
            ExpandProgressProperty,
            currentProgress,
            targetProgress,
            ExpandAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _expandProgressAnimation.Start();

        if (Content is null)
            return;

        double targetOpacity = expanding ? 1.0 : 0.0;
        double targetOffsetY = expanding ? 0.0 : ContentEntranceOffsetY;

        _contentOpacityAnimation = new(
            Content,
            OpacityProperty,
            startOpacity,
            targetOpacity,
            ExpandAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _contentOffsetAnimation = new(
            Content,
            RenderOffsetYProperty,
            startOffsetY,
            targetOffsetY,
            ExpandAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _contentOpacityAnimation.Start();
        _contentOffsetAnimation.Start();
    }

    private void StopContentAnimations(bool clearAnimationValue = true)
    {
        _expandProgressAnimation?.Stop(clearAnimationValue);
        _expandProgressAnimation?.Dispose();
        _expandProgressAnimation = null;

        _contentOpacityAnimation?.Stop(clearAnimationValue);
        _contentOpacityAnimation?.Dispose();
        _contentOpacityAnimation = null;

        _contentOffsetAnimation?.Stop(clearAnimationValue);
        _contentOffsetAnimation?.Dispose();
        _contentOffsetAnimation = null;
    }

    /// <summary>
    /// 释放 <see cref="Expander"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
            StopContentAnimations();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}