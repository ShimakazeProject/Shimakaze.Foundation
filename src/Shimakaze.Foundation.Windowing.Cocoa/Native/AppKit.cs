using System.Runtime.InteropServices;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

internal static partial class AppKit
{
    private const string AppKitFramework = "/System/Library/Frameworks/AppKit.framework/AppKit";
    private const string CoreGraphicsFramework = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreVideoFramework = "/System/Library/Frameworks/CoreVideo.framework/CoreVideo";
    private const string QuartzCoreFramework = "/System/Library/Frameworks/QuartzCore.framework/QuartzCore";

    private static readonly Lock InitLock = new();
    private static bool s_initialized;

    /// <summary>
    /// 确保 AppKit 与 QuartzCore 框架已加载到进程中，使所有 AppKit 与 Core Animation Objective-C 类对运行时可见。
    /// </summary>
    public static void EnsureLoaded()
    {
        if (Volatile.Read(ref s_initialized))
            return;

        using (InitLock.EnterScope())
        {
            if (s_initialized)
                return;

            _ = NSApplicationLoad();
            _ = NativeLibrary.TryLoad(QuartzCoreFramework, out _);
            Volatile.Write(ref s_initialized, true);
        }
    }

    public static nint GetClass(string name)
    {
        EnsureLoaded();
        return ObjC.GetClass(name);
    }

    public static nint Call(string className, string sel)
    {
        EnsureLoaded();
        return ObjC.Call(ObjC.GetClass(className), sel);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct CVTime
    {
        public readonly long TimeValue;
        public readonly int TimeScale;
        public readonly int Flags;
    }

    [LibraryImport(AppKitFramework)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static partial bool NSApplicationLoad();

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial nint CGDisplayCopyDisplayMode(uint display);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial double CGDisplayModeGetRefreshRate(nint mode);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial void CGDisplayModeRelease(nint mode);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial int CGAssociateMouseAndMouseCursorPosition(int connected);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial nint CGColorSpaceCreateDeviceRGB();

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial void CGColorSpaceRelease(nint space);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial nint CGBitmapContextCreate(
        nint data,
        nuint width,
        nuint height,
        nuint bitsPerComponent,
        nuint bytesPerRow,
        nint space,
        uint bitmapInfo);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial nint CGBitmapContextCreateImage(nint context);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial void CGContextRelease(nint context);

    [LibraryImport(CoreGraphicsFramework)]
    internal static partial void CGImageRelease(nint image);

    [LibraryImport(CoreVideoFramework)]
    internal static partial int CVDisplayLinkCreateWithCGDisplay(uint displayId, out nint displayLinkOut);

    [LibraryImport(CoreVideoFramework)]
    internal static partial CVTime CVDisplayLinkGetNominalOutputVideoRefreshPeriod(nint displayLink);

    [LibraryImport(CoreVideoFramework)]
    internal static partial void CVDisplayLinkRelease(nint displayLink);
}