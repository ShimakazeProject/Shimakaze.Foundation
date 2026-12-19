using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct WlMessage
{
    public byte* Name;
    public byte* Signature;
    public WlInterface** Types;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct WlInterface
{
    public byte* Name;
    public int Version;
    public int MethodCount;
    public WlMessage* Methods;
    public int EventCount;
    public WlMessage* Events;
}

[StructLayout(LayoutKind.Sequential)]
internal struct WlArray
{
    public nuint Size;
    public nuint Alloc;
    public nint Data;
}
