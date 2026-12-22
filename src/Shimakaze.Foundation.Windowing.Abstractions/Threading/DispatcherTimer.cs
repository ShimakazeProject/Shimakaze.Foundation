using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示按指定时间间隔在 <see cref="Dispatcher"/> 线程上周期性触发的定时器。
/// </summary>
/// <remarks>
/// 使用指定的调度器和优先级初始化 <see cref="DispatcherTimer"/> 类的新实例。
/// </remarks>
/// <param name="dispatcher">
/// 用于派发 <see cref="Tick"/> 事件的调度器。
/// </param>
/// <param name="priority">
/// 派发 <see cref="Tick"/> 事件时使用的优先级。
/// </param>
public sealed class DispatcherTimer(Dispatcher dispatcher, DispatcherPriority priority = DispatcherPriority.Normal) : IDisposable
{
    private enum TimerState : byte
    {
        Stopped = 0,
        Running = 1,
        Disposed = 2,
    }

    private static readonly TimeSpan MaxInterval = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    private readonly Dispatcher _dispatcher = dispatcher;
    private readonly DispatcherPriority _priority = priority;
    private Timer? _timer;
    private long _intervalTicks = TimeSpan.FromMilliseconds(16).Ticks;
    private TimerState _state = TimerState.Stopped;
    private int _version;
    private bool _tickPending;

    /// <summary>
    /// 使用当前应用程序调度器初始化 <see cref="DispatcherTimer"/> 类的新实例。
    /// </summary>
    public DispatcherTimer()
        : this(Application.Current.Dispatcher, DispatcherPriority.Normal)
    {
    }

    /// <summary>
    /// 当定时器间隔到期时在关联的 <see cref="Dispatcher"/> 线程上发生。
    /// </summary>
    public event EventHandler? Tick;

    /// <summary>
    /// 获取或设置定时器触发的时间间隔。
    /// </summary>
    public TimeSpan Interval
    {
        get => new(Interlocked.Read(ref _intervalTicks));
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxInterval);

            _ = Interlocked.Exchange(ref _intervalTicks, value.Ticks);
            int version = Interlocked.Increment(ref _version);
            if (ReadState() is TimerState.Running)
                ReplaceTimer(version, value);
        }
    }

    /// <summary>
    /// 获取或设置一个值，指示定时器当前是否正在运行。
    /// </summary>
    public bool IsEnabled
    {
        get => ReadState() is TimerState.Running;
        set
        {
            if (value)
                Start();
            else
                Stop();
        }
    }

    /// <summary>
    /// 启动定时器。
    /// </summary>
    public void Start()
    {
        var previous = Interlocked.CompareExchange(ref _state, TimerState.Running, TimerState.Stopped);
        ObjectDisposedException.ThrowIf(previous is TimerState.Disposed, this);

        if (previous is not TimerState.Stopped)
            return;

        int version = Interlocked.Increment(ref _version);
        TimeSpan interval = new(Interlocked.Read(ref _intervalTicks));
        ReplaceTimer(version, interval);
    }

    /// <summary>
    /// 停止定时器。
    /// </summary>
    public void Stop()
    {
        if (Interlocked.CompareExchange(ref _state, TimerState.Stopped, TimerState.Running) is not TimerState.Running)
            return;

        _ = Interlocked.Increment(ref _version);
        Interlocked.Exchange(ref _timer, null)?.Dispose();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _state, TimerState.Disposed) is TimerState.Disposed)
            return;

        _ = Interlocked.Increment(ref _version);
        Interlocked.Exchange(ref _timer, null)?.Dispose();
    }

    private TimerState ReadState()
        => (TimerState)Volatile.Read(ref Unsafe.As<TimerState, byte>(ref _state));

    private void ReplaceTimer(int expectedVersion, TimeSpan interval)
    {
        Timer newTimer = new(OnTimerCallback, null, interval, interval);
        if (Volatile.Read(ref _version) != expectedVersion
            || ReadState() is not TimerState.Running)
        {
            newTimer.Dispose();
            return;
        }

        Interlocked.Exchange(ref _timer, newTimer)?.Dispose();

        if (Volatile.Read(ref _version) != expectedVersion
            || ReadState() is not TimerState.Running)
        {
            if (Interlocked.CompareExchange(ref _timer, null, newTimer) == newTimer)
                newTimer.Dispose();
        }
    }

    private void OnTimerCallback(object? state)
    {
        if (ReadState() is not TimerState.Running)
            return;

        if (Interlocked.Exchange(ref _tickPending, true))
            return;

        _ = _dispatcher.InvokeAsync(_priority, OnTick);
    }

    private void OnTick()
    {
        try
        {
            if (ReadState() is not TimerState.Running)
                return;

            Tick?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            Volatile.Write(ref _tickPending, false);
        }
    }
}