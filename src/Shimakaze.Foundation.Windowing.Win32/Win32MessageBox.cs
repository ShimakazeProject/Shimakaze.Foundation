using System;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 API 的 <see cref="IMessageBox"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed class Win32MessageBox : IMessageBox
{
    /// <inheritdoc />
    public Task<MessageBoxResult> ShowAsync(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(title);

        return Task.Run(() =>
        {
            var hwndOwner = owner is Win32Window { NativeHandle: Win32NativeHandle nativeHandle }
                ? new HWND(nativeHandle.Hwnd)
                : HWND.Null;

            var style = MapButtons(buttons) | MapIcon(icon);
            var result = PInvoke.MessageBox(hwndOwner, message, title, style);

            return result switch
            {
                MESSAGEBOX_RESULT.IDOK => MessageBoxResult.Ok,
                MESSAGEBOX_RESULT.IDCANCEL => MessageBoxResult.Cancel,
                MESSAGEBOX_RESULT.IDYES => MessageBoxResult.Yes,
                MESSAGEBOX_RESULT.IDNO => MessageBoxResult.No,
                MESSAGEBOX_RESULT.IDABORT => MessageBoxResult.Abort,
                MESSAGEBOX_RESULT.IDRETRY => MessageBoxResult.Retry,
                MESSAGEBOX_RESULT.IDIGNORE => MessageBoxResult.Ignore,
                MESSAGEBOX_RESULT.IDCLOSE or MESSAGEBOX_RESULT.IDHELP or MESSAGEBOX_RESULT.IDTRYAGAIN or MESSAGEBOX_RESULT.IDCONTINUE or MESSAGEBOX_RESULT.IDASYNC or MESSAGEBOX_RESULT.IDTIMEOUT or _ => MessageBoxResult.None
            };
        }, cancellationToken);
    }

    /// <summary>
    /// 将 <see cref="MessageBoxButtons"/> 映射为 Win32 消息框按钮样式。
    /// </summary>
    /// <param name="buttons">
    /// 按钮组合枚举。
    /// </param>
    /// <returns>
    /// 对应的 <see cref="MESSAGEBOX_STYLE"/> 标志。
    /// </returns>
    private static MESSAGEBOX_STYLE MapButtons(MessageBoxButtons buttons)
        => buttons switch
        {
            MessageBoxButtons.Ok => MESSAGEBOX_STYLE.MB_OK,
            MessageBoxButtons.OkCancel => MESSAGEBOX_STYLE.MB_OKCANCEL,
            MessageBoxButtons.YesNo => MESSAGEBOX_STYLE.MB_YESNO,
            MessageBoxButtons.YesNoCancel => MESSAGEBOX_STYLE.MB_YESNOCANCEL,
            MessageBoxButtons.RetryCancel => MESSAGEBOX_STYLE.MB_RETRYCANCEL,
            MessageBoxButtons.AbortRetryIgnore => MESSAGEBOX_STYLE.MB_ABORTRETRYIGNORE,
            _ => MESSAGEBOX_STYLE.MB_OK
        };

    /// <summary>
    /// 将 <see cref="MessageBoxIcon"/> 映射为 Win32 消息框图标样式。
    /// </summary>
    /// <param name="icon">
    /// 图标类型枚举。
    /// </param>
    /// <returns>
    /// 对应的 <see cref="MESSAGEBOX_STYLE"/> 标志。
    /// </returns>
    private static MESSAGEBOX_STYLE MapIcon(MessageBoxIcon icon)
        => icon switch
        {
            MessageBoxIcon.Information => MESSAGEBOX_STYLE.MB_ICONINFORMATION,
            MessageBoxIcon.Warning => MESSAGEBOX_STYLE.MB_ICONWARNING,
            MessageBoxIcon.Error => MESSAGEBOX_STYLE.MB_ICONERROR,
            MessageBoxIcon.Question => MESSAGEBOX_STYLE.MB_ICONQUESTION,
            MessageBoxIcon.None or _ => 0
        };
}