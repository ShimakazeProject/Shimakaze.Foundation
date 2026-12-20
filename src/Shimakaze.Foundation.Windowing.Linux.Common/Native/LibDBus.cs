using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Linux.Common.Native;

internal static partial class LibDBus
{
    private const string LibDBusName = "libdbus-1.so.3";

    public const int BusSession = 0;
    public const int TypeByte = 'y';
    public const int TypeBoolean = 'b';
    public const int TypeInt32 = 'i';
    public const int TypeUint32 = 'u';
    public const int TypeString = 's';
    public const int TypeObjectPath = 'o';
    public const int TypeArray = 'a';
    public const int TypeStruct = 'r';
    public const int TypeVariant = 'v';
    public const int TypeDictEntry = 'e';
    public const int MessageTypeMethodCall = 1;

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_bus_get_private(int type, nint error);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_set_exit_on_disconnect(nint connection, int exitOnDisconnect);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_close(nint connection);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_unref(nint connection);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_bus_get_unique_name(nint connection);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint dbus_message_new_method_call(string destination, string path, string iface, string method);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint dbus_message_new_signal(string path, string iface, string name);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_message_new_method_return(nint methodCall);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_message_unref(nint message);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_message_get_path(nint message);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int dbus_message_is_signal(nint message, string iface, string signalName);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int dbus_message_is_method_call(nint message, string iface, string method);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_message_iter_init_append(nint message, out DBusMessageIter iter);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_init(nint message, out DBusMessageIter iter);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_next(in DBusMessageIter iter);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_get_arg_type(in DBusMessageIter iter);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_message_iter_get_basic(in DBusMessageIter iter, nint value);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_message_iter_recurse(in DBusMessageIter iter, out DBusMessageIter sub);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_append_basic(in DBusMessageIter iter, int type, nint value);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_append_fixed_array(in DBusMessageIter iter, int elementType, nint value, int nElements);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int dbus_message_iter_open_container(in DBusMessageIter iter, int type, string? containedSignature, out DBusMessageIter sub);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_iter_close_container(in DBusMessageIter iter, in DBusMessageIter sub);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_send(nint connection, nint message, nint serial);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_read_write_dispatch(nint connection, int timeoutMilliseconds);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_message_get_type(nint message);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_add_filter(nint connection, nint function, nint userData, nint freeDataFunction);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_threads_init_default();

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_send_with_reply(nint connection, nint message, out nint pendingReturn, int timeoutMilliseconds);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_pending_call_get_completed(nint pendingCall);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_pending_call_block(nint pendingCall);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_pending_call_steal_reply(nint pendingCall);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_pending_call_unref(nint pendingCall);
}