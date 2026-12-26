using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示 <see cref="NavigationView"/> 侧边导航栏中的单个导航项，支持图标字形、文本标题、选中态与 Fluent 左侧激活指示条。
/// </summary>
public class NavigationViewItem : UIElement, IDisposable
{
    private const double ItemHeight = 38;
    private const double IconSlotWidth = 40;
    private const double IndicatorWidth = 3;
    private const double IndicatorHeight = 16;
    private const double RightTextPadding = 12;

    private static readonly TimeSpan IndicatorDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>
    /// 标识 <see cref="Content"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> ContentProperty =
        FoundationProperty.Register<NavigationViewItem, string>(
            nameof(Content),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IconGlyph"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> IconGlyphProperty =
        FoundationProperty.Register<NavigationViewItem, string>(
            nameof(IconGlyph),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IsSelected"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        FoundationProperty.Register<NavigationViewItem, bool>(
            nameof(IsSelected),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<NavigationViewItem, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    private static readonly StyledProperty<double> IndicatorProgressProperty =
        FoundationProperty.Register<NavigationViewItem, double>(
            "IndicatorProgress",
            0.0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Clamp(value, 0.0, 1.0));

    private readonly TextBlock _iconText;
    private readonly TextBlock _contentText;
    private PropertyAnimation<double>? _indicatorAnimation;
    private bool _isPressed;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="NavigationViewItem"/> 类的新实例。
    /// </summary>
    public NavigationViewItem()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);

        _iconText = new()
        {
            FontSize = 15,
            Foreground = Color.White,
            IsHitTestVisible = false,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.None,
            IsVisible = false,
        };

        _contentText = new()
        {
            FontSize = FontSize,
            Foreground = Color.White,
            IsHitTestVisible = false,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        AddVisualChild(_iconText);
        AddVisualChild(_contentText);
    }

    /// <summary>
    /// 当导航项被点击时发生。
    /// </summary>
    public event EventHandler? Click;

    internal NavigationView? OwnerNavigationView
    {
        get;
        set
        {
            field = value;
            SyncVisualState();
        }
    }

    /// <summary>
    /// 获取或设置导航项显示的标题文本。
    /// </summary>
    public string Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// 获取或设置导航项左侧显示的图标字形（如 Unicode 图标或符号字符）。
    /// </summary>
    public string IconGlyph
    {
        get => GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    /// <summary>
    /// 获取或设置与该导航项关联的自定义业务数据标识。
    /// </summary>
    public object? Tag { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示该导航项当前是否处于选中状态。
    /// </summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// 获取或设置导航项文本字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    internal void SyncVisualState()
    {
        bool isPaneOpen = OwnerNavigationView?.IsPaneOpen ?? true;
        var baseForeground = OwnerNavigationView?.Foreground ?? Color.White;
        var effectiveForeground = !IsEnabled
            ? Color.FromArgb(110, baseForeground.R, baseForeground.G, baseForeground.B)
            : IsSelected || IsPointerOver
                ? baseForeground
                : Color.FromArgb(205, baseForeground.R, baseForeground.G, baseForeground.B);

        _iconText.Foreground = effectiveForeground;
        _contentText.Foreground = effectiveForeground;
        _iconText.IsVisible = !string.IsNullOrEmpty(IconGlyph);
        _contentText.IsVisible = isPaneOpen && !string.IsNullOrEmpty(Content);

        SetValue(CursorProperty, IsEnabled ? CursorType.Hand : null, BindingPriority.Template);
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ContentProperty))
        {
            _contentText.Text = Content;
            SyncVisualState();
        }
        else if (ReferenceEquals(change.Property, IconGlyphProperty))
        {
            _iconText.Text = IconGlyph;
            SyncVisualState();
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty))
        {
            _contentText.FontSize = FontSize;
        }
        else if (ReferenceEquals(change.Property, IsSelectedProperty))
        {
            UpdateIndicatorAnimation(IsSelected);
            SyncVisualState();
            OwnerNavigationView?.NotifyItemIsSelectedChanged(this);
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty))
        {
            if (!IsEnabled && _isPressed)
            {
                _isPressed = false;
                ReleasePointerCapture();
            }

            SyncVisualState();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        bool isPaneOpen = OwnerNavigationView?.IsPaneOpen ?? true;
        if (_iconText.IsVisible)
            _iconText.Measure(new(IconSlotWidth, ItemHeight));

        double desiredWidth = IconSlotWidth;
        if (isPaneOpen && _contentText.IsVisible)
        {
            double textAvailW = double.IsInfinity(availableSize.Width)
                ? double.PositiveInfinity
                : Math.Max(0, availableSize.Width - IconSlotWidth - RightTextPadding);
            _contentText.Measure(new(textAvailW, ItemHeight));
            desiredWidth = IconSlotWidth + _contentText.DesiredSize.Width + RightTextPadding;
        }

        double width = double.IsInfinity(availableSize.Width)
            ? desiredWidth
            : Math.Max(IconSlotWidth, availableSize.Width);
        return new(width, ItemHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_iconText.IsVisible)
        {
            double iconH = Math.Min(_iconText.DesiredSize.Height, finalSize.Height);
            double iconY = Math.Max(0, (finalSize.Height - iconH) * 0.5);
            _iconText.Arrange(new(0, iconY, Math.Min(IconSlotWidth, finalSize.Width), iconH));
        }

        if (_contentText.IsVisible)
        {
            double textX = IconSlotWidth;
            double textW = Math.Max(0, finalSize.Width - textX - RightTextPadding);
            double textH = Math.Min(_contentText.DesiredSize.Height, finalSize.Height);
            double textY = Math.Max(0, (finalSize.Height - textH) * 0.5);
            _contentText.Arrange(new(textX, textY, textW, textH));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        CornerRadius radius = new(6);

        var selectedBg = OwnerNavigationView?.SelectedItemBackground ?? Color.FromUInt32(0xFF383838);
        var hoverBg = OwnerNavigationView?.HoverItemBackground ?? Color.FromUInt32(0xFF2C2C2C);

        if (IsSelected)
            context.FillRoundedRectangle(rect, radius, selectedBg);
        else if (IsEnabled && (_isPressed || IsPointerOver))
            context.FillRoundedRectangle(rect, radius, hoverBg);

        // Fluent 风格 3px 圆角左侧激活指示条
        double indicatorProgress = Math.Clamp(GetValue(IndicatorProgressProperty), 0.0, 1.0);
        if (IsSelected && indicatorProgress > 0.0)
        {
            var indicatorColor = OwnerNavigationView?.ActiveIndicatorBrush ?? Color.FromUInt32(0xFF0078D4);
            double targetH = Math.Min(IndicatorHeight, Math.Max(4, rect.Height - 10));
            double indicatorH = targetH * indicatorProgress;
            if (indicatorH >= 0.5)
            {
                double indicatorY = (rect.Height - indicatorH) * 0.5;
                context.FillRoundedRectangle(
                    new(0, indicatorY, IndicatorWidth, indicatorH),
                    new(Math.Min(IndicatorWidth, indicatorH) * 0.5),
                    indicatorColor);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        SyncVisualState();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SyncVisualState();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left || !IsEnabled)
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

        if (IsEnabled && new Rect(Bounds.Size).Contains(e.LocalPosition))
        {
            OwnerNavigationView?.NotifyItemClicked(this);
            Click?.Invoke(this, EventArgs.Empty);
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
        => DrawFocusVisual(context, new(Bounds.Size), new(6));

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
                OwnerNavigationView?.NotifyItemClicked(this);
                Click?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;

            case Key.Up:
                OwnerNavigationView?.MoveFocusFromItem(this, -1);
                e.Handled = true;
                break;

            case Key.Down:
                OwnerNavigationView?.MoveFocusFromItem(this, 1);
                e.Handled = true;
                break;

            case Key.Home:
                OwnerNavigationView?.MoveFocusFromItem(this, -1, jumpToEdge: true);
                e.Handled = true;
                break;

            case Key.End:
                OwnerNavigationView?.MoveFocusFromItem(this, 1, jumpToEdge: true);
                e.Handled = true;
                break;
        }
    }

    private void UpdateIndicatorAnimation(bool isSelected)
    {
        _indicatorAnimation?.Stop(clearAnimationValue: true);
        _indicatorAnimation?.Dispose();
        _indicatorAnimation = null;

        if (!isSelected)
        {
            SetValue(IndicatorProgressProperty, 0.0);
            return;
        }

        SetValue(IndicatorProgressProperty, 1.0);
        if (VisualRoot is null)
            return;

        _indicatorAnimation = new(
            this,
            IndicatorProgressProperty,
            0.0,
            1.0,
            IndicatorDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _indicatorAnimation.Start();
    }

    /// <summary>
    /// 释放 <see cref="NavigationViewItem"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _indicatorAnimation?.Stop(clearAnimationValue: true);
            _indicatorAnimation?.Dispose();
            _indicatorAnimation = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}