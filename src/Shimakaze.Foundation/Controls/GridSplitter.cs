using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于拖拽调整父级 <see cref="Grid"/> 相邻列宽或行高的分割条控件。
/// </summary>
public class GridSplitter : UIElement
{
    private const double DefaultThickness = 6;

    /// <summary>
    /// 标识 <see cref="Orientation"/> 样式属性（为 <see langword="null"/> 时根据父级 <see cref="Grid"/> 自动推断方向）。
    /// </summary>
    public static readonly StyledProperty<Orientation?> OrientationProperty =
        FoundationProperty.Register<GridSplitter, Orientation?>(
            nameof(Orientation),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<GridSplitter, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBackgroundProperty =
        FoundationProperty.Register<GridSplitter, Color>(
            nameof(HoverBackground),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DragBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DragBackgroundProperty =
        FoundationProperty.Register<GridSplitter, Color>(
            nameof(DragBackground),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="GripBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> GripBrushProperty =
        FoundationProperty.Register<GridSplitter, Color>(
            nameof(GripBrush),
            Color.FromUInt32(0xFFA0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DragGripBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DragGripBrushProperty =
        FoundationProperty.Register<GridSplitter, Color>(
            nameof(DragGripBrush),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ShowsPreview"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> ShowsPreviewProperty =
        FoundationProperty.Register<GridSplitter, bool>(
            nameof(ShowsPreview),
            false,
            PropertyMetadataOptions.None);

    private bool _isDragging;
    private Orientation _dragOrientation;
    private double _dragStartWindowPos;
    private int _prevTrackIndex = -1;
    private int _nextTrackIndex = -1;
    private double _prevInitialSize;
    private double _nextInitialSize;
    private GridLength _prevInitialLength;
    private GridLength _nextInitialLength;
    private double _pendingDelta;

    /// <summary>
    /// 初始化 <see cref="GridSplitter"/> 类的新实例。
    /// </summary>
    public GridSplitter()
    {
        Focusable = true;
        ClipToBounds = true;
        UpdateCursor(Shimakaze.Foundation.Orientation.Vertical);
    }

    /// <summary>
    /// 获取或设置分割条的朝向：<see cref="Orientation.Vertical"/> 表示竖直分割条（调整左右列宽），
    /// <see cref="Orientation.Horizontal"/> 表示水平分割条（调整上下行高）；为 <see langword="null"/> 时自动推断。
    /// </summary>
    public Orientation? Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// 获取或设置默认状态下的分割条背景色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置指针悬停时的分割条背景色。
    /// </summary>
    public Color HoverBackground
    {
        get => GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置拖拽调整过程中的分割条背景色。
    /// </summary>
    public Color DragBackground
    {
        get => GetValue(DragBackgroundProperty);
        set => SetValue(DragBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置分割条中心拖拽把手条的默认颜色。
    /// </summary>
    public Color GripBrush
    {
        get => GetValue(GripBrushProperty);
        set => SetValue(GripBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置拖拽状态下分割条中心把手条的颜色。
    /// </summary>
    public Color DragGripBrush
    {
        get => GetValue(DragGripBrushProperty);
        set => SetValue(DragGripBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否在释放鼠标时才一次性提交尺寸变更而非实时调整。
    /// </summary>
    public bool ShowsPreview
    {
        get => GetValue(ShowsPreviewProperty);
        set => SetValue(ShowsPreviewProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, OrientationProperty))
            UpdateCursor(ResolveOrientation());
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var orientation = ResolveOrientation();
        UpdateCursor(orientation);

        return orientation is Shimakaze.Foundation.Orientation.Vertical
            ? new(DefaultThickness, 0)
            : new(0, DefaultThickness);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        UpdateCursor(ResolveOrientation());
        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        var color = _isDragging
            ? DragBackground
            : IsPointerOver
                ? HoverBackground
                : Background;
        context.FillRectangle(rect, color);

        // 在中心绘制精简的拖拽把手条以提示可拖动
        var orientation = ResolveOrientation();
        var gripColor = _isDragging
            ? DragGripBrush
            : GripBrush;

        if (orientation is Shimakaze.Foundation.Orientation.Vertical)
        {
            double gripH = Math.Min(28, Math.Max(0, rect.Height - 8));
            if (gripH > 4)
            {
                double gripW = Math.Min(2, rect.Width);
                context.FillRoundedRectangle(
                    new((rect.Width - gripW) * 0.5, (rect.Height - gripH) * 0.5, gripW, gripH),
                    new(gripW * 0.5),
                    gripColor);
            }
        }
        else
        {
            double gripW = Math.Min(28, Math.Max(0, rect.Width - 8));
            if (gripW > 4)
            {
                double gripH = Math.Min(2, rect.Height);
                context.FillRoundedRectangle(
                    new((rect.Width - gripW) * 0.5, (rect.Height - gripH) * 0.5, gripW, gripH),
                    new(gripH * 0.5),
                    gripColor);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        UpdateCursor(ResolveOrientation());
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
        if (e.Button is not MouseButton.Left || !IsEnabled)
            return;

        if (VisualParent is not Grid grid)
            return;

        var orientation = ResolveOrientation();
        if (!TryCaptureAdjacentTracks(grid, orientation))
            return;

        _isDragging = true;
        _dragOrientation = orientation;
        _dragStartWindowPos = orientation is Shimakaze.Foundation.Orientation.Vertical
            ? e.WindowPosition.X
            : e.WindowPosition.Y;
        _pendingDelta = 0;

        CapturePointer();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging || VisualParent is not Grid grid)
            return;

        double currentPos = _dragOrientation is Shimakaze.Foundation.Orientation.Vertical
            ? e.WindowPosition.X
            : e.WindowPosition.Y;
        double delta = currentPos - _dragStartWindowPos;

        if (ShowsPreview)
            _pendingDelta = delta;
        else
            ApplyDelta(grid, delta);

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left || !_isDragging)
            return;

        if (ShowsPreview && VisualParent is Grid grid)
            ApplyDelta(grid, _pendingDelta);

        _isDragging = false;
        _prevTrackIndex = -1;
        _nextTrackIndex = -1;
        _pendingDelta = 0;

        ReleasePointerCapture();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
        => DrawFocusVisual(context, new(Bounds.Size), CornerRadius.Zero);

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled
            || VisualParent is not Grid grid)
        {
            return;
        }

        var orientation = ResolveOrientation();
        double step = (e.Modifiers & KeyModifiers.Shift) is not 0 ? 30.0 : 10.0;
        double delta = orientation is Shimakaze.Foundation.Orientation.Vertical
            ? e.Key switch
            {
                Key.Left => -step,
                Key.Right => step,
                _ => 0,
            }
            : e.Key switch
            {
                Key.Up => -step,
                Key.Down => step,
                _ => 0,
            };

        if (delta is 0)
            return;

        if (!TryCaptureAdjacentTracks(grid, orientation))
            return;

        _dragOrientation = orientation;
        ApplyDelta(grid, delta);
        _prevTrackIndex = -1;
        _nextTrackIndex = -1;
        e.Handled = true;
    }

    private Orientation ResolveOrientation()
    {
        if (Orientation is { } explicitOrientation)
            return explicitOrientation;

        if (!double.IsNaN(Width) && double.IsNaN(Height))
            return Shimakaze.Foundation.Orientation.Vertical;

        if (!double.IsNaN(Height) && double.IsNaN(Width))
            return Shimakaze.Foundation.Orientation.Horizontal;

        if (VisualParent is Grid grid)
        {
            int colCount = grid.ColumnDefinitions.Count;
            int rowCount = grid.RowDefinitions.Count;
            int col = Grid.GetColumn(this);
            int row = Grid.GetRow(this);

            bool canSplitCols = colCount >= 3 && col > 0 && col < colCount - 1;
            bool canSplitRows = rowCount >= 3 && row > 0 && row < rowCount - 1;

            if (canSplitCols && !canSplitRows)
                return Shimakaze.Foundation.Orientation.Vertical;

            if (canSplitRows && !canSplitCols)
                return Shimakaze.Foundation.Orientation.Horizontal;

            if (colCount > rowCount)
                return Shimakaze.Foundation.Orientation.Vertical;

            if (rowCount > colCount)
                return Shimakaze.Foundation.Orientation.Horizontal;
        }

        if (Bounds.Width > 0 && Bounds.Height > 0)
        {
            return Bounds.Width >= Bounds.Height
                ? Shimakaze.Foundation.Orientation.Horizontal
                : Shimakaze.Foundation.Orientation.Vertical;
        }

        return Shimakaze.Foundation.Orientation.Vertical;
    }

    private void UpdateCursor(Orientation orientation)
    {
        var cursor = orientation is Shimakaze.Foundation.Orientation.Vertical
            ? CursorType.SizeWE
            : CursorType.SizeNS;
        SetValue(CursorProperty, cursor, BindingPriority.Template);
    }

    private bool TryCaptureAdjacentTracks(Grid grid, Orientation orientation)
    {
        if (orientation is Shimakaze.Foundation.Orientation.Vertical)
        {
            int count = grid.ColumnDefinitions.Count;
            if (count < 2)
                return false;

            int col = Math.Clamp(Grid.GetColumn(this), 0, count - 1);
            int prev = col > 0 && col < count - 1 ? col - 1 : 0;
            int next = col > 0 && col < count - 1 ? col + 1 : 1;
            if (prev == next || next >= count)
                return false;

            _prevTrackIndex = prev;
            _nextTrackIndex = next;
            _prevInitialSize = grid.ColumnDefinitions[prev].ActualWidth;
            _nextInitialSize = grid.ColumnDefinitions[next].ActualWidth;
            _prevInitialLength = grid.ColumnDefinitions[prev].Width;
            _nextInitialLength = grid.ColumnDefinitions[next].Width;
            return true;
        }
        else
        {
            int count = grid.RowDefinitions.Count;
            if (count < 2)
                return false;

            int row = Math.Clamp(Grid.GetRow(this), 0, count - 1);
            int prev = row > 0 && row < count - 1 ? row - 1 : 0;
            int next = row > 0 && row < count - 1 ? row + 1 : 1;
            if (prev == next || next >= count)
                return false;

            _prevTrackIndex = prev;
            _nextTrackIndex = next;
            _prevInitialSize = grid.RowDefinitions[prev].ActualHeight;
            _nextInitialSize = grid.RowDefinitions[next].ActualHeight;
            _prevInitialLength = grid.RowDefinitions[prev].Height;
            _nextInitialLength = grid.RowDefinitions[next].Height;
            return true;
        }
    }

    private void ApplyDelta(Grid grid, double rawDelta)
    {
        if (_dragOrientation is Shimakaze.Foundation.Orientation.Vertical)
        {
            if (_prevTrackIndex < 0
                || _nextTrackIndex < 0
                || _prevTrackIndex >= grid.ColumnDefinitions.Count
                || _nextTrackIndex >= grid.ColumnDefinitions.Count)
            {
                return;
            }

            var prevDef = grid.ColumnDefinitions[_prevTrackIndex];
            var nextDef = grid.ColumnDefinitions[_nextTrackIndex];

            double delta = ClampDelta(
                rawDelta,
                _prevInitialSize,
                Math.Max(0, prevDef.MinWidth),
                Math.Max(0, prevDef.MaxWidth),
                _nextInitialSize,
                Math.Max(0, nextDef.MinWidth),
                Math.Max(0, nextDef.MaxWidth));

            double newPrev = _prevInitialSize + delta;
            double newNext = _nextInitialSize - delta;
            var (prevLen, nextLen) = ComputeUpdatedLengths(
                _prevInitialLength,
                _nextInitialLength,
                _prevInitialSize,
                _nextInitialSize,
                newPrev,
                newNext);

            prevDef.Width = prevLen;
            nextDef.Width = nextLen;
            grid.InvalidateMeasure();
        }
        else
        {
            if (_prevTrackIndex < 0
                || _nextTrackIndex < 0
                || _prevTrackIndex >= grid.RowDefinitions.Count
                || _nextTrackIndex >= grid.RowDefinitions.Count)
            {
                return;
            }

            var prevDef = grid.RowDefinitions[_prevTrackIndex];
            var nextDef = grid.RowDefinitions[_nextTrackIndex];

            double delta = ClampDelta(
                rawDelta,
                _prevInitialSize,
                Math.Max(0, prevDef.MinHeight),
                Math.Max(0, prevDef.MaxHeight),
                _nextInitialSize,
                Math.Max(0, nextDef.MinHeight),
                Math.Max(0, nextDef.MaxHeight));

            double newPrev = _prevInitialSize + delta;
            double newNext = _nextInitialSize - delta;
            var (prevLen, nextLen) = ComputeUpdatedLengths(
                _prevInitialLength,
                _nextInitialLength,
                _prevInitialSize,
                _nextInitialSize,
                newPrev,
                newNext);

            prevDef.Height = prevLen;
            nextDef.Height = nextLen;
            grid.InvalidateMeasure();
        }
    }

    private static double ClampDelta(
        double rawDelta,
        double prevStart,
        double prevMin,
        double prevMax,
        double nextStart,
        double nextMin,
        double nextMax)
    {
        double effectivePrevMax = Math.Max(prevMin, prevMax);
        double effectiveNextMax = Math.Max(nextMin, nextMax);

        double minDelta = Math.Max(prevMin - prevStart, nextStart - effectiveNextMax);
        double maxDelta = Math.Min(effectivePrevMax - prevStart, nextStart - nextMin);

        if (minDelta > maxDelta)
            return 0;

        return Math.Clamp(rawDelta, minDelta, maxDelta);
    }

    private static (GridLength Prev, GridLength Next) ComputeUpdatedLengths(
        GridLength prevOrig,
        GridLength nextOrig,
        double prevStart,
        double nextStart,
        double newPrev,
        double newNext)
    {
        if (prevOrig.IsStar && nextOrig.IsStar)
        {
            double totalPixels = prevStart + nextStart;
            double totalWeight = prevOrig.Value + nextOrig.Value;
            if (totalPixels > 0 && totalWeight > 0)
            {
                double prevWeight = Math.Max(0.0001, totalWeight * (newPrev / totalPixels));
                double nextWeight = Math.Max(0.0001, totalWeight * (newNext / totalPixels));
                return (GridLength.FromStar(prevWeight), GridLength.FromStar(nextWeight));
            }

            return (GridLength.FromStar(Math.Max(0.0001, newPrev)), GridLength.FromStar(Math.Max(0.0001, newNext)));
        }

        if (!prevOrig.IsStar && nextOrig.IsStar)
            return (GridLength.FromPixels(newPrev), nextOrig);

        if (prevOrig.IsStar && !nextOrig.IsStar)
            return (prevOrig, GridLength.FromPixels(newNext));

        return (GridLength.FromPixels(newPrev), GridLength.FromPixels(newNext));
    }
}