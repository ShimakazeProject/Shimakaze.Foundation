using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 通过 <c>libdbus-1.so.3</c> 调用 <c>org.freedesktop.Notifications</c> 并使用 <see cref="TaskCompletionSource{TResult}"/> 等待用户操作。
/// </summary>
public sealed partial class XdgNotificationMessageBox : IMessageBox
{
    /// <summary>
    /// 获取 <see cref="XdgNotificationMessageBox"/> 的共享实例。
    /// </summary>
    public static XdgNotificationMessageBox Instance { get; } = new();

    private const string NotifyDest = "org.freedesktop.Notifications";
    private const string NotifyPath = "/org/freedesktop/Notifications";
    private const string NotifyInterface = "org.freedesktop.Notifications";

    /// <inheritdoc />
    public async Task<MessageBoxResult> ShowAsync(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None,
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsLinux() || !XdgDBusLoop.Instance.IsConnected)
            return MessageBoxResult.None;

        cancellationToken.ThrowIfCancellationRequested();

        nint msg = LibDBus.dbus_message_new_method_call(NotifyDest, NotifyPath, NotifyInterface, "Notify");
        if (msg is 0)
            return MessageBoxResult.None;

        TaskCompletionSource<MessageBoxResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        uint notificationId = 0;

        void OnMessage(object? sender, nint incoming)
        {
            if (notificationId is 0)
                return;

            if (LibDBus.dbus_message_is_signal(incoming, NotifyInterface, "ActionInvoked") is not 0)
            {
                if (TryReadActionInvoked(incoming, notificationId, out string? actionKey))
                    tcs.TrySetResult(MapActionResult(actionKey));
            }
            else if (LibDBus.dbus_message_is_signal(incoming, NotifyInterface, "NotificationClosed") is not 0)
            {
                if (ReadFirstUint32(incoming) == notificationId)
                    tcs.TrySetResult(MessageBoxResult.None);
            }
        }

        string actionInvokedRule = $"type='signal',interface='{NotifyInterface}',member='ActionInvoked'";
        string closedRule = $"type='signal',interface='{NotifyInterface}',member='NotificationClosed'";
        XdgDBusLoop.Instance.AddMatch(actionInvokedRule);
        XdgDBusLoop.Instance.AddMatch(closedRule);
        XdgDBusLoop.Instance.MessageReceived += OnMessage;
        try
        {
            BuildNotifyMessage(msg, message, title, buttons, icon);

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 5000);
            if (reply is 0)
                return MessageBoxResult.None;

            notificationId = ReadFirstUint32(reply);
            LibDBus.dbus_message_unref(reply);
            if (notificationId is 0)
                return MessageBoxResult.None;

            using var reg = cancellationToken.Register(static state => ((TaskCompletionSource<MessageBoxResult>)state!).TrySetCanceled(), tcs);
            return await tcs.Task;
        }
        finally
        {
            XdgDBusLoop.Instance.MessageReceived -= OnMessage;
            if (XdgDBusLoop.Instance.IsConnected)
            {
                XdgDBusLoop.Instance.RemoveMatch(actionInvokedRule);
                XdgDBusLoop.Instance.RemoveMatch(closedRule);
            }
            LibDBus.dbus_message_unref(msg);
        }
    }

    private static unsafe void BuildNotifyMessage(
        nint msg,
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
    {
        LibDBus.dbus_message_iter_init_append(msg, out var iter);

        AppendString(iter, "Shimakaze.Foundation"); // app_name (s)
        uint replacesId = 0;
        LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&replacesId)); // replaces_id (u)
        AppendString(iter, MapIconName(icon)); // app_icon (s)
        AppendString(iter, string.IsNullOrEmpty(title) ? "Message" : title); // summary (s)
        AppendString(iter, message); // body (s)

        // actions (as): alternating [key, label, key, label, ...]
        LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "s", out var actions);
        foreach ((string key, string label) in GetActionPairs(buttons))
        {
            AppendString(actions, key);
            AppendString(actions, label);
        }
        LibDBus.dbus_message_iter_close_container(iter, actions);

        // hints (a{sv})
        LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "{sv}", out var hints);
        LibDBus.dbus_message_iter_close_container(iter, hints);

        int timeout = 0; // 0 = never expire until user interacts
        LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeInt32, (nint)(&timeout));
    }

    private static string MapIconName(MessageBoxIcon icon) => icon switch
    {
        MessageBoxIcon.Information => "dialog-information",
        MessageBoxIcon.Warning => "dialog-warning",
        MessageBoxIcon.Error => "dialog-error",
        MessageBoxIcon.Question => "dialog-question",
        MessageBoxIcon.None or _ => string.Empty,
    };

    private static IReadOnlyList<(string Key, string Label)> GetActionPairs(MessageBoxButtons buttons) => buttons switch
    {
        MessageBoxButtons.Ok => [("ok", "确定")],
        MessageBoxButtons.OkCancel => [("ok", "确定"), ("cancel", "取消")],
        MessageBoxButtons.YesNo => [("yes", "是"), ("no", "否")],
        MessageBoxButtons.YesNoCancel => [("yes", "是"), ("no", "否"), ("cancel", "取消")],
        MessageBoxButtons.RetryCancel => [("retry", "重试"), ("cancel", "取消")],
        MessageBoxButtons.AbortRetryIgnore => [("abort", "中止"), ("retry", "重试"), ("ignore", "忽略")],
        _ => [("ok", "确定")],
    };

    private static MessageBoxResult MapActionResult(string? actionKey) => actionKey switch
    {
        "ok" => MessageBoxResult.Ok,
        "cancel" => MessageBoxResult.Cancel,
        "yes" => MessageBoxResult.Yes,
        "no" => MessageBoxResult.No,
        "abort" => MessageBoxResult.Abort,
        "retry" => MessageBoxResult.Retry,
        "ignore" => MessageBoxResult.Ignore,
        _ => MessageBoxResult.None,
    };

    private static unsafe uint ReadFirstUint32(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeUint32)
            return 0;

        uint value = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&value));
        return value;
    }

    private static unsafe bool TryReadActionInvoked(nint msg, uint expectedId, out string? actionKey)
    {
        actionKey = null;
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeUint32)
            return false;

        uint id = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&id));
        if (id != expectedId)
            return false;

        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
            return false;

        nint keyPtr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&keyPtr));
        actionKey = Marshal.PtrToStringUTF8(keyPtr);
        return true;
    }

    private static unsafe void AppendString(in DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
        }
    }
}