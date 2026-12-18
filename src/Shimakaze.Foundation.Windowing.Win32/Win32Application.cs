using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 消息循环的 <see cref="Application"/> 实现。
/// </summary>
/// <remarks>
/// 初始化 <see cref="Win32Application"/> 类的新实例。
/// </remarks>
/// <param name="dispatcher">可选的调度器实例。</param>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class Win32Application(Dispatcher? dispatcher = null) : Application(dispatcher)
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly Win32Clipboard _clipboard = new();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override void Run()
    {
        while (!_cancellationTokenSource.IsCancellationRequested)
        {
            bool worked = false;

            if (Dispatcher.Dequeue(out var task))
            {
                worked = true;
                if (!task.CancellationToken.IsCancellationRequested)
                    task.Invoke();
            }

            if (PInvoke.PeekMessage(
                out var message,
                HWND.Null,
                0,
                0,
                PEEK_MESSAGE_REMOVE_TYPE.PM_REMOVE))
            {
                worked = true;
                if (message.message is PInvoke.WM_QUIT)
                    break;

                PInvoke.TranslateMessage(message);
                PInvoke.DispatchMessage(message);
            }

            if (!worked)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    public override void Shutdown()
    {
        _cancellationTokenSource.Cancel();
        PInvoke.PostQuitMessage(0);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellationTokenSource.Dispose();
        }

        base.Dispose(disposing);
    }
}
