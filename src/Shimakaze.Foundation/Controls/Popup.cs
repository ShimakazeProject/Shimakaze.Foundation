using System;
using System.Diagnostics.CodeAnalysis;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 指定 <see cref="Popup"/> 相对于定位目标的弹出方位。
/// </summary>
public enum PlacementMode : byte
{
    /// <summary>
    /// 弹出在定位目标的正下方。
    /// </summary>
    Bottom,

    /// <summary>
    /// 弹出在定位目标的正上方。
    /// </summary>
    Top,

    /// <summary>
    /// 弹出在定位目标的左侧。
    /// </summary>
    Left,

    /// <summary>
    /// 弹出在定位目标的右侧。
    /// </summary>
    Right,

    /// <summary>
    /// 居中对齐于定位目标（或窗口视口）。
    /// </summary>
    Center,
}

/// <summary>
/// 表示依托窗口 <see cref="OverlayLayer"/> 显示的轻量弹出层控件，
/// 支持相对目标定位、偏移量、自动视口边界钳制与点击外部轻量关闭。
/// </summary>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "弹出层动画在关闭、替换或自然完成时自动停止并释放，避免使持有 Popup 字段的复合控件产生破坏性 API 变更。")]
public class Popup : UIElement
{
    private const double EntranceSlideOffset = 8;

    private static readonly TimeSpan OpenAnimationDuration = TimeSpan.FromMilliseconds(140);
    private static readonly TimeSpan CloseAnimationDuration = TimeSpan.FromMilliseconds(120);

    /// <summary>
    /// 标识 <see cref="IsOpen"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        FoundationProperty.Register<Popup, bool>(
            nameof(IsOpen),
            false);

    /// <summary>
    /// 标识 <see cref="PlacementMode"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<PlacementMode> PlacementModeProperty =
        FoundationProperty.Register<Popup, PlacementMode>(
            nameof(PlacementMode),
            PlacementMode.Bottom);

    /// <summary>
    /// 标识 <see cref="HorizontalOffset"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        FoundationProperty.Register<Popup, double>(
            nameof(HorizontalOffset),
            0);

    /// <summary>
    /// 标识 <see cref="VerticalOffset"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> VerticalOffsetProperty =
        FoundationProperty.Register<Popup, double>(
            nameof(VerticalOffset),
            0);

    /// <summary>
    /// 标识 <see cref="IsLightDismissEnabled"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        FoundationProperty.Register<Popup, bool>(
            nameof(IsLightDismissEnabled),
            true);

    /// <summary>
    /// 标识 <see cref="ShowArrow"/> 样式属性（启用后在朝向定位目标的一侧绘制指向尖角）。
    /// </summary>
    public static readonly StyledProperty<bool> ShowArrowProperty =
        FoundationProperty.Register<Popup, bool>(
            nameof(ShowArrow),
            false);

    /// <summary>
    /// 标识 <see cref="ArrowSize"/> 样式属性（尖角高度，逻辑像素）。
    /// </summary>
    public static readonly StyledProperty<double> ArrowSizeProperty =
        FoundationProperty.Register<Popup, double>(
            nameof(ArrowSize),
            8.0,
            PropertyMetadataOptions.None,
            static (_, value) => Math.Clamp(value, 4.0, 24.0));

    /// <summary>
    /// 标识 <see cref="ArrowFill"/> 样式属性；为 <see langword="null"/> 时自动沿用 <see cref="Child"/> 边框的背景色。
    /// </summary>
    public static readonly StyledProperty<Color?> ArrowFillProperty =
        FoundationProperty.Register<Popup, Color?>(
            nameof(ArrowFill),
            null);

    /// <summary>
    /// 标识 <see cref="ArrowBorderBrush"/> 样式属性；为 <see langword="null"/> 时自动沿用 <see cref="Child"/> 边框的描边色。
    /// </summary>
    public static readonly StyledProperty<Color?> ArrowBorderBrushProperty =
        FoundationProperty.Register<Popup, Color?>(
            nameof(ArrowBorderBrush),
            null);

    private OverlayLayer? _activeLayer;
    private UIElement? _activeOverlayElement;
    private PopupArrowHost? _arrowHost;
    private PropertyAnimation<double>? _activeOpacityAnimation;
    private PropertyAnimation<double>? _activeOffsetAnimation;
    private bool _isClosing;

    /// <summary>
    /// 在弹出层打开并挂载到 <see cref="OverlayLayer"/> 后发生。
    /// </summary>
    public event EventHandler? Opened;

    /// <summary>
    /// 在弹出层关闭并从 <see cref="OverlayLayer"/> 移除后发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 获取或设置一个值，指示弹出层当前是否处于打开状态。
    /// </summary>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>
    /// 获取或设置弹出层承载的内容元素。
    /// </summary>
    public UIElement? Child
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            if (IsOpen)
            {
                DetachFromOverlay();
                AttachToOverlay();
            }
        }
    }

    /// <summary>
    /// 获取或设置用于计算弹出位置的目标视觉元素；未设置时回落到逻辑/视觉父节点或窗口视口。
    /// </summary>
    public Visual? PlacementTarget
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            _activeLayer?.InvalidateArrange();
        }
    }

    /// <summary>
    /// 获取或设置显式的窗口坐标系锚点矩形（设置后优先于 <see cref="PlacementTarget"/> 的边界）。
    /// </summary>
    public Rect? PlacementRect
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            _activeLayer?.InvalidateArrange();
        }
    }

    /// <summary>
    /// 获取或设置弹出层相对于定位目标的方位，默认为 <see cref="PlacementMode.Bottom"/>。
    /// </summary>
    public PlacementMode PlacementMode
    {
        get => GetValue(PlacementModeProperty);
        set => SetValue(PlacementModeProperty, value);
    }

    /// <summary>
    /// 获取或设置弹出层在水平方向上的逻辑像素偏移量。
    /// </summary>
    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    /// <summary>
    /// 获取或设置弹出层在垂直方向上的逻辑像素偏移量。
    /// </summary>
    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示点击弹出层外部区域时是否自动关闭，默认为 <see langword="true"/>。
    /// </summary>
    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否在弹出层朝向定位目标的一侧绘制指向尖角，默认为 <see langword="false"/>。
    /// </summary>
    public bool ShowArrow
    {
        get => GetValue(ShowArrowProperty);
        set => SetValue(ShowArrowProperty, value);
    }

    /// <summary>
    /// 获取或设置指向尖角的高度（逻辑像素，默认 8）。
    /// </summary>
    public double ArrowSize
    {
        get => GetValue(ArrowSizeProperty);
        set => SetValue(ArrowSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置指向尖角的填充色；为 <see langword="null"/> 时自动从 <see cref="Child"/>（若为 <see cref="Border"/>）继承背景色。
    /// </summary>
    public Color? ArrowFill
    {
        get => GetValue(ArrowFillProperty);
        set => SetValue(ArrowFillProperty, value);
    }

    /// <summary>
    /// 获取或设置指向尖角的描边色；为 <see langword="null"/> 时自动从 <see cref="Child"/>（若为 <see cref="Border"/>）继承边框色。
    /// </summary>
    public Color? ArrowBorderBrush
    {
        get => GetValue(ArrowBorderBrushProperty);
        set => SetValue(ArrowBorderBrushProperty, value);
    }

    /// <summary>
    /// 打开弹出层。
    /// </summary>
    public void Open() => IsOpen = true;

    /// <summary>
    /// 关闭弹出层。
    /// </summary>
    public void Close() => IsOpen = false;

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsOpenProperty))
        {
            if (IsOpen)
            {
                if (_isClosing
                    && _activeLayer is not null
                    && _activeOverlayElement is not null)
                {
                    _isClosing = false;
                    StartOpenAnimation(_activeOverlayElement, fromCurrentState: true);
                    Opened?.Invoke(this, EventArgs.Empty);
                }
                else if (AttachToOverlay())
                {
                    Opened?.Invoke(this, EventArgs.Empty);
                }
            }
            else
            {
                BeginClose();
            }
        }
        else if (ReferenceEquals(change.Property, PlacementModeProperty)
            || ReferenceEquals(change.Property, HorizontalOffsetProperty)
            || ReferenceEquals(change.Property, VerticalOffsetProperty))
        {
            _activeLayer?.InvalidateArrange();
        }
        else if ((ReferenceEquals(change.Property, IsLightDismissEnabledProperty)
                || ReferenceEquals(change.Property, ShowArrowProperty))
            && IsOpen)
        {
            DetachFromOverlay();
            AttachToOverlay();
        }
        else if (ReferenceEquals(change.Property, ArrowSizeProperty)
            || ReferenceEquals(change.Property, ArrowFillProperty)
            || ReferenceEquals(change.Property, ArrowBorderBrushProperty))
        {
            _arrowHost?.InvalidateMeasure();
            _arrowHost?.InvalidateVisual();
            _activeLayer?.InvalidateArrange();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) => Size.Empty;

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize) => Size.Empty;

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint) => false;

    private bool AttachToOverlay()
    {
        if (Child is null)
            return false;

        var layer = ResolveOverlayLayer();
        if (layer is null)
            return false;

        _activeLayer = layer;
        if (ShowArrow && PlacementMode is not PlacementMode.Center)
        {
            PopupArrowHost host = new(this, Child);
            _arrowHost = host;
            _activeOverlayElement = host;
        }
        else
        {
            _arrowHost = null;
            _activeOverlayElement = Child;
        }

        layer.Add(
            _activeOverlayElement,
            isModal: false,
            isLightDismiss: IsLightDismissEnabled,
            arrangeCallback: ComputePlacementRect,
            onDismiss: OnLightDismiss);

        StartOpenAnimation(_activeOverlayElement);
        return true;
    }

    private bool DetachFromOverlay()
    {
        _isClosing = false;
        StopActiveAnimations(clearAnimationValue: true);

        if (_activeOverlayElement is not null)
        {
            _activeOverlayElement.Opacity = 1.0;
            _activeOverlayElement.RenderOffsetX = 0.0;
            _activeOverlayElement.RenderOffsetY = 0.0;
        }

        if (_activeLayer is null
            || _activeOverlayElement is null)
        {
            _activeLayer = null;
            _activeOverlayElement = null;
            _arrowHost?.DetachChild();
            _arrowHost = null;
            return false;
        }

        bool removed = _activeLayer.Remove(_activeOverlayElement);
        _arrowHost?.DetachChild();
        _arrowHost = null;
        _activeLayer = null;
        _activeOverlayElement = null;
        return removed;
    }

    private void BeginClose()
    {
        if (_activeLayer is null
            || _activeOverlayElement is null)
        {
            return;
        }

        if (_activeOverlayElement.VisualRoot is null)
        {
            if (DetachFromOverlay())
                Closed?.Invoke(this, EventArgs.Empty);

            return;
        }

        StartCloseAnimation(_activeOverlayElement);
    }

    private (StyledProperty<double> OffsetProperty, double HiddenOffset) GetSlideParameters() => PlacementMode switch
    {
        PlacementMode.Top => (RenderOffsetYProperty, EntranceSlideOffset),
        PlacementMode.Left => (RenderOffsetXProperty, EntranceSlideOffset),
        PlacementMode.Right => (RenderOffsetXProperty, -EntranceSlideOffset),
        _ => (RenderOffsetYProperty, -EntranceSlideOffset),
    };

    private void StartOpenAnimation(UIElement element, bool fromCurrentState = false)
    {
        if (element.VisualRoot is null)
        {
            StopActiveAnimations(clearAnimationValue: true);
            element.Opacity = 1.0;
            element.RenderOffsetX = 0.0;
            element.RenderOffsetY = 0.0;
            return;
        }

        (var offsetProperty, double hiddenOffset) = GetSlideParameters();
        double startOpacity = fromCurrentState ? element.Opacity : 0.0;
        double startOffset = fromCurrentState ? element.GetValue(offsetProperty) : hiddenOffset;

        StopActiveAnimations(clearAnimationValue: false);

        _activeOpacityAnimation = new(
            element,
            OpacityProperty,
            startOpacity,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _activeOffsetAnimation = new(
            element,
            offsetProperty,
            startOffset,
            0.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _activeOpacityAnimation.Start();
        _activeOffsetAnimation.Start();
    }

    private void StartCloseAnimation(UIElement element)
    {
        _isClosing = true;

        (var offsetProperty, double targetOffset) = GetSlideParameters();
        double startOpacity = element.Opacity;
        double startOffset = element.GetValue(offsetProperty);

        StopActiveAnimations(clearAnimationValue: false);

        PropertyAnimation<double> opacityAnimation = new(
            element,
            OpacityProperty,
            startOpacity,
            0.0,
            CloseAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        PropertyAnimation<double> offsetAnimation = new(
            element,
            offsetProperty,
            startOffset,
            targetOffset,
            CloseAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };

        opacityAnimation.Completed += (_, _) =>
        {
            if (!_isClosing
                || IsOpen)
            {
                return;
            }

            if (DetachFromOverlay())
                Closed?.Invoke(this, EventArgs.Empty);
        };

        _activeOpacityAnimation = opacityAnimation;
        _activeOffsetAnimation = offsetAnimation;
        opacityAnimation.Start();
        offsetAnimation.Start();
    }

    private void StopActiveAnimations(bool clearAnimationValue)
    {
        _activeOpacityAnimation?.Stop(clearAnimationValue);
        _activeOpacityAnimation?.Dispose();
        _activeOpacityAnimation = null;

        _activeOffsetAnimation?.Stop(clearAnimationValue);
        _activeOffsetAnimation?.Dispose();
        _activeOffsetAnimation = null;
    }

    private void OnLightDismiss() => IsOpen = false;

    private OverlayLayer? ResolveOverlayLayer()
    {
        if (PlacementTarget is not null)
        {
            var targetLayer = OverlayLayer.GetOverlayLayer(PlacementTarget);
            if (targetLayer is not null)
                return targetLayer;
        }

        return OverlayLayer.GetOverlayLayer(this);
    }

    private Rect ComputePlacementRect(Size viewportSize, Size desiredSize)
    {
        var targetRect = PlacementRect is { } explicitRect
            ? explicitRect
            : PlacementTarget is { } target
                ? OverlayLayer.GetBoundsInWindow(target)
                : VisualParent is { } parent
                    ? OverlayLayer.GetBoundsInWindow(parent)
                    : new(viewportSize);

        double width = Math.Min(desiredSize.Width, viewportSize.Width);
        double height = Math.Min(desiredSize.Height, viewportSize.Height);

        double x;
        double y;
        var resolvedMode = PlacementMode;
        switch (PlacementMode)
        {
            case PlacementMode.Top:
                x = targetRect.X + ((targetRect.Width - width) * 0.5);
                y = targetRect.Y - height;
                if (y < 0
                    && targetRect.Bottom + height <= viewportSize.Height)
                {
                    y = targetRect.Bottom;
                    resolvedMode = PlacementMode.Bottom;
                }

                break;

            case PlacementMode.Left:
                x = targetRect.X - width;
                y = targetRect.Y + ((targetRect.Height - height) * 0.5);
                if (x < 0
                    && targetRect.Right + width <= viewportSize.Width)
                {
                    x = targetRect.Right;
                    resolvedMode = PlacementMode.Right;
                }

                break;

            case PlacementMode.Right:
                x = targetRect.Right;
                y = targetRect.Y + ((targetRect.Height - height) * 0.5);
                if (x + width > viewportSize.Width
                    && targetRect.X - width >= 0)
                {
                    x = targetRect.X - width;
                    resolvedMode = PlacementMode.Left;
                }

                break;

            case PlacementMode.Center:
                x = targetRect.X + ((targetRect.Width - width) * 0.5);
                y = targetRect.Y + ((targetRect.Height - height) * 0.5);
                break;

            default:
                x = ShowArrow
                    ? targetRect.X + ((targetRect.Width - width) * 0.5)
                    : targetRect.X;
                y = targetRect.Bottom;
                if (y + height > viewportSize.Height
                    && targetRect.Y - height >= 0)
                {
                    y = targetRect.Y - height;
                    resolvedMode = PlacementMode.Top;
                }

                break;
        }

        x += HorizontalOffset;
        y += VerticalOffset;

        double maxX = Math.Max(0, viewportSize.Width - width);
        double maxY = Math.Max(0, viewportSize.Height - height);
        Rect finalRect = new(
            Math.Clamp(x, 0, maxX),
            Math.Clamp(y, 0, maxY),
            width,
            height);

        if (_arrowHost is not null)
        {
            double targetCenter = resolvedMode is PlacementMode.Left or PlacementMode.Right
                ? targetRect.Y + (targetRect.Height * 0.5) - finalRect.Y
                : targetRect.X + (targetRect.Width * 0.5) - finalRect.X;
            _arrowHost.UpdateArrowGeometry(resolvedMode, targetCenter);
        }

        return finalRect;
    }

    private sealed class PopupArrowHost : UIElement
    {
        private readonly Popup _owner;
        private UIElement? _content;
        private PlacementMode _resolvedSide;
        private double _arrowCenterOffset;

        public PopupArrowHost(Popup owner, UIElement content)
        {
            _owner = owner;
            _content = content;
            _resolvedSide = owner.PlacementMode;
            AddVisualChild(content);
        }

        public void DetachChild()
        {
            if (_content is null)
                return;

            RemoveVisualChild(_content);
            _content = null;
        }

        public void UpdateArrowGeometry(PlacementMode resolvedSide, double arrowCenterOffset)
        {
            if (_resolvedSide == resolvedSide
                && Math.Abs(_arrowCenterOffset - arrowCenterOffset) < 0.25)
            {
                return;
            }

            bool sideChanged = _resolvedSide != resolvedSide;
            _resolvedSide = resolvedSide;
            _arrowCenterOffset = arrowCenterOffset;
            if (sideChanged)
                InvalidateMeasure();

            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (_content is null || !_content.IsVisible)
                return Size.Empty;

            double arrow = _owner.ArrowSize;
            bool isHorizontal = _resolvedSide is PlacementMode.Left or PlacementMode.Right;
            Size childAvail = isHorizontal
                ? new(Math.Max(0, availableSize.Width - arrow), availableSize.Height)
                : new(availableSize.Width, Math.Max(0, availableSize.Height - arrow));
            _content.Measure(childAvail);

            return isHorizontal
                ? new(_content.DesiredSize.Width + arrow, _content.DesiredSize.Height)
                : new(_content.DesiredSize.Width, _content.DesiredSize.Height + arrow);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_content is null || !_content.IsVisible)
                return finalSize;

            double arrow = _owner.ArrowSize;
            Rect childRect = _resolvedSide switch
            {
                PlacementMode.Top => new(0, 0, finalSize.Width, Math.Max(0, finalSize.Height - arrow)),
                PlacementMode.Left => new(0, 0, Math.Max(0, finalSize.Width - arrow), finalSize.Height),
                PlacementMode.Right => new(arrow, 0, Math.Max(0, finalSize.Width - arrow), finalSize.Height),
                _ => new(0, arrow, finalSize.Width, Math.Max(0, finalSize.Height - arrow)),
            };

            _content.Arrange(childRect);
            return finalSize;
        }

        protected override void OnRenderOverlay(DrawingContext context)
        {
            if (_content is null || _resolvedSide is PlacementMode.Center)
                return;

            var border = _content as Border;
            var fill = _owner.ArrowFill
                ?? border?.Background
                ?? Color.FromUInt32(0xFF2C2C2C);
            var stroke = _owner.ArrowBorderBrush
                ?? border?.BorderBrush;
            double strokeThickness = border is not null
                ? Math.Max(1.0, border.BorderThickness)
                : 1.0;

            double arrow = _owner.ArrowSize;
            double halfBase = arrow;
            double safeInset = (border is { CornerRadius.HasRadius: true } ? Math.Max(border.CornerRadius.TopLeft, 8.0) : 8.0) + halfBase;

            Point tip;
            Point baseStart;
            Point baseEnd;
            switch (_resolvedSide)
            {
                case PlacementMode.Top:
                    {
                        double cx = Math.Clamp(_arrowCenterOffset, safeInset, Math.Max(safeInset, Bounds.Width - safeInset));
                        double baseY = Math.Max(0, Bounds.Height - arrow - strokeThickness);
                        tip = new(cx, Bounds.Height);
                        baseStart = new(cx - halfBase, baseY);
                        baseEnd = new(cx + halfBase, baseY);
                        break;
                    }

                case PlacementMode.Left:
                    {
                        double cy = Math.Clamp(_arrowCenterOffset, safeInset, Math.Max(safeInset, Bounds.Height - safeInset));
                        double baseX = Math.Max(0, Bounds.Width - arrow - strokeThickness);
                        tip = new(Bounds.Width, cy);
                        baseStart = new(baseX, cy - halfBase);
                        baseEnd = new(baseX, cy + halfBase);
                        break;
                    }

                case PlacementMode.Right:
                    {
                        double cy = Math.Clamp(_arrowCenterOffset, safeInset, Math.Max(safeInset, Bounds.Height - safeInset));
                        double baseX = arrow + strokeThickness;
                        tip = new(0, cy);
                        baseStart = new(baseX, cy - halfBase);
                        baseEnd = new(baseX, cy + halfBase);
                        break;
                    }

                default:
                    {
                        double cx = Math.Clamp(_arrowCenterOffset, safeInset, Math.Max(safeInset, Bounds.Width - safeInset));
                        double baseY = arrow + strokeThickness;
                        tip = new(cx, 0);
                        baseStart = new(cx - halfBase, baseY);
                        baseEnd = new(cx + halfBase, baseY);
                        break;
                    }
            }

            context.DrawCalloutArrow(tip, baseStart, baseEnd, fill, stroke, strokeThickness);
        }
    }
}