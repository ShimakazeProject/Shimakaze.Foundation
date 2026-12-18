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

[Flags]
internal enum NSWindowStyleMask : ulong
{
    Borderless = 0,
    Titled = 1 << 0,
    Closable = 1 << 1,
    Miniaturizable = 1 << 2,
    Resizable = 1 << 3,
}
