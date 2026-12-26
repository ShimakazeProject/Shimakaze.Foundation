using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示具备胶囊轨道与平滑滑动圆钮动效的拨动开关控件，支持鼠标悬停微缩放、键盘空格/回车切换与双向数据绑定。
/// </summary>
public class ToggleSwitch : UIElement, IDisposable
{
    private const double TrackWidth = 40;
    private const double TrackHeight = 20;
    private const double KnobBaseDiameter = 12;
    private const double KnobMargin = 4;
    private const double HeaderSpacing = 6;
    private const double ContentSpacing = 10;
    private const double FocusPadding = 3.0;

    private static readonly TimeSpan SlideDuration = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan HoverScaleDuration = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// 标识 <see cref="IsOn"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsOnProperty =
        FoundationProperty.Register<ToggleSwitch, bool>(
            nameof(IsOn),
            false,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Header"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> HeaderProperty =
        FoundationProperty.Register<ToggleSwitch, string>(
            nameof(Header),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="OnContent"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> OnContentProperty =
        FoundationProperty.Register<ToggleSwitch, string>(
            nameof(OnContent),
            "开",
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="OffContent"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> OffContentProperty =
        FoundationProperty.Register<ToggleSwitch, string>(
            nameof(OffContent),
            "关",
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="TrackOnBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackOnBrushProperty =
        FoundationProperty.Register<ToggleSwitch, Color>(
            nameof(TrackOnBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TrackOffBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackOffBrushProperty =
        FoundationProperty.Register<ToggleSwitch, Color>(
            nameof(TrackOffBrush),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TrackBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackBorderBrushProperty =
        FoundationProperty.Register<ToggleSwitch, Color>(
            nameof(TrackBorderBrush),
            Color.FromUInt32(0xFF767676),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="KnobBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> KnobBrushProperty =
        FoundationProperty.Register<ToggleSwitch, Color>(
            nameof(KnobBrush),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<ToggleSwitch, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> KnobProgressProperty =
        FoundationProperty.Register<ToggleSwitch, double>(
            "KnobProgress",
            0.0,
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> KnobScaleProperty =
        FoundationProperty.Register<ToggleSwitch, double>(
            "KnobScale",
            1.0,
            PropertyMetadataOptions.AffectsRender);

    private readonly TextBlock _headerText;
    private readonly TextBlock _stateText;
    private PropertyAnimation<double>? _slideAnimation;
    private PropertyAnimation<double>? _scaleAnimation;
    private bool _isPressed;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="ToggleSwitch"/> 类的新实例。
    /// </summary>
    public ToggleSwitch()
    {
        Focusable = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);

        _headerText = new()
        {
            FontSize = 14,
            Foreground = Foreground,
            IsHitTestVisible = false,
            IsVisible = false,
        };
        AddVisualChild(_headerText);

        _stateText = new()
        {
            FontSize = 14,
            Foreground = Foreground,
            Text = OffContent,
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AddVisualChild(_stateText);
    }

    /// <summary>
    /// 当 <see cref="IsOn"/> 状态发生切换时发生。
    /// </summary>
    public event EventHandler? Toggled;

    /// <summary>
    /// 获取或设置一个值，指示开关当前是否处于开启状态。
    /// </summary>
    public bool IsOn
    {
        get => GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

    /// <summary>
    /// 获取或设置显示在开关上方的标题文本。
    /// </summary>
    public string Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>
    /// 获取或设置处于开启状态时显示在轨道右侧的状态文案。
    /// </summary>
    public string OnContent
    {
        get => GetValue(OnContentProperty);
        set => SetValue(OnContentProperty, value);
    }

    /// <summary>
    /// 获取或设置处于关闭状态时显示在轨道右侧的状态文案。
    /// </summary>
    public string OffContent
    {
        get => GetValue(OffContentProperty);
        set => SetValue(OffContentProperty, value);
    }

    /// <summary>
    /// 获取或设置开启状态下的胶囊轨道填充色。
    /// </summary>
    public Color TrackOnBrush
    {
        get => GetValue(TrackOnBrushProperty);
        set => SetValue(TrackOnBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置关闭状态下的胶囊轨道填充色。
    /// </summary>
    public Color TrackOffBrush
    {
        get => GetValue(TrackOffBrushProperty);
        set => SetValue(TrackOffBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置关闭状态下的胶囊轨道边框色。
    /// </summary>
    public Color TrackBorderBrush
    {
        get => GetValue(TrackBorderBrushProperty);
        set => SetValue(TrackBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置滑动圆钮的填充色。
    /// </summary>
    public Color KnobBrush
    {
        get => GetValue(KnobBrushProperty);
        set => SetValue(KnobBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置标题与状态文案的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    private double KnobProgress => GetValue(KnobProgressProperty);

    private double KnobScale => GetValue(KnobScaleProperty);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsOnProperty))
        {
            UpdateStateText();
            AnimateKnobProgress(IsOn ? 1.0 : 0.0);
            Toggled?.Invoke(this, EventArgs.Empty);
        }
        else if (ReferenceEquals(change.Property, HeaderProperty))
        {
            string header = Header;
            _headerText.Text = header;
            _headerText.IsVisible = header.Length > 0;
        }
        else if (ReferenceEquals(change.Property, OnContentProperty)
            || ReferenceEquals(change.Property, OffContentProperty))
        {
            UpdateStateText();
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty))
        {
            var foreground = Foreground;
            _headerText.Foreground = foreground;
            _stateText.Foreground = foreground;
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled)
        {
            if (_isPressed)
            {
                _isPressed = false;
                ReleasePointerCapture();
            }

            AnimateKnobScale(1.0);
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double padding = FocusPadding * 2;
        double innerAvailableWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - padding);
        double innerAvailableHeight = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - padding);

        double width = 0;
        double height = 0;

        if (_headerText.IsVisible)
        {
            _headerText.Measure(new(innerAvailableWidth, innerAvailableHeight));
            width = _headerText.DesiredSize.Width;
            height = _headerText.DesiredSize.Height + HeaderSpacing;
        }

        double rowWidth = TrackWidth;
        double rowHeight = TrackHeight;

        if (_stateText.IsVisible)
        {
            double remainingWidth = double.IsInfinity(innerAvailableWidth)
                ? double.PositiveInfinity
                : Math.Max(0, innerAvailableWidth - TrackWidth - ContentSpacing);
            double remainingHeight = double.IsInfinity(innerAvailableHeight)
                ? double.PositiveInfinity
                : Math.Max(0, innerAvailableHeight - height);
            _stateText.Measure(new(remainingWidth, remainingHeight));
            rowWidth += ContentSpacing + _stateText.DesiredSize.Width;
            rowHeight = Math.Max(rowHeight, _stateText.DesiredSize.Height);
        }

        return new(Math.Max(width, rowWidth) + padding, height + rowHeight + padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double innerWidth = Math.Max(0, finalSize.Width - (FocusPadding * 2));
        double topOffset = FocusPadding;
        if (_headerText.IsVisible)
        {
            double headerHeight = _headerText.DesiredSize.Height;
            _headerText.Arrange(new(FocusPadding, topOffset, innerWidth, headerHeight));
            topOffset += headerHeight + HeaderSpacing;
        }

        double rowHeight = Math.Max(0, finalSize.Height - topOffset - FocusPadding);
        if (_stateText.IsVisible)
        {
            double textX = FocusPadding + TrackWidth + ContentSpacing;
            double textWidth = Math.Max(0, finalSize.Width - textX - FocusPadding);
            double textHeight = Math.Min(_stateText.DesiredSize.Height, rowHeight);
            double textY = topOffset + Math.Max(0, (rowHeight - textHeight) * 0.5);
            _stateText.Arrange(new(textX, textY, textWidth, textHeight));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double topOffset = _headerText.IsVisible
            ? FocusPadding + _headerText.DesiredSize.Height + HeaderSpacing
            : FocusPadding;
        double rowHeight = Math.Max(TrackHeight, Bounds.Height - topOffset - FocusPadding);
        double trackX = FocusPadding;
        double trackY = topOffset + Math.Max(0, (rowHeight - TrackHeight) * 0.5);
        Rect trackRect = new(trackX, trackY, TrackWidth, TrackHeight);
        CornerRadius capsuleRadius = new(TrackHeight * 0.5);

        bool enabled = IsEnabled;
        double progress = Math.Clamp(KnobProgress, 0.0, 1.0);
        double scale = Math.Clamp(KnobScale, 0.8, 1.35);

        if (IsFocused
            && enabled)
        {
            Rect focusRect = new(trackX - 2, trackY - 2, TrackWidth + 4, TrackHeight + 4);
            context.DrawRoundedRectangle(focusRect, new((TrackHeight + 4) * 0.5), TrackOnBrush, 1.5);
        }

        var trackFill = InterpolateColor(TrackOffBrush, TrackOnBrush, progress);
        context.FillRoundedRectangle(trackRect, capsuleRadius, trackFill);

        if (progress < 1.0)
        {
            byte borderAlpha = (byte)Math.Round(TrackBorderBrush.A * (1.0 - progress));
            var borderColor = Color.FromArgb(borderAlpha, TrackBorderBrush.R, TrackBorderBrush.G, TrackBorderBrush.B);
            if (borderColor.A > 0)
                context.DrawRoundedRectangle(trackRect, capsuleRadius, borderColor, 1.5);
        }

        double knobDiameter = KnobBaseDiameter * scale;
        double minCenterX = trackX + KnobMargin + (KnobBaseDiameter * 0.5);
        double maxCenterX = trackX + TrackWidth - KnobMargin - (KnobBaseDiameter * 0.5);
        double centerX = minCenterX + ((maxCenterX - minCenterX) * progress);
        double centerY = trackY + (TrackHeight * 0.5);
        double halfDiameter = knobDiameter * 0.5;
        Rect knobRect = new(centerX - halfDiameter, centerY - halfDiameter, knobDiameter, knobDiameter);

        context.FillEllipse(knobRect, new SolidColorBrush(KnobBrush));
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (IsEnabled)
            AnimateKnobScale(_isPressed ? 0.92 : 1.12);
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!_isPressed)
            AnimateKnobScale(1.0);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        _isPressed = true;
        CapturePointer();
        AnimateKnobScale(0.92);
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

        bool isInside = new Rect(Bounds.Size).Contains(e.LocalPosition);
        if (isInside
            && IsEnabled)
        {
            Toggle();
        }

        AnimateKnobScale(isInside && IsEnabled ? 1.12 : 1.0);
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

    /// <summary>
    /// 释放 <see cref="ToggleSwitch"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _slideAnimation?.Dispose();
            _slideAnimation = null;
            _scaleAnimation?.Dispose();
            _scaleAnimation = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void Toggle()
        => SetBindingValue(IsOnProperty, !IsOn, BindingPriority.LocalValue);

    private void UpdateStateText()
    {
        string content = IsOn ? OnContent : OffContent;
        _stateText.Text = content;
        _stateText.IsVisible = content.Length > 0;
    }

    private void AnimateKnobProgress(double target)
    {
        if (_disposed)
            return;

        double current = KnobProgress;
        _slideAnimation?.Stop(clearAnimationValue: false);
        _slideAnimation?.Dispose();
        _slideAnimation = new(this, KnobProgressProperty, current, target, SlideDuration, CubicEaseOut.Instance);
        _slideAnimation.Start();
    }

    private void AnimateKnobScale(double target)
    {
        if (_disposed)
            return;

        double current = KnobScale;
        _scaleAnimation?.Stop(clearAnimationValue: false);
        _scaleAnimation?.Dispose();
        _scaleAnimation = new(this, KnobScaleProperty, current, target, HoverScaleDuration, CubicEaseOut.Instance);
        _scaleAnimation.Start();
    }

    private static Color InterpolateColor(Color from, Color to, double t)
    {
        double clamped = Math.Clamp(t, 0.0, 1.0);
        byte a = (byte)Math.Round(from.A + ((to.A - from.A) * clamped));
        byte r = (byte)Math.Round(from.R + ((to.R - from.R) * clamped));
        byte g = (byte)Math.Round(from.G + ((to.G - from.G) * clamped));
        byte b = (byte)Math.Round(from.B + ((to.B - from.B) * clamped));
        return Color.FromArgb(a, r, g, b);
    }
}