using System;

namespace Shimakaze.Foundation.Windowing.Threading;

/// <summary>
/// 为 <see cref="Dispatcher.UnhandledException"/> 事件提供数据。
/// </summary>
/// <param name="exception">未处理的异常。</param>
public sealed class DispatcherUnhandledExceptionEventArgs(Exception exception) : EventArgs
{
    /// <summary>
    /// 获取引发事件的未处理异常。
    /// </summary>
    public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));

    /// <summary>
    /// 获取或设置一个值，该值指示异常是否已被处理。
    /// </summary>
    public bool Handled { get; set; }
}