using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Cocoa;

public sealed unsafe partial class CocoaWindow
{
    private const nuint NSBackingStoreBuffered = 2;

    // NSTrackingAreaOptions: MouseEnteredAndExited (0x01) | MouseMoved (0x02) | CursorUpdate (0x04) | ActiveAlways (0x80) | InVisibleRect (0x200)
    private const nuint TrackingAreaOptions = 0x01 | 0x02 | 0x04 | 0x80 | 0x200;

    private static readonly Lock ClassLock = new();
    private static readonly ConcurrentDictionary<nint, CocoaWindow> Windows = new();
    private static readonly ConcurrentDictionary<nint, CocoaWindow> Views = new();
    private static readonly ConcurrentDictionary<nint, CocoaWindow> Delegates = new();

    private static nint s_windowClass;
    private static nint s_viewClass;
    private static nint s_delegateClass;
    private static nint s_nsViewSuperClass;

    private nint _trackingArea;

    private static nint EnsureWindowClass()
    {
        nint existing = Volatile.Read(ref s_windowClass);
        if (existing is not 0)
            return existing;

        using (ClassLock.EnterScope())
        {
            if (s_windowClass is not 0)
                return s_windowClass;

            nint baseClass = AppKit.GetClass("NSWindow");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeNSWindow");
            ObjC.AddMethod(cls, "canBecomeKeyWindow", (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte>)&OnCanBecomeKeyOrMainWindowNative, "B@:");
            ObjC.AddMethod(cls, "canBecomeMainWindow", (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte>)&OnCanBecomeKeyOrMainWindowNative, "B@:");
            ObjC.RegisterClassPair(cls);
            Volatile.Write(ref s_windowClass, cls);
            return cls;
        }
    }

    private static nint EnsureViewClass()
    {
        nint existing = Volatile.Read(ref s_viewClass);
        if (existing is not 0)
            return existing;

        using (ClassLock.EnterScope())
        {
            if (s_viewClass is not 0)
                return s_viewClass;

            s_nsViewSuperClass = AppKit.GetClass("NSView");
            nint cls = ObjC.AllocateClassPair(s_nsViewSuperClass, "ShimakazeNSView");
            _ = ObjC.AddProtocol(cls, "NSTextInputClient");

            ObjC.AddMethod(cls, "acceptsFirstResponder", (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte>)&OnViewTrueNative, "B@:");
            ObjC.AddMethod(cls, "isFlipped", (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte>)&OnViewTrueNative, "B@:");
            ObjC.AddMethod(cls, "acceptsFirstMouse:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, byte>)&OnAcceptsFirstMouseNative, "B@:@");
            ObjC.AddMethod(cls, "updateTrackingAreas", (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnUpdateTrackingAreasNative, "v@:");
            ObjC.AddMethod(cls, "resetCursorRects", (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnResetCursorRectsNative, "v@:");
            ObjC.AddMethod(cls, "cursorUpdate:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnCursorUpdateNative, "v@:@");

            // 键盘与修饰键事件
            ObjC.AddMethod(cls, "keyDown:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnKeyDownNative, "v@:@");
            ObjC.AddMethod(cls, "keyUp:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnKeyUpNative, "v@:@");
            ObjC.AddMethod(cls, "flagsChanged:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnFlagsChangedNative, "v@:@");
            ObjC.AddMethod(cls, "doCommandBySelector:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnDoCommandBySelectorNative, "v@::");

            // 鼠标事件
            ObjC.AddMethod(cls, "mouseDown:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseDownNative, "v@:@");
            ObjC.AddMethod(cls, "rightMouseDown:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseDownNative, "v@:@");
            ObjC.AddMethod(cls, "otherMouseDown:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseDownNative, "v@:@");
            ObjC.AddMethod(cls, "mouseUp:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseUpNative, "v@:@");
            ObjC.AddMethod(cls, "rightMouseUp:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseUpNative, "v@:@");
            ObjC.AddMethod(cls, "otherMouseUp:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseUpNative, "v@:@");
            ObjC.AddMethod(cls, "mouseMoved:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseMoveNative, "v@:@");
            ObjC.AddMethod(cls, "mouseDragged:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseMoveNative, "v@:@");
            ObjC.AddMethod(cls, "rightMouseDragged:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseMoveNative, "v@:@");
            ObjC.AddMethod(cls, "otherMouseDragged:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseMoveNative, "v@:@");
            ObjC.AddMethod(cls, "mouseEntered:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseEnteredNative, "v@:@");
            ObjC.AddMethod(cls, "mouseExited:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnMouseExitedNative, "v@:@");
            ObjC.AddMethod(cls, "scrollWheel:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnScrollWheelNative, "v@:@");

            // 文件拖放事件
            ObjC.AddMethod(cls, "draggingEntered:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, nuint>)&OnDraggingEnteredNative, "Q@:@");
            ObjC.AddMethod(cls, "draggingUpdated:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, nuint>)&OnDraggingEnteredNative, "Q@:@");
            ObjC.AddMethod(cls, "prepareForDragOperation:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, byte>)&OnPrepareForDragOperationNative, "B@:@");
            ObjC.AddMethod(cls, "performDragOperation:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, byte>)&OnPerformDragOperationNative, "B@:@");

            // NSTextInputClient 输入法协议方法
            ObjC.AddMethod(cls, "setMarkedText:selectedRange:replacementRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, NSRange, NSRange, void>)&OnSetMarkedTextNative, "v@:@{_NSRange=QQ}{_NSRange=QQ}");
            ObjC.AddMethod(cls, "unmarkText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnUnmarkTextNative, "v@:");
            ObjC.AddMethod(cls, "insertText:replacementRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, NSRange, void>)&OnInsertTextNative, "v@:@{_NSRange=QQ}");
            ObjC.AddMethod(cls, "hasMarkedText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte>)&OnHasMarkedTextNative, "B@:");
            ObjC.AddMethod(cls, "markedRange", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange>)&OnMarkedRangeNative, "{_NSRange=QQ}@:");
            ObjC.AddMethod(cls, "selectedRange", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange>)&OnSelectedRangeNative, "{_NSRange=QQ}@:");
            ObjC.AddMethod(cls, "validAttributesForMarkedText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint>)&OnValidAttributesForMarkedTextNative, "@@:");
            ObjC.AddMethod(cls, "attributedSubstringForProposedRange:actualRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange, NSRange*, nint>)&OnAttributedSubstringNative, "@@:{_NSRange=QQ}^{_NSRange=QQ}");
            ObjC.AddMethod(cls, "characterIndexForPoint:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, CGPoint, nuint>)&OnCharacterIndexForPointNative, "Q@:{CGPoint=dd}");

            // CGRect (32 bytes) 在 x64 ABI 下通过隐式首参 sret 返回，在 arm64 ABI 下通过浮点寄存器直接返回。
            if (RuntimeInformation.ProcessArchitecture is Architecture.X64)
            {
                ObjC.AddMethod(
                    cls,
                    "firstRectForCharacterRange:actualRange:",
                    (nint)(delegate* unmanaged[Cdecl]<CGRect*, nint, nint, NSRange, NSRange*, void>)&OnFirstRectForCharacterRangeStretNative,
                    "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}");
            }
            else
            {
                ObjC.AddMethod(
                    cls,
                    "firstRectForCharacterRange:actualRange:",
                    (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange, NSRange*, CGRect>)&OnFirstRectForCharacterRangeNative,
                    "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}");
            }

            ObjC.RegisterClassPair(cls);
            Volatile.Write(ref s_viewClass, cls);
            return cls;
        }
    }

    private static nint EnsureDelegateClass()
    {
        nint existing = Volatile.Read(ref s_delegateClass);
        if (existing is not 0)
            return existing;

        using (ClassLock.EnterScope())
        {
            if (s_delegateClass is not 0)
                return s_delegateClass;

            nint baseClass = ObjC.GetClass("NSObject");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeWindowDelegate");
            _ = ObjC.AddProtocol(cls, "NSWindowDelegate");

            ObjC.AddMethod(cls, "windowShouldClose:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, byte>)&OnWindowShouldCloseNative, "B@:@");
            ObjC.AddMethod(cls, "windowWillClose:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowWillCloseNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidMove:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidMoveNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidResize:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidResizeNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidMiniaturize:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowStateNotificationNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidDeminiaturize:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowStateNotificationNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidEnterFullScreen:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowStateNotificationNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidExitFullScreen:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowStateNotificationNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidBecomeKey:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidBecomeKeyNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidResignKey:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidResignKeyNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidChangeBackingProperties:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidChangeBackingPropertiesNative, "v@:@");
            ObjC.AddMethod(cls, "windowDidChangeScreen:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnWindowDidChangeBackingPropertiesNative, "v@:@");

            ObjC.RegisterClassPair(cls);
            Volatile.Write(ref s_delegateClass, cls);
            return cls;
        }
    }

    private void UpdateViewTrackingArea(nint view)
    {
        if (view is 0)
            return;

        if (_trackingArea is not 0)
        {
            ObjC.Call(view, "removeTrackingArea:", _trackingArea);
            ObjC.Call(_trackingArea, "release");
            _trackingArea = 0;
        }

        nint trackingAreaClass = AppKit.GetClass("NSTrackingArea");
        if (trackingAreaClass is 0)
            return;

        _trackingArea = ObjC.Call(
            ObjC.Call(trackingAreaClass, "alloc"),
            "initWithRect:options:owner:userInfo:",
            new CGRect(0, 0, 0, 0),
            TrackingAreaOptions,
            view,
            0);

        if (_trackingArea is not 0)
            ObjC.Call(view, "addTrackingArea:", _trackingArea);
    }

    private LogicalPoint ConvertEventPointToView(nint nsEvent)
    {
        var windowPt = ObjC.CallCGPoint(nsEvent, "locationInWindow");
        if (_view is not 0)
        {
            // ShimakazeNSView 重写了 isFlipped = YES，转换后原点为左上角。
            var viewPt = ObjC.CallCGPoint(_view, "convertPoint:fromView:", windowPt, 0);
            return new(viewPt.X, viewPt.Y);
        }

        return new(windowPt.X, windowPt.Y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnCanBecomeKeyOrMainWindowNative(nint self, nint op) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnViewTrueNative(nint self, nint op) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnAcceptsFirstMouseNative(nint self, nint op, nint nsEvent) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnUpdateTrackingAreasNative(nint self, nint op)
    {
        if (s_nsViewSuperClass is not 0)
            ObjC.CallSuper(self, s_nsViewSuperClass, "updateTrackingAreas");

        if (Views.TryGetValue(self, out var window))
            window.UpdateViewTrackingArea(self);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnResetCursorRectsNative(nint self, nint op)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        nint cursor = window._customCursor is not 0
            ? window._customCursor
            : ResolveSystemCursor(window._cursorType);
        if (cursor is not 0)
        {
            var bounds = ObjC.CallRect(self, "bounds");
            ObjC.Call(self, "addCursorRect:cursor:", bounds, cursor);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnCursorUpdateNative(nint self, nint op, nint nsEvent)
    {
        if (Views.TryGetValue(self, out var window))
            window.ApplyCurrentCursor();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnWindowShouldCloseNative(nint self, nint op, nint sender)
    {
        if (!Delegates.TryGetValue(self, out var window))
            return 1;

        // 返回 YES (1) 让 AppKit 执行标准的关闭流程并触发 windowWillClose: 进行清理。
        return window.RequestClose() ? (byte)1 : (byte)0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowWillCloseNative(nint self, nint op, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)
            && window._handle is not 0)
        {
            window.DestroyNativeWindow(raiseClosed: true);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowDidMoveNative(nint self, nint op, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)
            && window._handle is not 0)
        {
            window.OnLocationChanged(new(window.Location));
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowDidResizeNative(nint self, nint op, nint notification)
    {
        if (!Delegates.TryGetValue(self, out var window)
            || window._handle is 0)
        {
            return;
        }

        window.OnSizeChanged(new(window.Size));
        window.UpdateWindowStateIfChanged();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowStateNotificationNative(nint self, nint op, nint notification)
    {
        if (Delegates.TryGetValue(self, out var window)
            && window._handle is not 0)
        {
            window.UpdateWindowStateIfChanged();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowDidBecomeKeyNative(nint self, nint op, nint notification)
    {
        if (!Delegates.TryGetValue(self, out var window)
            || window._handle is 0)
        {
            return;
        }

        if (window._view is not 0)
            ObjC.Call(window._handle, "makeFirstResponder:", window._view);

        window.OnGotFocus(EventArgs.Empty);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowDidResignKeyNative(nint self, nint op, nint notification)
    {
        if (!Delegates.TryGetValue(self, out var window)
            || window._handle is 0)
        {
            return;
        }

        window._lastModifierFlags = 0;
        if (window._hasMarkedText)
        {
            window._hasMarkedText = false;
            window._markedText = string.Empty;
            window.OnImeCompositionEnd();
        }

        window.OnLostFocus(EventArgs.Empty);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnWindowDidChangeBackingPropertiesNative(nint self, nint op, nint notification)
    {
        if (!Delegates.TryGetValue(self, out var window)
            || window._handle is 0)
        {
            return;
        }

        float currentScale = window.ScaleFactor;
        if (Math.Abs(currentScale - window._lastScaleFactor) > 0.001f)
        {
            window._lastScaleFactor = currentScale;
            window.OnDpiChanged(new(currentScale, window.ClientPixelSize));
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyDownNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        using AutoReleasePool pool = new();
        var key = CocoaInput.MapKey(ObjC.CallUShort(nsEvent, "keyCode"));
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        bool isRepeat = ObjC.CallBool(nsEvent, "isARepeat");
        window.OnKeyDown(new(key, mods, isRepeat));

        if (window._isImeEnabled)
        {
            nint inputContext = ObjC.Call(self, "inputContext");
            if (inputContext is not 0)
                _ = ObjC.CallBool(inputContext, "handleEvent:", nsEvent);
        }
        else if ((mods & (KeyModifiers.Control | KeyModifiers.Super)) is 0)
        {
            // 禁用 IME 时直接提取可打印字符触发 TextInput。
            nint nsChars = ObjC.Call(nsEvent, "characters");
            string? chars = NSStringMarshaller.ConvertToManaged(nsChars);
            if (chars is { Length: > 0 }
                && !char.IsControl(chars[0])
                && chars[0] < 0xF700)
            {
                window.OnTextInput(new(chars));
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyUpNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        var key = CocoaInput.MapKey(ObjC.CallUShort(nsEvent, "keyCode"));
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnKeyUp(new(key, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnFlagsChangedNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        ushort keyCode = ObjC.CallUShort(nsEvent, "keyCode");
        nuint flags = ObjC.CallNUInt(nsEvent, "modifierFlags");
        var key = CocoaInput.MapKey(keyCode);
        var mods = CocoaInput.MapModifiers(flags);

        nuint bit = CocoaInput.GetModifierBitForKey(key);
        bool isDown;
        if (bit is not 0
            && (flags & 0xFFFFu) is not 0)
        {
            isDown = (flags & bit) is not 0;
        }
        else
        {
            nuint mask = 0;
            if (key is Key.LeftShift or Key.RightShift)
                mask = 1u << 17;
            else if (key is Key.LeftControl or Key.RightControl)
                mask = 1u << 18;
            else if (key is Key.LeftAlt or Key.RightAlt)
                mask = 1u << 19;
            else if (key is Key.LeftSuper or Key.RightSuper)
                mask = 1u << 20;
            else if (key is Key.CapsLock)
                mask = 1u << 16;

            isDown = mask is not 0
                && (flags & mask) > (window._lastModifierFlags & mask);
        }

        window._lastModifierFlags = flags;
        if (key is Key.None)
            return;

        if (isDown)
            window.OnKeyDown(new(key, mods, isRepeat: false));
        else
            window.OnKeyUp(new(key, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDoCommandBySelectorNative(nint self, nint op, nint selector)
    {
        // 拦截未处理的编辑命令（如回车、Esc、功能键），避免 macOS 发出系统错误提示音（NSBeep）。
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseDownNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        if (window._handle is not 0)
            ObjC.Call(window._handle, "makeFirstResponder:", self);

        var btn = CocoaInput.MapMouseButton(ObjC.Call(nsEvent, "buttonNumber"));
        var pos = window.ConvertEventPointToView(nsEvent);
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseDown(new(btn, pos, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseUpNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        var btn = CocoaInput.MapMouseButton(ObjC.Call(nsEvent, "buttonNumber"));
        var pos = window.ConvertEventPointToView(nsEvent);
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseUp(new(btn, pos, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseMoveNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        var pos = window.ConvertEventPointToView(nsEvent);
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        float dx = 0;
        float dy = 0;
        if (window._inputMode is InputMode.Raw)
        {
            dx = (float)ObjC.CallDouble(nsEvent, "deltaX");
            dy = (float)ObjC.CallDouble(nsEvent, "deltaY");
        }

        window.OnMouseMove(new(pos, mods, dx, dy));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseEnteredNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        window.ApplyCurrentCursor();
        window.OnMouseEnter(EventArgs.Empty);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseExitedNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        window.EnsureCursorVisible(true);
        window.OnMouseLeave(EventArgs.Empty);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnScrollWheelNative(nint self, nint op, nint nsEvent)
    {
        if (!Views.TryGetValue(self, out var window))
            return;

        var pos = window.ConvertEventPointToView(nsEvent);
        bool precise = ObjC.CallBool(nsEvent, "hasPreciseScrollingDeltas");
        double rawDx = ObjC.CallDouble(nsEvent, "scrollingDeltaX");
        double rawDy = ObjC.CallDouble(nsEvent, "scrollingDeltaY");
        float dx = precise ? (float)(rawDx * 0.1) : (float)rawDx;
        float dy = precise ? (float)(rawDy * 0.1) : (float)rawDy;
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseWheel(new(pos, dx, dy, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nuint OnDraggingEnteredNative(nint self, nint op, nint sender)
        => Views.ContainsKey(self) ? (nuint)1 : 0; // NSDragOperationCopy

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnPrepareForDragOperationNative(nint self, nint op, nint sender)
        => Views.ContainsKey(self) ? (byte)1 : (byte)0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnPerformDragOperationNative(nint self, nint op, nint sender)
    {
        if (!Views.TryGetValue(self, out var window))
            return 0;

        using AutoReleasePool pool = new();
        nint pasteboard = ObjC.Call(sender, "draggingPasteboard");
        if (pasteboard is 0)
            return 0;

        List<string> files = [];

        // 优先通过现代 NSURL class 读取拖入的文件 URL。
        nint nsUrlClass = ObjC.GetClass("NSURL");
        nint classes = ObjC.Call(ObjC.GetClass("NSArray"), "arrayWithObject:", nsUrlClass);
        nint urls = ObjC.Call(pasteboard, "readObjectsForClasses:options:", classes, 0);
        if (urls is not 0)
        {
            nint urlCount = ObjC.Call(urls, "count");
            for (int i = 0; i < (int)urlCount; i++)
            {
                nint url = ObjC.Call(urls, "objectAtIndex:", (nuint)i);
                if (url is 0
                    || !ObjC.CallBool(url, "isFileURL"))
                {
                    continue;
                }

                nint nsPath = ObjC.Call(url, "path");
                string? path = NSStringMarshaller.ConvertToManaged(nsPath);
                if (!string.IsNullOrEmpty(path))
                    files.Add(path);
            }
        }

        // 回退支持旧版 NSFilenamesPboardType。
        if (files.Count is 0)
        {
            nint nsType = NSStringMarshaller.ConvertToUnmanaged("NSFilenamesPboardType");
            nint filesArray = ObjC.Call(pasteboard, "propertyListForType:", nsType);
            if (filesArray is not 0)
            {
                nint count = ObjC.Call(filesArray, "count");
                for (int i = 0; i < (int)count; i++)
                {
                    nint nsPath = ObjC.Call(filesArray, "objectAtIndex:", (nuint)i);
                    string? path = NSStringMarshaller.ConvertToManaged(nsPath);
                    if (!string.IsNullOrEmpty(path))
                        files.Add(path);
                }
            }
        }

        if (files.Count is 0)
            return 0;

        var dragWinPt = ObjC.CallCGPoint(sender, "draggingLocation");
        var viewPt = ObjC.CallCGPoint(self, "convertPoint:fromView:", dragWinPt, 0);
        window.OnFileDrop(new(files, new(viewPt.X, viewPt.Y)));
        return 1;
    }

    private static string ExtractNSString(nint str)
    {
        if (str is 0)
            return string.Empty;

        nint stringSel = ObjC.RegisterSelector("string");
        nint nsString = ObjC.CallBool(str, "respondsToSelector:", stringSel)
            ? ObjC.Call(str, "string")
            : str;

        return NSStringMarshaller.ConvertToManaged(nsString) ?? string.Empty;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSetMarkedTextNative(nint self, nint op, nint str, NSRange selectedRange, NSRange replacementRange)
    {
        if (!Views.TryGetValue(self, out var window)
            || !window._isImeEnabled)
        {
            return;
        }

        using AutoReleasePool pool = new();
        string text = ExtractNSString(str);
        if (text.Length is 0)
        {
            if (window._hasMarkedText)
            {
                window._hasMarkedText = false;
                window._markedText = string.Empty;
                window.OnImeCompositionEnd();
            }

            return;
        }

        if (!window._hasMarkedText)
        {
            window._hasMarkedText = true;
            window.OnImeCompositionStart();
        }

        window._markedText = text;
        window.OnImeCompositionUpdate(new(text, (int)selectedRange.Location));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnUnmarkTextNative(nint self, nint op)
    {
        if (!Views.TryGetValue(self, out var window)
            || !window._hasMarkedText)
        {
            return;
        }

        window._hasMarkedText = false;
        window._markedText = string.Empty;
        window.OnImeCompositionEnd();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnInsertTextNative(nint self, nint op, nint str, NSRange replacementRange)
    {
        if (!Views.TryGetValue(self, out var window)
            || !window._isImeEnabled)
        {
            return;
        }

        using AutoReleasePool pool = new();
        if (window._hasMarkedText)
        {
            window._hasMarkedText = false;
            window._markedText = string.Empty;
            window.OnImeCompositionEnd();
        }

        string text = ExtractNSString(str);
        if (text is { Length: > 0 }
            && !char.IsControl(text[0]))
        {
            window.OnTextInput(new(text));
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte OnHasMarkedTextNative(nint self, nint op)
        => Views.TryGetValue(self, out var window)
            && window._hasMarkedText
            ? (byte)1
            : (byte)0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NSRange OnMarkedRangeNative(nint self, nint op)
        => Views.TryGetValue(self, out var window)
            && window._hasMarkedText
            ? new(0, (nuint)window._markedText.Length)
            : new(nuint.MaxValue, 0);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NSRange OnSelectedRangeNative(nint self, nint op)
        => new(0, 0);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nint OnAttributedSubstringNative(nint self, nint op, NSRange proposedRange, NSRange* actualRange)
    {
        if (actualRange is not null)
            *actualRange = new(nuint.MaxValue, 0);
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nuint OnCharacterIndexForPointNative(nint self, nint op, CGPoint point)
        => nuint.MaxValue;

    private static CGRect ComputeImeScreenRect(nint viewSelf, NSRange range, NSRange* actualRange)
    {
        if (actualRange is not null)
            *actualRange = range;

        if (!Views.TryGetValue(viewSelf, out var window)
            || window._handle is 0)
        {
            return default;
        }

        // _imePosition 是以视图左上角为原点的逻辑坐标，先转为窗口坐标再转为屏幕坐标供输入法候选框定位。
        CGRect viewRect = new(window._imePosition.X, window._imePosition.Y, 1, 20);
        var windowRect = ObjC.CallRect(viewSelf, "convertRect:toView:", viewRect, 0);
        return ObjC.CallRect(window._handle, "convertRectToScreen:", windowRect);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static CGRect OnFirstRectForCharacterRangeNative(nint self, nint op, NSRange range, NSRange* actualRange)
        => ComputeImeScreenRect(self, range, actualRange);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnFirstRectForCharacterRangeStretNative(CGRect* retPtr, nint self, nint op, NSRange range, NSRange* actualRange)
    {
        if (retPtr is not null)
            *retPtr = ComputeImeScreenRect(self, range, actualRange);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nint OnValidAttributesForMarkedTextNative(nint self, nint op)
        => ObjC.Call(ObjC.GetClass("NSArray"), "array");
}