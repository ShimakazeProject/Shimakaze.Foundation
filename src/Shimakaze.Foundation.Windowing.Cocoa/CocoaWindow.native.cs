using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

public sealed unsafe partial class CocoaWindow
{
    private const nuint NSBackingStoreBuffered = 2;
    private static readonly Lock ClassLock = new();
    private static readonly ConcurrentDictionary<nint, CocoaWindow> Windows = new();
    private static nint s_windowClass;

    private static nint EnsureWindowClass()
    {
        if (s_windowClass is not 0)
            return s_windowClass;

        lock (ClassLock)
        {
            if (s_windowClass is not 0)
                return s_windowClass;

            nint baseClass = AppKit.GetClass("NSWindow");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeNSWindow");
            ObjC.AddMethod(cls, "keyDown:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnKeyDownNative, "v@:@");
            ObjC.AddMethod(cls, "keyUp:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnKeyUpNative, "v@:@");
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
            ObjC.AddMethod(cls, "scrollWheel:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnScrollWheelNative, "v@:@");
            ObjC.AddMethod(cls, "draggingEntered:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, nuint>)&OnDraggingEnteredNative, "Q@:@");
            ObjC.AddMethod(cls, "performDragOperation:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, bool>)&OnPerformDragOperationNative, "B@:@");
            ObjC.AddMethod(cls, "setMarkedText:selectedRange:replacementRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, NSRange, NSRange, void>)&OnSetMarkedTextNative, "v@:@{_NSRange=QQ}{_NSRange=QQ}");
            ObjC.AddMethod(cls, "unmarkText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnUnmarkTextNative, "v@:");
            ObjC.AddMethod(cls, "insertText:replacementRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, NSRange, void>)&OnInsertTextNative, "v@:@{_NSRange=QQ}");
            ObjC.AddMethod(cls, "hasMarkedText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, bool>)&OnHasMarkedTextNative, "B@:");
            ObjC.AddMethod(cls, "markedRange", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange>)&OnMarkedRangeNative, "{_NSRange=QQ}@:");
            ObjC.AddMethod(cls, "selectedRange", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange>)&OnSelectedRangeNative, "{_NSRange=QQ}@:");
            ObjC.AddMethod(cls, "firstRectForCharacterRange:actualRange:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, NSRange, nint, CGRect>)&OnFirstRectForCharacterRangeNative, "{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^v");
            ObjC.AddMethod(cls, "validAttributesForMarkedText", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint>)&OnValidAttributesForMarkedTextNative, "@@:");
            ObjC.RegisterClassPair(cls);
            s_windowClass = cls;
            return cls;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyDownNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var key = CocoaInput.MapKey(ObjC.CallUShort(nsEvent, "keyCode"));
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        bool isRepeat = ObjC.CallBool(nsEvent, "isARepeat");
        window.OnKeyDown(new(key, mods, isRepeat));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyUpNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var key = CocoaInput.MapKey(ObjC.CallUShort(nsEvent, "keyCode"));
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnKeyUp(new(key, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseDownNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var btn = CocoaInput.MapMouseButton(ObjC.Call(nsEvent, "buttonNumber"));
        var pt = ObjC.CallCGPoint(nsEvent, "locationInWindow");
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseDown(new(btn, new((int)pt.X, (int)pt.Y), mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseUpNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var btn = CocoaInput.MapMouseButton(ObjC.Call(nsEvent, "buttonNumber"));
        var pt = ObjC.CallCGPoint(nsEvent, "locationInWindow");
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseUp(new(btn, new((int)pt.X, (int)pt.Y), mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnMouseMoveNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var pt = ObjC.CallCGPoint(nsEvent, "locationInWindow");
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseMove(new(new((int)pt.X, (int)pt.Y), mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnScrollWheelNative(nint self, nint op, nint nsEvent)
    {
        if (!Windows.TryGetValue(self, out var window))
            return;

        var pt = ObjC.CallCGPoint(nsEvent, "locationInWindow");
        float dx = (float)ObjC.CallDouble(nsEvent, "scrollingDeltaX");
        float dy = (float)ObjC.CallDouble(nsEvent, "scrollingDeltaY");
        var mods = CocoaInput.MapModifiers(ObjC.CallNUInt(nsEvent, "modifierFlags"));
        window.OnMouseWheel(new(new((int)pt.X, (int)pt.Y), dx, dy, mods));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nuint OnDraggingEnteredNative(nint self, nint op, nint sender)
        => Windows.ContainsKey(self) ? (nuint)1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static bool OnPerformDragOperationNative(nint self, nint op, nint sender)
    {
        if (!Windows.TryGetValue(self, out var window))
            return false;

        nint pasteboard = ObjC.Call(sender, "draggingPasteboard");
        if (pasteboard is 0)
            return false;

        nint nsType = NSStringMarshaller.ConvertToUnmanaged("NSFilenamesPboardType");
        nint filesArray = ObjC.Call(pasteboard, "propertyListForType:", nsType);
        if (filesArray is 0)
            return false;

        nint count = ObjC.Call(filesArray, "count");
        List<string> files = [with((int)count)];
        for (int i = 0; i < (int)count; i++)
        {
            nint nsPath = ObjC.Call(filesArray, "objectAtIndex:", (nuint)i);
            string? path = NSStringMarshaller.ConvertToManaged(nsPath);
            if (path is not null)
                files.Add(path);
        }

        var pt = ObjC.CallCGPoint(sender, "draggingLocation");
        Point location = new((int)pt.X, (int)pt.Y);
        window.OnFileDrop(new(files, location));
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NSRange(nuint location, nuint length)
    {
        public readonly nuint Location = location;
        public readonly nuint Length = length;
    }

    private static string ExtractNSString(nint str)
    {
        if (str is 0)
            return string.Empty;

        nint stringSel = ObjC.RegisterSelector("string");
        nint nsString = ObjC.Call(str, "respondsToSelector:", stringSel) is not 0
            ? ObjC.Call(str, "string")
            : str;

        return NSStringMarshaller.ConvertToManaged(nsString) ?? string.Empty;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSetMarkedTextNative(nint self, nint op, nint str, NSRange selectedRange, NSRange replacementRange)
    {
        if (!Windows.TryGetValue(self, out var window)
            || !window._isImeEnabled)
        {
            return;
        }

        string text = ExtractNSString(str);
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
        if (!Windows.TryGetValue(self, out var window)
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
        if (!Windows.TryGetValue(self, out var window)
            || !window._isImeEnabled)
        {
            return;
        }

        if (window._hasMarkedText)
        {
            window._hasMarkedText = false;
            window._markedText = string.Empty;
            window.OnImeCompositionEnd();
        }

        string text = ExtractNSString(str);
        if (text.Length > 0)
            window.OnTextInput(new(text));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static bool OnHasMarkedTextNative(nint self, nint op)
        => Windows.TryGetValue(self, out var window) && window._hasMarkedText;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NSRange OnMarkedRangeNative(nint self, nint op)
        => Windows.TryGetValue(self, out var window) && window._hasMarkedText
            ? new(0, (nuint)window._markedText.Length)
            : new(nuint.MaxValue, 0);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static NSRange OnSelectedRangeNative(nint self, nint op)
        => new(nuint.MaxValue, 0);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static CGRect OnFirstRectForCharacterRangeNative(nint self, nint op, NSRange range, nint actualRange)
        => Windows.TryGetValue(self, out var window)
            ? new(window._imePosition.X, window._imePosition.Y, 0, 0)
            : default;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nint OnValidAttributesForMarkedTextNative(nint self, nint op)
        => ObjC.Call(ObjC.GetClass("NSArray"), "array");
}