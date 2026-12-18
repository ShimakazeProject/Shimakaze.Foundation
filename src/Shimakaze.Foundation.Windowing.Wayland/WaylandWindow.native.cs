using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandWindow
{
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgSurfaceConfigure(nint data, nint xdgSurface, uint serial)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandWindow window)
            return;

        _ = WaylandClient.wl_proxy_marshal_flags(xdgSurface, 4, null, WaylandClient.wl_proxy_get_version(xdgSurface), 0, serial);
        window.CommitSurface();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgToplevelConfigure(nint data, nint xdgToplevel, int width, int height, nint states)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandWindow window)
            return;

        if (width > 0 && height > 0)
            window.Size = new(width, height);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgToplevelClose(nint data, nint xdgToplevel)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandWindow window)
            window.Close();
    }
}
