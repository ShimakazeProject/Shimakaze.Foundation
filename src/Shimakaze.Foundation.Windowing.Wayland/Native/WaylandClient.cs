using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

internal static unsafe partial class WaylandClient
{
    private const string WaylandLib = "libwayland-client.so.0";
    public const uint WlMarshalFlagDestroy = 1 << 0;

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
    public static readonly WlInterface* WlRegistry = CreateInterface("wl_registry", 1);
    public static readonly WlInterface* WlCompositor = CreateInterface("wl_compositor", 4);
    public static readonly WlInterface* WlSurface = CreateInterface("wl_surface", 4);
    public static readonly WlInterface* XdgWmBase = CreateInterface("xdg_wm_base", 2);
    public static readonly WlInterface* XdgSurface = CreateInterface("xdg_surface", 2);
    public static readonly WlInterface* XdgToplevel = CreateInterface("xdg_toplevel", 2);
    public static readonly WlInterface* WlSeat = CreateInterface("wl_seat", 5);
    public static readonly WlInterface* WlPointer = CreateInterface("wl_pointer", 5);
    public static readonly WlInterface* WlKeyboard = CreateInterface("wl_keyboard", 5);
    public static readonly WlInterface* WlDataDeviceManager = CreateInterface("wl_data_device_manager", 3);
    public static readonly WlInterface* WlDataDevice = CreateInterface("wl_data_device", 3);
    public static readonly WlInterface* WlDataSource = CreateInterface("wl_data_source", 3);
    public static readonly WlInterface* WlDataOffer = CreateInterface("wl_data_offer", 3);
    public static readonly WlInterface* WlOutput = CreateInterface("wl_output", 4);
    public static readonly WlInterface* WlShm = CreateInterface("wl_shm", 1);
    public static readonly WlInterface* WlShmPool = CreateInterface("wl_shm_pool", 1);
    public static readonly WlInterface* WlBuffer = CreateInterface("wl_buffer", 1);
    public static readonly WlInterface* ZwpTextInputManagerV3 = CreateInterface("zwp_text_input_manager_v3", 1);
    public static readonly WlInterface* ZwpTextInputV3 = CreateInterface("zwp_text_input_v3", 1);

    private static WlInterface* CreateInterface(string name, int version)
    {
        var iface = (WlInterface*)NativeMemory.AllocZeroed((nuint)sizeof(WlInterface));
        iface->Name = (byte*)Marshal.StringToCoTaskMemUTF8(name);
        iface->Version = version;
        return iface;
    }
}