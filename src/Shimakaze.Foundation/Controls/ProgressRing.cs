using System;
using System.Globalization;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于展示加载状态或确定进度的环形进度指示器控件，支持不确定模式的旋转呼吸弧线动效与确定模式的平滑圆帽弧线渲染。
/// </summary>
public class ProgressRing : UIElement, IDisposable
{
    private const double IndeterminateCycleSeconds = 1.5;
    private const double IndeterminateRotationDegreesPerSecond = 120.0;
    private const double MinIndeterminateSweepDegrees = 20.0;
    private const double MaxIndeterminateSweepDegrees = 260.0;
    private const double IndeterminateSweepDeltaDegrees = MaxIndeterminateSweepDegrees - MinIndeterminateSweepDegrees;
    private const double DeterminateStartAngleDegrees = -90.0;

    private static readonly TimeSpan ValueAnimationDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>
    /// 标识 <see cref="IsActive"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsActiveProperty =
        FoundationProperty.Register<ProgressRing, bool>(
            nameof(IsActive),
            true,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsIndeterminate"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        FoundationProperty.Register<ProgressRing, bool>(
            nameof(IsIndeterminate),
            true,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Minimum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinimumProperty =
        FoundationProperty.Register<ProgressRing, double>(
            nameof(Minimum),
            0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Maximum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaximumProperty =
        FoundationProperty.Register<ProgressRing, double>(
            nameof(Maximum),
            100,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Value"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        FoundationProperty.Register<ProgressRing, double>(
            nameof(Value),
            0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="RingSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> RingSizeProperty =
        FoundationProperty.Register<ProgressRing, double>(
            nameof(RingSize),
            32,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(12, value));

    /// <summary>
    /// 标识 <see cref="StrokeThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> StrokeThicknessProperty =
        FoundationProperty.Register<ProgressRing, double>(
            nameof(StrokeThickness),
            3.5,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1, value));

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<ProgressRing, Color>(
            nameof(Foreground),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TrackBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackBrushProperty =
        FoundationProperty.Register<ProgressRing, Color>(
            nameof(TrackBrush),
            Color.FromUInt32(0x28808080),
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> AnimatedValueProperty =
        FoundationProperty.Register<ProgressRing, double>(
            "AnimatedValue",
            0,
            PropertyMetadataOptions.AffectsRender);

    private readonly IndeterminateTicker _indeterminateTicker;
    private PropertyAnimation<double>? _valueAnimation;
    private double _indeterminateCyclePhase;
    private double _indeterminateBaseAngle = DeterminateStartAngleDegrees;
    private bool _isIndeterminateSubscribed;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="ProgressRing"/> 类的新实例。
    /// </summary>
    public ProgressRing() => _indeterminateTicker = new(this);

    /// <summary>
    /// 获取或设置一个值，指示环形进度指示器是否处于活动状态。
    /// </summary>
    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否处于不确定进度模式（旋转与伸缩呼吸弧线）。
    /// </summary>
    public bool IsIndeterminate
    {
        get => GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    /// <summary>
    /// 获取或设置确定进度模式下的最小值。
    /// </summary>
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// 获取或设置确定进度模式下的最大值。
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// 获取或设置确定进度模式下的当前值。
    /// </summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// 获取或设置进度环的默认外径尺寸（最小 12 逻辑像素）。
    /// </summary>
    public double RingSize
    {
        get => GetValue(RingSizeProperty);
        set => SetValue(RingSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置进度环弧线描边宽度（最小 1 逻辑像素）。
    /// </summary>
    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置进度弧线的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置背景环形轨道的颜色。
    /// </summary>
    public Color TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    private double AnimatedValue => GetValue(AnimatedValueProperty);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ValueProperty))
        {
            AnimateValueTo(Value);
        }
        else if (ReferenceEquals(change.Property, IsIndeterminateProperty))
        {
            if (IsIndeterminate)
            {
                StopValueAnimation(clearAnimationValue: true);
                SetValue(AnimatedValueProperty, Value);
            }
            else
            {
                _indeterminateCyclePhase = 0;
                _indeterminateBaseAngle = DeterminateStartAngleDegrees;
                SetValue(AnimatedValueProperty, Value);
            }

            UpdateIndeterminateSubscription();
        }
        else if (ReferenceEquals(change.Property, IsActiveProperty)
            || ReferenceEquals(change.Property, IsVisibleProperty))
        {
            UpdateIndeterminateSubscription();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double size = RingSize;
        double width = double.IsInfinity(availableSize.Width)
            ? size
            : Math.Min(size, availableSize.Width);
        double height = double.IsInfinity(availableSize.Height)
            ? size
            : Math.Min(size, availableSize.Height);
        return new(width, height);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        UpdateIndeterminateSubscription();

        bool isIndeterminate = IsIndeterminate;
        if (isIndeterminate
            && !IsActive)
        {
            return;
        }

        double diameter = Math.Min(Bounds.Width, Bounds.Height);
        if (diameter <= 0)
            return;

        double effectiveStroke = Math.Min(StrokeThickness, diameter * 0.5);
        double x = (Bounds.Width - diameter) * 0.5;
        double y = (Bounds.Height - diameter) * 0.5;
        Rect ringRect = new(x, y, diameter, diameter);

        var trackColor = TrackBrush;
        if (trackColor.A > 0)
            context.DrawEllipse(ringRect, new SolidColorBrush(trackColor), effectiveStroke);

        var foregroundColor = Foreground;
        if (foregroundColor.A is 0)
            return;

        double centerX = x + (diameter * 0.5);
        double centerY = y + (diameter * 0.5);
        double radius = (diameter - effectiveStroke) * 0.5;
        if (radius <= 0)
            return;

        if (isIndeterminate)
        {
            var (startAngle, sweepAngle) = ComputeIndeterminateArc();
            DrawRoundedArc(context, ringRect, centerX, centerY, radius, effectiveStroke, startAngle, sweepAngle, foregroundColor);
        }
        else
        {
            double min = Minimum;
            double max = Maximum;
            double ratio = max > min ? Math.Clamp((AnimatedValue - min) / (max - min), 0.0, 1.0) : 0.0;
            double sweepAngle = ratio * 360.0;
            DrawRoundedArc(context, ringRect, centerX, centerY, radius, effectiveStroke, DeterminateStartAngleDegrees, sweepAngle, foregroundColor);
        }
    }

    /// <summary>
    /// 释放 <see cref="ProgressRing"/> 持有的动画与帧时钟订阅资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            StopValueAnimation(clearAnimationValue: false);
            UnsubscribeIndeterminate();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void AnimateValueTo(double target)
    {
        if (_disposed)
            return;

        if (VisualRoot is null
            || IsIndeterminate)
        {
            StopValueAnimation(clearAnimationValue: true);
            SetValue(AnimatedValueProperty, target);
            return;
        }

        double current = AnimatedValue;
        StopValueAnimation(clearAnimationValue: false);
        _valueAnimation = new(this, AnimatedValueProperty, current, target, ValueAnimationDuration, CubicEaseOut.Instance);
        _valueAnimation.Start();
    }

    private void StopValueAnimation(bool clearAnimationValue)
    {
        if (_valueAnimation is null)
            return;

        _valueAnimation.Stop(clearAnimationValue);
        _valueAnimation.Dispose();
        _valueAnimation = null;
    }

    private void UpdateIndeterminateSubscription()
    {
        bool shouldRun = !_disposed
            && IsIndeterminate
            && IsActive
            && IsVisible
            && VisualRoot is not null;

        if (shouldRun)
        {
            if (!_isIndeterminateSubscribed)
            {
                _isIndeterminateSubscribed = true;
                AnimationClock.Shared.Register(_indeterminateTicker);
            }
        }
        else
        {
            UnsubscribeIndeterminate();
        }
    }

    private void UnsubscribeIndeterminate()
    {
        if (!_isIndeterminateSubscribed)
            return;

        _isIndeterminateSubscribed = false;
        AnimationClock.Shared.Unregister(_indeterminateTicker);
    }

    private bool OnIndeterminateTick(TimeSpan deltaTime)
    {
        if (_disposed
            || !IsIndeterminate
            || !IsActive
            || !IsVisible
            || VisualRoot is null)
        {
            _isIndeterminateSubscribed = false;
            return false;
        }

        double seconds = deltaTime.TotalSeconds;
        _indeterminateBaseAngle = (_indeterminateBaseAngle + (IndeterminateRotationDegreesPerSecond * seconds)) % 360.0;

        double nextPhase = _indeterminateCyclePhase + (seconds / IndeterminateCycleSeconds);
        while (nextPhase >= 1.0)
        {
            nextPhase -= 1.0;
            _indeterminateBaseAngle = (_indeterminateBaseAngle + IndeterminateSweepDeltaDegrees) % 360.0;
        }

        _indeterminateCyclePhase = nextPhase;
        InvalidateVisual();
        return true;
    }

    private (double StartAngle, double SweepAngle) ComputeIndeterminateArc()
    {
        double phase = _indeterminateCyclePhase;
        if (phase < 0.5)
        {
            double t = CubicEaseInOut.Instance.Ease(phase * 2.0);
            double sweep = MinIndeterminateSweepDegrees + (IndeterminateSweepDeltaDegrees * t);
            return (_indeterminateBaseAngle, sweep);
        }
        else
        {
            double t = CubicEaseInOut.Instance.Ease((phase - 0.5) * 2.0);
            double tailOffset = IndeterminateSweepDeltaDegrees * t;
            double sweep = MaxIndeterminateSweepDegrees - tailOffset;
            return (_indeterminateBaseAngle + tailOffset, sweep);
        }
    }

    private static void DrawRoundedArc(
        DrawingContext context,
        Rect ringRect,
        double centerX,
        double centerY,
        double radius,
        double strokeThickness,
        double startAngleDegrees,
        double sweepAngleDegrees,
        Color color)
    {
        if (sweepAngleDegrees <= 0.01)
            return;

        SolidColorBrush brush = new(color);
        if (sweepAngleDegrees >= 359.99)
        {
            context.DrawEllipse(ringRect, brush, strokeThickness);
            return;
        }

        double halfStroke = strokeThickness * 0.5;
        double outerRadius = radius + halfStroke;
        double innerRadius = Math.Max(0.01, radius - halfStroke);

        double startRad = startAngleDegrees * (Math.PI / 180.0);
        double endRad = (startAngleDegrees + sweepAngleDegrees) * (Math.PI / 180.0);

        double cosStart = Math.Cos(startRad);
        double sinStart = Math.Sin(startRad);
        double cosEnd = Math.Cos(endRad);
        double sinEnd = Math.Sin(endRad);

        double ox1 = centerX + (outerRadius * cosStart);
        double oy1 = centerY + (outerRadius * sinStart);
        double ox2 = centerX + (outerRadius * cosEnd);
        double oy2 = centerY + (outerRadius * sinEnd);
        double ix2 = centerX + (innerRadius * cosEnd);
        double iy2 = centerY + (innerRadius * sinEnd);
        double ix1 = centerX + (innerRadius * cosStart);
        double iy1 = centerY + (innerRadius * sinStart);

        int largeArc = sweepAngleDegrees > 180.0 ? 1 : 0;

        // 通过封闭环形扇区路径与两端半圆帽构造无重叠、支持半透明前色的精确圆帽弧线
        string svgPath = string.Create(
            CultureInfo.InvariantCulture,
            $"M {ox1:F3} {oy1:F3} A {outerRadius:F3} {outerRadius:F3} 0 {largeArc} 1 {ox2:F3} {oy2:F3} A {halfStroke:F3} {halfStroke:F3} 0 0 1 {ix2:F3} {iy2:F3} A {innerRadius:F3} {innerRadius:F3} 0 {largeArc} 0 {ix1:F3} {iy1:F3} A {halfStroke:F3} {halfStroke:F3} 0 0 1 {ox1:F3} {oy1:F3} Z");

        using var geometry = PathGeometry.Parse(svgPath);
        context.DrawGeometry(geometry, brush, null, 0, ringRect);
    }

    private sealed class IndeterminateTicker(ProgressRing owner) : IAnimationTickable
    {
        public bool OnTick(TimeSpan deltaTime) => owner.OnIndeterminateTick(deltaTime);
    }
}