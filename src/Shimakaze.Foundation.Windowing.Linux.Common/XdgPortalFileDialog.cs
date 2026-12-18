using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 通过 <c>libdbus-1.so.3</c> P/Invoke 调用 XDG Desktop Portal (<c>org.freedesktop.portal.FileChooser</c>)。
/// </summary>
internal static partial class XdgPortalFileDialog
{
    private const int DbusBusSession = 0;
    private const int DbusTypeBoolean = 'b';
    private const int DbusTypeString = 's';
    private const int DbusTypeArray = 'a';
    private const int DbusTypeVariant = 'v';
    private const int DbusTypeDictEntry = 'e';
    private const int DbusTypeUint32 = 'u';

    private const string PortalDest = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";
    private const string FileChooserInterface = "org.freedesktop.portal.FileChooser";
    private const string RequestInterface = "org.freedesktop.portal.Request";

    public static IReadOnlyList<string> OpenFile(OpenFileDialogOptions options)
    {
        return CallFileChooser(
            "OpenFile",
            options.Title ?? "Open File",
            multiple: options.AllowMultiple,
            directory: false,
            currentName: null) ?? [];
    }

    public static string? SaveFile(SaveFileDialogOptions options)
    {
        var uris = CallFileChooser(
            "SaveFile",
            options.Title ?? "Save File",
            multiple: false,
            directory: false,
            currentName: options.DefaultFileName);
        return uris is { Count: > 0 } ? uris[0] : null;
    }

    public static string? PickFolder(FolderPickerOptions options)
    {
        var uris = CallFileChooser(
            "OpenFile",
            options.Title ?? "Select Folder",
            multiple: false,
            directory: true,
            currentName: null);
        return uris is { Count: > 0 } ? uris[0] : null;
    }

    private static unsafe IReadOnlyList<string>? CallFileChooser(
        string method,
        string title,
        bool multiple,
        bool directory,
        string? currentName)
    {
        if (!OperatingSystem.IsLinux())
            return null;

        nint conn;
        try
        {
            conn = dbus_bus_get(DbusBusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return null;
        }

        if (conn is 0)
            return null;

        string token = $"shimakaze_{Environment.ProcessId}_{Environment.TickCount64}";
        nint msg = dbus_message_new_method_call(PortalDest, PortalPath, FileChooserInterface, method);
        if (msg is 0)
            return null;

        try
        {
            DBusMessageIter iter = default;
            dbus_message_iter_init_append(msg, &iter);

            // parent_window (s)
            AppendString(&iter, string.Empty);
            // title (s)
            AppendString(&iter, title);

            // options (a{sv})
            DBusMessageIter dict = default;
            dbus_message_iter_open_container(&iter, DbusTypeArray, "{sv}", &dict);
            AppendDictString(&dict, "handle_token", token);
            if (multiple)
                AppendDictBool(&dict, "multiple", true);
            if (directory)
                AppendDictBool(&dict, "directory", true);
            if (!string.IsNullOrEmpty(currentName))
                AppendDictString(&dict, "current_name", currentName);
            _ = dbus_message_iter_close_container(&iter, &dict);

            nint reply = dbus_connection_send_with_reply_and_block(conn, msg, 5000, 0);
            if (reply is 0)
                return null;

            string? requestPath = ReadFirstString(reply);
            dbus_message_unref(reply);
            if (string.IsNullOrEmpty(requestPath))
                return null;

            dbus_bus_add_match(
                conn,
                $"type='signal',interface='{RequestInterface}',member='Response',path='{requestPath}'",
                0);
            dbus_connection_flush(conn);

            while (dbus_connection_read_write_dispatch(conn, 100) is not 0)
            {
                nint incoming = dbus_connection_pop_message(conn);
                while (incoming is not 0)
                {
                    if (dbus_message_is_signal(incoming, RequestInterface, "Response") is not 0)
                    {
                        string? path = Marshal.PtrToStringUTF8(dbus_message_get_path(incoming));
                        if (path == requestPath)
                        {
                            IReadOnlyList<string>? result = ParseResponseUris(incoming);
                            dbus_message_unref(incoming);
                            return result;
                        }
                    }

                    dbus_message_unref(incoming);
                    incoming = dbus_connection_pop_message(conn);
                }
            }

            return null;
        }
        finally
        {
            dbus_message_unref(msg);
        }
    }

    private static unsafe List<string>? ParseResponseUris(nint msg)
    {
        DBusMessageIter iter = default;
        if (dbus_message_iter_init(msg, &iter) is 0)
            return null;

        if (dbus_message_iter_get_arg_type(&iter) != DbusTypeUint32)
            return null;

        uint responseCode = 0;
        dbus_message_iter_get_basic(&iter, &responseCode);
        if (responseCode is not 0)
            return null;

        if (dbus_message_iter_next(&iter) is 0 || dbus_message_iter_get_arg_type(&iter) != DbusTypeArray)
            return null;

        DBusMessageIter dict = default;
        dbus_message_iter_recurse(&iter, &dict);

        List<string> results = [];
        while (dbus_message_iter_get_arg_type(&dict) == DbusTypeDictEntry)
        {
            DBusMessageIter entry = default;
            dbus_message_iter_recurse(&dict, &entry);

            nint keyPtr = 0;
            dbus_message_iter_get_basic(&entry, &keyPtr);
            string? key = Marshal.PtrToStringUTF8(keyPtr);

            if (key is "uris" && dbus_message_iter_next(&entry) is not 0 && dbus_message_iter_get_arg_type(&entry) == DbusTypeVariant)
            {
                DBusMessageIter variant = default;
                dbus_message_iter_recurse(&entry, &variant);
                if (dbus_message_iter_get_arg_type(&variant) == DbusTypeArray)
                {
                    DBusMessageIter arr = default;
                    dbus_message_iter_recurse(&variant, &arr);
                    while (dbus_message_iter_get_arg_type(&arr) == DbusTypeString)
                    {
                        nint uriPtr = 0;
                        dbus_message_iter_get_basic(&arr, &uriPtr);
                        string? uriStr = Marshal.PtrToStringUTF8(uriPtr);
                        if (!string.IsNullOrEmpty(uriStr) && Uri.TryCreate(uriStr, UriKind.Absolute, out var uri) && uri.IsFile)
                            results.Add(uri.LocalPath);

                        _ = dbus_message_iter_next(&arr);
                    }
                }
            }

            _ = dbus_message_iter_next(&dict);
        }

        return results;
    }

    private static unsafe string? ReadFirstString(nint msg)
    {
        DBusMessageIter iter = default;
        if (dbus_message_iter_init(msg, &iter) is 0)
            return null;

        nint ptr = 0;
        dbus_message_iter_get_basic(&iter, &ptr);
        return Marshal.PtrToStringUTF8(ptr);
    }

    private static unsafe void AppendString(DBusMessageIter* iter, string value)
    {
        byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            _ = dbus_message_iter_append_basic(iter, DbusTypeString, &ptr);
        }
    }

    private static unsafe void AppendDictString(DBusMessageIter* dict, string key, string value)
    {
        DBusMessageIter entry = default;
        DBusMessageIter variant = default;
        _ = dbus_message_iter_open_container(dict, DbusTypeDictEntry, null, &entry);
        AppendString(&entry, key);
        _ = dbus_message_iter_open_container(&entry, DbusTypeVariant, "s", &variant);
        AppendString(&variant, value);
        _ = dbus_message_iter_close_container(&entry, &variant);
        _ = dbus_message_iter_close_container(dict, &entry);
    }

    private static unsafe void AppendDictBool(DBusMessageIter* dict, string key, bool value)
    {
        DBusMessageIter entry = default;
        DBusMessageIter variant = default;
        _ = dbus_message_iter_open_container(dict, DbusTypeDictEntry, null, &entry);
        AppendString(&entry, key);
        _ = dbus_message_iter_open_container(&entry, DbusTypeVariant, "b", &variant);
        int b = value ? 1 : 0;
        _ = dbus_message_iter_append_basic(&variant, DbusTypeBoolean, &b);
        _ = dbus_message_iter_close_container(&entry, &variant);
        _ = dbus_message_iter_close_container(dict, &entry);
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
    private static unsafe partial void dbus_message_iter_recurse(DBusMessageIter* iter, DBusMessageIter* sub);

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

    [LibraryImport("libdbus-1.so.3")]
    private static partial nint dbus_message_get_path(nint message);
}
