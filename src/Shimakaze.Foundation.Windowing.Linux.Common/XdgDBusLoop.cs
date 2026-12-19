using System;
using System.Threading;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 共享的 Linux D-Bus 会话总线事件循环（单连接、单后台线程），通过事件分发所有入站消息。
/// </summary>
public sealed class XdgDBusLoop : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private readonly Lock _sendLock = new();


    /// <summary>
    /// 获取全局共享的 <see cref="XdgDBusLoop"/> 实例。
    /// </summary>
    public static XdgDBusLoop Instance => field ??= new();

    /// <summary>
    /// 获取底层 D-Bus 会话连接句柄。
    /// </summary>
    public nint Connection { get; private set; }

    /// <summary>
    /// 获取当前 D-Bus 会话连接是否可用。
    /// </summary>
    public bool IsConnected => Connection is not 0;

    /// <summary>
    /// 当收到任何 D-Bus 消息（信号或方法调用）时触发。
    /// </summary>
    public event EventHandler<nint>? MessageReceived;

    private XdgDBusLoop()
    {
        try
        {
            Connection = LibDBus.dbus_bus_get_private(LibDBus.BusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return;
        }

        if (Connection is 0)
            return;

        LibDBus.dbus_connection_set_exit_on_disconnect(Connection, 0);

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
    public void AddMatch(string rule)
    {
        if (Connection is 0)
            return;

        lock (_sendLock)
        {
            LibDBus.dbus_bus_add_match(Connection, rule, 0);
            LibDBus.dbus_connection_flush(Connection);
        }
    }

    /// <summary>
    /// 请求总线名称。
    /// </summary>
    /// <param name="name">要注册的总线服务名。</param>
    public void RequestName(string name)
    {
        if (Connection is 0)
            return;

        lock (_sendLock)
        {
            _ = LibDBus.dbus_bus_request_name(Connection, name, 0, 0);
            LibDBus.dbus_connection_flush(Connection);
        }
    }

    /// <summary>
    /// 发送单向 D-Bus 消息并刷新连接。
    /// </summary>
    /// <param name="message">要发送的消息句柄。</param>
    public void Send(nint message)
    {
        if (Connection is 0 || message is 0)
            return;

        lock (_sendLock)
        {
            _ = LibDBus.dbus_connection_send(Connection, message, 0);
            LibDBus.dbus_connection_flush(Connection);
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

        lock (_sendLock)
        {
            return LibDBus.dbus_connection_send_with_reply_and_block(Connection, message, timeoutMilliseconds, 0);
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
            while (!_cts.IsCancellationRequested && LibDBus.dbus_connection_read_write(Connection, 50) is not 0)
            {
                nint msg = LibDBus.dbus_connection_pop_message(Connection);
                while (msg is not 0)
                {
                    try
                    {
                        MessageReceived?.Invoke(this, msg);
                    }
                    finally
                    {
                        LibDBus.dbus_message_unref(msg);
                    }

                    msg = LibDBus.dbus_connection_pop_message(Connection);
                }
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
}
