using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示用于管理线程工作项队列并在关联的 UI 线程上按优先级调度执行的消息调度器。
/// </summary>
public sealed class Dispatcher
{
    private const int HighPriorityThreshold = 4;
    private const int NormalPriorityThreshold = 4;
    private const int LowPriorityThreshold = 4;
    private const int IdlePriorityThreshold = 4;

    private readonly ConcurrentQueue<IDispatcherTask> _high = new();
    private readonly ConcurrentQueue<IDispatcherTask> _normal = new();
    private readonly ConcurrentQueue<IDispatcherTask> _low = new();
    private readonly ConcurrentQueue<IDispatcherTask> _idle = new();

    private volatile int _highCount;
    private volatile int _normalCount;
    private volatile int _lowCount;
    private volatile int _idleCount;

    private readonly Thread _thread;

    /// <summary>
    /// 初始化调度器，创建并配置UI线程
    /// </summary>
    internal Dispatcher()
    {
        _thread = Thread.CurrentThread;
        DispatcherSynchronizationContext context = new(this);
        SynchronizationContext.SetSynchronizationContext(context);
        if (OperatingSystem.IsWindows())
        {
            if (!Thread.CurrentThread.TrySetApartmentState(ApartmentState.STA))
            {
                Thread.CurrentThread.SetApartmentState(ApartmentState.Unknown);
                Thread.CurrentThread.SetApartmentState(ApartmentState.STA);
            }

            Debug.Assert(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA, "UI线程必须为STA线程");
        }
    }

    /// <summary>
    /// 检查当前线程是否为UI线程
    /// </summary>
    /// <returns>如果当前线程是UI线程返回true，否则返回false</returns>
    public bool CheckAccess() => _thread == Thread.CurrentThread;

    /// <summary>
    /// 将任务加入对应优先级的调度队列。
    /// </summary>
    /// <param name="task">要加入调度队列的任务。</param>
    private void Enqueue(IDispatcherTask task)
    {
        var queue = task.Priority switch
        {
            DispatcherPriority.Idle => _idle,
            DispatcherPriority.Low => _low,
            DispatcherPriority.Normal => _normal,
            DispatcherPriority.High => _high,
            _ => _normal,
        };
        queue.Enqueue(task);
    }

    /// <summary>
    /// 尝试从调度队列中按优先级顺序取出一个待执行的任务。
    /// </summary>
    /// <param name="task">当方法返回 <see langword="true"/> 时，包含取出的任务；否则为 <see langword="null"/>。</param>
    /// <returns>如果成功取出任务则返回 <see langword="true"/>；否则返回 <see langword="false"/>。</returns>
    internal bool Dequeue([NotNullWhen(true)] out IDispatcherTask? task)
    {
        if (_highCount < HighPriorityThreshold && _high.TryDequeue(out task))
        {
            Interlocked.Increment(ref _highCount);
            return true;
        }
        Interlocked.Exchange(ref _highCount, 0);

        if (_normalCount < NormalPriorityThreshold && _normal.TryDequeue(out task))
        {
            Interlocked.Increment(ref _normalCount);
            return true;
        }
        Interlocked.Exchange(ref _normalCount, 0);

        if (_lowCount < LowPriorityThreshold && _low.TryDequeue(out task))
        {
            Interlocked.Increment(ref _lowCount);
            return true;
        }
        Interlocked.Exchange(ref _lowCount, 0);

        if (_idleCount < IdlePriorityThreshold && _idle.TryDequeue(out task))
        {
            Interlocked.Increment(ref _idleCount);
            return true;
        }
        Interlocked.Exchange(ref _idleCount, 0);

        task = null;
        return false;
    }

    /// <summary>
    /// 在 UI 线程上异步执行指定操作。
    /// </summary>
    /// <param name="priority">调度优先级。</param>
    /// <param name="action">要执行的操作。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>表示已调度操作的任务。</returns>
    public IDispatcherTask InvokeAsync(DispatcherPriority priority, Action action, CancellationToken cancellationToken = default)
        => InvokeAsync(priority, _ => action(), cancellationToken);

    /// <summary>
    /// 在 UI 线程上异步执行支持取消的操作。
    /// </summary>
    /// <param name="priority">调度优先级。</param>
    /// <param name="action">接收取消令牌并要执行的操作。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>表示已调度操作的任务。</returns>
    public IDispatcherTask InvokeAsync(DispatcherPriority priority, Action<CancellationToken> action, CancellationToken cancellationToken = default)
    {
        DispatcherTask task = new(priority, action, cancellationToken);
        Enqueue(task);
        return task;
    }

    /// <summary>
    /// 在 UI 线程上异步执行带返回值的操作。
    /// </summary>
    /// <typeparam name="TResult">操作返回值的类型。</typeparam>
    /// <param name="priority">调度优先级。</param>
    /// <param name="action">要执行并返回结果的函数。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>表示已调度操作的泛型任务。</returns>
    public IDispatcherTask<TResult> InvokeAsync<TResult>(DispatcherPriority priority, Func<TResult> action, CancellationToken cancellationToken = default)
        => InvokeAsync(priority, _ => action(), cancellationToken);

    /// <summary>
    /// 在 UI 线程上异步执行支持取消且带返回值的操作。
    /// </summary>
    /// <typeparam name="TResult">操作返回值的类型。</typeparam>
    /// <param name="priority">调度优先级。</param>
    /// <param name="action">接收取消令牌并返回结果的函数。</param>
    /// <param name="cancellationToken">用于取消操作的取消令牌。</param>
    /// <returns>表示已调度操作的泛型任务。</returns>
    public IDispatcherTask<TResult> InvokeAsync<TResult>(DispatcherPriority priority, Func<CancellationToken, TResult> action, CancellationToken cancellationToken = default)
    {
        DispatcherTask<TResult> task = new(priority, action, cancellationToken);
        Enqueue(task);
        return task;
    }
}