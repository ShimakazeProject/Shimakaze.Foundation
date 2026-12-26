using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可在 <see cref="Minimum"/> 与 <see cref="Maximum"/> 之间拖拽滑块或点击轨道选择数值的滑动条控件。
/// </summary>
public class Slider : UIElement, IDisposable
{
    private const double DefaultTrackLength = 180;
    private const double FocusPadding = 3.0;

    private static readonly TimeSpan ThumbScaleDuration = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan VisualRatioDuration = TimeSpan.FromMilliseconds(80);

    /// <summary>
    /// 标识 <see cref="Minimum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinimumProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(Minimum),
            0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Maximum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaximumProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(Maximum),
            100,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Value"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(Value),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (owner, value) => ((Slider)owner).CoerceValue(value));

    /// <summary>
    /// 标识 <see cref="Orientation"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        FoundationProperty.Register<Slider, Orientation>(
            nameof(Orientation),
            Orientation.Horizontal,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="StepFrequency"/> 样式属性（0 表示连续调节）。
    /// </summary>
    public static readonly StyledProperty<double> StepFrequencyProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(StepFrequency),
            0,
            PropertyMetadataOptions.None,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="TrackThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> TrackThicknessProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(TrackThickness),
            4,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1, value));

    /// <summary>
    /// 标识 <see cref="ThumbSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ThumbSizeProperty =
        FoundationProperty.Register<Slider, double>(
            nameof(ThumbSize),
            18,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(8, value));

    /// <summary>
    /// 标识 <see cref="TrackBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackBrushProperty =
        FoundationProperty.Register<Slider, Color>(
            nameof(TrackBrush),
            Color.FromUInt32(0xFF383838),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FillBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> FillBrushProperty =
        FoundationProperty.Register<Slider, Color>(
            nameof(FillBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="ThumbBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ThumbBrushProperty =
        FoundationProperty.Register<Slider, Color>(
            nameof(ThumbBrush),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DisabledBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DisabledBrushProperty =
        FoundationProperty.Register<Slider, Color>(
            nameof(DisabledBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    internal static readonly StyledProperty<double> ThumbInnerScaleProperty =
        FoundationProperty.Register<Slider, double>(
            "ThumbInnerScale",
            1.0,
            PropertyMetadataOptions.AffectsRender);

    internal static readonly StyledProperty<double> VisualRatioProperty =
        FoundationProperty.Register<Slider, double>(
            "VisualRatio",
            0.0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Clamp(value, 0.0, 1.0));

    private PropertyAnimation<double>? _thumbScaleAnimation;
    private PropertyAnimation<double>? _visualRatioAnimation;
    private bool _isDragging;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="Slider"/> 类的新实例。
    /// </summary>
    public Slider()
    {
        Focusable = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
    }

    /// <summary>
    /// 当 <see cref="Value"/> 发生变更时发生。
    /// </summary>
    public event EventHandler<double>? ValueChanged;

    /// <summary>
    /// 获取或设置滑动条允许的最小值。
    /// </summary>
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// 获取或设置滑动条允许的最大值。
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// 获取或设置滑动条的当前数值。
    /// </summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// 获取或设置滑动条的布局方向（水平或垂直）。
    /// </summary>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// 获取或设置数值步进粒度（0 表示连续平滑调节）。
    /// </summary>
    public double StepFrequency
    {
        get => GetValue(StepFrequencyProperty);
        set => SetValue(StepFrequencyProperty, value);
    }

    /// <summary>
    /// 获取或设置轨道粗细。
    /// </summary>
    public double TrackThickness
    {
        get => GetValue(TrackThicknessProperty);
        set => SetValue(TrackThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置圆形滑块的直径。
    /// </summary>
    public double ThumbSize
    {
        get => GetValue(ThumbSizeProperty);
        set => SetValue(ThumbSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置轨道底色。
    /// </summary>
    public Color TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置已填充轨道的前景色。
    /// </summary>
    public Color FillBrush
    {
        get => GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置滑块填充色。
    /// </summary>
    public Color ThumbBrush
    {
        get => GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置禁用状态下的颜色。
    /// </summary>
    public Color DisabledBrush
    {
        get => GetValue(DisabledBrushProperty);
        set => SetValue(DisabledBrushProperty, value);
    }

    private double ThumbInnerScale => GetValue(ThumbInnerScaleProperty);

    private double VisualRatio => GetValue(VisualRatioProperty);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ValueProperty))
        {
            ValueChanged?.Invoke(this, Value);
            if (!_isDragging)
                SyncVisualRatio(GetNormalizedRatio(), animate: VisualRoot is not null);
        }
        else if (ReferenceEquals(change.Property, MinimumProperty)
            || ReferenceEquals(change.Property, MaximumProperty))
        {
            double clamped = CoerceValue(Value);
            if (!clamped.Equals(Value))
                SetBindingValue(ValueProperty, clamped, BindingPriority.LocalValue);
            else if (!_isDragging)
                SyncVisualRatio(GetNormalizedRatio(), animate: false);
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ReleasePointerCapture();
                SyncVisualRatio(GetNormalizedRatio(), animate: VisualRoot is not null);
            }

            AnimateThumbInnerScale(1.0);
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double crossSize = Math.Max(ThumbSize + (FocusPadding * 2), 24);
        if (Orientation is Orientation.Horizontal)
        {
            double width = double.IsInfinity(availableSize.Width)
                ? DefaultTrackLength
                : Math.Min(DefaultTrackLength, availableSize.Width);
            return new(width, crossSize);
        }

        double height = double.IsInfinity(availableSize.Height)
            ? DefaultTrackLength
            : Math.Min(DefaultTrackLength, availableSize.Height);
        return new(crossSize, height);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double thumbSize = ThumbSize;
        double halfThumb = thumbSize * 0.5;
        double trackThickness = TrackThickness;
        double ratio = VisualRatio;
        bool enabled = IsEnabled;

        var fillColor = enabled ? FillBrush : DisabledBrush;
        var thumbColor = enabled ? ThumbBrush : DisabledBrush;
        CornerRadius trackRadius = new(trackThickness * 0.5);

        Rect thumbRect;
        if (Orientation is Orientation.Horizontal)
        {
            double trackStart = FocusPadding + halfThumb;
            double trackLength = Math.Max(0, Bounds.Width - thumbSize - (FocusPadding * 2));
            double centerY = Bounds.Height * 0.5;
            double trackY = centerY - (trackThickness * 0.5);

            Rect trackRect = new(trackStart, trackY, trackLength, trackThickness);
            context.FillRoundedRectangle(trackRect, trackRadius, TrackBrush);

            double filledWidth = trackLength * ratio;
            if (filledWidth > 0)
                context.FillRoundedRectangle(new(trackStart, trackY, filledWidth, trackThickness), trackRadius, fillColor);

            double thumbCenterX = trackStart + filledWidth;
            thumbRect = new(thumbCenterX - halfThumb, centerY - halfThumb, thumbSize, thumbSize);
        }
        else
        {
            double trackStart = FocusPadding + halfThumb;
            double trackLength = Math.Max(0, Bounds.Height - thumbSize - (FocusPadding * 2));
            double centerX = Bounds.Width * 0.5;
            double trackX = centerX - (trackThickness * 0.5);

            Rect trackRect = new(trackX, trackStart, trackThickness, trackLength);
            context.FillRoundedRectangle(trackRect, trackRadius, TrackBrush);

            double filledHeight = trackLength * ratio;
            double thumbCenterY = trackStart + trackLength - filledHeight;
            if (filledHeight > 0)
                context.FillRoundedRectangle(new(trackX, thumbCenterY, trackThickness, filledHeight), trackRadius, fillColor);

            thumbRect = new(centerX - halfThumb, thumbCenterY - halfThumb, thumbSize, thumbSize);
        }

        if (IsFocused
            && enabled)
        {
            Rect focusRect = new(thumbRect.X - 2, thumbRect.Y - 2, thumbRect.Width + 4, thumbRect.Height + 4);
            var focusRingColor = Color.FromArgb(0x88, FillBrush.R, FillBrush.G, FillBrush.B);
            context.DrawEllipse(focusRect, new SolidColorBrush(focusRingColor), 2.0);
        }
        else if ((IsPointerOver
                || _isDragging)
            && enabled)
        {
            Rect hoverRect = new(thumbRect.X - 2, thumbRect.Y - 2, thumbRect.Width + 4, thumbRect.Height + 4);
            var hoverRingColor = Color.FromArgb(0x55, FillBrush.R, FillBrush.G, FillBrush.B);
            context.DrawEllipse(hoverRect, new SolidColorBrush(hoverRingColor), 2.0);
        }

        context.FillEllipse(thumbRect, new SolidColorBrush(thumbColor));
        context.DrawEllipse(thumbRect, new SolidColorBrush(fillColor), 1.5);

        double innerScale = Math.Clamp(ThumbInnerScale, 0.5, 1.3);
        double innerSize = Math.Min(thumbSize - 2, thumbSize * 0.56 * innerScale);
        double innerInset = (thumbSize - innerSize) * 0.5;
        Rect innerDotRect = new(
            thumbRect.X + innerInset,
            thumbRect.Y + innerInset,
            innerSize,
            innerSize);
        context.FillEllipse(innerDotRect, new SolidColorBrush(fillColor));
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (IsEnabled)
            AnimateThumbInnerScale(_isDragging ? 0.85 : 1.15);

        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (!_isDragging)
            AnimateThumbInnerScale(1.0);

        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        _isDragging = true;
        CapturePointer();
        if (IsEnabled)
            AnimateThumbInnerScale(0.85);

        UpdateValueFromPoint(e.LocalPosition, animateVisualRatio: VisualRoot is not null);
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging)
            return;

        UpdateValueFromPoint(e.LocalPosition, animateVisualRatio: false);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left
            || !_isDragging)
        {
            return;
        }

        _isDragging = false;
        ReleasePointerCapture();

        SyncVisualRatio(GetNormalizedRatio(), animate: VisualRoot is not null);

        bool isInside = new Rect(Bounds.Size).Contains(e.LocalPosition);
        AnimateThumbInnerScale(isInside && IsEnabled ? 1.15 : 1.0);
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);

        double range = Math.Max(0, Maximum - Minimum);
        double step = StepFrequency > 0 ? StepFrequency : Math.Max(range * 0.02, 1.0);

        switch (e.Key)
        {
            case Key.Left:
            case Key.Down:
                SetUserValue(Value - step);
                e.Handled = true;
                break;

            case Key.Right:
            case Key.Up:
                SetUserValue(Value + step);
                e.Handled = true;
                break;

            case Key.Home:
                SetUserValue(Minimum);
                e.Handled = true;
                break;

            case Key.End:
                SetUserValue(Maximum);
                e.Handled = true;
                break;
        }
    }

    /// <summary>
    /// 释放 <see cref="Slider"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _thumbScaleAnimation?.Dispose();
            _thumbScaleAnimation = null;

            _visualRatioAnimation?.Dispose();
            _visualRatioAnimation = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void AnimateThumbInnerScale(double target)
    {
        if (_disposed)
            return;

        double current = ThumbInnerScale;
        _thumbScaleAnimation?.Stop(clearAnimationValue: false);
        _thumbScaleAnimation?.Dispose();
        _thumbScaleAnimation = new(this, ThumbInnerScaleProperty, current, target, ThumbScaleDuration, CubicEaseOut.Instance);
        _thumbScaleAnimation.Start();
    }

    private void SyncVisualRatio(double targetRatio, bool animate)
    {
        if (_disposed)
            return;

        double clampedTarget = Math.Clamp(targetRatio, 0.0, 1.0);
        double current = VisualRatio;

        if (!animate
            || Math.Abs(current - clampedTarget) <= 0.0005)
        {
            _visualRatioAnimation?.Stop(clearAnimationValue: true);
            _visualRatioAnimation?.Dispose();
            _visualRatioAnimation = null;
            SetValue(VisualRatioProperty, clampedTarget, BindingPriority.LocalValue);
            return;
        }

        _visualRatioAnimation?.Stop(clearAnimationValue: false);
        _visualRatioAnimation?.Dispose();
        SetValue(VisualRatioProperty, clampedTarget, BindingPriority.LocalValue);

        _visualRatioAnimation = new(
            this,
            VisualRatioProperty,
            current,
            clampedTarget,
            VisualRatioDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _visualRatioAnimation.Start();
    }

    private double GetNormalizedRatio()
    {
        double min = Minimum;
        double max = Maximum;
        if (max <= min)
            return 0;

        return Math.Clamp((Value - min) / (max - min), 0, 1);
    }

    private void UpdateValueFromPoint(Point localPoint, bool animateVisualRatio)
    {
        double halfThumb = ThumbSize * 0.5;
        double trackStart = FocusPadding + halfThumb;
        double ratio;

        if (Orientation is Orientation.Horizontal)
        {
            double trackLength = Math.Max(1, Bounds.Width - ThumbSize - (FocusPadding * 2));
            ratio = Math.Clamp((localPoint.X - trackStart) / trackLength, 0, 1);
        }
        else
        {
            double trackLength = Math.Max(1, Bounds.Height - ThumbSize - (FocusPadding * 2));
            ratio = 1.0 - Math.Clamp((localPoint.Y - trackStart) / trackLength, 0, 1);
        }

        SyncVisualRatio(ratio, animate: animateVisualRatio);

        double min = Minimum;
        double max = Math.Max(min, Maximum);
        SetUserValue(min + ((max - min) * ratio));
    }

    private void SetUserValue(double value)
    {
        double coerced = CoerceValue(value);
        SetBindingValue(ValueProperty, coerced, BindingPriority.LocalValue);
    }

    private double CoerceValue(double value)
    {
        double min = Minimum;
        double max = Math.Max(min, Maximum);
        double clamped = Math.Clamp(value, min, max);
        double step = StepFrequency;
        if (step > 0)
        {
            double snapped = min + (Math.Round((clamped - min) / step) * step);
            clamped = Math.Clamp(snapped, min, max);
        }

        return clamped;
    }
}