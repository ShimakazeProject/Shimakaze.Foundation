using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 共享的 Linux D-Bus 会话总线事件循环（单连接、单后台线程），通过事件分发所有入站消息。
/// </summary>
public sealed class XdgDBusLoop : IDisposable
{
    private const int HandlerResultHandled = 0;
    private const int HandlerResultNotYetHandled = 1;

    private const string DBusService = "org.freedesktop.DBus";
    private const string DBusPath = "/org/freedesktop/DBus";
    private const string DBusInterface = "org.freedesktop.DBus";

    private static readonly Lock InitLock = new();
    private static XdgDBusLoop? s_instance;

    private readonly CancellationTokenSource _cts = new();
    private readonly Lock _sendLock = new();


    /// <summary>
    /// 获取全局共享的 <see cref="XdgDBusLoop"/> 实例。
    /// </summary>
    public static XdgDBusLoop Instance
    {
        get
        {
            var instance = Volatile.Read(ref s_instance);
            if (instance is not null)
                return instance;

            using (InitLock.EnterScope())
            {
                instance = s_instance;
                if (instance is not null)
                    return instance;

                instance = new XdgDBusLoop();
                Volatile.Write(ref s_instance, instance);
                return instance;
            }
        }
    }

    /// <summary>
    /// 获取底层 D-Bus 会话连接句柄。
    /// </summary>
    public nint Connection { get; private set; }

    /// <summary>
    /// 获取当前连接在总线上的唯一名。
    /// </summary>
    public string? UniqueName { get; }

    /// <summary>
    /// 获取当前 D-Bus 会话连接是否可用。
    /// </summary>
    public bool IsConnected => Connection is not 0;

    /// <summary>
    /// 当收到任何 D-Bus 消息（信号或方法调用）时触发。
    /// </summary>
    public event EventHandler<nint>? MessageReceived;

    /// <summary>
    /// 当收到 D-Bus 方法调用时触发；返回 <see langword="true"/> 表示已处理并回复该调用。
    /// </summary>
    public event Func<nint, bool>? MethodCallReceived;

    private XdgDBusLoop()
    {
        try
        {
            // 多线程使用 libdbus 前必须先初始化线程锁，否则内部互斥锁不生效。
            _ = LibDBus.dbus_threads_init_default();
            Connection = LibDBus.dbus_bus_get_private(LibDBus.BusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return;
        }

        if (Connection is 0)
            return;

        LibDBus.dbus_connection_set_exit_on_disconnect(Connection, 0);
        UniqueName = Marshal.PtrToStringUTF8(LibDBus.dbus_bus_get_unique_name(Connection));

        unsafe
        {
            _ = LibDBus.dbus_connection_add_filter(
                Connection,
                (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, int>)&OnMessageFilter,
                0,
                0);
        }

        Thread thread = new(Loop)
        {
            IsBackground = true,
            Name = "XdgDBus Loop"
        };
        thread.Start();
    }

    /// <summary>
    /// 添加 D-Bus 信号匹配规则。
    /// </summary>
    /// <param name="rule">匹配规则字符串。</param>
    public void AddMatch(string rule) => CallBusMethod("AddMatch", rule);

    /// <summary>
    /// 移除 D-Bus 信号匹配规则。
    /// </summary>
    /// <param name="rule">匹配规则字符串。</param>
    public void RemoveMatch(string rule) => CallBusMethod("RemoveMatch", rule);

    /// <summary>
    /// 请求总线名称。
    /// </summary>
    /// <param name="name">要注册的总线服务名。</param>
    public unsafe void RequestName(string name)
    {
        if (Connection is 0)
            return;

        nint message = LibDBus.dbus_message_new_method_call(DBusService, DBusPath, DBusInterface, "RequestName");
        if (message is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(message, out var iter);
            AppendStringBasic(iter, name);
            uint flags = 0;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&flags));

            nint reply = SendWithReplyAndBlock(message, 5000);
            if (reply is not 0)
                LibDBus.dbus_message_unref(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(message);
        }
    }

    /// <summary>
    /// 释放已请求的总线名称。
    /// </summary>
    /// <param name="name">要释放的总线服务名。</param>
    public void ReleaseName(string name) => CallBusMethod("ReleaseName", name);

    /// <summary>
    /// 发送单向 D-Bus 消息并刷新连接。
    /// </summary>
    /// <param name="message">要发送的消息句柄。</param>
    public void Send(nint message)
    {
        if (Connection is 0 || message is 0)
            return;

        using (_sendLock.EnterScope())
        {
            _ = LibDBus.dbus_connection_send(Connection, message, 0);
        }
    }

    /// <summary>
    /// 同步发送 D-Bus 方法调用并等待回复。
    /// </summary>
    /// <param name="message">要发送的方法调用消息句柄。</param>
    /// <param name="timeoutMilliseconds">超时毫秒数。</param>
    /// <returns>回复消息句柄，失败时返回 0。</returns>
    public nint SendWithReplyAndBlock(nint message, int timeoutMilliseconds = 5000)
    {
        if (Connection is 0 || message is 0)
            return 0;

        nint pending;
        using (_sendLock.EnterScope())
        {
            if (LibDBus.dbus_connection_send_with_reply(Connection, message, out pending, timeoutMilliseconds) is 0
                || pending is 0)
            {
                return 0;
            }
        }

        try
        {
            LibDBus.dbus_pending_call_block(pending);
            return LibDBus.dbus_pending_call_steal_reply(pending);
        }
        finally
        {
            LibDBus.dbus_pending_call_unref(pending);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    private void Loop()
    {
        try
        {
            // 必须用 dispatch 而不是 pop_message：libdbus 的同步调用依赖内部 dispatch
            // 把 method return 交给 pending call，pop_message 会把回复抢走。
            while (!_cts.IsCancellationRequested
                && LibDBus.dbus_connection_read_write_dispatch(Connection, 5) is not 0)
            {
            }
        }
        finally
        {
            if (Connection is not 0)
            {
                LibDBus.dbus_connection_close(Connection);
                LibDBus.dbus_connection_unref(Connection);
                Connection = 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int OnMessageFilter(nint connection, nint message, nint userData)
    {
        try
        {
            var loop = Volatile.Read(ref s_instance);
            if (loop is null)
                return HandlerResultNotYetHandled;

            loop.RaiseMessageReceived(message);

            if (LibDBus.dbus_message_get_type(message) == LibDBus.MessageTypeMethodCall
                && loop.RaiseMethodCallReceived(message))
            {
                return HandlerResultHandled;
            }
        }
        catch
        {
            // 订阅者异常不得穿过原生栈帧。
        }

        return HandlerResultNotYetHandled;
    }

    /// <summary>
    /// 查询指定的 D-Bus 服务名当前是否已有所有者。
    /// </summary>
    /// <param name="name">要检查的 D-Bus 服务名。</param>
    /// <returns>如果服务已注册且有所有者则返回 <see langword="true"/>；否则返回 <see langword="false"/>。</returns>
    public unsafe bool NameHasOwner(string name)
    {
        if (Connection is 0 || string.IsNullOrEmpty(name))
            return false;

        nint message = LibDBus.dbus_message_new_method_call(DBusService, DBusPath, DBusInterface, "NameHasOwner");
        if (message is 0)
            return false;

        try
        {
            LibDBus.dbus_message_iter_init_append(message, out var iter);
            AppendStringBasic(iter, name);

            nint reply = SendWithReplyAndBlock(message, 1000);
            if (reply is 0)
                return false;

            try
            {
                if (LibDBus.dbus_message_iter_init(reply, out var replyIter) is 0
                    || LibDBus.dbus_message_iter_get_arg_type(replyIter) != LibDBus.TypeBoolean)
                {
                    return false;
                }

                int result = 0;
                LibDBus.dbus_message_iter_get_basic(replyIter, (nint)(&result));
                return result is not 0;
            }
            finally
            {
                LibDBus.dbus_message_unref(reply);
            }
        }
        finally
        {
            LibDBus.dbus_message_unref(message);
        }
    }

    /// <summary>
    /// 检测当前 Linux 会话中实际可用的 D-Bus 能力标志。
    /// </summary>
    /// <param name="includeGlobalShortcuts">是否同时将 Portal 可用性映射到 <see cref="ApplicationCapabilities.GlobalHotkey"/>。</param>
    /// <returns>当前可用的 <see cref="ApplicationCapabilities"/> 组合。</returns>
    public ApplicationCapabilities GetAvailableCapabilities(bool includeGlobalShortcuts)
    {
        if (Connection is 0)
            return ApplicationCapabilities.None;

        var caps = ApplicationCapabilities.None;
        if (NameHasOwner("org.freedesktop.portal.Desktop"))
        {
            caps |= ApplicationCapabilities.FileDialog | ApplicationCapabilities.SystemTheme;
            if (includeGlobalShortcuts)
                caps |= ApplicationCapabilities.GlobalHotkey;
        }

        if (NameHasOwner("org.freedesktop.Notifications"))
            caps |= ApplicationCapabilities.MessageBox;

        if (NameHasOwner("org.kde.StatusNotifierWatcher"))
            caps |= ApplicationCapabilities.TrayIcon;

        return caps;
    }

    private void CallBusMethod(string method, string argument)
    {
        if (Connection is 0)
            return;

        nint message = LibDBus.dbus_message_new_method_call(DBusService, DBusPath, DBusInterface, method);
        if (message is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(message, out var iter);
            AppendStringBasic(iter, argument);

            nint reply = SendWithReplyAndBlock(message, 5000);
            if (reply is not 0)
                LibDBus.dbus_message_unref(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(message);
        }
    }

    /// <summary>
    /// 释放已请求的总线名称。
    /// </summary>
    /// <param name="name">要释放的总线服务名。</param>
    public void ReleaseName(string name) => CallBusMethod("ReleaseName", name);

    private static unsafe void AppendStringBasic(in DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
        }
    }

    private void RaiseMessageReceived(nint message)
        => MessageReceived?.Invoke(this, message);

    private bool RaiseMethodCallReceived(nint message)
    {
        var handlers = MethodCallReceived;
        if (handlers is null)
            return false;

        bool handled = false;
        foreach (Func<nint, bool> handler in handlers.GetInvocationList())
        {
            if (handler(message))
                handled = true;
        }

        return handled;
    }
}