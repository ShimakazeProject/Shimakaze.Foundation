using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandApplication
{
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSeatCapabilities(nint data, nint seat, uint capabilities)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if ((capabilities & 1u) is not 0 && app.Pointer is 0)
        {
            app.Pointer = WaylandClient.wl_proxy_marshal_flags(seat, 0, WaylandInterfaces.WlPointer, WaylandClient.wl_proxy_get_version(seat), 0, 0);
            _ = WaylandClient.wl_proxy_add_listener(app.Pointer, app._pointerListener, data);
        }

        if ((capabilities & 2u) is not 0 && app.Keyboard is 0)
        {
            app.Keyboard = WaylandClient.wl_proxy_marshal_flags(seat, 1, WaylandInterfaces.WlKeyboard, WaylandClient.wl_proxy_get_version(seat), 0, 0);
            _ = WaylandClient.wl_proxy_add_listener(app.Keyboard, app._keyboardListener, data);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSeatName(nint data, nint seat, byte* name)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerEnter(nint data, nint pointer, uint serial, nint surface, int sx, int sy)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app.LastSerial = serial;
        LogicalPoint position = new(sx / 256.0, sy / 256.0);

        if (app.DecorationSurfaces.TryGetValue(surface, out var deco))
        {
            app._pointerWindow?.RaiseMouseLeave();
            app._pointerWindow = null;

            if (app._decorationPointerWindow != deco.Window)
                app._decorationPointerWindow?.ClearClientSideHover();

            app._decorationPointerWindow = deco.Window;
            app._decorationPointerPart = deco.Part;
            app._decorationPointerPosition = position;
            deco.Window.UpdateClientSideHover(deco.Part, position);
            return;
        }

        if (app.Windows.TryGetValue(surface, out var window))
        {
            if (app._decorationPointerWindow is not null)
            {
                app._decorationPointerWindow.ClearClientSideHover();
                app._decorationPointerWindow = null;
                app._decorationPointerPart = 0;
            }

            if (app._pointerWindow != window)
            {
                app._pointerWindow?.RaiseMouseLeave();
                window.RaiseMouseEnter();
            }

            app._pointerWindow = window;
            app._pointerPosition = position;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerLeave(nint data, nint pointer, uint serial, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app.LastSerial = serial;
        if (app.DecorationSurfaces.TryGetValue(surface, out var deco)
            && app._decorationPointerWindow == deco.Window
            && app._decorationPointerPart == deco.Part)
        {
            app._decorationPointerWindow = null;
            app._decorationPointerPart = 0;
            deco.Window.ClearClientSideHover();
            return;
        }

        if (app.Windows.TryGetValue(surface, out var window) && app._pointerWindow == window)
        {
            app._pointerWindow = null;
            window.RaiseMouseLeave();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerMotion(nint data, nint pointer, uint time, int sx, int sy)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        LogicalPoint position = new(sx / 256.0, sy / 256.0);
        if (app._decorationPointerWindow is not null)
        {
            app._decorationPointerPosition = position;
            app._decorationPointerWindow.UpdateClientSideHover(app._decorationPointerPart, position);
            return;
        }

        if (app._pointerWindow is null)
            return;

        app._pointerPosition = position;
        app._pointerWindow.RaiseMouseMove(new(app._pointerPosition, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerButton(nint data, nint pointer, uint serial, uint time, uint button, uint state)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app.LastSerial = serial;
        var mapped = WaylandInput.MapMouseButton(button);
        if (app._decorationPointerWindow is not null)
        {
            if (state is 1)
                _ = app._decorationPointerWindow.HandleClientSidePointerButton(app._decorationPointerPart, mapped, app._decorationPointerPosition, serial);
            return;
        }

        if (app._pointerWindow is null)
            return;

        if (state is 1)
            app._pointerWindow.RaiseMouseDown(new(mapped, app._pointerPosition, app._modifiers));
        else
            app._pointerWindow.RaiseMouseUp(new(mapped, app._pointerPosition, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerAxis(nint data, nint pointer, uint time, uint axis, int value)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._pointerWindow is null)
            return;

        float delta = value / 256f;
        if (axis is 0)
            app._pointerWindow.RaiseMouseWheel(new(app._pointerPosition, 0, -delta, app._modifiers));
        else
            app._pointerWindow.RaiseMouseWheel(new(app._pointerPosition, delta, 0, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerFrame(nint data, nint pointer)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerAxisSource(nint data, nint pointer, uint axisSource)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerAxisStop(nint data, nint pointer, uint time, uint axis)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerAxisDiscrete(nint data, nint pointer, uint time, uint axis, int discrete)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardKeymap(nint data, nint keyboard, uint format, int fd, uint size)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardEnter(nint data, nint keyboard, uint serial, nint surface, nint keys)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app && app.Windows.TryGetValue(surface, out var window))
        {
            app.LastSerial = serial;
            app._keyboardWindow = window;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardLeave(nint data, nint keyboard, uint serial, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app)
            app._keyboardWindow = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardKey(nint data, nint keyboard, uint serial, uint time, uint key, uint state)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._keyboardWindow is null)
            return;

        app.LastSerial = serial;
        var mapped = WaylandInput.MapEvdevKey(key);
        if (state is 1)
            app._keyboardWindow.RaiseKeyDown(new(mapped, app._modifiers));
        else if (state is 0)
            app._keyboardWindow.RaiseKeyUp(new(mapped, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardModifiers(nint data, nint keyboard, uint serial, uint modsDepressed, uint modsLatched, uint modsLocked, uint group)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app)
            app._modifiers = WaylandInput.MapModifiers(modsDepressed);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardRepeatInfo(nint data, nint keyboard, int rate, int delay)
    {
    }
}