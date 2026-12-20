namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 表示 <see cref="IDispatcherTask"/> 的当前执行状态。
/// </summary>
public enum DispatcherTaskStatus : byte
{
    /// <summary>
    /// 任务已创建并等待调度器执行。
    /// </summary>
    WaitingToRun,

    /// <summary>
    /// 任务正在执行中。
    /// </summary>
    Running,

    /// <summary>
    /// 任务已成功完成。
    /// </summary>
    Completed,

    /// <summary>
    /// 任务已被取消。
    /// </summary>
    Canceled,

    /// <summary>
    /// 任务因未处理的异常而失败。
    /// </summary>
    Faulted,
}