using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.X.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct XWindowAttributes
{
    public int X, Y;
    public int Width, Height;
    public int BorderWidth;
    public int Depth;
    public nint Visual;
    public nuint Root;
    public int Class;
    public int BitGravity;
    public int WinGravity;
    public int BackingStore;
    public nuint BackingPlanes;
    public nuint BackingPixel;
    public int SaveUnder;
    public nint Colormap;
    public int MapInstalled;
    public int MapState;
    public long AllEventMasks;
    public long YourEventMask;
    public long DoNotPropagateMask;
    public int OverrideRedirect;
    public nint Screen;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct XRRMonitorInfo
{
    public nuint Name;
    public int Primary;
    public int Automatic;
    public int NOutput;
    public int X;
    public int Y;
    public int Width;
    public int Height;
    public int MWidth;
    public int MHeight;
    public nuint* Outputs;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XSizeHints
{
    public long Flags;
    public int X, Y;
    public int Width, Height;
    public int MinWidth, MinHeight;
    public int MaxWidth, MaxHeight;
    public int WidthInc, HeightInc;
    public int MinAspectX, MinAspectY;
    public int MaxAspectX, MaxAspectY;
    public int BaseWidth, BaseHeight;
    public int WinGravity;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MotifWmHints
{
    public nuint Flags;
    public nuint Functions;
    public nuint Decorations;
    public nint InputMode;
    public nuint Status;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct XcursorImage
{
    public uint Version;
    public uint Size;
    public uint Width;
    public uint Height;
    public uint Xhot;
    public uint Yhot;
    public uint Delay;
    public uint* Pixels;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XPoint
{
    public short X;
    public short Y;
}