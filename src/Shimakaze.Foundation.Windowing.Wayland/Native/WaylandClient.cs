using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

internal static unsafe partial class WaylandClient
{
    private const string WaylandLib = "libwayland-client.so.0";
    private const string CLib = "libc";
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
    internal static partial int wl_display_get_fd(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_display_prepare_read(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial int wl_display_read_events(nint display);

    [LibraryImport(WaylandLib)]
    internal static partial void wl_display_cancel_read(nint display);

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

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, nint arg1);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, nint arg1, nint arg2);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, int arg0, int arg1);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, int arg1, uint arg2);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, int arg1, int arg2, int arg3, int arg4, uint arg5);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, uint arg0, uint arg1);

    [LibraryImport(WaylandLib)]
    internal static partial nint wl_proxy_marshal_flags(nint proxy, uint opcode, WlInterface* @interface, uint version, uint flags, nint arg0, uint arg1, uint arg2);

    [StructLayout(LayoutKind.Sequential)]
    internal struct PollFd
    {
        public int Fd;
        public short Events;
        public short Revents;
    }

    [LibraryImport(CLib, EntryPoint = "poll", SetLastError = true)]
    internal static partial int Poll(PollFd* fds, nuint nfds, int timeout);

    [LibraryImport(CLib, EntryPoint = "eventfd", SetLastError = true)]
    internal static partial int EventFd(uint initval, int flags);

    [LibraryImport(CLib, EntryPoint = "read", SetLastError = true)]
    internal static partial nint Read(int fd, void* buf, nuint count);

    [LibraryImport(CLib, EntryPoint = "write", SetLastError = true)]
    internal static partial nint Write(int fd, void* buf, nuint count);

    [LibraryImport(CLib, EntryPoint = "close", SetLastError = true)]
    internal static partial int Close(int fd);

    [LibraryImport(CLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int memfd_create(string name, uint flags);

    [LibraryImport(CLib)]
    internal static partial int ftruncate(int fd, nint length);

    [LibraryImport(CLib)]
    internal static partial nint mmap(nint addr, nuint length, int prot, int flags, int fd, nint offset);

    [LibraryImport(CLib)]
    internal static partial int munmap(nint addr, nuint length);

    internal static bool IsAvailable()
    {
        if (!NativeLibrary.TryLoad(WaylandLib, out nint handle))
            return false;

        return NativeLibrary.TryGetExport(handle, "wl_display_connect", out _);
    }
}

internal static unsafe class WaylandInterfaces
{
    private static readonly nint WaylandClientLibrary = NativeLibrary.TryLoad("libwayland-client.so.0", out nint handle) ? handle : 0;

    public static WlInterface* WlRegistry => Get("wl_registry_interface");
    public static WlInterface* WlCompositor => Get("wl_compositor_interface");
    public static WlInterface* WlSubcompositor => Get("wl_subcompositor_interface");
    public static WlInterface* WlSurface => Get("wl_surface_interface");
    public static WlInterface* WlSubsurface => Get("wl_subsurface_interface");
    public static WlInterface* WlSeat => Get("wl_seat_interface");
    public static WlInterface* WlPointer => Get("wl_pointer_interface");
    public static WlInterface* WlKeyboard => Get("wl_keyboard_interface");
    public static WlInterface* WlDataDeviceManager => Get("wl_data_device_manager_interface");
    public static WlInterface* WlDataDevice => Get("wl_data_device_interface");
    public static WlInterface* WlDataSource => Get("wl_data_source_interface");
    public static WlInterface* WlDataOffer => Get("wl_data_offer_interface");
    public static WlInterface* WlOutput => Get("wl_output_interface");
    public static WlInterface* WlShm => Get("wl_shm_interface");
    public static WlInterface* WlShmPool => Get("wl_shm_pool_interface");
    public static WlInterface* WlBuffer => Get("wl_buffer_interface");

    // 扩展协议（xdg-shell / text-input-unstable-v3）由 WaylandProtocols 构建完整接口表；
    // 核心协议的接口表直接从 libwayland-client 导出的全局符号获取。
    public static readonly WlInterface* XdgWmBase = WaylandProtocols.XdgWmBase;
    public static readonly WlInterface* XdgPositioner = WaylandProtocols.XdgPositioner;
    public static readonly WlInterface* XdgSurface = WaylandProtocols.XdgSurface;
    public static readonly WlInterface* XdgToplevel = WaylandProtocols.XdgToplevel;
    public static readonly WlInterface* XdgPopup = WaylandProtocols.XdgPopup;
    public static readonly WlInterface* ZwpTextInputManagerV3 = WaylandProtocols.ZwpTextInputManagerV3;
    public static readonly WlInterface* ZwpTextInputV3 = WaylandProtocols.ZwpTextInputV3;
    public static readonly WlInterface* ZxdgDecorationManagerV1 = WaylandProtocols.ZxdgDecorationManagerV1;
    public static readonly WlInterface* ZxdgToplevelDecorationV1 = WaylandProtocols.ZxdgToplevelDecorationV1;

    private static WlInterface* Get(string symbol)
        => WaylandClientLibrary is not 0 && NativeLibrary.TryGetExport(WaylandClientLibrary, symbol, out nint export)
            ? (WlInterface*)export
            : null;
}