using System;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 调度队列中的任务基类。仅供 <see cref="Dispatcher"/> 内部执行。
/// </summary>
internal abstract class DispatcherTask(DispatcherPriority priority)
{
    public DispatcherPriority Priority { get; } = priority;

    /// <summary>
    /// 在 UI 线程上执行任务。同一任务至多执行一次，重复调用将被忽略。
    /// </summary>
    public abstract void Invoke();

    /// <summary>
    /// 取消尚未执行的任务。
    /// </summary>
    public abstract void Cancel();
}

/// <summary>
/// 基于 <see cref="TaskCompletionSource{TResult}"/> 实现的调度任务。
/// </summary>
internal sealed class DispatcherTask<TResult> : DispatcherTask, IDispatcherTask<TResult>
{
    private enum ExecutionState : byte
    {
        Waiting = 0,
        Running = 1,
        Done = 2,
    }

    private readonly Dispatcher _dispatcher;
    private readonly Func<CancellationToken, TResult> _action;
    private readonly bool _propagateUnhandledException;
    private readonly TaskCompletionSource<TResult> _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Awaiter _awaiter;
    private readonly CancellationTokenRegistration _registration;
    private ExecutionState _state;

    public DispatcherTask(
        Dispatcher dispatcher,
        DispatcherPriority priority,
        Func<CancellationToken, TResult> action,
        CancellationToken cancellationToken,
        bool propagateUnhandledException = false)
        : base(priority)
    {
        _dispatcher = dispatcher;
        _action = action;
        _propagateUnhandledException = propagateUnhandledException;
        CancellationToken = cancellationToken;
        _awaiter = new(this);

        if (cancellationToken.CanBeCanceled)
            _registration = cancellationToken.Register(static s => ((DispatcherTask<TResult>)s!).OnCanceled(), this);
    }

    public CancellationToken CancellationToken { get; }

    public DispatcherTaskStatus Status => _tcs.Task.Status switch
    {
        TaskStatus.RanToCompletion => DispatcherTaskStatus.Completed,
        TaskStatus.Faulted => DispatcherTaskStatus.Faulted,
        TaskStatus.Canceled => DispatcherTaskStatus.Canceled,
        TaskStatus.Created or TaskStatus.WaitingForActivation or TaskStatus.WaitingToRun or TaskStatus.Running or TaskStatus.WaitingForChildrenToComplete => ReadState() is ExecutionState.Running ? DispatcherTaskStatus.Running : DispatcherTaskStatus.WaitingToRun,
        _ => DispatcherTaskStatus.WaitingToRun,
    };

    public Task<TResult> AsTask() => _tcs.Task;

    Task IDispatcherTask.AsTask() => _tcs.Task;

    public IDispatcherTaskAwaiter<TResult> GetAwaiter() => _awaiter;

    private ExecutionState ReadState()
        => (ExecutionState)Volatile.Read(ref Unsafe.As<ExecutionState, byte>(ref _state));

    private void WriteState(ExecutionState state)
        => Volatile.Write(ref Unsafe.As<ExecutionState, byte>(ref _state), (byte)state);

    private void OnCanceled()
    {
        if (Interlocked.CompareExchange(ref _state, ExecutionState.Done, ExecutionState.Waiting) is ExecutionState.Waiting)
        {
            _registration.Unregister();
            _tcs.TrySetCanceled(CancellationToken);
        }
    }

    public override void Cancel()
    {
        if (Interlocked.CompareExchange(ref _state, ExecutionState.Done, ExecutionState.Waiting) is ExecutionState.Waiting)
        {
            _registration.Unregister();
            _tcs.TrySetCanceled();
        }
    }

    public override void Invoke()
    {
        if (Interlocked.CompareExchange(ref _state, ExecutionState.Running, ExecutionState.Waiting) is not ExecutionState.Waiting)
            return;

        _registration.Dispose();
        try
        {
            CancellationToken.ThrowIfCancellationRequested();
            var result = _action(CancellationToken);
            WriteState(ExecutionState.Done);
            _tcs.TrySetResult(result);
        }
        catch (OperationCanceledException ex) when (ex.CancellationToken == CancellationToken && CancellationToken.IsCancellationRequested)
        {
            WriteState(ExecutionState.Done);
            _tcs.TrySetCanceled(CancellationToken);
        }
        catch (Exception ex)
        {
            WriteState(ExecutionState.Done);
            _tcs.TrySetException(ex);
            if (_propagateUnhandledException
                && !_dispatcher.RaiseUnhandledException(ex))
            {
                ExceptionDispatchInfo.Throw(ex);
            }
        }
    }

    private sealed class Awaiter(DispatcherTask<TResult> task) : IDispatcherTaskAwaiter<TResult>
    {
        public bool IsCompleted => task._tcs.Task.IsCompleted;

        public TResult GetResult()
        {
            // 在 UI 线程上同步等待尚未执行的任务时直接内联执行，避免 UI 线程自锁。
            if (!task._tcs.Task.IsCompleted
                && task._dispatcher.CheckAccess())
            {
                task.Invoke();
            }

            return task._tcs.Task.GetAwaiter().GetResult();
        }

        public void OnCompleted(Action continuation) => task._tcs.Task.GetAwaiter().OnCompleted(continuation);

        public void UnsafeOnCompleted(Action continuation) => task._tcs.Task.GetAwaiter().UnsafeOnCompleted(continuation);
    }
}