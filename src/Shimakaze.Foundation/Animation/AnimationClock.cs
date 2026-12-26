using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Animation;

/// <summary>
/// 表示由 <see cref="AnimationClock"/> 逐帧驱动的内部动画目标。
/// </summary>
internal interface IAnimationTickable
{
    /// <summary>
    /// 推进一次动画帧步进。
    /// </summary>
    /// <param name="deltaTime">距离上一帧的真实挂钟时间增量。</param>
    /// <returns>若动画仍需继续接收后续帧更新则返回 <see langword="true"/>；若已完成或停止则返回 <see langword="false"/>。</returns>
    bool OnTick(TimeSpan deltaTime);
}

/// <summary>
/// 基于 UI 线程 <see cref="DispatcherTimer"/> 与高精度 <see cref="Stopwatch"/> 的共享动画帧时钟。
/// 当存在活跃动画时自动以约 60 Hz 启动；当活跃动画数量归零时自动停止，保证空闲状态下 CPU 零占用。
/// </summary>
/// <param name="dispatcher">可选的目标调度器；为 <see langword="null"/> 时在首次启动时绑定当前应用程序调度器。</param>
public sealed class AnimationClock(Dispatcher? dispatcher = null) : IDisposable
{
    private static readonly TimeSpan DefaultFrameInterval = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);

    private readonly Lock _lock = new();
    private readonly List<IAnimationTickable> _subscribers = [];
    private readonly List<IAnimationTickable> _tickBuffer = [];
    private readonly Dispatcher? _dispatcher = dispatcher;
    private DispatcherTimer? _timer;
    private TimeSpan _frameInterval = DefaultFrameInterval;
    private long _lastTimestamp;
    private bool _disposed;

    /// <summary>
    /// 获取全局共享的 UI 线程动画时钟实例。
    /// </summary>
    public static AnimationClock Shared { get; } = new();

    /// <summary>
    /// 获取或设置目标帧间隔，默认约为 60 Hz（16.67 ms）。
    /// </summary>
    public TimeSpan FrameInterval
    {
        get
        {
            using (_lock.EnterScope())
                return _frameInterval;
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);

            using (_lock.EnterScope())
            {
                _frameInterval = value;
                _timer?.Interval = value;
            }
        }
    }

    /// <summary>
    /// 获取当前正在由此时钟驱动的活跃动画数量。
    /// </summary>
    public int ActiveCount
    {
        get
        {
            using (_lock.EnterScope())
                return _subscribers.Count;
        }
    }

    /// <summary>
    /// 获取一个值，指示此时钟底层的定时器当前是否正在运行。
    /// </summary>
    public bool IsRunning
    {
        get
        {
            using (_lock.EnterScope())
                return _timer?.IsEnabled ?? false;
        }
    }

    /// <summary>
    /// 注册一个活跃动画目标；当活跃数量由 0 变为 1 时自动启动底层定时器。
    /// </summary>
    internal void Register(IAnimationTickable target)
    {
        DispatcherTimer? timerToStart = null;

        using (_lock.EnterScope())
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_subscribers.Contains(target))
                return;

            _subscribers.Add(target);
            if (_subscribers.Count is 1)
            {
                _lastTimestamp = Stopwatch.GetTimestamp();
                timerToStart = EnsureTimerLocked();
            }
        }

        timerToStart?.Start();
    }

    /// <summary>
    /// 注销一个动画目标；当活跃数量降为 0 时自动停止底层定时器。
    /// </summary>
    internal void Unregister(IAnimationTickable target)
    {
        DispatcherTimer? timerToStop = null;

        using (_lock.EnterScope())
        {
            if (!_subscribers.Remove(target))
                return;

            if (_subscribers.Count is 0)
                timerToStop = _timer;
        }

        timerToStop?.Stop();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DispatcherTimer? timerToDispose;

        using (_lock.EnterScope())
        {
            if (_disposed)
                return;

            _disposed = true;
            _subscribers.Clear();
            timerToDispose = _timer;
            _timer = null;
        }

        if (timerToDispose is not null)
        {
            timerToDispose.Tick -= OnTimerTick;
            timerToDispose.Dispose();
        }
    }

    private DispatcherTimer EnsureTimerLocked()
    {
        if (_timer is null)
        {
            _timer = _dispatcher is not null
                ? new(_dispatcher, DispatcherPriority.Normal)
                : new();
            _timer.Interval = _frameInterval;
            _timer.Tick += OnTimerTick;
        }

        return _timer;
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        TimeSpan deltaTime;

        using (_lock.EnterScope())
        {
            if (_disposed
                || _subscribers.Count is 0)
            {
                _timer?.Stop();
                return;
            }

            deltaTime = Stopwatch.GetElapsedTime(_lastTimestamp, now);
            if (deltaTime < TimeSpan.Zero)
                deltaTime = TimeSpan.Zero;

            _lastTimestamp = now;

            _tickBuffer.Clear();
            _tickBuffer.AddRange(_subscribers);
        }

        List<IAnimationTickable>? completed = null;
        try
        {
            for (int i = 0; i < _tickBuffer.Count; i++)
            {
                var subscriber = _tickBuffer[i];
                if (!subscriber.OnTick(deltaTime))
                {
                    completed ??= [];
                    completed.Add(subscriber);
                }
            }
        }
        finally
        {
            _tickBuffer.Clear();
        }

        DispatcherTimer? timerToStop = null;

        using (_lock.EnterScope())
        {
            if (completed is not null)
            {
                for (int i = 0; i < completed.Count; i++)
                    _subscribers.Remove(completed[i]);
            }

            if (_subscribers.Count is 0)
                timerToStop = _timer;
        }

        timerToStop?.Stop();
    }
}