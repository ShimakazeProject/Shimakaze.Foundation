using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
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

    MessageBoxResult IMessageBox.Show(
        Window? owner,
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
        => Show(message, title, buttons, icon);
    private const int DbusBusSession = 0;
    private const int DbusTypeString = 's';
    private const int DbusTypeArray = 'a';
    private const int DbusTypeUint32 = 'u';
    private const int DbusTypeInt32 = 'i';

    private const string NotifyDest = "org.freedesktop.Notifications";
    private const string NotifyPath = "/org/freedesktop/Notifications";
    private const string NotifyInterface = "org.freedesktop.Notifications";

    /// <summary>
    /// 显示系统通知消息框并等待用户选择结果。
    /// </summary>
    /// <param name="message">消息正文。</param>
    /// <param name="title">消息标题。</param>
    /// <param name="buttons">按钮组合。</param>
    /// <param name="icon">消息图标。</param>
    /// <returns>用户的选择结果。</returns>
    public static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
    {
        if (!OperatingSystem.IsLinux())
            return MessageBoxResult.None;

        TaskCompletionSource<MessageBoxResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task.Run(() =>
        {
            try
            {
                tcs.TrySetResult(ShowCore(message, title, buttons, icon));
            }
            catch
            {
                tcs.TrySetResult(MessageBoxResult.None);
            }
        });

        return tcs.Task.GetAwaiter().GetResult();
    }

    private static unsafe MessageBoxResult ShowCore(
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
    {
        nint conn;
        try
        {
            conn = LibDBus.dbus_bus_get(DbusBusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return MessageBoxResult.None;
        }

        if (conn is 0)
            return MessageBoxResult.None;

        nint msg = LibDBus.dbus_message_new_method_call(NotifyDest, NotifyPath, NotifyInterface, "Notify");
        if (msg is 0)
            return MessageBoxResult.None;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);

            AppendString(iter, "Shimakaze.Foundation"); // app_name (s)
            uint replacesId = 0;
            LibDBus.dbus_message_iter_append_basic(iter, DbusTypeUint32, (nint)(&replacesId)); // replaces_id (u)
            AppendString(iter, MapIconName(icon)); // app_icon (s)
            AppendString(iter, string.IsNullOrEmpty(title) ? "Message" : title); // summary (s)
            AppendString(iter, message); // body (s)

            // actions (as): alternating [key, label, key, label, ...]
            LibDBus.dbus_message_iter_open_container(iter, DbusTypeArray, "s", out var actions);
            foreach ((string key, string label) in GetActionPairs(buttons))
            {
                AppendString(actions, key);
                AppendString(actions, label);
            }
            LibDBus.dbus_message_iter_close_container(iter, actions);

            // hints (a{sv})
            LibDBus.dbus_message_iter_open_container(iter, DbusTypeArray, "{sv}", out var hints);
            LibDBus.dbus_message_iter_close_container(iter, hints);

            int timeout = 0; // 0 = never expire until user interacts
            LibDBus.dbus_message_iter_append_basic(iter, DbusTypeInt32, (nint)(&timeout));

            nint reply = LibDBus.dbus_connection_send_with_reply_and_block(conn, msg, 5000, 0);
            if (reply is 0)
                return MessageBoxResult.None;

            uint notificationId = ReadFirstUint32(reply);
            LibDBus.dbus_message_unref(reply);
            if (notificationId is 0)
                return MessageBoxResult.None;

            LibDBus.dbus_bus_add_match(conn, $"type='signal',interface='{NotifyInterface}',member='ActionInvoked'", 0);
            LibDBus.dbus_bus_add_match(conn, $"type='signal',interface='{NotifyInterface}',member='NotificationClosed'", 0);
            LibDBus.dbus_connection_flush(conn);

            while (LibDBus.dbus_connection_read_write_dispatch(conn, 100) is not 0)
            {
                nint incoming = LibDBus.dbus_connection_pop_message(conn);
                while (incoming is not 0)
                {
                    if (LibDBus.dbus_message_is_signal(incoming, NotifyInterface, "ActionInvoked") is not 0)
                    {
                        if (TryReadActionInvoked(incoming, notificationId, out string? actionKey))
                        {
                            LibDBus.dbus_message_unref(incoming);
                            return MapActionResult(actionKey);
                        }
                    }
                    else if (LibDBus.dbus_message_is_signal(incoming, NotifyInterface, "NotificationClosed") is not 0)
                    {
                        if (ReadFirstUint32(incoming) == notificationId)
                        {
                            LibDBus.dbus_message_unref(incoming);
                            return MessageBoxResult.None;
                        }
                    }

                    LibDBus.dbus_message_unref(incoming);
                    incoming = LibDBus.dbus_connection_pop_message(conn);
                }
            }

            return MessageBoxResult.None;
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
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
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeUint32)
            return 0;

        uint value = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&value));
        return value;
    }

    private static unsafe bool TryReadActionInvoked(nint msg, uint expectedId, out string? actionKey)
    {
        actionKey = null;
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeUint32)
            return false;

        uint id = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&id));
        if (id != expectedId)
            return false;

        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeString)
            return false;

        nint keyPtr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&keyPtr));
        actionKey = Marshal.PtrToStringUTF8(keyPtr);
        return true;
    }

    private static unsafe void AppendString(in LibDBus.DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, DbusTypeString, (nint)(&ptr));
        }
    }
}