using System;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 检测并通过 D-Bus 连接 Linux 输入法框架（Fcitx5 / IBus）。
/// </summary>
[SupportedOSPlatform("linux")]
public static class XdgInputMethod
{
    private const string DBusDest = "org.freedesktop.DBus";
    private const string DBusPath = "/org/freedesktop/DBus";
    private const string DBusInterface = "org.freedesktop.DBus";

    /// <summary>
    /// Fcitx5 的 D-Bus 服务名。
    /// </summary>
    public const string Fcitx5ServiceName = "org.fcitx.Fcitx5";

    /// <summary>
    /// IBus 的 D-Bus 服务名。
    /// </summary>
    public const string IBusServiceName = "org.freedesktop.IBus";

    /// <summary>
    /// 检测当前可用的 D-Bus 输入法后端（返回 <c>"fcitx5"</c>、<c>"ibus"</c> 或 <see langword="null"/>）。
    /// </summary>
    /// <returns>可用的输入法后端名称。</returns>
    public static string? DetectBackend()
    {
        if (!XdgDBusLoop.Instance.IsConnected)
            return null;

        string? hint = string.Concat(
            Environment.GetEnvironmentVariable("XMODIFIERS"), " ",
            Environment.GetEnvironmentVariable("GTK_IM_MODULE"), " ",
            Environment.GetEnvironmentVariable("QT_IM_MODULE"));

        bool preferIBus = hint.Contains("ibus", StringComparison.OrdinalIgnoreCase)
            && !hint.Contains("fcitx", StringComparison.OrdinalIgnoreCase);

        if (preferIBus)
        {
            if (NameHasOwner(IBusServiceName))
                return "ibus";
            if (NameHasOwner(Fcitx5ServiceName))
                return "fcitx5";
        }
        else
        {
            if (NameHasOwner(Fcitx5ServiceName))
                return "fcitx5";
            if (NameHasOwner(IBusServiceName))
                return "ibus";
        }

        return null;
    }

    /// <summary>
    /// 查询指定 D-Bus 服务名当前是否有活跃所有者。
    /// </summary>
    /// <param name="serviceName">D-Bus 服务名。</param>
    /// <returns>如果有活跃所有者返回 <see langword="true"/>，否则返回 <see langword="false"/>。</returns>
    public static unsafe bool NameHasOwner(string serviceName)
    {
        if (!XdgDBusLoop.Instance.IsConnected)
            return false;

        nint msg = LibDBus.dbus_message_new_method_call(DBusDest, DBusPath, DBusInterface, "NameHasOwner");
        if (msg is 0)
            return false;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            byte[] utf8 = Encoding.UTF8.GetBytes(serviceName + "\0");
            fixed (byte* p = utf8)
            {
                byte* ptr = p;
                LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
            }

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 1000);
            if (reply is 0)
                return false;

            try
            {
                if (LibDBus.dbus_message_iter_init(reply, out var replyIter) is 0
                    || LibDBus.dbus_message_iter_get_arg_type(replyIter) != LibDBus.TypeBoolean)
                {
                    return false;
                }

                int hasOwner = 0;
                LibDBus.dbus_message_iter_get_basic(replyIter, (nint)(&hasOwner));
                return hasOwner is not 0;
            }
            finally
            {
                LibDBus.dbus_message_unref(reply);
            }
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }
}
