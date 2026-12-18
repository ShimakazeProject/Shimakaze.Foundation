using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

internal static partial class ObjC
{
    private const string ObjCLib = "objc";

    public static nint AllocateClassPair(nint superclass, string name)
        => objc_allocateClassPair(superclass, name, 0);

    public static void RegisterClassPair(nint cls)
        => objc_registerClassPair(cls);

    public static bool AddMethod(nint cls, string sel, nint imp, string types)
        => class_addMethod(cls, sel_registerName(sel), imp, types);

    public static ushort CallUShort(nint self, string sel)
        => objc_msgSend_ushort(self, sel_registerName(sel));

    public static nuint CallNUInt(nint self, string sel)
        => objc_msgSend_nuint(self, sel_registerName(sel));

    public static bool CallBool(nint self, string sel)
        => objc_msgSend_bool(self, sel_registerName(sel));

    public static double CallDouble(nint self, string sel)
        => objc_msgSend_double(self, sel_registerName(sel));

    public static CGRect CallRect(nint self, string sel)
        => objc_msgSend_rect(self, sel_registerName(sel));

    public static CGPoint CallCGPoint(nint self, string sel)
        => objc_msgSend_cgpoint(self, sel_registerName(sel));

    public static nint GetClass(string name)
        => objc_getClass(name);

    public static nint RegisterSelector(string name)
        => sel_registerName(name);

    public static nint Call(nint self, string sel)
        => objc_msgSend(self, sel_registerName(sel));

    public static nint Call(nint self, string sel, nint a)
        => objc_msgSend(self, sel_registerName(sel), a);

    public static nint Call(nint self, string sel, nint a, nint b)
        => objc_msgSend(self, sel_registerName(sel), a, b);

    public static nint Call(nint self, string sel, nuint a)
        => objc_msgSend(self, sel_registerName(sel), a);

    public static nint Call(nint self, string sel, bool value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint Call(nint self, string sel, double value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint Call(nint self, string sel, CGPoint point)
        => objc_msgSend(self, sel_registerName(sel), point);

    public static nint Call(nint self, string sel, nint a, CGPoint point)
        => objc_msgSend(self, sel_registerName(sel), a, point);

    public static nint CallBitmapRep(
        nint self,
        string sel,
        nint planes,
        nint width,
        nint height,
        nint bps,
        nint spp,
        bool hasAlpha,
        bool isPlanar,
        nint colorSpaceName,
        nint bytesPerRow,
        nint bitsPerPixel)
        => objc_msgSend_bitmapRep(
            self,
            sel_registerName(sel),
            planes,
            width,
            height,
            bps,
            spp,
            hasAlpha,
            isPlanar,
            colorSpaceName,
            bytesPerRow,
            bitsPerPixel);

    public static nint Call(nint self, string sel, CGSize size)
        => objc_msgSend(self, sel_registerName(sel), size);

    public static string CallString(nint self, string sel)
        => objc_msgSend_string(self, sel_registerName(sel));

    public static void Call(nint self, string sel, string value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint Call(nint self, string sel, CGRect rect, nuint styleMask, nuint backing, bool defer)
        => objc_msgSend(self, sel_registerName(sel), rect, styleMask, backing, defer);

    public static nint CallNextEvent(nint self, string sel, ulong mask, nint untilDate, nint mode, bool dequeue)
        => objc_msgSend_nextEvent(self, sel_registerName(sel), mask, untilDate, mode, dequeue);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_getClass(string name);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint sel_registerName(string? name);

    [LibraryImport(ObjCLib)]
    internal static partial nint objc_msgSend(nint self, nint op);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a, nint b);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nuint a);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, [MarshalAs(UnmanagedType.I1)] bool value);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, double value);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, CGPoint point);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, CGSize size);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, nint a, CGPoint point);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend_bitmapRep(
        nint self,
        nint op,
        nint planes,
        nint width,
        nint height,
        nint bps,
        nint spp,
        [MarshalAs(UnmanagedType.I1)] bool hasAlpha,
        [MarshalAs(UnmanagedType.I1)] bool isPlanar,
        nint colorSpaceName,
        nint bytesPerRow,
        nint bitsPerPixel);

    [LibraryImport(ObjCLib)]
    private static partial void objc_msgSend(nint self, nint op, [MarshalUsing(typeof(NSStringMarshaller))] string value);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    [return: MarshalUsing(typeof(NSStringMarshaller))]
    private static partial string objc_msgSend_string(nint self, nint op);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect, nuint styleMask, nuint backing, [MarshalAs(UnmanagedType.I1)] bool defer);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_allocateClassPair(nint superclass, string name, nint extraBytes);

    [LibraryImport(ObjCLib)]
    private static partial void objc_registerClassPair(nint cls);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool class_addMethod(nint cls, nint name, nint imp, string types);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial ushort objc_msgSend_ushort(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nuint objc_msgSend_nuint(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool objc_msgSend_bool(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial double objc_msgSend_double(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGRect objc_msgSend_rect(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGPoint objc_msgSend_cgpoint(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend_nextEvent(nint self, nint op, ulong mask, nint untilDate, nint mode, [MarshalAs(UnmanagedType.I1)] bool dequeue);
}