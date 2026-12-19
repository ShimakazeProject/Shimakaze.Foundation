using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSAlert) 的 <see cref="IMessageBox"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class CocoaMessageBox : IMessageBox
{
    private const nint NSAlertFirstButtonReturn = 1000;
    private const nint NSAlertSecondButtonReturn = 1001;
    private const nint NSAlertThirdButtonReturn = 1002;

    /// <inheritdoc />
    public Task<MessageBoxResult> ShowAsync(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<MessageBoxResult>(cancellationToken);
        nint alert = ObjC.Call(ObjC.GetClass("NSAlert"), "new");
        if (alert is 0)
            return Task.FromResult(MessageBoxResult.None);

        ObjC.Call(alert, "setMessageText:", title);
        ObjC.Call(alert, "setInformativeText:", message);
        ObjC.Call(alert, "setAlertStyle:", MapAlertStyle(icon));

        AddButtons(alert, buttons);
        nint response = ObjC.Call(alert, "runModal");
        return Task.FromResult(MapResult(buttons, response));
    }

    private static nuint MapAlertStyle(MessageBoxIcon icon) => icon switch
    {
        MessageBoxIcon.Warning => 0,
        MessageBoxIcon.Error => 2,
        MessageBoxIcon.None or MessageBoxIcon.Information or MessageBoxIcon.Question or _ => 1,
    };

    private static void AddButtons(nint alert, MessageBoxButtons buttons)
    {
        switch (buttons)
        {
            case MessageBoxButtons.Ok:
                ObjC.Call(alert, "addButtonWithTitle:", "OK");
                break;
            case MessageBoxButtons.OkCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "OK");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.YesNo:
                ObjC.Call(alert, "addButtonWithTitle:", "Yes");
                ObjC.Call(alert, "addButtonWithTitle:", "No");
                break;
            case MessageBoxButtons.YesNoCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "Yes");
                ObjC.Call(alert, "addButtonWithTitle:", "No");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.RetryCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "Retry");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.AbortRetryIgnore:
                ObjC.Call(alert, "addButtonWithTitle:", "Abort");
                ObjC.Call(alert, "addButtonWithTitle:", "Retry");
                ObjC.Call(alert, "addButtonWithTitle:", "Ignore");
                break;
            default:
                break;
        }
    }

    private static MessageBoxResult MapResult(MessageBoxButtons buttons, nint response) => (buttons, response) switch
    {
        (MessageBoxButtons.Ok, NSAlertFirstButtonReturn) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, NSAlertSecondButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.YesNo, NSAlertFirstButtonReturn) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNo, NSAlertSecondButtonReturn) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNoCancel, NSAlertSecondButtonReturn) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, NSAlertThirdButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.RetryCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Retry,
        (MessageBoxButtons.RetryCancel, NSAlertSecondButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertFirstButtonReturn) => MessageBoxResult.Abort,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertSecondButtonReturn) => MessageBoxResult.Retry,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertThirdButtonReturn) => MessageBoxResult.Ignore,
        _ => MessageBoxResult.None,
    };
}