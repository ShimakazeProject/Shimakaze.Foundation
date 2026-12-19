using System;
using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

[StructLayout(LayoutKind.Sequential)]
internal readonly struct CGPoint(double x, double y)
{
    public readonly double X = x;
    public readonly double Y = y;
}

[StructLayout(LayoutKind.Sequential)]
internal readonly struct CGSize(double width, double height)
{
    public readonly double Width = width;
    public readonly double Height = height;
}

[StructLayout(LayoutKind.Sequential)]
internal readonly struct CGRect(double x, double y, double width, double height)
{
    public readonly CGPoint Origin = new(x, y);
    public readonly CGSize Size = new(width, height);
}

[StructLayout(LayoutKind.Sequential)]
internal readonly struct NSRange(nuint location, nuint length)
{
    public readonly nuint Location = location;
    public readonly nuint Length = length;
}

[Flags]
internal enum NSWindowStyleMask : ulong
{
    Borderless = 0,
    Titled = 1 << 0,
    Closable = 1 << 1,
    Miniaturizable = 1 << 2,
    Resizable = 1 << 3,
    FullScreen = 1 << 14,
}

/// <summary>
/// 表示 Objective-C 自动释放池作用域。
/// </summary>
internal readonly ref struct AutoReleasePool
{
    private readonly nint _pool;

    public AutoReleasePool()
    {
        _pool = ObjC.AutoreleasePoolPush();
    }

    public void Dispose()
    {
        if (_pool is not 0)
            ObjC.AutoreleasePoolPop(_pool);
    }
}