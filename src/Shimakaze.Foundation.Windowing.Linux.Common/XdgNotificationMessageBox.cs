using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 通过 <c>libdbus-1.so.3</c> 调用 <c>org.freedesktop.Notifications</c> 并使用 <see cref="TaskCompletionSource{TResult}"/> 等待用户操作。
/// </summary>
internal static partial class XdgNotificationMessageBox
{
    private const int DbusBusSession = 0;
    private const int DbusTypeString = 's';
    private const int DbusTypeArray = 'a';
    private const int DbusTypeUint32 = 'u';
    private const int DbusTypeInt32 = 'i';

    private const string NotifyDest = "org.freedesktop.Notifications";
    private const string NotifyPath = "/org/freedesktop/Notifications";
    private const string NotifyInterface = "org.freedesktop.Notifications";

    public static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon)
    {
        if (!OperatingSystem.IsLinux())
            return MessageBoxResult.None;

        TaskCompletionSource<MessageBoxResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Task.Run(() =>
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
            conn = dbus_bus_get(DbusBusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return MessageBoxResult.None;
        }

        if (conn is 0)
            return MessageBoxResult.None;

        nint msg = dbus_message_new_method_call(NotifyDest, NotifyPath, NotifyInterface, "Notify");
        if (msg is 0)
            return MessageBoxResult.None;

        try
        {
            DBusMessageIter iter = default;
            dbus_message_iter_init_append(msg, &iter);

            AppendString(&iter, "Shimakaze.Foundation"); // app_name (s)
            uint replacesId = 0;
            _ = dbus_message_iter_append_basic(&iter, DbusTypeUint32, &replacesId); // replaces_id (u)
            AppendString(&iter, MapIconName(icon)); // app_icon (s)
            AppendString(&iter, string.IsNullOrEmpty(title) ? "Message" : title); // summary (s)
            AppendString(&iter, message); // body (s)

            // actions (as): alternating [key, label, key, label, ...]
            DBusMessageIter actions = default;
            _ = dbus_message_iter_open_container(&iter, DbusTypeArray, "s", &actions);
            foreach ((string key, string label) in GetActionPairs(buttons))
            {
                AppendString(&actions, key);
                AppendString(&actions, label);
            }
            _ = dbus_message_iter_close_container(&iter, &actions);

            // hints (a{sv})
            DBusMessageIter hints = default;
            _ = dbus_message_iter_open_container(&iter, DbusTypeArray, "{sv}", &hints);
            _ = dbus_message_iter_close_container(&iter, &hints);

            int timeout = 0; // 0 = never expire until user interacts
            _ = dbus_message_iter_append_basic(&iter, DbusTypeInt32, &timeout);

            nint reply = dbus_connection_send_with_reply_and_block(conn, msg, 5000, 0);
            if (reply is 0)
                return MessageBoxResult.None;

            uint notificationId = ReadFirstUint32(reply);
            dbus_message_unref(reply);
            if (notificationId is 0)
                return MessageBoxResult.None;

            dbus_bus_add_match(conn, $"type='signal',interface='{NotifyInterface}',member='ActionInvoked'", 0);
            dbus_bus_add_match(conn, $"type='signal',interface='{NotifyInterface}',member='NotificationClosed'", 0);
            dbus_connection_flush(conn);

            while (dbus_connection_read_write_dispatch(conn, 100) is not 0)
            {
                nint incoming = dbus_connection_pop_message(conn);
                while (incoming is not 0)
                {
                    if (dbus_message_is_signal(incoming, NotifyInterface, "ActionInvoked") is not 0)
                    {
                        if (TryReadActionInvoked(incoming, notificationId, out string? actionKey))
                        {
                            dbus_message_unref(incoming);
                            return MapActionResult(actionKey);
                        }
                    }
                    else if (dbus_message_is_signal(incoming, NotifyInterface, "NotificationClosed") is not 0)
                    {
                        if (ReadFirstUint32(incoming) == notificationId)
                        {
                            dbus_message_unref(incoming);
                            return MessageBoxResult.None;
                        }
                    }

                    dbus_message_unref(incoming);
                    incoming = dbus_connection_pop_message(conn);
                }
            }

            return MessageBoxResult.None;
        }
        finally
        {
            dbus_message_unref(msg);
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
        DBusMessageIter iter = default;
        if (dbus_message_iter_init(msg, &iter) is 0 || dbus_message_iter_get_arg_type(&iter) != DbusTypeUint32)
            return 0;

        uint value = 0;
        dbus_message_iter_get_basic(&iter, &value);
        return value;
    }

    private static unsafe bool TryReadActionInvoked(nint msg, uint expectedId, out string? actionKey)
    {
        actionKey = null;
        DBusMessageIter iter = default;
        if (dbus_message_iter_init(msg, &iter) is 0 || dbus_message_iter_get_arg_type(&iter) != DbusTypeUint32)
            return false;

        uint id = 0;
        dbus_message_iter_get_basic(&iter, &id);
        if (id != expectedId)
            return false;

        if (dbus_message_iter_next(&iter) is 0 || dbus_message_iter_get_arg_type(&iter) != DbusTypeString)
            return false;

        nint keyPtr = 0;
        dbus_message_iter_get_basic(&iter, &keyPtr);
        actionKey = Marshal.PtrToStringUTF8(keyPtr);
        return true;
    }

    private static unsafe void AppendString(DBusMessageIter* iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            _ = dbus_message_iter_append_basic(iter, DbusTypeString, &ptr);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct DBusMessageIter
    {
        public void* Dummy1;
        public void* Dummy2;
        public uint Dummy3;
        public int Dummy4;
        public int Dummy5;
        public int Dummy6;
        public int Dummy7;
        public int Dummy8;
        public int Dummy9;
        public int Dummy10;
        public int Dummy11;
        public int Pad1;
        public void* Pad2;
        public void* Pad3;
    }

    [LibraryImport("libdbus-1.so.3")]
    private static partial nint dbus_bus_get(int type, nint error);

    [LibraryImport("libdbus-1.so.3", StringMarshalling = StringMarshalling.Utf8)]
    private static partial void dbus_bus_add_match(nint connection, string rule, nint error);

    [LibraryImport("libdbus-1.so.3", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint dbus_message_new_method_call(string destination, string path, string iface, string method);

    [LibraryImport("libdbus-1.so.3")]
    private static partial void dbus_message_unref(nint message);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial void dbus_message_iter_init_append(nint message, DBusMessageIter* iter);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial int dbus_message_iter_init(nint message, DBusMessageIter* iter);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial int dbus_message_iter_next(DBusMessageIter* iter);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial int dbus_message_iter_get_arg_type(DBusMessageIter* iter);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial void dbus_message_iter_get_basic(DBusMessageIter* iter, void* value);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial int dbus_message_iter_append_basic(DBusMessageIter* iter, int type, void* value);

    [LibraryImport("libdbus-1.so.3", StringMarshalling = StringMarshalling.Utf8)]
    private static unsafe partial int dbus_message_iter_open_container(DBusMessageIter* iter, int type, string? containedSignature, DBusMessageIter* sub);

    [LibraryImport("libdbus-1.so.3")]
    private static unsafe partial int dbus_message_iter_close_container(DBusMessageIter* iter, DBusMessageIter* sub);

    [LibraryImport("libdbus-1.so.3")]
    private static partial nint dbus_connection_send_with_reply_and_block(nint connection, nint message, int timeoutMilliseconds, nint error);

    [LibraryImport("libdbus-1.so.3")]
    private static partial void dbus_connection_flush(nint connection);

    [LibraryImport("libdbus-1.so.3")]
    private static partial int dbus_connection_read_write_dispatch(nint connection, int timeoutMilliseconds);

    [LibraryImport("libdbus-1.so.3")]
    private static partial nint dbus_connection_pop_message(nint connection);

    [LibraryImport("libdbus-1.so.3", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int dbus_message_is_signal(nint message, string iface, string signalName);
}
