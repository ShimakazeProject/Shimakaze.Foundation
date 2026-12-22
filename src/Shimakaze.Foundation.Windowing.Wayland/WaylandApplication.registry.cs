using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandApplication
{
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnRegistryGlobal(nint data, nint registry, uint name, byte* @interface, uint version)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        string? ifaceName = Marshal.PtrToStringUTF8((nint)@interface);
        if (ifaceName is "wl_compositor")
        {
            app.Compositor = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlCompositor,
                Math.Min(version, 4u),
                0,
                name,
                "wl_compositor",
                Math.Min(version, 4u),
                0);
        }
        else if (ifaceName is "wl_subcompositor")
        {
            app.Subcompositor = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlSubcompositor,
                Math.Min(version, 1u),
                0,
                name,
                "wl_subcompositor",
                Math.Min(version, 1u),
                0);
        }
        else if (ifaceName is "xdg_wm_base")
        {
            app.XdgWmBase = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.XdgWmBase,
                Math.Min(version, 2u),
                0,
                name,
                "xdg_wm_base",
                Math.Min(version, 2u),
                0);
            _ = WaylandClient.wl_proxy_add_listener(app.XdgWmBase, app._xdgWmBaseListener, data);
        }
        else if (ifaceName is "wl_seat")
        {
            app.Seat = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlSeat,
                Math.Min(version, 5u),
                0,
                name,
                "wl_seat",
                Math.Min(version, 5u),
                0);
            _ = WaylandClient.wl_proxy_add_listener(app.Seat, app._seatListener, data);
            app.EnsureTextInput();
            app._clipboard?.EnsureDataDevice();
        }
        else if (ifaceName is "wl_data_device_manager")
        {
            app.DataDeviceManager = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlDataDeviceManager,
                Math.Min(version, 3u),
                0,
                name,
                "wl_data_device_manager",
                Math.Min(version, 3u),
                0);
            app._clipboard?.EnsureDataDevice();
        }
        else if (ifaceName is "wl_shm")
        {
            app.Shm = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlShm,
                Math.Min(version, 1u),
                0,
                name,
                "wl_shm",
                Math.Min(version, 1u),
                0);
        }
        else if (ifaceName is "zwp_text_input_manager_v3")
        {
            app.TextInputManager = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.ZwpTextInputManagerV3,
                Math.Min(version, 1u),
                0,
                name,
                "zwp_text_input_manager_v3",
                Math.Min(version, 1u),
                0);
            app.EnsureTextInput();
        }
        else if (ifaceName is "zxdg_decoration_manager_v1")
        {
            app.DecorationManager = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.ZxdgDecorationManagerV1,
                Math.Min(version, 1u),
                0,
                name,
                "zxdg_decoration_manager_v1",
                Math.Min(version, 1u),
                0);
        }
        else if (ifaceName is "wl_output")
        {
            nint output = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlOutput,
                Math.Min(version, 4u),
                0,
                name,
                "wl_output",
                Math.Min(version, 4u),
                0);
            if (output is not 0)
            {
                app._outputs[output] = new WaylandOutputState(output, name);
                app._outputOrder.Add(output);
                _ = WaylandClient.wl_proxy_add_listener(output, app._outputListener, data);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnRegistryGlobalRemove(nint data, nint registry, uint name)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        for (int i = app._outputOrder.Count - 1; i >= 0; i--)
        {
            nint handle = app._outputOrder[i];
            if (app._outputs.TryGetValue(handle, out var state) && state.GlobalName == name)
            {
                app._outputs.Remove(handle);
                app._outputOrder.RemoveAt(i);
                WaylandClient.wl_proxy_destroy(handle);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputGeometry(nint data, nint output, int x, int y, int physicalWidth, int physicalHeight, int subpixel, byte* make, byte* model, int transform)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app._outputs.TryGetValue(output, out var state))
            return;

        state.X = x;
        state.Y = y;
        if (string.IsNullOrEmpty(state.Name))
        {
            string? modelName = Marshal.PtrToStringUTF8((nint)model);
            if (!string.IsNullOrEmpty(modelName))
                state.Name = modelName;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputMode(nint data, nint output, uint flags, int width, int height, int refresh)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app._outputs.TryGetValue(output, out var state))
            return;

        if ((flags & 1u) is not 0)
        {
            state.Width = width;
            state.Height = height;
            state.RefreshRate = refresh > 0 ? refresh / 1000 : 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputDone(nint data, nint output)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._outputs.TryGetValue(output, out var state))
            state.Done = true;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputScale(nint data, nint output, int factor)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._outputs.TryGetValue(output, out var state) && factor > 0)
            state.Scale = factor;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputName(nint data, nint output, byte* name)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        string? outputName = Marshal.PtrToStringUTF8((nint)name);
        if (outputName is not null && app._outputs.TryGetValue(output, out var state))
            state.Name = outputName;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputDescription(nint data, nint output, byte* description)
    {
    }

    private sealed class WaylandOutputState(nint handle, uint globalName)
    {
        public nint Handle { get; } = handle;
        public uint GlobalName { get; } = globalName;
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshRate { get; set; }
        public double Scale { get; set; } = 1.0;
        public string Name { get; set; } = string.Empty;
        public bool Done { get; set; }
    }
}