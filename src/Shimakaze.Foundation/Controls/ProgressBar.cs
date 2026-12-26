using System;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于展示操作完成进度的平滑圆角进度条控件，支持确定进度的缓动过渡以及不确定状态的双脉冲流动动效。
/// </summary>
public class ProgressBar : UIElement, IDisposable
{
    private const double DefaultWidth = 200;
    private const double DefaultHeight = 10;
    private const double IndeterminateCycleSeconds = 2.0;

    private static readonly TimeSpan ValueAnimationDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>
    /// 标识 <see cref="Minimum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinimumProperty =
        FoundationProperty.Register<ProgressBar, double>(
            nameof(Minimum),
            0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Maximum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaximumProperty =
        FoundationProperty.Register<ProgressBar, double>(
            nameof(Maximum),
            100,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Value"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        FoundationProperty.Register<ProgressBar, double>(
            nameof(Value),
            0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsIndeterminate"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        FoundationProperty.Register<ProgressBar, bool>(
            nameof(IsIndeterminate),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TrackBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> TrackBrushProperty =
        FoundationProperty.Register<ProgressBar, Color>(
            nameof(TrackBrush),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FillBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> FillBrushProperty =
        FoundationProperty.Register<ProgressBar, Color>(
            nameof(FillBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<ProgressBar, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<ProgressBar, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<ProgressBar, CornerRadius>(
            nameof(CornerRadius),
            new(999),
            PropertyMetadataOptions.AffectsRender);

    private static readonly StyledProperty<double> AnimatedValueProperty =
        FoundationProperty.Register<ProgressBar, double>(
            "AnimatedValue",
            0,
            PropertyMetadataOptions.AffectsRender);

    private readonly IndeterminateTicker _indeterminateTicker;
    private PropertyAnimation<double>? _valueAnimation;
    private double _indeterminatePhase;
    private bool _isIndeterminateSubscribed;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="ProgressBar"/> 类的新实例。
    /// </summary>
    public ProgressBar() => _indeterminateTicker = new(this);

    /// <summary>
    /// 获取或设置进度条最小值。
    /// </summary>
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条最大值。
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条当前值。
    /// </summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示进度条是否处于不确定进度模式（播放循环双脉冲滑动动效）。
    /// </summary>
    public bool IsIndeterminate
    {
        get => GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条轨道背景色。
    /// </summary>
    public Color TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条已完成区域的填充色。
    /// </summary>
    public Color FillBrush
    {
        get => GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条边框线宽。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置进度条圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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
                _indeterminatePhase = 0;
                SetValue(AnimatedValueProperty, Value);
            }

            UpdateIndeterminateSubscription();
        }
        else if (ReferenceEquals(change.Property, IsVisibleProperty))
        {
            UpdateIndeterminateSubscription();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width)
            ? DefaultWidth
            : Math.Min(DefaultWidth, availableSize.Width);
        double height = double.IsInfinity(availableSize.Height)
            ? DefaultHeight
            : Math.Min(DefaultHeight, availableSize.Height);
        return new(width, height);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        UpdateIndeterminateSubscription();

        Rect rect = new(Bounds.Size);
        if (rect.Width <= 0
            || rect.Height <= 0)
        {
            return;
        }

        double maxRadius = Math.Min(rect.Width, rect.Height) * 0.5;
        var rawRadius = CornerRadius;
        CornerRadius effectiveRadius = new(
            Math.Min(rawRadius.TopLeft, maxRadius),
            Math.Min(rawRadius.TopRight, maxRadius),
            Math.Min(rawRadius.BottomRight, maxRadius),
            Math.Min(rawRadius.BottomLeft, maxRadius));

        context.FillRoundedRectangle(rect, effectiveRadius, TrackBrush);

        if (IsIndeterminate)
        {
            RenderIndeterminate(context, rect, effectiveRadius);
        }
        else
        {
            double min = Minimum;
            double max = Maximum;
            double ratio = max > min ? Math.Clamp((AnimatedValue - min) / (max - min), 0, 1) : 0;
            double fillWidth = rect.Width * ratio;

            if (fillWidth > 0)
            {
                using var clipScope = context.PushRoundedClip(rect, effectiveRadius);
                Rect fillRect = new(0, 0, fillWidth, rect.Height);
                context.FillRoundedRectangle(fillRect, effectiveRadius, FillBrush);
            }
        }

        if (BorderBrush is { } borderBrush
            && BorderThickness > 0)
        {
            context.DrawRoundedRectangle(rect, effectiveRadius, borderBrush, BorderThickness);
        }
    }

    /// <summary>
    /// 释放 <see cref="ProgressBar"/> 持有的动画与帧时钟订阅资源。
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
            || !IsVisible
            || VisualRoot is null)
        {
            _isIndeterminateSubscribed = false;
            return false;
        }

        double deltaPhase = deltaTime.TotalSeconds / IndeterminateCycleSeconds;
        _indeterminatePhase = (_indeterminatePhase + deltaPhase) % 1.0;
        InvalidateVisual();
        return true;
    }

    private void RenderIndeterminate(DrawingContext context, Rect rect, CornerRadius effectiveRadius)
    {
        using var clipScope = context.PushRoundedClip(rect, effectiveRadius);

        double phase = _indeterminatePhase;

        // 主脉冲：在周期前半段（0.0 ~ 0.65）快速伸展滑过轨道并收尾退出
        if (phase < 0.65)
        {
            double p1 = phase / 0.65;
            double end1 = CubicEaseOut.Instance.Ease(Math.Clamp(p1 * 1.15, 0.0, 1.0));
            double start1 = CubicEaseIn(Math.Clamp((p1 - 0.2) / 0.8, 0.0, 1.0));
            DrawIndeterminateSegment(context, rect, effectiveRadius, start1, end1);
        }

        // 次脉冲：在周期后半段（0.45 ~ 1.0）紧随主脉冲快速掠过轨道
        if (phase > 0.45)
        {
            double p2 = (phase - 0.45) / 0.55;
            double end2 = QuadraticEaseOut.Instance.Ease(Math.Clamp(p2 * 1.25, 0.0, 1.0));
            double start2 = CubicEaseInOut.Instance.Ease(Math.Clamp((p2 - 0.15) / 0.85, 0.0, 1.0));
            DrawIndeterminateSegment(context, rect, effectiveRadius, start2, end2);
        }
    }

    private void DrawIndeterminateSegment(
        DrawingContext context,
        Rect rect,
        CornerRadius effectiveRadius,
        double normalizedStart,
        double normalizedEnd)
    {
        double start = Math.Clamp(normalizedStart, 0.0, 1.0);
        double end = Math.Clamp(normalizedEnd, 0.0, 1.0);
        if (end <= start)
            return;

        double x = rect.Width * start;
        double width = rect.Width * (end - start);
        if (width <= 0)
            return;

        Rect segmentRect = new(x, 0, width, rect.Height);
        context.FillRoundedRectangle(segmentRect, effectiveRadius, FillBrush);
    }

    private static double CubicEaseIn(double progress) => progress * progress * progress;

    private sealed class IndeterminateTicker(ProgressBar owner) : IAnimationTickable
    {
        public bool OnTick(TimeSpan deltaTime) => owner.OnIndeterminateTick(deltaTime);
    }
}