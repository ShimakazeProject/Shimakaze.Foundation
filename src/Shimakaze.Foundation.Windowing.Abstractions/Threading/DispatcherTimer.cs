using System;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示按指定时间间隔在 <see cref="Dispatcher"/> 线程上周期性触发的定时器。
/// </summary>
public sealed class DispatcherTimer : IDisposable
{
    private static readonly TimeSpan MaxInterval = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    private readonly Dispatcher _dispatcher;
    private readonly DispatcherPriority _priority;
    private readonly Lock _lock = new();
    private Timer? _timer;
    private TimeSpan _interval;
    private bool _isEnabled;
    private bool _disposed;
    private int _tickPending;

    /// <summary>
    /// 使用当前应用程序调度器初始化 <see cref="DispatcherTimer"/> 类的新实例。
    /// </summary>
    public DispatcherTimer()
        : this(Application.Current.Dispatcher, DispatcherPriority.Normal)
    {
    }

    /// <summary>
    /// 使用指定的调度器和优先级初始化 <see cref="DispatcherTimer"/> 类的新实例。
    /// </summary>
    /// <param name="dispatcher">
    /// 用于派发 <see cref="Tick"/> 事件的调度器。
    /// </param>
    /// <param name="priority">
    /// 派发 <see cref="Tick"/> 事件时使用的优先级。
    /// </param>
    public DispatcherTimer(Dispatcher dispatcher, DispatcherPriority priority = DispatcherPriority.Normal)
    {
        _dispatcher = dispatcher;
        _priority = priority;
        _interval = TimeSpan.FromMilliseconds(16);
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
        get
        {
            using (_lock.EnterScope())
                return _interval;
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxInterval);

            using (_lock.EnterScope())
            {
                _interval = value;
                if (_isEnabled
                    && _timer is not null)
                {
                    _timer.Change(value, value);
                }
            }
        }
    }

    /// <summary>
    /// 获取或设置一个值，指示定时器当前是否正在运行。
    /// </summary>
    public bool IsEnabled
    {
        get
        {
            using (_lock.EnterScope())
                return _isEnabled;
        }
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
        using (_lock.EnterScope())
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_isEnabled)
                return;

            _isEnabled = true;
            _timer = new(OnTimerCallback, null, _interval, _interval);
        }
    }

    /// <summary>
    /// 停止定时器。
    /// </summary>
    public void Stop()
    {
        using (_lock.EnterScope())
        {
            if (!_isEnabled)
                return;

            _isEnabled = false;
            _timer?.Dispose();
            _timer = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        using (_lock.EnterScope())
        {
            if (_disposed)
                return;

            _disposed = true;
            _isEnabled = false;
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void OnTimerCallback(object? state)
    {
        using (_lock.EnterScope())
        {
            if (!_isEnabled
                || _disposed)
            {
                return;
            }
        }

        if (Interlocked.Exchange(ref _tickPending, 1) is not 0)
            return;

        _dispatcher.InvokeAsync(_priority, OnTick);
    }

    private void OnTick()
    {
        try
        {
            using (_lock.EnterScope())
            {
                if (!_isEnabled
                    || _disposed)
                {
                    return;
                }
            }

            Tick?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            Volatile.Write(ref _tickPending, 0);
        }
    }
}