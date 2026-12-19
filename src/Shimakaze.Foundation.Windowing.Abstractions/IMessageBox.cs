using System.Threading;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 指定消息框中显示的按钮组合。
/// </summary>
public enum MessageBoxButtons : byte
{
    /// <summary>
    /// 仅显示“确定”按钮。
    /// </summary>
    Ok = 0,

    /// <summary>
    /// 显示“确定”和“取消”按钮。
    /// </summary>
    OkCancel = 1,

    /// <summary>
    /// 显示“是”和“否”按钮。
    /// </summary>
    YesNo = 2,

    /// <summary>
    /// 显示“是”、“否”和“取消”按钮。
    /// </summary>
    YesNoCancel = 3,

    /// <summary>
    /// 显示“重试”和“取消”按钮。
    /// </summary>
    RetryCancel = 4,

    /// <summary>
    /// 显示“中止”、“重试”和“忽略”按钮。
    /// </summary>
    AbortRetryIgnore = 5,
}

/// <summary>
/// 指定消息框中显示的图标类型。
/// </summary>
public enum MessageBoxIcon : byte
{
    /// <summary>
    /// 不显示图标。
    /// </summary>
    None = 0,

    /// <summary>
    /// 显示信息图标。
    /// </summary>
    Information = 1,

    /// <summary>
    /// 显示警告图标。
    /// </summary>
    Warning = 2,

    /// <summary>
    /// 显示错误图标。
    /// </summary>
    Error = 3,

    /// <summary>
    /// 显示询问图标。
    /// </summary>
    Question = 4,
}

/// <summary>
/// 指定用户点击消息框按钮后的返回值。
/// </summary>
public enum MessageBoxResult : byte
{
    /// <summary>
    /// 未返回结果或对话框被关闭。
    /// </summary>
    None = 0,

    /// <summary>
    /// 用户点击了“确定”按钮。
    /// </summary>
    Ok = 1,

    /// <summary>
    /// 用户点击了“取消”按钮。
    /// </summary>
    Cancel = 2,

    /// <summary>
    /// 用户点击了“是”按钮。
    /// </summary>
    Yes = 3,

    /// <summary>
    /// 用户点击了“否”按钮。
    /// </summary>
    No = 4,

    /// <summary>
    /// 用户点击了“中止”按钮。
    /// </summary>
    Abort = 5,

    /// <summary>
    /// 用户点击了“重试”按钮。
    /// </summary>
    Retry = 6,

    /// <summary>
    /// 用户点击了“忽略”按钮。
    /// </summary>
    Ignore = 7,
}

/// <summary>
/// 表示系统原生消息框接口。
/// </summary>
public interface IMessageBox
{
    /// <summary>
    /// 显示系统原生消息框。
    /// </summary>
    /// <param name="owner">
    /// 可选的所有者窗口。
    /// </param>
    /// <param name="message">
    /// 消息框正文内容。
    /// </param>
    /// <param name="title">
    /// 消息框标题。
    /// </param>
    /// <param name="buttons">
    /// 按钮组合。
    /// </param>
    /// <param name="icon">
    /// 图标类型。
    /// </param>
    /// <param name="cancellationToken">
    /// 取消令牌。
    /// </param>
    /// <returns>
    /// 用户点击的按钮结果。
    /// </returns>
    Task<MessageBoxResult> ShowAsync(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None,
        CancellationToken cancellationToken = default);
}