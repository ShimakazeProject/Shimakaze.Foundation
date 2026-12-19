using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

internal static unsafe partial class ObjC
{
    private const string ObjCLib = "/usr/lib/libobjc.A.dylib";

    [StructLayout(LayoutKind.Sequential)]
    internal struct ObjCSuper
    {
        public nint Receiver;
        public nint SuperClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BlockDescriptor
    {
        public nuint Reserved;
        public nuint Size;
        public nint CopyHelper;
        public nint DisposeHelper;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct StackBlock
    {
        public nint Isa;
        public int Flags;
        public int Reserved;
        public nint Invoke;
        public BlockDescriptor* Descriptor;
        public nint Context;
    }

    public static nint ConcreteStackBlockIsa
    {
        get
        {
            if (field is not 0)
                return field;

            if (NativeLibrary.TryLoad("/usr/lib/libSystem.B.dylib", out nint lib)
                && NativeLibrary.TryGetExport(lib, "_NSConcreteStackBlock", out nint symbol))
            {
                field = symbol;
            }

            return field;
        }
    }

    public static nint AutoreleasePoolPush()
        => objc_autoreleasePoolPush();

    public static void AutoreleasePoolPop(nint pool)
        => objc_autoreleasePoolPop(pool);

    public static nint AllocateClassPair(nint superclass, string name)
        => objc_allocateClassPair(superclass, name, 0);

    public static void RegisterClassPair(nint cls)
        => objc_registerClassPair(cls);

    public static bool AddMethod(nint cls, string sel, nint imp, string types)
        => class_addMethod(cls, sel_registerName(sel), imp, types);

    public static bool AddProtocol(nint cls, string protocolName)
    {
        nint protocol = objc_getProtocol(protocolName);
        return protocol is not 0
            && class_addProtocol(cls, protocol);
    }

    public static nint GetClass(string name)
        => objc_getClass(name);

    public static nint RegisterSelector(string name)
        => sel_registerName(name);

    public static ushort CallUShort(nint self, string sel)
        => objc_msgSend_ushort(self, sel_registerName(sel));

    public static uint CallUInt(nint self, string sel)
        => objc_msgSend_uint(self, sel_registerName(sel));

    public static nuint CallNUInt(nint self, string sel)
        => objc_msgSend_nuint(self, sel_registerName(sel));

    public static bool CallBool(nint self, string sel)
        => objc_msgSend_bool(self, sel_registerName(sel));

    public static bool CallBool(nint self, string sel, nint a)
        => objc_msgSend_bool(self, sel_registerName(sel), a);

    public static double CallDouble(nint self, string sel)
    {
        nint op = sel_registerName(sel);
        return RuntimeInformation.ProcessArchitecture is Architecture.X64
            ? objc_msgSend_fpret(self, op)
            : objc_msgSend_double(self, op);
    }

    public static CGRect CallRect(nint self, string sel)
    {
        nint op = sel_registerName(sel);
        if (RuntimeInformation.ProcessArchitecture is Architecture.X64)
        {
            objc_msgSend_stret(out var rect, self, op);
            return rect;
        }

        return objc_msgSend_rect(self, op);
    }

    public static CGRect CallRect(nint self, string sel, CGRect arg)
    {
        nint op = sel_registerName(sel);
        if (RuntimeInformation.ProcessArchitecture is Architecture.X64)
        {
            objc_msgSend_stret(out var rect, self, op, arg);
            return rect;
        }

        return objc_msgSend_rect(self, op, arg);
    }

    public static CGRect CallRect(nint self, string sel, CGRect arg, nint view)
    {
        nint op = sel_registerName(sel);
        if (RuntimeInformation.ProcessArchitecture is Architecture.X64)
        {
            objc_msgSend_stret(out var rect, self, op, arg, view);
            return rect;
        }

        return objc_msgSend_rect(self, op, arg, view);
    }

    public static CGRect CallRect(nint self, string sel, CGRect arg, nuint styleMask)
    {
        nint op = sel_registerName(sel);
        if (RuntimeInformation.ProcessArchitecture is Architecture.X64)
        {
            objc_msgSend_stret(out var rect, self, op, arg, styleMask);
            return rect;
        }

        return objc_msgSend_rect(self, op, arg, styleMask);
    }

    public static CGPoint CallCGPoint(nint self, string sel)
        => objc_msgSend_cgpoint(self, sel_registerName(sel));

    public static CGPoint CallCGPoint(nint self, string sel, CGPoint pt, nint fromView)
        => objc_msgSend_cgpoint(self, sel_registerName(sel), pt, fromView);

    public static nint Call(nint self, string sel)
        => objc_msgSend(self, sel_registerName(sel));

    public static nint Call(nint self, string sel, nint a)
        => objc_msgSend(self, sel_registerName(sel), a);

    public static nint Call(nint self, string sel, nint a, nint b)
        => objc_msgSend(self, sel_registerName(sel), a, b);

    public static nint Call(nint self, string sel, nuint a, nint b)
        => objc_msgSend(self, sel_registerName(sel), a, b);

    public static nint Call(nint self, string sel, nint a, nint b, nint c)
        => objc_msgSend(self, sel_registerName(sel), a, b, c);

    public static nint Call(nint self, string sel, nint a, nint b, nint c, nint d)
        => objc_msgSend(self, sel_registerName(sel), a, b, c, d);

    public static nint Call(nint self, string sel, double interval, nint target, nint selector, nint userInfo, bool repeats)
        => objc_msgSend_timer(self, sel_registerName(sel), interval, target, selector, userInfo, repeats);

    public static nint Call(nint self, string sel, nuint a)
        => objc_msgSend(self, sel_registerName(sel), a);

    public static nint Call(nint self, string sel, bool value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint Call(nint self, string sel, double value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint Call(nint self, string sel, CGPoint point)
        => objc_msgSend(self, sel_registerName(sel), point);

    public static nint Call(nint self, string sel, CGSize size)
        => objc_msgSend(self, sel_registerName(sel), size);

    public static nint Call(nint self, string sel, CGRect rect)
        => objc_msgSend(self, sel_registerName(sel), rect);

    public static nint Call(nint self, string sel, CGRect rect, bool display)
        => objc_msgSend(self, sel_registerName(sel), rect, display);

    public static nint Call(nint self, string sel, CGRect rect, nint a)
        => objc_msgSend(self, sel_registerName(sel), rect, a);

    public static nint Call(nint self, string sel, nint a, CGPoint point)
        => objc_msgSend(self, sel_registerName(sel), a, point);

    public static nint Call(nint self, string sel, CGRect rect, nuint options, nint owner, nint userInfo)
        => objc_msgSend(self, sel_registerName(sel), rect, options, owner, userInfo);

    public static nint Call(nint self, string sel, CGRect rect, nuint styleMask, nuint backing, bool defer)
        => objc_msgSend(self, sel_registerName(sel), rect, styleMask, backing, defer);

    public static void CallSuper(nint receiver, nint superClass, string sel)
    {
        ObjCSuper sup = new()
        {
            Receiver = receiver,
            SuperClass = superClass,
        };
        objc_msgSendSuper(ref sup, sel_registerName(sel));
    }

    public static void CallSuper(nint receiver, nint superClass, string sel, nint arg)
    {
        ObjCSuper sup = new()
        {
            Receiver = receiver,
            SuperClass = superClass,
        };
        objc_msgSendSuper(ref sup, sel_registerName(sel), arg);
    }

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

    public static nint CallOtherEvent(
        nint self,
        string sel,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        short subtype,
        nint data1,
        nint data2)
        => objc_msgSend_otherEvent(
            self,
            sel_registerName(sel),
            type,
            location,
            flags,
            timestamp,
            windowNumber,
            context,
            subtype,
            data1,
            data2);

    public static void CallPostEvent(nint self, string sel, nint nsEvent, bool atStart)
        => objc_msgSend_postEvent(self, sel_registerName(sel), nsEvent, atStart);

    public static string CallString(nint self, string sel)
        => objc_msgSend_string(self, sel_registerName(sel));

    public static void Call(nint self, string sel, string value)
        => objc_msgSend(self, sel_registerName(sel), value);

    public static nint CallNextEvent(nint self, string sel, ulong mask, nint untilDate, nint mode, bool dequeue)
        => objc_msgSend_nextEvent(self, sel_registerName(sel), mask, untilDate, mode, dequeue);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_autoreleasePoolPush();

    [LibraryImport(ObjCLib)]
    private static partial void objc_autoreleasePoolPop(nint pool);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_getClass(string name);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_getProtocol(string name);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint sel_registerName(string? name);

    [LibraryImport(ObjCLib)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool class_addProtocol(nint cls, nint protocol);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_allocateClassPair(nint superclass, string name, nint extraBytes);

    [LibraryImport(ObjCLib)]
    private static partial void objc_registerClassPair(nint cls);

    [LibraryImport(ObjCLib, StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool class_addMethod(nint cls, nint name, nint imp, string types);

    [LibraryImport(ObjCLib)]
    internal static partial nint objc_msgSend(nint self, nint op);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a, nint b);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, nuint a, nint b);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a, nint b, nint c);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, nint a, nint b, nint c, nint d);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend_timer(
        nint self,
        nint op,
        double interval,
        nint target,
        nint selector,
        nint userInfo,
        [MarshalAs(UnmanagedType.I1)] bool repeats);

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
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect, [MarshalAs(UnmanagedType.I1)] bool display);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect, nint a);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, nint a, CGPoint point);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect, nuint options, nint owner, nint userInfo);

    [LibraryImport(ObjCLib)]
    private static partial nint objc_msgSend(nint self, nint op, CGRect rect, nuint styleMask, nuint backing, [MarshalAs(UnmanagedType.I1)] bool defer);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSendSuper")]
    private static partial void objc_msgSendSuper(ref ObjCSuper sup, nint op);

    [LibraryImport(ObjCLib)]
    private static partial void objc_msgSendSuper(ref ObjCSuper sup, nint op, nint arg);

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

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend_otherEvent(
        nint self,
        nint op,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        short subtype,
        nint data1,
        nint data2);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial void objc_msgSend_postEvent(
        nint self,
        nint op,
        nint nsEvent,
        [MarshalAs(UnmanagedType.I1)] bool atStart);

    [LibraryImport(ObjCLib)]
    private static partial void objc_msgSend(nint self, nint op, [MarshalUsing(typeof(NSStringMarshaller))] string value);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    [return: MarshalUsing(typeof(NSStringMarshaller))]
    private static partial string objc_msgSend_string(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial ushort objc_msgSend_ushort(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial uint objc_msgSend_uint(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nuint objc_msgSend_nuint(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool objc_msgSend_bool(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    private static partial bool objc_msgSend_bool(nint self, nint op, nint a);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial double objc_msgSend_double(nint self, nint op);

    [LibraryImport(ObjCLib)]
    private static partial double objc_msgSend_fpret(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGRect objc_msgSend_rect(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGRect objc_msgSend_rect(nint self, nint op, CGRect arg);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGRect objc_msgSend_rect(nint self, nint op, CGRect arg, nint view);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGRect objc_msgSend_rect(nint self, nint op, CGRect arg, nuint styleMask);

    [LibraryImport(ObjCLib)]
    private static partial void objc_msgSend_stret(out CGRect result, nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend_stret")]
    private static partial void objc_msgSend_stret(out CGRect result, nint self, nint op, CGRect arg);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend_stret")]
    private static partial void objc_msgSend_stret(out CGRect result, nint self, nint op, CGRect arg, nint view);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend_stret")]
    private static partial void objc_msgSend_stret(out CGRect result, nint self, nint op, CGRect arg, nuint styleMask);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGPoint objc_msgSend_cgpoint(nint self, nint op);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial CGPoint objc_msgSend_cgpoint(nint self, nint op, CGPoint pt, nint fromView);

    [LibraryImport(ObjCLib, EntryPoint = "objc_msgSend")]
    private static partial nint objc_msgSend_nextEvent(nint self, nint op, ulong mask, nint untilDate, nint mode, [MarshalAs(UnmanagedType.I1)] bool dequeue);
}