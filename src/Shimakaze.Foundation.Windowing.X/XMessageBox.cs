namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 提供 X11 平台的系统消息框实现（通过 <c>org.freedesktop.Notifications</c>）。
/// </summary>
internal sealed class XMessageBox : IMessageBox
{
    /// <inheritdoc />
    public MessageBoxResult Show(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None)
        => XdgNotificationMessageBox.Show(message, title, buttons, icon);
}
