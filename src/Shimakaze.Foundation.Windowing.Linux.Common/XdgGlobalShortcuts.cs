using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 通过 XDG Desktop Portal (<c>org.freedesktop.portal.GlobalShortcuts</c>) 注册全局快捷键。
/// </summary>
public sealed class XdgGlobalShortcuts : IDisposable
{
    private const string PortalDest = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";
    private const string ShortcutsInterface = "org.freedesktop.portal.GlobalShortcuts";
    private const string RequestInterface = "org.freedesktop.portal.Request";
    private const string SessionInterface = "org.freedesktop.portal.Session";

    private static int s_tokenCounter;

    private readonly ConcurrentDictionary<string, (string ShortcutId, Action Callback)> _sessions = new();
    private bool _listening;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="XdgGlobalShortcuts"/> 类的新实例。
    /// </summary>
    public XdgGlobalShortcuts()
    {
        if (XdgDBusLoop.Instance.IsConnected)
        {
            XdgDBusLoop.Instance.MessageReceived += OnMessageReceived;
            _listening = true;
        }
    }

    /// <summary>
    /// 注册一个全局快捷键。
    /// </summary>
    /// <param name="shortcutId">Portal 会话内的快捷键标识。</param>
    /// <param name="description">供用户阅读的说明文本。</param>
    /// <param name="preferredTrigger">首选的快捷键触发器（XDG shortcuts 规范格式，如 <c>CTRL+ALT+h</c>）。</param>
    /// <param name="callback">快捷键被触发时的回调。</param>
    /// <returns>注册成功时返回可用于注销的 <see cref="ShortcutRegistration"/>，失败时返回 <see langword="null"/>。</returns>
    public ShortcutRegistration? Register(string shortcutId, string description, string? preferredTrigger, Action callback)
    {
        ArgumentNullException.ThrowIfNull(shortcutId);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(callback);

        if (_disposed || !XdgDBusLoop.Instance.IsConnected)
            return null;

        string? sessionHandle = CreateSession();
        if (string.IsNullOrEmpty(sessionHandle))
            return null;

        if (!BindShortcut(sessionHandle, shortcutId, description, preferredTrigger))
        {
            CloseSession(sessionHandle);
            return null;
        }

        XdgDBusLoop.Instance.AddMatch(CreateActivatedMatchRule(sessionHandle));
        _sessions[sessionHandle] = (shortcutId, callback);
        return new ShortcutRegistration(this, sessionHandle);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_listening)
        {
            XdgDBusLoop.Instance.MessageReceived -= OnMessageReceived;
            _listening = false;
        }

        foreach (string sessionHandle in _sessions.Keys)
            Unregister(sessionHandle);
    }

    private void Unregister(string sessionHandle)
    {
        if (!_sessions.TryRemove(sessionHandle, out _))
            return;

        if (!XdgDBusLoop.Instance.IsConnected)
            return;

        XdgDBusLoop.Instance.RemoveMatch(CreateActivatedMatchRule(sessionHandle));
        CloseSession(sessionHandle);
    }

    private void OnMessageReceived(object? sender, nint message)
    {
        if (LibDBus.dbus_message_is_signal(message, ShortcutsInterface, "Activated") is 0)
            return;

        string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(message));
        if (path is null || !_sessions.TryGetValue(path, out var entry))
            return;

        if (ReadActivatedShortcutId(message) is { } shortcutId && shortcutId == entry.ShortcutId)
            entry.Callback();
    }

    private static unsafe string? ReadActivatedShortcutId(nint message)
    {
        // Activated(o session_handle, s shortcut_id, t timestamp, a{sv} options)
        if (LibDBus.dbus_message_iter_init(message, out var iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeObjectPath)
        {
            return null;
        }

        if (LibDBus.dbus_message_iter_next(iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
        {
            return null;
        }

        nint ptr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&ptr));
        return Marshal.PtrToStringUTF8(ptr);
    }

    private static string? CreateSession()
    {
        string handleToken = NextToken("shimakaze_gs_cs");
        string sessionToken = NextToken("shimakaze_gs_session");

        return RunRequest(
            "CreateSession",
            handleToken,
            5000,
            msg =>
            {
                LibDBus.dbus_message_iter_init_append(msg, out var iter);
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "{sv}", out var options);
                AppendDictString(options, "handle_token", handleToken);
                AppendDictString(options, "session_handle_token", sessionToken);
                LibDBus.dbus_message_iter_close_container(iter, options);
            },
            ParseSessionHandle);
    }

    private static bool BindShortcut(string sessionHandle, string shortcutId, string description, string? preferredTrigger)
    {
        string handleToken = NextToken("shimakaze_gs_bind");

        string? result = RunRequest(
            "BindShortcuts",
            handleToken,
            30000,
            msg =>
            {
                LibDBus.dbus_message_iter_init_append(msg, out var iter);

                // session_handle (o)
                AppendObjectPath(iter, sessionHandle);

                // shortcuts (a(sa{sv}))
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "(sa{sv})", out var shortcuts);
                LibDBus.dbus_message_iter_open_container(shortcuts, LibDBus.TypeStruct, null, out var shortcut);
                AppendString(shortcut, shortcutId);
                LibDBus.dbus_message_iter_open_container(shortcut, LibDBus.TypeArray, "{sv}", out var shortcutOptions);
                AppendDictString(shortcutOptions, "description", description);
                if (!string.IsNullOrEmpty(preferredTrigger))
                    AppendDictString(shortcutOptions, "preferred_trigger", preferredTrigger);
                LibDBus.dbus_message_iter_close_container(shortcut, shortcutOptions);
                LibDBus.dbus_message_iter_close_container(shortcuts, shortcut);
                LibDBus.dbus_message_iter_close_container(iter, shortcuts);

                // parent_window (s)
                AppendString(iter, string.Empty);

                // options (a{sv})
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "{sv}", out var options);
                AppendDictString(options, "handle_token", handleToken);
                LibDBus.dbus_message_iter_close_container(iter, options);
            },
            ParseResponseSuccess);

        return result is not null;
    }

    private static void CloseSession(string sessionHandle)
    {
        nint message = LibDBus.dbus_message_new_method_call(PortalDest, sessionHandle, SessionInterface, "Close");
        if (message is 0)
            return;

        try
        {
            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(message, 1000);
            if (reply is not 0)
                LibDBus.dbus_message_unref(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(message);
        }
    }

    private static T? RunRequest<T>(
        string method,
        string handleToken,
        int timeoutMilliseconds,
        Action<nint> buildArguments,
        Func<nint, T?> parseResponse)
        where T : class
    {
        if (!XdgDBusLoop.Instance.IsConnected)
            return null;

        string? uniqueName = XdgDBusLoop.Instance.UniqueName;
        if (string.IsNullOrEmpty(uniqueName))
            return null;

        string sender = uniqueName.TrimStart(':').Replace('.', '_');
        string predictedRequestPath = $"/org/freedesktop/portal/desktop/request/{sender}/{handleToken}";

        nint message = LibDBus.dbus_message_new_method_call(PortalDest, PortalPath, ShortcutsInterface, method);
        if (message is 0)
            return null;

        TaskCompletionSource<T?> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        string? requestPath = predictedRequestPath;

        void OnMessage(object? senderObject, nint incoming)
        {
            if (LibDBus.dbus_message_is_signal(incoming, RequestInterface, "Response") is 0)
                return;

            string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(incoming));
            if (path != requestPath)
                return;

            tcs.TrySetResult(parseResponse(incoming));
        }

        string predictedMatchRule = CreateResponseMatchRule(predictedRequestPath);
        string? actualMatchRule = null;
        XdgDBusLoop.Instance.MessageReceived += OnMessage;
        try
        {
            XdgDBusLoop.Instance.AddMatch(predictedMatchRule);
            buildArguments(message);

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(message, 5000);
            if (reply is 0)
                return null;

            string? actualRequestPath = ReadFirstString(reply);
            LibDBus.dbus_message_unref(reply);
            if (string.IsNullOrEmpty(actualRequestPath))
                return null;

            if (actualRequestPath != predictedRequestPath)
            {
                requestPath = actualRequestPath;
                actualMatchRule = CreateResponseMatchRule(actualRequestPath);
                XdgDBusLoop.Instance.AddMatch(actualMatchRule);
            }

            return tcs.Task.Wait(timeoutMilliseconds) ? tcs.Task.Result : null;
        }
        finally
        {
            XdgDBusLoop.Instance.RemoveMatch(predictedMatchRule);
            if (actualMatchRule is not null)
                XdgDBusLoop.Instance.RemoveMatch(actualMatchRule);
            XdgDBusLoop.Instance.MessageReceived -= OnMessage;
            LibDBus.dbus_message_unref(message);
        }
    }

    private static unsafe string? ParseSessionHandle(nint message)
    {
        // Response(u response, a{sv} results)，results 中 session_handle 为字符串
        if (LibDBus.dbus_message_iter_init(message, out var iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeUint32)
        {
            return null;
        }

        uint responseCode = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&responseCode));
        if (responseCode is not 0)
            return null;

        if (LibDBus.dbus_message_iter_next(iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeArray)
        {
            return null;
        }

        LibDBus.dbus_message_iter_recurse(iter, out var dict);
        while (LibDBus.dbus_message_iter_get_arg_type(dict) == LibDBus.TypeDictEntry)
        {
            LibDBus.dbus_message_iter_recurse(dict, out var entry);

            nint keyPtr = 0;
            LibDBus.dbus_message_iter_get_basic(entry, (nint)(&keyPtr));
            string? key = Marshal.PtrToStringUTF8(keyPtr);

            if (key is "session_handle"
                && LibDBus.dbus_message_iter_next(entry) is not 0
                && LibDBus.dbus_message_iter_get_arg_type(entry) == LibDBus.TypeVariant)
            {
                LibDBus.dbus_message_iter_recurse(entry, out var variant);
                int variantType = LibDBus.dbus_message_iter_get_arg_type(variant);
                if (variantType is LibDBus.TypeString or LibDBus.TypeObjectPath)
                {
                    nint valuePtr = 0;
                    LibDBus.dbus_message_iter_get_basic(variant, (nint)(&valuePtr));
                    return Marshal.PtrToStringUTF8(valuePtr);
                }
            }

            LibDBus.dbus_message_iter_next(dict);
        }

        return null;
    }

    private static unsafe string? ParseResponseSuccess(nint message)
    {
        if (LibDBus.dbus_message_iter_init(message, out var iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeUint32)
        {
            return null;
        }

        uint responseCode = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&responseCode));
        return responseCode is 0 ? "ok" : null;
    }

    private static string CreateResponseMatchRule(string requestPath)
        => $"type='signal',interface='{RequestInterface}',member='Response',path='{requestPath}'";

    private static string CreateActivatedMatchRule(string sessionHandle)
        => $"type='signal',interface='{ShortcutsInterface}',member='Activated',path='{sessionHandle}'";

    private static unsafe string? ReadFirstString(nint message)
    {
        if (LibDBus.dbus_message_iter_init(message, out var iter) is 0)
            return null;

        int type = LibDBus.dbus_message_iter_get_arg_type(iter);
        if (type is not (LibDBus.TypeString or LibDBus.TypeObjectPath))
            return null;

        nint ptr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&ptr));
        return Marshal.PtrToStringUTF8(ptr);
    }

    private static unsafe void AppendString(in DBusMessageIter iter, string value)
        => AppendStringWithType(iter, LibDBus.TypeString, value);

    private static unsafe void AppendObjectPath(in DBusMessageIter iter, string value)
        => AppendStringWithType(iter, LibDBus.TypeObjectPath, value);

    private static unsafe void AppendStringWithType(in DBusMessageIter iter, int type, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, type, (nint)(&ptr));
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

    private static string NextToken(string prefix)
        => $"{prefix}_{Environment.ProcessId}_{Interlocked.Increment(ref s_tokenCounter)}";

    /// <summary>
    /// 表示一个已注册的全局快捷键，释放时关闭对应的 Portal 会话。
    /// </summary>
    public sealed class ShortcutRegistration : IDisposable
    {
        private readonly XdgGlobalShortcuts _owner;
        private bool _disposed;

        internal ShortcutRegistration(XdgGlobalShortcuts owner, string sessionHandle)
        {
            _owner = owner;
            SessionHandle = sessionHandle;
        }

        /// <summary>
        /// 获取 Portal 会话对象路径。
        /// </summary>
        public string SessionHandle { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _owner.Unregister(SessionHandle);
        }
    }
}
