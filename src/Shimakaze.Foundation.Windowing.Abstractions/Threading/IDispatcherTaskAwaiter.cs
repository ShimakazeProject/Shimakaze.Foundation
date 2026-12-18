using System.Runtime.CompilerServices;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示用于等待 <see cref="IDispatcherTask"/> 完成的等待器。
/// </summary>
public interface IDispatcherTaskAwaiter : ICriticalNotifyCompletion
{
    /// <summary>
    /// 获取一个值，该值指示关联的任务是否已完成。
    /// </summary>
    bool IsCompleted { get; }

    /// <summary>
    /// 结束对关联任务完成的等待，并在任务失败或取消时重新引发相应异常。
    /// </summary>
    void GetResult();
}

/// <summary>
/// 表示用于等待 <see cref="IDispatcherTask{TResult}"/> 完成并获取结果的等待器。
/// </summary>
/// <typeparam name="TResult">任务结果的类型。</typeparam>
public interface IDispatcherTaskAwaiter<out TResult> : IDispatcherTaskAwaiter
{
    /// <summary>
    /// 结束对关联任务完成的等待并返回结果，在任务失败或取消时重新引发相应异常。
    /// </summary>
    /// <returns>任务的执行结果。</returns>
    new TResult GetResult();

    void IDispatcherTaskAwaiter.GetResult() => GetResult();
}