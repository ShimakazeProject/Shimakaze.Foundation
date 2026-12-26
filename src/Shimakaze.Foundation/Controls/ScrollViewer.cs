using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 指定 <see cref="ScrollViewer"/> 在某个方向上的滚动能力与滚动条显示策略。
/// </summary>
public enum ScrollBarVisibility : byte
{
    /// <summary>
    /// 禁用该方向滚动，子元素受限于视口尺寸。
    /// </summary>
    Disabled,

    /// <summary>
    /// 允许滚动；仅当内容超出视口尺寸时显示滚动条。
    /// </summary>
    Auto,

    /// <summary>
    /// 允许滚动，但不绘制滚动条。
    /// </summary>
    Hidden,

    /// <summary>
    /// 允许滚动并始终显示滚动条。
    /// </summary>
    Visible,
}

/// <summary>
/// 表示可裁剪并滚动显示超大子内容的滚动视图容器，支持鼠标滚轮、滚动条滑块拖拽与轨道点击跳转。
/// </summary>
public class ScrollViewer : ContentElement
{
    private const double ScrollBarThickness = 12;
    private const double IdleThumbThickness = 4;
    private const double ExpandedThumbThickness = 7;
    private const double ThumbEdgeMargin = 2;
    private const double ThumbMargin = 3;
    private const double MinThumbLength = 28;
    private const double WheelStep = 48;

    /// <summary>
    /// 标识 <see cref="HorizontalScrollBarVisibility"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<ScrollBarVisibility> HorizontalScrollBarVisibilityProperty =
        FoundationProperty.Register<ScrollViewer, ScrollBarVisibility>(
            nameof(HorizontalScrollBarVisibility),
            ScrollBarVisibility.Disabled,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="VerticalScrollBarVisibility"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<ScrollBarVisibility> VerticalScrollBarVisibilityProperty =
        FoundationProperty.Register<ScrollViewer, ScrollBarVisibility>(
            nameof(VerticalScrollBarVisibility),
            ScrollBarVisibility.Auto,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HorizontalOffset"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        FoundationProperty.Register<ScrollViewer, double>(
            nameof(HorizontalOffset),
            0,
            PropertyMetadataOptions.AffectsArrange | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="VerticalOffset"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> VerticalOffsetProperty =
        FoundationProperty.Register<ScrollViewer, double>(
            nameof(VerticalOffset),
            0,
            PropertyMetadataOptions.AffectsArrange | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<ScrollViewer, Thickness>(
            nameof(Padding),
            Thickness.Zero,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BackgroundProperty =
        FoundationProperty.Register<ScrollViewer, Color?>(
            nameof(Background),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ScrollBarTrackBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ScrollBarTrackBrushProperty =
        FoundationProperty.Register<ScrollViewer, Color>(
            nameof(ScrollBarTrackBrush),
            Color.Transparent,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ScrollBarThumbBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ScrollBarThumbBrushProperty =
        FoundationProperty.Register<ScrollViewer, Color>(
            nameof(ScrollBarThumbBrush),
            Color.FromUInt32(0x70A0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ScrollBarThumbHoverBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ScrollBarThumbHoverBrushProperty =
        FoundationProperty.Register<ScrollViewer, Color>(
            nameof(ScrollBarThumbHoverBrush),
            Color.FromUInt32(0xB0A0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ScrollBarThumbDragBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ScrollBarThumbDragBrushProperty =
        FoundationProperty.Register<ScrollViewer, Color>(
            nameof(ScrollBarThumbDragBrush),
            Color.FromUInt32(0xE0C8C8C8),
            PropertyMetadataOptions.AffectsRender);

    private DragAxis _dragAxis;
    private double _dragStartPointer;
    private double _dragStartOffset;
    private bool _isVerticalBarHovered;
    private bool _isHorizontalBarHovered;

    /// <summary>
    /// 初始化 <see cref="ScrollViewer"/> 类的新实例。
    /// </summary>
    public ScrollViewer() => ClipToBounds = true;

    /// <summary>
    /// 获取或设置水平滚动条策略（默认 <see cref="ScrollBarVisibility.Disabled"/>）。
    /// </summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => GetValue(HorizontalScrollBarVisibilityProperty);
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>
    /// 获取或设置垂直滚动条策略（默认 <see cref="ScrollBarVisibility.Auto"/>）。
    /// </summary>
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => GetValue(VerticalScrollBarVisibilityProperty);
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>
    /// 获取或设置当前水平滚动偏移量（DIP）。
    /// </summary>
    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, Math.Clamp(value, 0, ScrollableWidth));
    }

    /// <summary>
    /// 获取或设置当前垂直滚动偏移量（DIP）。
    /// </summary>
    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, Math.Clamp(value, 0, ScrollableHeight));
    }

    /// <summary>
    /// 获取或设置视口内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置滚动区域背景填充色。
    /// </summary>
    public Color? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置滚动条悬停或拖拽时的轨道背景色。
    /// </summary>
    public Color ScrollBarTrackBrush
    {
        get => GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置滚动条滑块默认状态下的填充色。
    /// </summary>
    public Color ScrollBarThumbBrush
    {
        get => GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置滚动条滑块悬停状态下的填充色。
    /// </summary>
    public Color ScrollBarThumbHoverBrush
    {
        get => GetValue(ScrollBarThumbHoverBrushProperty);
        set => SetValue(ScrollBarThumbHoverBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置滚动条滑块拖拽状态下的填充色。
    /// </summary>
    public Color ScrollBarThumbDragBrush
    {
        get => GetValue(ScrollBarThumbDragBrushProperty);
        set => SetValue(ScrollBarThumbDragBrushProperty, value);
    }

    /// <summary>
    /// 获取内容的完整逻辑尺寸。
    /// </summary>
    public Size Extent { get; private set; }

    /// <summary>
    /// 获取当前可视区域（扣除内边距后）的逻辑尺寸。
    /// </summary>
    public Size Viewport { get; private set; }

    /// <summary>
    /// 获取水平方向可滚动的最大距离。
    /// </summary>
    public double ScrollableWidth => Math.Max(0, Extent.Width - Viewport.Width);

    /// <summary>
    /// 获取垂直方向可滚动的最大距离。
    /// </summary>
    public double ScrollableHeight => Math.Max(0, Extent.Height - Viewport.Height);

    /// <summary>
    /// 滚动可视区域以确保指定的后代元素完整进入当前视口。
    /// </summary>
    public void BringIntoView(UIElement target)
    {
        if (Content is null
            || target.Bounds.Width <= 0
            || target.Bounds.Height <= 0)
        {
            return;
        }

        double x = 0;
        double y = 0;
        bool isDescendant = false;
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (ReferenceEquals(current, this))
            {
                isDescendant = true;
                break;
            }

            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        if (!isDescendant)
            return;

        const double margin = 8;
        var padding = Padding;

        if (CanScrollVertically
            && ScrollableHeight > 0.5)
        {
            double viewTop = padding.Top + margin;
            double viewBottom = Math.Max(viewTop, Bounds.Height - padding.Bottom - margin);
            double targetTop = y;
            double targetBottom = y + target.Bounds.Height;

            if (targetTop < viewTop)
                VerticalOffset = Math.Clamp(VerticalOffset - (viewTop - targetTop), 0, ScrollableHeight);
            else if (targetBottom > viewBottom)
                VerticalOffset = Math.Clamp(VerticalOffset + (targetBottom - viewBottom), 0, ScrollableHeight);
        }

        if (CanScrollHorizontally
            && ScrollableWidth > 0.5)
        {
            double viewLeft = padding.Left + margin;
            double viewRight = Math.Max(viewLeft, Bounds.Width - padding.Right - margin);
            double targetLeft = x;
            double targetRight = x + target.Bounds.Width;

            if (targetLeft < viewLeft)
                HorizontalOffset = Math.Clamp(HorizontalOffset - (viewLeft - targetLeft), 0, ScrollableWidth);
            else if (targetRight > viewRight)
                HorizontalOffset = Math.Clamp(HorizontalOffset + (targetRight - viewRight), 0, ScrollableWidth);
        }
    }

    private bool CanScrollHorizontally => HorizontalScrollBarVisibility is not ScrollBarVisibility.Disabled;

    private bool CanScrollVertically => VerticalScrollBarVisibility is not ScrollBarVisibility.Disabled;

    private bool ShowVerticalBar
        => VerticalScrollBarVisibility is ScrollBarVisibility.Visible
            || (VerticalScrollBarVisibility is ScrollBarVisibility.Auto && ScrollableHeight > 0.5);

    private bool ShowHorizontalBar
        => HorizontalScrollBarVisibility is ScrollBarVisibility.Visible
            || (HorizontalScrollBarVisibility is ScrollBarVisibility.Auto && ScrollableWidth > 0.5);

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var padding = Padding;
        var innerAvailable = availableSize.Deflate(padding);

        if (Content is null || !Content.IsVisible)
        {
            Extent = Size.Empty;
            Viewport = new(
                double.IsInfinity(innerAvailable.Width) ? 0 : innerAvailable.Width,
                double.IsInfinity(innerAvailable.Height) ? 0 : innerAvailable.Height);
            return new(padding.Horizontal, padding.Vertical);
        }

        double childAvailableW = CanScrollHorizontally ? double.PositiveInfinity : innerAvailable.Width;
        double childAvailableH = CanScrollVertically ? double.PositiveInfinity : innerAvailable.Height;
        Content.Measure(new(childAvailableW, childAvailableH));

        Extent = Content.DesiredSize;
        double desiredW = double.IsInfinity(innerAvailable.Width)
            ? Extent.Width
            : Math.Min(innerAvailable.Width, Extent.Width);
        double desiredH = double.IsInfinity(innerAvailable.Height)
            ? Extent.Height
            : Math.Min(innerAvailable.Height, Extent.Height);

        return new Size(desiredW, desiredH).Inflate(padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var padding = Padding;
        var innerRect = new Rect(finalSize).Deflate(padding);
        Viewport = innerRect.Size;

        double clampedX = Math.Clamp(HorizontalOffset, 0, ScrollableWidth);
        double clampedY = Math.Clamp(VerticalOffset, 0, ScrollableHeight);
        if (!clampedX.Equals(HorizontalOffset))
            SetValue(HorizontalOffsetProperty, clampedX);

        if (!clampedY.Equals(VerticalOffset))
            SetValue(VerticalOffsetProperty, clampedY);

        if (Content is not null && Content.IsVisible)
        {
            double contentW = CanScrollHorizontally ? Math.Max(Viewport.Width, Extent.Width) : Viewport.Width;
            double contentH = CanScrollVertically ? Math.Max(Viewport.Height, Extent.Height) : Viewport.Height;
            Content.Arrange(new(innerRect.X - clampedX, innerRect.Y - clampedY, contentW, contentH));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        if (Background is { } background)
            context.FillRectangle(new(Bounds.Size), background);
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        if (ShowVerticalBar)
        {
            var track = GetVerticalTrackRect();
            bool isActive = _dragAxis is DragAxis.Vertical
                || _isVerticalBarHovered;
            if (isActive && ScrollBarTrackBrush.A > 0)
                context.FillRoundedRectangle(track, new(ScrollBarThickness * 0.5), ScrollBarTrackBrush);

            var hitThumb = GetVerticalThumbRect(track);
            double thumbThickness = isActive ? ExpandedThumbThickness : IdleThumbThickness;
            double thumbX = track.Right - ThumbEdgeMargin - thumbThickness;
            Rect renderThumb = new(thumbX, hitThumb.Y, thumbThickness, hitThumb.Height);

            var thumbColor = _dragAxis is DragAxis.Vertical
                ? ScrollBarThumbDragBrush
                : _isVerticalBarHovered
                    ? ScrollBarThumbHoverBrush
                    : ScrollBarThumbBrush;
            context.FillRoundedRectangle(renderThumb, new(thumbThickness * 0.5), thumbColor);
        }

        if (ShowHorizontalBar)
        {
            var track = GetHorizontalTrackRect();
            bool isActive = _dragAxis is DragAxis.Horizontal
                || _isHorizontalBarHovered;
            if (isActive && ScrollBarTrackBrush.A > 0)
                context.FillRoundedRectangle(track, new(ScrollBarThickness * 0.5), ScrollBarTrackBrush);

            var hitThumb = GetHorizontalThumbRect(track);
            double thumbThickness = isActive ? ExpandedThumbThickness : IdleThumbThickness;
            double thumbY = track.Bottom - ThumbEdgeMargin - thumbThickness;
            Rect renderThumb = new(hitThumb.X, thumbY, hitThumb.Width, thumbThickness);

            var thumbColor = _dragAxis is DragAxis.Horizontal
                ? ScrollBarThumbDragBrush
                : _isHorizontalBarHovered
                    ? ScrollBarThumbHoverBrush
                    : ScrollBarThumbBrush;
            context.FillRoundedRectangle(renderThumb, new(thumbThickness * 0.5), thumbColor);
        }
    }

    /// <inheritdoc />
    protected override bool InterceptHitTest(Point localPoint)
    {
        if (ShowVerticalBar && GetVerticalTrackRect().Contains(localPoint))
            return true;

        if (ShowHorizontalBar && GetHorizontalTrackRect().Contains(localPoint))
            return true;

        return false;
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        bool shiftHeld = (e.Modifiers & KeyModifiers.Shift) is not 0;
        bool scrolled = false;

        if (CanScrollVertically && !shiftHeld && e.DeltaY is not 0 && ScrollableHeight > 0)
        {
            double nextY = Math.Clamp(VerticalOffset - (e.DeltaY * WheelStep), 0, ScrollableHeight);
            if (!nextY.Equals(VerticalOffset))
            {
                VerticalOffset = nextY;
                scrolled = true;
            }
        }

        if (CanScrollHorizontally && ScrollableWidth > 0)
        {
            double delta = shiftHeld && e.DeltaX is 0 ? e.DeltaY : e.DeltaX;
            if (delta is 0 && !CanScrollVertically)
                delta = e.DeltaY;

            if (delta is not 0)
            {
                double nextX = Math.Clamp(HorizontalOffset - (delta * WheelStep), 0, ScrollableWidth);
                if (!nextX.Equals(HorizontalOffset))
                {
                    HorizontalOffset = nextX;
                    scrolled = true;
                }
            }
        }

        if (scrolled)
            e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_dragAxis is DragAxis.Vertical)
        {
            var track = GetVerticalTrackRect();
            var thumb = GetVerticalThumbRect(track);
            double movableTrack = Math.Max(1, track.Height - thumb.Height);
            double deltaPointer = e.LocalPosition.Y - _dragStartPointer;
            VerticalOffset = _dragStartOffset + (deltaPointer / movableTrack * ScrollableHeight);
            e.Handled = true;
            return;
        }

        if (_dragAxis is DragAxis.Horizontal)
        {
            var track = GetHorizontalTrackRect();
            var thumb = GetHorizontalThumbRect(track);
            double movableTrack = Math.Max(1, track.Width - thumb.Width);
            double deltaPointer = e.LocalPosition.X - _dragStartPointer;
            HorizontalOffset = _dragStartOffset + (deltaPointer / movableTrack * ScrollableWidth);
            e.Handled = true;
            return;
        }

        bool vHover = ShowVerticalBar && GetVerticalTrackRect().Contains(e.LocalPosition);
        bool hHover = ShowHorizontalBar && GetHorizontalTrackRect().Contains(e.LocalPosition);
        if (vHover != _isVerticalBarHovered || hHover != _isHorizontalBarHovered)
        {
            _isVerticalBarHovered = vHover;
            _isHorizontalBarHovered = hHover;
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_isVerticalBarHovered || _isHorizontalBarHovered)
        {
            _isVerticalBarHovered = false;
            _isHorizontalBarHovered = false;
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        if (ShowVerticalBar && ScrollableHeight > 0)
        {
            var track = GetVerticalTrackRect();
            if (track.Contains(e.LocalPosition))
            {
                var thumb = GetVerticalThumbRect(track);
                if (!thumb.Contains(e.LocalPosition))
                {
                    double movableTrack = Math.Max(1, track.Height - thumb.Height);
                    double targetThumbTop = Math.Clamp(
                        e.LocalPosition.Y - track.Y - (thumb.Height * 0.5),
                        0,
                        movableTrack);
                    VerticalOffset = targetThumbTop / movableTrack * ScrollableHeight;
                }

                _dragAxis = DragAxis.Vertical;
                _dragStartPointer = e.LocalPosition.Y;
                _dragStartOffset = VerticalOffset;
                CapturePointer();
                InvalidateVisual();
                e.Handled = true;
                return;
            }
        }

        if (ShowHorizontalBar && ScrollableWidth > 0)
        {
            var track = GetHorizontalTrackRect();
            if (track.Contains(e.LocalPosition))
            {
                var thumb = GetHorizontalThumbRect(track);
                if (!thumb.Contains(e.LocalPosition))
                {
                    double movableTrack = Math.Max(1, track.Width - thumb.Width);
                    double targetThumbLeft = Math.Clamp(
                        e.LocalPosition.X - track.X - (thumb.Width * 0.5),
                        0,
                        movableTrack);
                    HorizontalOffset = targetThumbLeft / movableTrack * ScrollableWidth;
                }

                _dragAxis = DragAxis.Horizontal;
                _dragStartPointer = e.LocalPosition.X;
                _dragStartOffset = HorizontalOffset;
                CapturePointer();
                InvalidateVisual();
                e.Handled = true;
            }
        }
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || _dragAxis is DragAxis.None)
            return;

        _dragAxis = DragAxis.None;
        ReleasePointerCapture();
        InvalidateVisual();
        e.Handled = true;
    }

    private Rect GetVerticalTrackRect()
    {
        double bottomReserve = ShowHorizontalBar ? ScrollBarThickness : 0;
        double height = Math.Max(0, Bounds.Height - bottomReserve);
        return new(Math.Max(0, Bounds.Width - ScrollBarThickness), 0, ScrollBarThickness, height);
    }

    private Rect GetHorizontalTrackRect()
    {
        double rightReserve = ShowVerticalBar ? ScrollBarThickness : 0;
        double width = Math.Max(0, Bounds.Width - rightReserve);
        return new(0, Math.Max(0, Bounds.Height - ScrollBarThickness), width, ScrollBarThickness);
    }

    private Rect GetVerticalThumbRect(Rect track)
    {
        double innerHeight = Math.Max(0, track.Height - (ThumbMargin * 2));
        double thumbWidth = Math.Max(2, track.Width - (ThumbMargin * 2));
        if (Extent.Height <= 0 || ScrollableHeight <= 0)
            return new(track.X + ThumbMargin, track.Y + ThumbMargin, thumbWidth, innerHeight);

        double ratio = Math.Clamp(Viewport.Height / Extent.Height, 0, 1);
        double thumbHeight = Math.Clamp(innerHeight * ratio, Math.Min(MinThumbLength, innerHeight), innerHeight);
        double movable = Math.Max(0, innerHeight - thumbHeight);
        double progress = Math.Clamp(VerticalOffset / ScrollableHeight, 0, 1);
        return new(track.X + ThumbMargin, track.Y + ThumbMargin + (movable * progress), thumbWidth, thumbHeight);
    }

    private Rect GetHorizontalThumbRect(Rect track)
    {
        double innerWidth = Math.Max(0, track.Width - (ThumbMargin * 2));
        double thumbHeight = Math.Max(2, track.Height - (ThumbMargin * 2));
        if (Extent.Width <= 0 || ScrollableWidth <= 0)
            return new(track.X + ThumbMargin, track.Y + ThumbMargin, innerWidth, thumbHeight);

        double ratio = Math.Clamp(Viewport.Width / Extent.Width, 0, 1);
        double thumbWidth = Math.Clamp(innerWidth * ratio, Math.Min(MinThumbLength, innerWidth), innerWidth);
        double movable = Math.Max(0, innerWidth - thumbWidth);
        double progress = Math.Clamp(HorizontalOffset / ScrollableWidth, 0, 1);
        return new(track.X + ThumbMargin + (movable * progress), track.Y + ThumbMargin, thumbWidth, thumbHeight);
    }

    private enum DragAxis : byte
    {
        None,
        Vertical,
        Horizontal,
    }
}