using System;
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

        bool maximized = false;
        bool fullscreen = false;
        bool activated = false;
        if (states is not 0)
        {
            var array = (WlArray*)states;
            if (array->Data is not 0)
            {
                uint* values = (uint*)array->Data;
                int count = (int)(array->Size / sizeof(uint));
                for (int i = 0; i < count; i++)
                {
                    switch (values[i])
                    {
                        case 1: // maximized
                            maximized = true;
                            break;
                        case 2: // fullscreen
                            fullscreen = true;
                            break;
                        case 4: // activated
                            activated = true;
                            break;
                        default:
                            break;
                    }
                }
            }
        }

        window.ApplyConfigureStates(maximized, fullscreen, activated);

        if (width > 0 && height > 0)
        {
            int clientWidth = Math.Max(1, width - window.DecorationExtraWidth);
            int clientHeight = Math.Max(1, height - window.DecorationExtraHeight);
            window._inConfigure = true;
            try
            {
                window.Size = new(clientWidth, clientHeight);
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
        else
            window.HandleDecorationBufferRelease(buffer);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDecorationConfigure(nint data, nint decoration, uint mode)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandWindow window)
            return;

        // mode: 1 = client_side（客户端自行绘制装饰），2 = server_side。
        window._decorationMode = mode;
        window.ApplyMinMaxSize();
        window.UpdateDecorationsAndGeometry();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgToplevelClose(nint data, nint xdgToplevel)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandWindow window)
            window.Close();
    }
}