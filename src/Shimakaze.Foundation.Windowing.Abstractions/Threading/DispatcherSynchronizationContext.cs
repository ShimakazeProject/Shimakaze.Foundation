using System;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 为 <see cref="Dispatcher"/> 提供同步上下文，以便将异步续延封送到关联的 UI 线程。
/// </summary>
/// <param name="dispatcher">关联的调度器实例。</param>
public sealed class DispatcherSynchronizationContext(Dispatcher dispatcher) : SynchronizationContext
{
    /// <summary>
    /// 将同步消息分派到调度器关联的线程。
    /// </summary>
    /// <param name="d">要调用的 <see cref="SendOrPostCallback"/> 委托。</param>
    /// <param name="state">传递给委托的状态对象。</param>
    public override void Send(SendOrPostCallback d, object? state)
    {
        if (dispatcher.IsShutDown)
            throw new InvalidOperationException("调度器已关闭，无法执行同步操作。");

        if (dispatcher.CheckAccess())
            d(state);
        else
            dispatcher.InvokeAsync(DispatcherPriority.Normal, () => d(state)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// 将异步消息分派到调度器关联的线程。
    /// </summary>
    /// <param name="d">要调用的 <see cref="SendOrPostCallback"/> 委托。</param>
    /// <param name="state">传递给委托的状态对象。</param>
    public override void Post(SendOrPostCallback d, object? state)
        => dispatcher.Post(DispatcherPriority.Normal, () => d(state));
}