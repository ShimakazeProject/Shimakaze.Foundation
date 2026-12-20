namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 指定操作在 <see cref="Dispatcher"/> 中的调度优先级。
/// </summary>
public enum DispatcherPriority : byte
{
    /// <summary>
    /// 空闲优先级。仅当没有更高优先级的操作等待时执行。
    /// </summary>
    Idle,

    /// <summary>
    /// 低优先级。
    /// </summary>
    Low,

    /// <summary>
    /// 正常优先级。这是大多数操作的默认优先级。
    /// </summary>
    Normal,

    /// <summary>
    /// 高优先级。
    /// </summary>
    High,
}