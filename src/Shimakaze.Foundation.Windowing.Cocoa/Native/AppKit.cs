using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

internal static partial class AppKit
{
    private const string AppKitFramework = "/System/Library/Frameworks/AppKit.framework/AppKit";

    public static nint GetClass(string name)
        => objc_getClass(name);

    public static nint Call(string className, string sel)
        => ObjC.objc_msgSend(objc_getClass(className), ObjC.sel_registerName(sel));

    [LibraryImport(AppKitFramework, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint objc_getClass(string name);
}
