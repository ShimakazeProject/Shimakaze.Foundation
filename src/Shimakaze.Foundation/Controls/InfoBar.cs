using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 指定 <see cref="InfoBar"/> 提示横幅的语义严重级别。
/// </summary>
public enum InfoBarSeverity : byte
{
    /// <summary>
    /// 一般信息提示。
    /// </summary>
    Informational,

    /// <summary>
    /// 操作成功提示。
    /// </summary>
    Success,

    /// <summary>
    /// 警告提示。
    /// </summary>
    Warning,

    /// <summary>
    /// 错误提示。
    /// </summary>
    Error,
}

/// <summary>
/// 表示用于展示非阻塞应用内通知的语义提示横幅控件，包含状态徽章、可换行标题与正文消息及可选关闭按钮。
/// </summary>
public class InfoBar : UIElement, IDisposable
{
    private const double BadgeSize = 20;
    private const double BadgeGap = 12;
    private const double CloseButtonSize = 28;
    private const double CloseButtonGap = 8;
    private const double TitleMessageSpacing = 4;
    private const double ProgressEpsilon = 0.001;

    private static readonly TimeSpan OpenAnimationDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan CloseAnimationDuration = TimeSpan.FromMilliseconds(160);

    /// <summary>
    /// 标识 <see cref="Severity"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<InfoBarSeverity> SeverityProperty =
        FoundationProperty.Register<InfoBar, InfoBarSeverity>(
            nameof(Severity),
            InfoBarSeverity.Informational,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Title"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> TitleProperty =
        FoundationProperty.Register<InfoBar, string>(
            nameof(Title),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="Message"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> MessageProperty =
        FoundationProperty.Register<InfoBar, string>(
            nameof(Message),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IsOpen"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        FoundationProperty.Register<InfoBar, bool>(
            nameof(IsOpen),
            true,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsClosable"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsClosableProperty =
        FoundationProperty.Register<InfoBar, bool>(
            nameof(IsClosable),
            true,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<InfoBar, CornerRadius>(
            nameof(CornerRadius),
            new(8),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<InfoBar, Thickness>(
            nameof(Padding),
            new(14, 12),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<InfoBar, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    internal static readonly StyledProperty<double> OpenProgressProperty =
        FoundationProperty.Register<InfoBar, double>(
            "OpenProgress",
            1.0,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Clamp(value, 0.0, 1.0));

    private readonly TextBlock _titleText;
    private readonly TextBlock _messageText;
    private Rect _closeButtonRect;
    private bool _isCloseHovered;
    private bool _isClosePressed;
    private bool _isClosing;
    private bool _disposed;
    private PropertyAnimation<double>? _openProgressAnimation;
    private PropertyAnimation<double>? _opacityAnimation;

    /// <summary>
    /// 初始化 <see cref="InfoBar"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public InfoBar()
    {
        Focusable = IsClosable && IsOpen;
        ClipToBounds = true;

        _titleText = new()
        {
            FontSize = 14,
            Foreground = Foreground,
            TextWrapping = TextWrapping.Wrap,
            IsHitTestVisible = false,
            IsVisible = false,
        };

        _messageText = new()
        {
            FontSize = 13,
            Foreground = Color.FromArgb(215, Foreground.R, Foreground.G, Foreground.B),
            TextWrapping = TextWrapping.Wrap,
            IsHitTestVisible = false,
            IsVisible = false,
        };

        AddVisualChild(_titleText);
        AddVisualChild(_messageText);
    }

    /// <summary>
    /// 当提示横幅关闭（<see cref="IsOpen"/> 变为 <see langword="false"/>）时发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 获取或设置提示横幅的语义严重级别（决定配色与状态图标）。
    /// </summary>
    public InfoBarSeverity Severity
    {
        get => GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    /// <summary>
    /// 获取或设置提示横幅的标题文本。
    /// </summary>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// 获取或设置提示横幅的详细说明文本。
    /// </summary>
    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示提示横幅当前是否处于打开显示状态。
    /// </summary>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否显示右侧关闭按钮。
    /// </summary>
    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <summary>
    /// 获取或设置横幅外框圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置横幅内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置标题与关闭图标的文本前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    private double OpenProgress => GetValue(OpenProgressProperty);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, TitleProperty))
        {
            _titleText.Text = Title;
            _titleText.IsVisible = !string.IsNullOrEmpty(Title);
        }
        else if (ReferenceEquals(change.Property, MessageProperty))
        {
            _messageText.Text = Message;
            _messageText.IsVisible = !string.IsNullOrEmpty(Message);
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty))
        {
            var fg = Foreground;
            _titleText.Foreground = fg;
            _messageText.Foreground = Color.FromArgb(215, fg.R, fg.G, fg.B);
        }
        else if (ReferenceEquals(change.Property, IsClosableProperty))
        {
            Focusable = IsClosable && IsOpen;
        }
        else if (ReferenceEquals(change.Property, IsOpenProperty))
        {
            Focusable = IsClosable && IsOpen;
            if (IsOpen)
            {
                StartOpenAnimation();
            }
            else
            {
                _isCloseHovered = false;
                _isClosePressed = false;
                ReleasePointerCapture();
                StartCloseAnimation();
            }
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double progress = OpenProgress;
        if (!IsOpen
            && progress <= ProgressEpsilon)
        {
            return Size.Empty;
        }

        var padding = Padding;
        var innerAvail = availableSize.Deflate(padding);
        double closeReserve = IsClosable ? CloseButtonGap + CloseButtonSize : 0;
        double textAvailW = double.IsInfinity(innerAvail.Width)
            ? double.PositiveInfinity
            : Math.Max(0, innerAvail.Width - BadgeSize - BadgeGap - closeReserve);

        double textW = 0;
        double textH = 0;

        if (_titleText.IsVisible)
        {
            _titleText.Measure(new(textAvailW, innerAvail.Height));
            textW = Math.Max(textW, _titleText.DesiredSize.Width);
            textH += _titleText.DesiredSize.Height;
        }

        if (_messageText.IsVisible)
        {
            if (_titleText.IsVisible)
                textH += TitleMessageSpacing;

            _messageText.Measure(new(textAvailW, innerAvail.Height));
            textW = Math.Max(textW, _messageText.DesiredSize.Width);
            textH += _messageText.DesiredSize.Height;
        }

        double contentW = BadgeSize + BadgeGap + textW + closeReserve;
        double contentH = Math.Max(Math.Max(BadgeSize, IsClosable ? CloseButtonSize : 0), textH);
        var fullSize = new Size(contentW, contentH).Inflate(padding);
        return new(fullSize.Width, Math.Round(fullSize.Height * progress));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double progress = OpenProgress;
        if (!IsOpen
            && progress <= ProgressEpsilon)
        {
            _closeButtonRect = Rect.Empty;
            _titleText.Arrange(Rect.Empty);
            _messageText.Arrange(Rect.Empty);
            return Size.Empty;
        }

        var inner = new Rect(finalSize).Deflate(Padding);
        double closeReserve = IsClosable ? CloseButtonGap + CloseButtonSize : 0;
        double textX = inner.X + BadgeSize + BadgeGap;
        double textW = Math.Max(0, inner.Width - BadgeSize - BadgeGap - closeReserve);

        double totalTextH = 0;
        if (_titleText.IsVisible)
            totalTextH += _titleText.DesiredSize.Height;

        if (_messageText.IsVisible)
        {
            if (_titleText.IsVisible)
                totalTextH += TitleMessageSpacing;

            totalTextH += _messageText.DesiredSize.Height;
        }

        double currentY = inner.Y + Math.Max(0, (inner.Height - totalTextH) * 0.5);
        if (_titleText.IsVisible)
        {
            double h = _titleText.DesiredSize.Height;
            _titleText.Arrange(new(textX, currentY, textW, h));
            currentY += h + TitleMessageSpacing;
        }

        if (_messageText.IsVisible)
        {
            double h = _messageText.DesiredSize.Height;
            _messageText.Arrange(new(textX, currentY, textW, h));
        }

        _closeButtonRect = IsClosable
            ? new(
                Math.Max(inner.X, inner.Right - CloseButtonSize),
                inner.Y + Math.Max(0, (inner.Height - CloseButtonSize) * 0.5),
                CloseButtonSize,
                CloseButtonSize)
            : Rect.Empty;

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
        if (!IsOpen
            && OpenProgress <= ProgressEpsilon)
        {
            return;
        }

        Rect rect = new(Bounds.Size);
        var (bg, border, badge) = GetSeverityColors(Severity);

        context.FillRoundedRectangle(rect, CornerRadius, bg);
        context.DrawRoundedRectangle(rect, CornerRadius, border, 1);

        var inner = rect.Deflate(Padding);
        double badgeY = inner.Y + Math.Max(0, (inner.Height - BadgeSize) * 0.5);
        Rect badgeRect = new(inner.X, badgeY, BadgeSize, BadgeSize);
        context.FillEllipse(badgeRect, new SolidColorBrush(badge));
        DrawSeverityGlyph(context, badgeRect, Severity);

        if (IsClosable && _closeButtonRect.Width > 0 && _closeButtonRect.Height > 0)
        {
            if (_isClosePressed || _isCloseHovered)
            {
                var hoverBg = _isClosePressed
                    ? Color.FromArgb(64, 255, 255, 255)
                    : Color.FromArgb(36, 255, 255, 255);
                context.FillRoundedRectangle(_closeButtonRect, new(6), hoverBg);
            }

            SolidColorBrush closeBrush = new(Foreground);
            double cx = _closeButtonRect.X + (_closeButtonRect.Width * 0.5);
            double cy = _closeButtonRect.Y + (_closeButtonRect.Height * 0.5);
            double r = 4.2;
            context.DrawLine(new(cx - r, cy - r), new(cx + r, cy + r), closeBrush, 1.5);
            context.DrawLine(new(cx + r, cy - r), new(cx - r, cy + r), closeBrush, 1.5);
        }
    }

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint)
        => IsOpen && base.HitTestCore(localPoint);

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        UpdateCloseHover(IsClosable && _closeButtonRect.Contains(e.LocalPosition));
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        UpdateCloseHover(false);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left || !IsClosable || !IsEnabled)
            return;

        if (!_closeButtonRect.Contains(e.LocalPosition))
            return;

        _isClosePressed = true;
        CapturePointer();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || !_isClosePressed)
            return;

        _isClosePressed = false;
        ReleasePointerCapture();

        if (IsClosable && IsEnabled && _closeButtonRect.Contains(e.LocalPosition))
            SetBindingValue(IsOpenProperty, false, BindingPriority.LocalValue);

        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        if (IsClosable
            && IsOpen
            && _closeButtonRect.Width > 0
            && _closeButtonRect.Height > 0)
        {
            DrawFocusVisual(context, _closeButtonRect, new(6));
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled
            || !IsClosable
            || !IsOpen)
        {
            return;
        }

        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
        {
            SetBindingValue(IsOpenProperty, false, BindingPriority.LocalValue);
            e.Handled = true;
        }
    }

    private void UpdateCloseHover(bool hovered)
    {
        if (_isCloseHovered == hovered)
            return;

        _isCloseHovered = hovered;
        SetValue(CursorProperty, hovered && IsEnabled ? CursorType.Hand : null, BindingPriority.Template);
        InvalidateVisual();
    }

    private static (Color Background, Color Border, Color Badge) GetSeverityColors(InfoBarSeverity severity)
    {
        if (ThemeManager.CurrentVariant is ThemeVariant.Light)
        {
            return severity switch
            {
                InfoBarSeverity.Success => (
                    Color.FromUInt32(0xFFDFF6DD),
                    Color.FromUInt32(0xFF8FD18E),
                    Color.FromUInt32(0xFF0F7B0F)),
                InfoBarSeverity.Warning => (
                    Color.FromUInt32(0xFFFFF4CE),
                    Color.FromUInt32(0xFFE2C06D),
                    Color.FromUInt32(0xFF9D5D00)),
                InfoBarSeverity.Error => (
                    Color.FromUInt32(0xFFFDE7E9),
                    Color.FromUInt32(0xFFE6A1A8),
                    Color.FromUInt32(0xFFC42B1C)),
                _ => (
                    Color.FromUInt32(0xFFF4F4F4),
                    Color.FromUInt32(0xFFD6D6D6),
                    Color.FromUInt32(0xFF005FB8)),
            };
        }

        return severity switch
        {
            InfoBarSeverity.Success => (
                Color.FromUInt32(0xFF393D1B),
                Color.FromUInt32(0xFF4F5626),
                Color.FromUInt32(0xFF6CCB5F)),
            InfoBarSeverity.Warning => (
                Color.FromUInt32(0xFF433519),
                Color.FromUInt32(0xFF614C24),
                Color.FromUInt32(0xFFFCE100)),
            InfoBarSeverity.Error => (
                Color.FromUInt32(0xFF442726),
                Color.FromUInt32(0xFF633736),
                Color.FromUInt32(0xFFFF99A4)),
            _ => (
                Color.FromUInt32(0xFF272727),
                Color.FromUInt32(0xFF3C3C3C),
                Color.FromUInt32(0xFF60CDFF)),
        };
    }

    private static void DrawSeverityGlyph(DrawingContext context, Rect badgeRect, InfoBarSeverity severity)
    {
        double cx = badgeRect.X + (badgeRect.Width * 0.5);
        double cy = badgeRect.Y + (badgeRect.Height * 0.5);
        SolidColorBrush glyphBrush = new(severity is InfoBarSeverity.Warning
            ? Color.FromUInt32(0xFF202020)
            : Color.White);

        switch (severity)
        {
            case InfoBarSeverity.Success:
                context.DrawLine(new(cx - 4.2, cy + 0.2), new(cx - 1.2, cy + 3.2), glyphBrush, 1.8);
                context.DrawLine(new(cx - 1.2, cy + 3.2), new(cx + 4.5, cy - 3.0), glyphBrush, 1.8);
                break;

            case InfoBarSeverity.Warning:
                context.DrawLine(new(cx, cy - 4.5), new(cx, cy + 1.2), glyphBrush, 1.8);
                context.FillEllipse(new(cx - 1.1, cy + 3.0, 2.2, 2.2), glyphBrush);
                break;

            case InfoBarSeverity.Error:
                context.DrawLine(new(cx - 3.5, cy - 3.5), new(cx + 3.5, cy + 3.5), glyphBrush, 1.8);
                context.DrawLine(new(cx + 3.5, cy - 3.5), new(cx - 3.5, cy + 3.5), glyphBrush, 1.8);
                break;

            default:
                context.FillEllipse(new(cx - 1.1, cy - 4.8, 2.2, 2.2), glyphBrush);
                context.DrawLine(new(cx, cy - 1.0), new(cx, cy + 4.8), glyphBrush, 1.8);
                break;
        }
    }

    private void StartOpenAnimation()
    {
        _isClosing = false;

        if (VisualRoot is null)
        {
            StopAnimations();
            SetValue(OpenProgressProperty, 1.0, BindingPriority.LocalValue);
            Opacity = 1.0;
            return;
        }

        double startProgress = OpenProgress;
        double startOpacity = startProgress <= ProgressEpsilon ? 0.0 : Opacity;

        StopAnimations(clearAnimationValue: false);
        SetValue(OpenProgressProperty, 1.0, BindingPriority.LocalValue);
        Opacity = 1.0;

        _openProgressAnimation = new(
            this,
            OpenProgressProperty,
            startProgress,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _opacityAnimation = new(
            this,
            OpacityProperty,
            startOpacity,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _openProgressAnimation.Start();
        _opacityAnimation.Start();
    }

    private void StartCloseAnimation()
    {
        if (VisualRoot is null)
        {
            _isClosing = false;
            StopAnimations();
            SetValue(OpenProgressProperty, 0.0, BindingPriority.LocalValue);
            Opacity = 1.0;
            Closed?.Invoke(this, EventArgs.Empty);
            return;
        }

        double startProgress = OpenProgress;
        double startOpacity = Opacity;

        _isClosing = true;
        StopAnimations(clearAnimationValue: false);
        SetValue(OpenProgressProperty, 0.0, BindingPriority.LocalValue);

        PropertyAnimation<double> progressAnimation = new(
            this,
            OpenProgressProperty,
            startProgress,
            0.0,
            CloseAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        PropertyAnimation<double> opacityAnimation = new(
            this,
            OpacityProperty,
            startOpacity,
            0.0,
            CloseAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };

        progressAnimation.Completed += (_, _) =>
        {
            if (!_isClosing
                || IsOpen)
            {
                return;
            }

            _isClosing = false;
            StopAnimations();
            SetValue(OpenProgressProperty, 0.0, BindingPriority.LocalValue);
            Opacity = 1.0;
            Closed?.Invoke(this, EventArgs.Empty);
        };

        _openProgressAnimation = progressAnimation;
        _opacityAnimation = opacityAnimation;
        progressAnimation.Start();
        opacityAnimation.Start();
    }

    private void StopAnimations(bool clearAnimationValue = true)
    {
        _openProgressAnimation?.Stop(clearAnimationValue);
        _openProgressAnimation?.Dispose();
        _openProgressAnimation = null;

        _opacityAnimation?.Stop(clearAnimationValue);
        _opacityAnimation?.Dispose();
        _opacityAnimation = null;
    }

    /// <summary>
    /// 释放 <see cref="InfoBar"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
            StopAnimations();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}