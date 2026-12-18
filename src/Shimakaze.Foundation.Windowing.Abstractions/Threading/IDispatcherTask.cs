using System.Threading;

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
    /// 获取与任务关联的取消令牌。
    /// </summary>
    CancellationToken CancellationToken { get; }

    /// <summary>
    /// 执行该任务。
    /// </summary>
    void Invoke();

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
public interface IDispatcherTask<out TResult> : IDispatcherTask
{
    /// <summary>
    /// 获取用于等待此任务完成并获取结果的等待器。
    /// </summary>
    /// <returns>泛型任务等待器。</returns>
    new IDispatcherTaskAwaiter<TResult> GetAwaiter();

    IDispatcherTaskAwaiter IDispatcherTask.GetAwaiter() => GetAwaiter();
}