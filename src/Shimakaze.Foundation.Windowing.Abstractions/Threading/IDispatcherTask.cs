using System.Threading;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示由 <see cref="Dispatcher"/> 调度的异步操作任务。
/// </summary>
public interface IDispatcherTask
{
    /// <summary>
    /// 获取任务的调度优先级。
    /// </summary>
    DispatcherPriority Priority { get; }

    /// <summary>
    /// 获取任务的当前状态。
    /// </summary>
    DispatcherTaskStatus Status { get; }

    /// <summary>
    /// 获取与任务关联的取消令牌。
    /// </summary>
    CancellationToken CancellationToken { get; }

    /// <summary>
    /// 获取表示此任务完成的 <see cref="Task"/>。
    /// </summary>
    Task AsTask();

    /// <summary>
    /// 获取用于等待此任务完成的等待器。
    /// </summary>
    /// <returns>任务等待器。</returns>
    IDispatcherTaskAwaiter GetAwaiter();
}

/// <summary>
/// 表示由 <see cref="Dispatcher"/> 调度的带返回值的异步操作任务。
/// </summary>
/// <typeparam name="TResult">任务结果的类型。</typeparam>
public interface IDispatcherTask<TResult> : IDispatcherTask
{
    /// <summary>
    /// 获取表示此任务完成的 <see cref="Task{TResult}"/>。
    /// </summary>
    new Task<TResult> AsTask();

    /// <summary>
    /// 获取用于等待此任务完成并获取结果的等待器。
    /// </summary>
    /// <returns>泛型任务等待器。</returns>
    new IDispatcherTaskAwaiter<TResult> GetAwaiter();

    Task IDispatcherTask.AsTask() => AsTask();

    IDispatcherTaskAwaiter IDispatcherTask.GetAwaiter() => GetAwaiter();
}