using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

internal static unsafe partial class WaylandClient
{
    private const string WaylandLib = "libwayland-client.so.0";
    public const uint WlMarshalFlagDestroy = 1 << 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct WlMessage
    {
        public byte* Name;
        public byte* Signature;
        public WlInterface** Types;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WlInterface
    {
        public byte* Name;
        public int Version;
        public int MethodCount;
        public WlMessage* Methods;
        public int EventCount;
        public WlMessage* Events;
    }

    [LibraryImport(WaylandLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint wl_display_connect(string? name);

    [LibraryImport(WaylandLib)]
    internal static partial void wl_display_disconnect(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_display_dispatch_pending(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_display_roundtrip(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_display_flush(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_proxy_add_listener(nint proxy, nint* implementation, nint data);

    [LibraryImport(WaylandLib)]
    internal static partial void wl_proxy_destroy(nint proxy);

    [LibraryImport(WaylandLib)]
    internal static partial uint wl_proxy_get_version(nint proxy);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, uint arg0);

    [LibraryImport(WaylandLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, string arg0);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, uint arg1);

    [LibraryImport(WaylandLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, string arg0, int arg1);

    [LibraryImport(WaylandLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, uint arg0, string arg1, uint arg2, nint arg3);

    [LibraryImport(WaylandLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, uint arg0, string arg1);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, uint arg0, nint arg1, int arg2, int arg3);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, int arg0, int arg1, int arg2, int arg3, uint arg4);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, int arg1, int arg2);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, int arg0, int arg1, int arg2, int arg3);
}

internal static unsafe class WaylandInterfaces
{
    public static readonly WaylandClient.WlInterface* WlRegistry = CreateInterface("wl_registry", 1);
    public static readonly WaylandClient.WlInterface* WlCompositor = CreateInterface("wl_compositor", 4);
    public static readonly WaylandClient.WlInterface* WlSurface = CreateInterface("wl_surface", 4);
    public static readonly WaylandClient.WlInterface* XdgWmBase = CreateInterface("xdg_wm_base", 2);
    public static readonly WaylandClient.WlInterface* XdgSurface = CreateInterface("xdg_surface", 2);
    public static readonly WaylandClient.WlInterface* XdgToplevel = CreateInterface("xdg_toplevel", 2);
    public static readonly WaylandClient.WlInterface* WlSeat = CreateInterface("wl_seat", 5);
    public static readonly WaylandClient.WlInterface* WlPointer = CreateInterface("wl_pointer", 5);
    public static readonly WaylandClient.WlInterface* WlKeyboard = CreateInterface("wl_keyboard", 5);
    public static readonly WaylandClient.WlInterface* WlDataDeviceManager = CreateInterface("wl_data_device_manager", 3);
    public static readonly WaylandClient.WlInterface* WlDataDevice = CreateInterface("wl_data_device", 3);
    public static readonly WaylandClient.WlInterface* WlDataSource = CreateInterface("wl_data_source", 3);
    public static readonly WaylandClient.WlInterface* WlDataOffer = CreateInterface("wl_data_offer", 3);
    public static readonly WaylandClient.WlInterface* WlOutput = CreateInterface("wl_output", 4);
    public static readonly WaylandClient.WlInterface* WlShm = CreateInterface("wl_shm", 1);
    public static readonly WaylandClient.WlInterface* WlShmPool = CreateInterface("wl_shm_pool", 1);
    public static readonly WaylandClient.WlInterface* WlBuffer = CreateInterface("wl_buffer", 1);
    public static readonly WaylandClient.WlInterface* ZwpTextInputManagerV3 = CreateInterface("zwp_text_input_manager_v3", 1);
    public static readonly WaylandClient.WlInterface* ZwpTextInputV3 = CreateInterface("zwp_text_input_v3", 1);

    private static WaylandClient.WlInterface* CreateInterface(string name, int version)
    {
        var iface = (WaylandClient.WlInterface*)NativeMemory.AllocZeroed((nuint)sizeof(WaylandClient.WlInterface));
        iface->Name = (byte*)Marshal.StringToCoTaskMemUTF8(name);
        iface->Version = version;
        return iface;
    }
}