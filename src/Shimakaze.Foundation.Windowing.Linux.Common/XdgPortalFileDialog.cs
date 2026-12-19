using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 通过 <c>libdbus-1.so.3</c> P/Invoke 调用 XDG Desktop Portal (<c>org.freedesktop.portal.FileChooser</c>)。
/// </summary>
public sealed partial class XdgPortalFileDialog : IFileDialog
{
    /// <summary>
    /// 获取 <see cref="XdgPortalFileDialog"/> 的共享实例。
    /// </summary>
    public static XdgPortalFileDialog Instance { get; } = new();

    IReadOnlyList<string> IFileDialog.OpenFile(Window? owner, OpenFileDialogOptions options)
        => OpenFile(options);

    string? IFileDialog.SaveFile(Window? owner, SaveFileDialogOptions options)
        => SaveFile(options);

    string? IFileDialog.PickFolder(Window? owner, FolderPickerOptions options)
        => PickFolder(options);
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

    /// <summary>
    /// 打开文件选择对话框。
    /// </summary>
    /// <param name="options">打开文件对话框选项。</param>
    /// <returns>用户选择的文件路径列表。</returns>
    public static IReadOnlyList<string> OpenFile(OpenFileDialogOptions options)
    {
        return CallFileChooser(
            "OpenFile",
            options.Title ?? "Open File",
            multiple: options.AllowMultiple,
            directory: false,
            currentName: null) ?? [];
    }

    /// <summary>
    /// 打开保存文件对话框。
    /// </summary>
    /// <param name="options">保存文件对话框选项。</param>
    /// <returns>用户选择的保存路径，取消时返回 <see langword="null"/>。</returns>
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

    /// <summary>
    /// 打开文件夹选择对话框。
    /// </summary>
    /// <param name="options">文件夹选择对话框选项。</param>
    /// <returns>用户选择的文件夹路径，取消时返回 <see langword="null"/>。</returns>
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

    private static IReadOnlyList<string>? CallFileChooser(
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
            conn = LibDBus.dbus_bus_get(DbusBusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return null;
        }

        if (conn is 0)
            return null;

        string token = $"shimakaze_{Environment.ProcessId}_{Environment.TickCount64}";
        nint msg = LibDBus.dbus_message_new_method_call(PortalDest, PortalPath, FileChooserInterface, method);
        if (msg is 0)
            return null;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);

            // parent_window (s)
            AppendString(iter, string.Empty);
            // title (s)
            AppendString(iter, title);

            // options (a{sv})
            LibDBus.dbus_message_iter_open_container(iter, DbusTypeArray, "{sv}", out var dict);
            AppendDictString(dict, "handle_token", token);
            if (multiple)
                AppendDictBool(dict, "multiple", true);
            if (directory)
                AppendDictBool(dict, "directory", true);
            if (!string.IsNullOrEmpty(currentName))
                AppendDictString(dict, "current_name", currentName);
            LibDBus.dbus_message_iter_close_container(iter, dict);

            nint reply = LibDBus.dbus_connection_send_with_reply_and_block(conn, msg, 5000, 0);
            if (reply is 0)
                return null;

            string? requestPath = ReadFirstString(reply);
            LibDBus.dbus_message_unref(reply);
            if (string.IsNullOrEmpty(requestPath))
                return null;

            LibDBus.dbus_bus_add_match(
                conn,
                $"type='signal',interface='{RequestInterface}',member='Response',path='{requestPath}'",
                0);
            LibDBus.dbus_connection_flush(conn);

            while (LibDBus.dbus_connection_read_write_dispatch(conn, 100) is not 0)
            {
                nint incoming = LibDBus.dbus_connection_pop_message(conn);
                while (incoming is not 0)
                {
                    if (LibDBus.dbus_message_is_signal(incoming, RequestInterface, "Response") is not 0)
                    {
                        string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(incoming));
                        if (path == requestPath)
                        {
                            IReadOnlyList<string>? result = ParseResponseUris(incoming);
                            LibDBus.dbus_message_unref(incoming);
                            return result;
                        }
                    }

                    LibDBus.dbus_message_unref(incoming);
                    incoming = LibDBus.dbus_connection_pop_message(conn);
                }
            }

            return null;
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }

    private static unsafe List<string>? ParseResponseUris(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0)
            return null;

        if (LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeUint32)
            return null;

        uint responseCode = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&responseCode));
        if (responseCode is not 0)
            return null;

        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeArray)
            return null;

        LibDBus.dbus_message_iter_recurse(iter, out var dict);

        List<string> results = [];
        while (LibDBus.dbus_message_iter_get_arg_type(dict) == DbusTypeDictEntry)
        {
            LibDBus.dbus_message_iter_recurse(dict, out var entry);

            nint keyPtr = 0;
            LibDBus.dbus_message_iter_get_basic(entry, (nint)(&keyPtr));
            string? key = Marshal.PtrToStringUTF8(keyPtr);

            if (key is "uris" && LibDBus.dbus_message_iter_next(entry) is not 0 && LibDBus.dbus_message_iter_get_arg_type(entry) == DbusTypeVariant)
            {
                LibDBus.dbus_message_iter_recurse(entry, out var variant);
                if (LibDBus.dbus_message_iter_get_arg_type(variant) == DbusTypeArray)
                {
                    LibDBus.dbus_message_iter_recurse(variant, out var arr);
                    while (LibDBus.dbus_message_iter_get_arg_type(arr) == DbusTypeString)
                    {
                        nint uriPtr = 0;
                        LibDBus.dbus_message_iter_get_basic(arr, (nint)(&uriPtr));
                        string? uriStr = Marshal.PtrToStringUTF8(uriPtr);
                        if (!string.IsNullOrEmpty(uriStr) && Uri.TryCreate(uriStr, UriKind.Absolute, out var uri) && uri.IsFile)
                            results.Add(uri.LocalPath);

                        LibDBus.dbus_message_iter_next(arr);
                    }
                }
            }

            LibDBus.dbus_message_iter_next(dict);
        }

        return results;
    }

    private static unsafe string? ReadFirstString(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0)
            return null;

        nint ptr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&ptr));
        return Marshal.PtrToStringUTF8(ptr);
    }

    private static unsafe void AppendString(in LibDBus.DBusMessageIter iter, string value)
    {
        byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, DbusTypeString, (nint)(&ptr));
        }
    }

    private static void AppendDictString(in LibDBus.DBusMessageIter dict, string key, string value)
    {
        LibDBus.dbus_message_iter_open_container(dict, DbusTypeDictEntry, null, out var entry);
        AppendString(entry, key);
        LibDBus.dbus_message_iter_open_container(entry, DbusTypeVariant, "s", out var variant);
        AppendString(variant, value);
        LibDBus.dbus_message_iter_close_container(entry, variant);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }

    private static unsafe void AppendDictBool(in LibDBus.DBusMessageIter dict, string key, bool value)
    {
        LibDBus.dbus_message_iter_open_container(dict, DbusTypeDictEntry, null, out var entry);
        AppendString(entry, key);
        LibDBus.dbus_message_iter_open_container(entry, DbusTypeVariant, "b", out var variant);
        int b = value ? 1 : 0;
        LibDBus.dbus_message_iter_append_basic(variant, DbusTypeBoolean, (nint)(&b));
        LibDBus.dbus_message_iter_close_container(entry, variant);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }
}