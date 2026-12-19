using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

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

    private static int s_requestCounter;

    private const string PortalDest = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";
    private const string FileChooserInterface = "org.freedesktop.portal.FileChooser";
    private const string RequestInterface = "org.freedesktop.portal.Request";

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> OpenFileAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken = default)
        => await CallFileChooserAsync(
            "OpenFile",
            options.Title ?? "Open File",
            multiple: options.AllowMultiple,
            directory: false,
            currentName: null,
            cancellationToken) ?? [];

    /// <inheritdoc />
    public async Task<string?> SaveFileAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        var uris = await CallFileChooserAsync(
            "SaveFile",
            options.Title ?? "Save File",
            multiple: false,
            directory: false,
            currentName: options.DefaultFileName,
            cancellationToken);
        return uris is { Count: > 0 } ? uris[0] : null;
    }

    /// <inheritdoc />
    public async Task<string?> PickFolderAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken = default)
    {
        var uris = await CallFileChooserAsync(
            "OpenFile",
            options.Title ?? "Select Folder",
            multiple: false,
            directory: true,
            currentName: null,
            cancellationToken);
        return uris is { Count: > 0 } ? uris[0] : null;
    }

    private static async Task<IReadOnlyList<string>?> CallFileChooserAsync(
        string method,
        string title,
        bool multiple,
        bool directory,
        string? currentName,
        CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux() || !XdgDBusLoop.Instance.IsConnected)
            return null;

        cancellationToken.ThrowIfCancellationRequested();

        string? uniqueName = XdgDBusLoop.Instance.UniqueName;
        if (string.IsNullOrEmpty(uniqueName))
            return null;

        // Portal 规范：请求对象路径由 handle_token 预测，
        // 必须先在总线上注册 Response 的匹配规则再发请求，否则早期响应会丢失。
        string token = $"shimakaze_{Environment.ProcessId}_{Interlocked.Increment(ref s_requestCounter)}";
        string sender = uniqueName.TrimStart(':').Replace('.', '_');
        string predictedRequestPath = $"/org/freedesktop/portal/desktop/request/{sender}/{token}";

        nint msg = LibDBus.dbus_message_new_method_call(PortalDest, PortalPath, FileChooserInterface, method);
        if (msg is 0)
            return null;

        var tcs = new TaskCompletionSource<IReadOnlyList<string>?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        string? requestPath = predictedRequestPath;

        void OnMessage(object? sender, nint incoming)
        {
            if (requestPath is null)
                return;

            if (LibDBus.dbus_message_is_signal(incoming, RequestInterface, "Response") is not 0)
            {
                string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(incoming));
                if (path == requestPath)
                    tcs.TrySetResult(ParseResponseUris(incoming));
            }
        }

        string predictedMatchRule = CreateResponseMatchRule(predictedRequestPath);
        string? actualMatchRule = null;
        XdgDBusLoop.Instance.MessageReceived += OnMessage;
        try
        {
            XdgDBusLoop.Instance.AddMatch(predictedMatchRule);

            LibDBus.dbus_message_iter_init_append(msg, out var iter);

            // parent_window (s)
            AppendString(iter, string.Empty);
            // title (s)
            AppendString(iter, title);

            // options (a{sv})
            LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "{sv}", out var dict);
            AppendDictString(dict, "handle_token", token);
            if (multiple)
                AppendDictBool(dict, "multiple", true);
            if (directory)
                AppendDictBool(dict, "directory", true);
            if (!string.IsNullOrEmpty(currentName))
                AppendDictString(dict, "current_name", currentName);
            LibDBus.dbus_message_iter_close_container(iter, dict);

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 5000);
            if (reply is 0)
                return null;

            string? actualRequestPath = ReadFirstString(reply);
            LibDBus.dbus_message_unref(reply);
            if (string.IsNullOrEmpty(actualRequestPath))
                return null;

            // 后端返回的请求路径与预测不一致时（理论上不该发生），补订阅实际路径。
            if (actualRequestPath != predictedRequestPath)
            {
                requestPath = actualRequestPath;
                actualMatchRule = CreateResponseMatchRule(actualRequestPath);
                XdgDBusLoop.Instance.AddMatch(actualMatchRule);
            }

            using var reg = cancellationToken.Register(static state => ((TaskCompletionSource<IReadOnlyList<string>?>)state!).TrySetCanceled(), tcs);
            return await tcs.Task;
        }
        finally
        {
            XdgDBusLoop.Instance.RemoveMatch(predictedMatchRule);
            if (actualMatchRule is not null)
                XdgDBusLoop.Instance.RemoveMatch(actualMatchRule);
            XdgDBusLoop.Instance.MessageReceived -= OnMessage;
            LibDBus.dbus_message_unref(msg);
        }
    }

    private static string CreateResponseMatchRule(string requestPath)
        => $"type='signal',interface='{RequestInterface}',member='Response',path='{requestPath}'";

    private static unsafe List<string>? ParseResponseUris(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0)
            return null;

        if (LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeUint32)
            return null;

        uint responseCode = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&responseCode));
        if (responseCode is not 0)
            return null;

        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeArray)
            return null;

        LibDBus.dbus_message_iter_recurse(iter, out var dict);

        List<string> results = [];
        while (LibDBus.dbus_message_iter_get_arg_type(dict) == LibDBus.TypeDictEntry)
        {
            LibDBus.dbus_message_iter_recurse(dict, out var entry);

            nint keyPtr = 0;
            LibDBus.dbus_message_iter_get_basic(entry, (nint)(&keyPtr));
            string? key = Marshal.PtrToStringUTF8(keyPtr);

            if (key is "uris" && LibDBus.dbus_message_iter_next(entry) is not 0 && LibDBus.dbus_message_iter_get_arg_type(entry) == LibDBus.TypeVariant)
            {
                LibDBus.dbus_message_iter_recurse(entry, out var variant);
                if (LibDBus.dbus_message_iter_get_arg_type(variant) == LibDBus.TypeArray)
                {
                    LibDBus.dbus_message_iter_recurse(variant, out var arr);
                    while (LibDBus.dbus_message_iter_get_arg_type(arr) == LibDBus.TypeString)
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

    private static unsafe void AppendString(in DBusMessageIter iter, string value)
    {
        byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
        }
    }

    private static void AppendDictString(in DBusMessageIter dict, string key, string value)
    {
        LibDBus.dbus_message_iter_open_container(dict, LibDBus.TypeDictEntry, null, out var entry);
        AppendString(entry, key);
        LibDBus.dbus_message_iter_open_container(entry, LibDBus.TypeVariant, "s", out var variant);
        AppendString(variant, value);
        LibDBus.dbus_message_iter_close_container(entry, variant);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }

    private static unsafe void AppendDictBool(in DBusMessageIter dict, string key, bool value)
    {
        LibDBus.dbus_message_iter_open_container(dict, LibDBus.TypeDictEntry, null, out var entry);
        AppendString(entry, key);
        LibDBus.dbus_message_iter_open_container(entry, LibDBus.TypeVariant, "b", out var variant);
        int b = value ? 1 : 0;
        LibDBus.dbus_message_iter_append_basic(variant, LibDBus.TypeBoolean, (nint)(&b));
        LibDBus.dbus_message_iter_close_container(entry, variant);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }
}
