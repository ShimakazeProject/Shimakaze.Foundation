using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示用于管理线程工作项队列并在关联的 UI 线程上按优先级调度执行的消息调度器。
/// </summary>
/// <remarks>
/// 队列按严格优先级出队：<see cref="DispatcherPriority.High"/> &gt; <see cref="DispatcherPriority.Normal"/>
/// &gt; <see cref="DispatcherPriority.Low"/> &gt; <see cref="DispatcherPriority.Idle"/>。
/// 平台后端应在处理完所有待处理的系统消息之后再处理调度队列，从而保证 Idle 任务只在系统空闲时执行。
/// </remarks>
public sealed class Dispatcher : IDisposable
{
    private readonly ConcurrentQueue<DispatcherTask>[] _queues =
    [
        new(), // Idle
        new(), // Low
        new(), // Normal
        new(), // High
    ];

    private readonly Thread _thread;
    private readonly Action _wakeUp;
    private readonly SynchronizationContext? _previousSyncContext;
    private int _wakeUpRequested;
    private int _isShutDown;
    private int _disposed;

    /// <summary>
    /// 初始化调度器，并将当前线程绑定为 UI 线程。
    /// </summary>
    /// <param name="wakeUp">当有新任务入队时用于唤醒平台主循环的回调，可在任意线程上调用。</param>
    internal Dispatcher(Action wakeUp)
    {
        _thread = Thread.CurrentThread;
        _wakeUp = wakeUp;
        _previousSyncContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(this));
        if (OperatingSystem.IsWindows())
        {
            if (!Thread.CurrentThread.TrySetApartmentState(ApartmentState.STA))
            {
                // MTA 线程无法直接切换到 STA，必须先切换为 Unknown 再切换到 STA。
                Thread.CurrentThread.SetApartmentState(ApartmentState.Unknown);
                Thread.CurrentThread.SetApartmentState(ApartmentState.STA);
            }

            Debug.Assert(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA, "UI线程必须为STA线程");
        }
    }

    /// <summary>
    /// 当通过 <see cref="DispatcherSynchronizationContext.Post"/> 投递的工作项引发未处理异常时发生。
    /// </summary>
    /// <remarks>
    /// 若没有处理程序将 <see cref="DispatcherUnhandledExceptionEventArgs.Handled"/> 设为 <see langword="true"/>，异常将在主循环中重新引发。
    /// </remarks>
    public event EventHandler<DispatcherUnhandledExceptionEventArgs>? UnhandledException;

    /// <summary>
    /// 检查当前线程是否为 UI 线程。
    /// </summary>
    /// <returns>如果当前线程是 UI 线程返回 <see langword="true"/>，否则返回 <see langword="false"/>。</returns>
    public bool CheckAccess() => _thread == Thread.CurrentThread;

    /// <summary>
    /// 确保当前线程为 UI 线程。
    /// </summary>
    /// <exception cref="InvalidOperationException">当前线程不是 UI 线程。</exception>
    public void VerifyAccess()
    {
        if (!CheckAccess())
            throw new InvalidOperationException("调用线程无法访问此对象，因为它属于另一个线程。");
    }

    /// <summary>
    /// 获取一个值，指示队列中是否还有待执行的任务。
    /// </summary>
    internal bool HasPendingTasks
    {
        get
        {
            foreach (var queue in _queues)
            {
                if (!queue.IsEmpty)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// 获取一个值，指示调度器是否已关闭。
    /// </summary>
    internal bool IsShutDown => Volatile.Read(ref _isShutDown) is not 0;

    /// <summary>
    /// 获取队列中待执行任务的快照数量。
    /// </summary>
    internal int PendingTaskCount
    {
        get
        {
            int count = 0;
            foreach (var queue in _queues)
                count += queue.Count;

            return count;
        }
    }

    /// <summary>
    /// 清除唤醒请求标记。平台主循环应在开始处理队列 <b>之前</b> 调用，以避免丢失唤醒。
    /// </summary>
    internal void ResetWakeUp() => Volatile.Write(ref _wakeUpRequested, 0);

    /// <summary>
    /// 请求唤醒平台主循环。
    /// </summary>
    internal void RequestWakeUp()
    {
        if (Interlocked.Exchange(ref _wakeUpRequested, 1) is 0)
            _wakeUp();
    }

    /// <summary>
    /// 关闭调度器并取消所有尚未执行的队列任务。
    /// </summary>
    internal void Shutdown()
    {
        Volatile.Write(ref _isShutDown, 1);
        while (TryDequeue(out var task))
            task.Cancel();
    }

    private void Enqueue(DispatcherTask task)
    {
        if (IsShutDown)
        {
            task.Cancel();
            return;
        }

        int index = Math.Clamp((int)task.Priority, 0, _queues.Length - 1);
        _queues[index].Enqueue(task);

        RequestWakeUp();
    }

    /// <summary>
    /// 按严格优先级从队列中取出一个待执行任务。仅可在 UI 线程上调用。
    /// </summary>
    internal bool TryDequeue([NotNullWhen(true)] out DispatcherTask? task)
    {
        for (int i = _queues.Length - 1; i >= 0; i--)
        {
            if (_queues[i].TryDequeue(out task))
                return true;
        }

        task = null;
        return false;
    }

    /// <summary>
    /// 引发 <see cref="UnhandledException"/> 事件。
    /// </summary>
    /// <returns>异常是否已被处理。</returns>
    internal bool RaiseUnhandledException(Exception exception)
    {
        DispatcherUnhandledExceptionEventArgs e = new(exception);
        UnhandledException?.Invoke(this, e);
        return e.Handled;
    }

    /// <summary>
    /// 投递一个“发后即忘”的工作项。其未处理异常会经由 <see cref="UnhandledException"/> 上报，未处理时在主循环中重新引发。
    /// </summary>
    internal void Post(DispatcherPriority priority, Action action)
        => Enqueue(new DispatcherTask<object?>(this, priority, _ =>
        {
            action();
            return null;
        }, CancellationToken.None, propagateUnhandledException: true));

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
        DispatcherTask<object?> task = new(this, priority, ct =>
        {
            action(ct);
            return null;
        }, cancellationToken);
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
        DispatcherTask<TResult> task = new(this, priority, action, cancellationToken);
        Enqueue(task);
        return task;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) is not 0)
            return;

        Shutdown();
        if (CheckAccess())
            SynchronizationContext.SetSynchronizationContext(_previousSyncContext);
    }
}