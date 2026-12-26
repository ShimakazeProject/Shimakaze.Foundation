using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Animation;

/// <summary>
/// 指定属性动画完成后的值保留策略。
/// </summary>
public enum FillBehavior : byte
{
    /// <summary>
    /// 动画完成后在 <see cref="BindingPriority.Animation"/> 优先级上保留最终值。
    /// </summary>
    HoldEnd = 0,

    /// <summary>
    /// 动画完成后清除 <see cref="BindingPriority.Animation"/> 优先级上的值，使属性回落到底层生效值。
    /// </summary>
    Stop = 1,
}

/// <summary>
/// 表示属性动画当前的生命周期状态。
/// </summary>
public enum AnimationState : byte
{
    /// <summary>
    /// 尚未启动。
    /// </summary>
    Idle = 0,

    /// <summary>
    /// 正在播放。
    /// </summary>
    Running = 1,

    /// <summary>
    /// 已暂停。
    /// </summary>
    Paused = 2,

    /// <summary>
    /// 已自然播放完成。
    /// </summary>
    Completed = 3,

    /// <summary>
    /// 已被手动停止或被同一属性上的新动画取代。
    /// </summary>
    Cancelled = 4,
}

/// <summary>
/// 供内部冲突裁决表管理的活跃动画取消契约。
/// </summary>
internal interface IActiveAnimation
{
    /// <summary>
    /// 在被同一目标属性的新动画取代时取消当前动画（不清除动画层属性以避免单帧闪烁）。
    /// </summary>
    void CancelForReplacement();
}

/// <summary>
/// 按 <c>(ShimakazeObject, Property.Id)</c> 追踪当前活跃动画，避免同一属性同时运行多个冲突动画。
/// </summary>
internal static class ActiveAnimationRegistry
{
    private static readonly Lock SyncLock = new();
    private static readonly ConditionalWeakTable<ShimakazeObject, Dictionary<int, IActiveAnimation>> ActiveTable = [];

    public static void Activate(ShimakazeObject target, int propertyId, IActiveAnimation animation)
    {
        IActiveAnimation? previous = null;

        using (SyncLock.EnterScope())
        {
            var map = ActiveTable.GetOrCreateValue(target);
            if (map.TryGetValue(propertyId, out var existing)
                && !ReferenceEquals(existing, animation))
            {
                previous = existing;
            }

            map[propertyId] = animation;
        }

        previous?.CancelForReplacement();
    }

    public static void Deactivate(ShimakazeObject target, int propertyId, IActiveAnimation animation)
    {
        using (SyncLock.EnterScope())
        {
            if (ActiveTable.TryGetValue(target, out var map)
                && map.TryGetValue(propertyId, out var existing)
                && ReferenceEquals(existing, animation))
            {
                map.Remove(propertyId);
            }
        }
    }
}

/// <summary>
/// 驱动单个 <see cref="ShimakazeObject"/> 上指定 <see cref="StyledProperty{TValue}"/> 在起止值之间平滑变化的属性动画。
/// 动画帧值写入 <see cref="BindingPriority.Animation"/> 优先级，支持缓动曲线、重复次数、自动反向播放、完成事件与异步等待。
/// </summary>
/// <typeparam name="TValue">目标属性的值类型。</typeparam>
/// <param name="target">要应用动画的目标对象。</param>
/// <param name="property">要执行动画的样式属性。</param>
/// <param name="from">动画起始值。</param>
/// <param name="to">动画目标值。</param>
/// <param name="duration">单次正向（或反向）播放的持续时间。</param>
/// <param name="easing">缓动函数，默认使用 <see cref="LinearEasing.Instance"/>。</param>
/// <param name="interpolator">值插值器，默认按 <typeparamref name="TValue"/> 解析内置零反射插值器。</param>
/// <param name="clock">驱动此动画的帧时钟，默认使用 <see cref="AnimationClock.Shared"/>。</param>
public sealed class PropertyAnimation<TValue>(
    ShimakazeObject target,
    StyledProperty<TValue> property,
    TValue from,
    TValue to,
    TimeSpan duration,
    IEasing? easing = null,
    IInterpolator<TValue>? interpolator = null,
    AnimationClock? clock = null) : IAnimationTickable, IActiveAnimation, IDisposable
{
    /// <summary>
    /// 表示无限循环播放的 <see cref="RepeatCount"/> 特殊值。
    /// </summary>
    public const int Infinite = -1;

    private readonly AnimationClock _clock = clock ?? AnimationClock.Shared;
    private TaskCompletionSource _completionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TimeSpan _elapsed;
    private int _completedIterations;
    private bool _reversing;

    /// <summary>
    /// 当动画自然播放完成时发生。
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// 获取动画作用的目标对象。
    /// </summary>
    public ShimakazeObject Target { get; } = target;

    /// <summary>
    /// 获取动画作用的样式属性。
    /// </summary>
    public StyledProperty<TValue> Property { get; } = property;

    /// <summary>
    /// 获取或设置动画起始值。
    /// </summary>
    public TValue From { get; set; } = from;

    /// <summary>
    /// 获取或设置动画目标值。
    /// </summary>
    public TValue To { get; set; } = to;

    /// <summary>
    /// 获取或设置单程动画持续时间。
    /// </summary>
    public TimeSpan Duration { get; set; } = duration;

    /// <summary>
    /// 获取或设置缓动函数。
    /// </summary>
    public IEasing Easing { get; set; } = easing ?? LinearEasing.Instance;

    /// <summary>
    /// 获取用于计算中间值的强类型插值器。
    /// </summary>
    public IInterpolator<TValue> Interpolator { get; } = interpolator ?? Interpolators.GetDefault<TValue>();

    /// <summary>
    /// 获取或设置动画完成后的值保留策略，默认为 <see cref="FillBehavior.HoldEnd"/>。
    /// </summary>
    public FillBehavior FillBehavior { get; set; } = FillBehavior.HoldEnd;

    /// <summary>
    /// 获取或设置动画播放次数；<c>1</c> 表示播放一次，大于 <c>1</c> 表示重复指定次数，小于 <c>0</c>（如 <see cref="Infinite"/>）表示无限循环，<c>0</c> 表示立即完成。
    /// </summary>
    public int RepeatCount { get; set; } = 1;

    /// <summary>
    /// 获取或设置一个值，指示每次迭代在正向到达终点后是否自动反向播放回起点。
    /// </summary>
    public bool AutoReverse { get; set; }

    /// <summary>
    /// 获取当前动画所处的生命周期状态。
    /// </summary>
    public AnimationState State { get; private set; } = AnimationState.Idle;

    /// <summary>
    /// 获取一个值，指示当前动画是否正在运行。
    /// </summary>
    public bool IsRunning => State is AnimationState.Running;

    /// <summary>
    /// 获取在动画自然完成时完成、在动画被停止或取代时取消的可等待任务句柄。
    /// </summary>
    public Task Completion => _completionSource.Task;

    /// <summary>
    /// 返回等待 <see cref="Completion"/> 的等待器，使动画实例本身支持直接 <see langword="await"/>。
    /// </summary>
    public TaskAwaiter GetAwaiter() => Completion.GetAwaiter();

    /// <summary>
    /// 启动或重新从头播放动画。
    /// </summary>
    public void Start()
    {
        if (State is AnimationState.Running)
            _clock.Unregister(this);

        if (_completionSource.Task.IsCompleted)
            _completionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

        _elapsed = TimeSpan.Zero;
        _completedIterations = 0;
        _reversing = false;

        ActiveAnimationRegistry.Activate(Target, Property.Id, this);

        if (RepeatCount is 0
            || Duration <= TimeSpan.Zero)
        {
            CompleteCore();
            return;
        }

        State = AnimationState.Running;
        ApplyProgress(0.0);
        _clock.Register(this);
    }

    /// <summary>
    /// 启动动画并返回用于等待播放完成的 <see cref="Task"/>。
    /// </summary>
    public Task StartAsync()
    {
        Start();
        return Completion;
    }

    /// <summary>
    /// 暂停正在运行的动画并保留当前帧值。
    /// </summary>
    public void Pause()
    {
        if (State is not AnimationState.Running)
            return;

        State = AnimationState.Paused;
        _clock.Unregister(this);
    }

    /// <summary>
    /// 恢复已暂停的动画。
    /// </summary>
    public void Resume()
    {
        if (State is not AnimationState.Paused)
            return;

        State = AnimationState.Running;
        _clock.Register(this);
    }

    /// <summary>
    /// 停止动画并将其状态标记为 <see cref="AnimationState.Cancelled"/>。
    /// </summary>
    /// <param name="clearAnimationValue">是否同时清除 <see cref="BindingPriority.Animation"/> 层的值，默认为 <see langword="true"/>。</param>
    public void Stop(bool clearAnimationValue = true)
    {
        bool wasActive = State is AnimationState.Running or AnimationState.Paused;
        State = AnimationState.Cancelled;

        if (wasActive)
            _clock.Unregister(this);

        ActiveAnimationRegistry.Deactivate(Target, Property.Id, this);

        if (clearAnimationValue)
            Target.ClearValue(Property, BindingPriority.Animation);

        _ = _completionSource.TrySetCanceled();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (State is AnimationState.Running or AnimationState.Paused)
            Stop(clearAnimationValue: FillBehavior is FillBehavior.Stop);
        else if (FillBehavior is FillBehavior.Stop)
            Target.ClearValue(Property, BindingPriority.Animation);
    }

    void IActiveAnimation.CancelForReplacement() => Stop(clearAnimationValue: false);

    bool IAnimationTickable.OnTick(TimeSpan deltaTime)
    {
        if (State is not AnimationState.Running)
            return false;

        var duration = Duration;
        if (duration <= TimeSpan.Zero)
        {
            CompleteCore();
            return false;
        }

        _elapsed += deltaTime;

        while (_elapsed >= duration)
        {
            if (AutoReverse
                && !_reversing)
            {
                _elapsed -= duration;
                _reversing = true;
                continue;
            }

            _completedIterations++;
            if (RepeatCount > 0
                && _completedIterations >= RepeatCount)
            {
                CompleteCore();
                return false;
            }

            _elapsed -= duration;
            _reversing = false;
        }

        double rawProgress = Math.Clamp(_elapsed.TotalSeconds / duration.TotalSeconds, 0.0, 1.0);
        double directionalProgress = _reversing ? 1.0 - rawProgress : rawProgress;
        ApplyProgress(directionalProgress);
        return true;
    }

    private void ApplyProgress(double progress)
    {
        double eased = Easing.Ease(progress);
        var value = Interpolator.Interpolate(From, To, eased);
        Target.SetValue(Property, value, BindingPriority.Animation);
    }

    private void CompleteCore()
    {
        State = AnimationState.Completed;
        ActiveAnimationRegistry.Deactivate(Target, Property.Id, this);

        if (FillBehavior is FillBehavior.HoldEnd)
        {
            double finalProgress = AutoReverse ? 0.0 : 1.0;
            ApplyProgress(finalProgress);
        }
        else
        {
            Target.ClearValue(Property, BindingPriority.Animation);
        }

        Completed?.Invoke(this, EventArgs.Empty);
        _ = _completionSource.TrySetResult();
    }
}