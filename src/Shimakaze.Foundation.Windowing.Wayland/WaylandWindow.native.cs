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

        WaylandClient.wl_proxy_marshal_flags(xdgSurface, 4, null, WaylandClient.wl_proxy_get_version(xdgSurface), 0, serial);
        window._configured = true;
        window.CommitSurface();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgToplevelConfigure(nint data, nint xdgToplevel, int width, int height, nint states)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandWindow window)
            return;

        if (width > 0 && height > 0)
        {
            window._inConfigure = true;
            try
            {
                window.Size = new(width, height);
            }
            finally
            {
                window._inConfigure = false;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnBufferRelease(nint data, nint buffer)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandWindow window)
            return;

        if (buffer == window._shmBuffer)
            window._bufferReleased = true;
        else if (window._retiredBuffers.Remove(buffer))
            DestroyBufferObject(buffer);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgToplevelClose(nint data, nint xdgToplevel)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandWindow window)
            window.Close();
    }
}
