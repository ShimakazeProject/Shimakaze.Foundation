using System;
using System.Collections.Generic;

namespace Shimakaze.Foundation.Animation;

/// <summary>
/// 附加到指定 <see cref="ShimakazeObject"/> 与 <see cref="StyledProperty{TValue}"/> 的属性过渡器，
/// 自动拦截非动画层引发的属性值变更，并在 <see cref="BindingPriority.Animation"/> 层平滑过渡到新值。
/// </summary>
/// <typeparam name="TValue">被监听属性的值类型。</typeparam>
public sealed class PropertyTransition<TValue> : IDisposable
{
    private readonly AnimationClock _clock;
    private PropertyAnimation<TValue>? _activeAnimation;
    private TValue _targetValue;
    private bool _hasTargetValue;
    private bool _isUpdatingAnimation;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="PropertyTransition{TValue}"/> 实例并立即开始监听目标属性的非动画变更。
    /// </summary>
    /// <param name="target">被监听的目标对象。</param>
    /// <param name="property">被监听的样式属性。</param>
    /// <param name="duration">每次过渡动画的持续时间。</param>
    /// <param name="easing">过渡缓动函数，默认使用 <see cref="CubicEaseOut.Instance"/>。</param>
    /// <param name="interpolator">值插值器，默认按 <typeparamref name="TValue"/> 解析内置零反射插值器。</param>
    /// <param name="clock">驱动过渡动画的帧时钟，默认使用 <see cref="AnimationClock.Shared"/>。</param>
    public PropertyTransition(
        ShimakazeObject target,
        StyledProperty<TValue> property,
        TimeSpan duration,
        IEasing? easing = null,
        IInterpolator<TValue>? interpolator = null,
        AnimationClock? clock = null)
    {
        Target = target;
        Property = property;
        Duration = duration;
        Easing = easing ?? CubicEaseOut.Instance;
        Interpolator = interpolator ?? Interpolators.GetDefault<TValue>();
        _clock = clock ?? AnimationClock.Shared;
        _targetValue = target.GetValue(property);

        Target.PropertyChanged += OnTargetPropertyChanged;
    }

    /// <summary>
    /// 获取被监听的目标对象。
    /// </summary>
    public ShimakazeObject Target { get; }

    /// <summary>
    /// 获取被监听的样式属性。
    /// </summary>
    public StyledProperty<TValue> Property { get; }

    /// <summary>
    /// 获取或设置过渡动画的持续时间。
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// 获取或设置过渡动画使用的缓动函数。
    /// </summary>
    public IEasing Easing { get; set; }

    /// <summary>
    /// 获取过渡动画使用的强类型插值器。
    /// </summary>
    public IInterpolator<TValue> Interpolator { get; }

    /// <summary>
    /// 获取或设置一个值，指示该过渡器当前是否处于启用状态。
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Target.PropertyChanged -= OnTargetPropertyChanged;

        if (_activeAnimation is not null)
        {
            _activeAnimation.Completed -= OnTransitionAnimationCompleted;
            _activeAnimation.Stop(clearAnimationValue: true);
            _activeAnimation = null;
        }
    }

    private void OnTargetPropertyChanged(object? sender, FoundationPropertyChangedEventArgs e)
    {
        if (_disposed
            || !IsEnabled
            || _isUpdatingAnimation
            || !ReferenceEquals(e.Property, Property)
            || e.Priority is BindingPriority.Animation)
        {
            return;
        }

        var oldValue = UnboxOrDefault(e.OldValue);
        var newValue = UnboxOrDefault(e.NewValue);
        if (!CanInterpolate(oldValue, newValue))
            return;

        StartTransition(oldValue, newValue);
    }

    private void StartTransition(TValue from, TValue to)
    {
        if (Duration <= TimeSpan.Zero)
            return;

        _isUpdatingAnimation = true;
        try
        {
            if (_activeAnimation is not null)
            {
                _activeAnimation.Completed -= OnTransitionAnimationCompleted;
                _activeAnimation.Stop(clearAnimationValue: false);
            }

            _targetValue = to;
            _hasTargetValue = true;

            PropertyAnimation<TValue> animation = new(
                Target,
                Property,
                from,
                to,
                Duration,
                Easing,
                Interpolator,
                _clock)
            {
                FillBehavior = FillBehavior.Stop,
            };

            animation.Completed += OnTransitionAnimationCompleted;
            _activeAnimation = animation;
            animation.Start();
        }
        finally
        {
            _isUpdatingAnimation = false;
        }
    }

    private void OnTransitionAnimationCompleted(object? sender, EventArgs e)
    {
        if (sender is PropertyAnimation<TValue> finished)
            finished.Completed -= OnTransitionAnimationCompleted;

        if (ReferenceEquals(_activeAnimation, sender))
            _activeAnimation = null;

        if (_disposed
            || !IsEnabled
            || !_hasTargetValue)
        {
            return;
        }

        // 若动画运行期间底层 LocalValue/Style 被修改，清除动画层后会暴露出新的目标值，此时顺滑衔接下一段过渡
        var currentEffective = Target.GetValue(Property);
        if (EqualityComparer<TValue>.Default.Equals(currentEffective, _targetValue))
            return;

        if (CanInterpolate(_targetValue, currentEffective))
            StartTransition(_targetValue, currentEffective);
    }

    private TValue UnboxOrDefault(object? value)
        => value is TValue typed ? typed : Property.DefaultValue;

    private static bool CanInterpolate(TValue from, TValue to)
    {
        if (EqualityComparer<TValue>.Default.Equals(from, to))
            return false;

        // 跳过 NaN 或无穷大（例如 Width/Height 从自动尺寸变为固定值），避免插值产生无效布局数值
        if (from is double fromDouble
            && !double.IsFinite(fromDouble))
        {
            return false;
        }

        if (to is double toDouble
            && !double.IsFinite(toDouble))
        {
            return false;
        }

        return true;
    }
}

/// <summary>
/// 为 <see cref="ShimakazeObject"/> 提供流式属性动画与属性过渡扩展方法。
/// </summary>
public static class AnimationExtensions
{
    /// <summary>
    /// 从属性当前生效值平滑动画过渡到指定目标值，并立即开始播放。
    /// </summary>
    /// <typeparam name="TValue">目标属性的值类型。</typeparam>
    /// <param name="target">目标对象。</param>
    /// <param name="property">要执行动画的样式属性。</param>
    /// <param name="to">目标值。</param>
    /// <param name="duration">单程持续时间。</param>
    /// <param name="easing">缓动函数，默认使用 <see cref="CubicEaseOut.Instance"/>。</param>
    /// <param name="interpolator">强类型插值器，默认自动匹配内置零反射插值器。</param>
    /// <param name="fillBehavior">动画完成后的值保留策略，默认为 <see cref="FillBehavior.HoldEnd"/>。</param>
    /// <param name="repeatCount">重复次数，默认为 <c>1</c>。</param>
    /// <param name="autoReverse">是否在每次迭代后反向播放，默认为 <see langword="false"/>。</param>
    /// <returns>已启动的 <see cref="PropertyAnimation{TValue}"/> 实例（可直接 <see langword="await"/> 或手动控制）。</returns>
    public static PropertyAnimation<TValue> Animate<TValue>(
        this ShimakazeObject target,
        StyledProperty<TValue> property,
        TValue to,
        TimeSpan duration,
        IEasing? easing = null,
        IInterpolator<TValue>? interpolator = null,
        FillBehavior fillBehavior = FillBehavior.HoldEnd,
        int repeatCount = 1,
        bool autoReverse = false)
    {
        var from = target.GetValue(property);
        return target.Animate(
            property,
            from,
            to,
            duration,
            easing,
            interpolator,
            fillBehavior,
            repeatCount,
            autoReverse);
    }

    /// <summary>
    /// 在显式指定的起始值与目标值之间执行属性动画，并立即开始播放。
    /// </summary>
    /// <typeparam name="TValue">目标属性的值类型。</typeparam>
    /// <param name="target">目标对象。</param>
    /// <param name="property">要执行动画的样式属性。</param>
    /// <param name="from">起始值。</param>
    /// <param name="to">目标值。</param>
    /// <param name="duration">单程持续时间。</param>
    /// <param name="easing">缓动函数，默认使用 <see cref="CubicEaseOut.Instance"/>。</param>
    /// <param name="interpolator">强类型插值器，默认自动匹配内置零反射插值器。</param>
    /// <param name="fillBehavior">动画完成后的值保留策略，默认为 <see cref="FillBehavior.HoldEnd"/>。</param>
    /// <param name="repeatCount">重复次数，默认为 <c>1</c>。</param>
    /// <param name="autoReverse">是否在每次迭代后反向播放，默认为 <see langword="false"/>。</param>
    /// <returns>已启动的 <see cref="PropertyAnimation{TValue}"/> 实例（可直接 <see langword="await"/> 或手动控制）。</returns>
    public static PropertyAnimation<TValue> Animate<TValue>(
        this ShimakazeObject target,
        StyledProperty<TValue> property,
        TValue from,
        TValue to,
        TimeSpan duration,
        IEasing? easing = null,
        IInterpolator<TValue>? interpolator = null,
        FillBehavior fillBehavior = FillBehavior.HoldEnd,
        int repeatCount = 1,
        bool autoReverse = false)
    {
        PropertyAnimation<TValue> animation = new(
            target,
            property,
            from,
            to,
            duration,
            easing ?? CubicEaseOut.Instance,
            interpolator)
        {
            FillBehavior = fillBehavior,
            RepeatCount = repeatCount,
            AutoReverse = autoReverse,
        };

        animation.Start();
        return animation;
    }

    /// <summary>
    /// 为指定属性附加一个自动拦截非动画值变更的平滑过渡器。
    /// </summary>
    /// <typeparam name="TValue">目标属性的值类型。</typeparam>
    /// <param name="target">目标对象。</param>
    /// <param name="property">要监听的样式属性。</param>
    /// <param name="duration">过渡持续时间。</param>
    /// <param name="easing">缓动函数，默认使用 <see cref="CubicEaseOut.Instance"/>。</param>
    /// <param name="interpolator">强类型插值器，默认自动匹配内置零反射插值器。</param>
    /// <returns>用于管理或解除该过渡监听的 <see cref="PropertyTransition{TValue}"/> 实例。</returns>
    public static PropertyTransition<TValue> AddTransition<TValue>(
        this ShimakazeObject target,
        StyledProperty<TValue> property,
        TimeSpan duration,
        IEasing? easing = null,
        IInterpolator<TValue>? interpolator = null)
        => new(target, property, duration, easing, interpolator);
}