using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

public sealed unsafe partial class WaylandApplication
{
    internal void SetImeEnabled(bool enabled)
    {
        if (TextInput is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(TextInput);
        WaylandClient.wl_proxy_marshal_flags(TextInput, enabled ? 1u : 2u, null, version, 0);
        WaylandClient.wl_proxy_marshal_flags(TextInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(Display);
    }

    internal void SetImeCursorRectangle(int x, int y, int width, int height)
    {
        if (TextInput is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(TextInput);
        WaylandClient.wl_proxy_marshal_flags(TextInput, 6, null, version, 0, x, y, width, height);
        WaylandClient.wl_proxy_marshal_flags(TextInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(Display);
    }

    private void EnsureTextInput()
    {
        if (TextInput is not 0 || TextInputManager is 0 || Seat is 0)
            return;

        TextInput = WaylandClient.wl_proxy_marshal_flags(
            TextInputManager,
            1,
            WaylandInterfaces.ZwpTextInputV3,
            WaylandClient.wl_proxy_get_version(TextInputManager),
            0,
            0,
            Seat);
        if (TextInput is not 0)
            _ = WaylandClient.wl_proxy_add_listener(TextInput, _textInputListener, GCHandle.ToIntPtr(_selfHandle));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputEnter(nint data, nint textInput, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app.Windows.TryGetValue(surface, out var window))
            return;

        app._imeWindow = window;
        uint version = WaylandClient.wl_proxy_get_version(textInput);
        WaylandClient.wl_proxy_marshal_flags(textInput, 1, null, version, 0);
        WaylandClient.wl_proxy_marshal_flags(textInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(app.Display);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputLeave(nint data, nint textInput, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._imeComposing && app._imeWindow is not null)
        {
            app._imeWindow.RaiseImeCompositionEnd();
            app._imeComposing = false;
        }

        app._imeWindow = null;
        uint version = WaylandClient.wl_proxy_get_version(textInput);
        WaylandClient.wl_proxy_marshal_flags(textInput, 2, null, version, 0);
        WaylandClient.wl_proxy_marshal_flags(textInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(app.Display);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputPreeditString(nint data, nint textInput, byte* text, int cursorBegin, int cursorEnd)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app._pendingPreeditText = Marshal.PtrToStringUTF8((nint)text);
        app._pendingPreeditCursor = cursorBegin;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputCommitString(nint data, nint textInput, byte* text)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app._pendingCommitText = Marshal.PtrToStringUTF8((nint)text);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputDeleteSurroundingText(nint data, nint textInput, uint beforeLength, uint afterLength)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputDone(nint data, nint textInput, uint serial)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._imeWindow is not null)
        {
            if (app._pendingPreeditText is not null)
            {
                if (!app._imeComposing)
                {
                    app._imeComposing = true;
                    app._imeWindow.RaiseImeCompositionStart();
                }

                app._imeWindow.RaiseImeCompositionUpdate(app._pendingPreeditText, Math.Max(0, app._pendingPreeditCursor));
            }
            else if (app._imeComposing)
            {
                app._imeComposing = false;
                app._imeWindow.RaiseImeCompositionEnd();
            }

            if (app._pendingCommitText is not null)
                app._imeWindow.RaiseTextInput(new(app._pendingCommitText));
        }

        app._pendingPreeditText = null;
        app._pendingPreeditCursor = 0;
        app._pendingCommitText = null;
    }
}
