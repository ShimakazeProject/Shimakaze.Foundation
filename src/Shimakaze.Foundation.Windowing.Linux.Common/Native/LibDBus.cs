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
    public const int TypeArray = 'a';
    public const int TypeStruct = 'r';
    public const int TypeVariant = 'v';
    public const int TypeDictEntry = 'e';

    [StructLayout(LayoutKind.Sequential)]
    public struct DBusMessageIter
    {
        public nint Dummy1;
        public nint Dummy2;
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
        public nint Pad2;
        public nint Pad3;
    }

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_bus_get(int type, nint error);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_bus_get_private(int type, nint error);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_set_exit_on_disconnect(nint connection, int exitOnDisconnect);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_close(nint connection);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_unref(nint connection);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int dbus_bus_request_name(nint connection, string name, uint flags, nint error);

    [LibraryImport(LibDBusName, StringMarshalling = StringMarshalling.Utf8)]
    public static partial void dbus_bus_add_match(nint connection, string rule, nint error);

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
    public static partial nint dbus_connection_send_with_reply_and_block(nint connection, nint message, int timeoutMilliseconds, nint error);

    [LibraryImport(LibDBusName)]
    public static partial void dbus_connection_flush(nint connection);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_read_write(nint connection, int timeoutMilliseconds);

    [LibraryImport(LibDBusName)]
    public static partial int dbus_connection_read_write_dispatch(nint connection, int timeoutMilliseconds);

    [LibraryImport(LibDBusName)]
    public static partial nint dbus_connection_pop_message(nint connection);
}