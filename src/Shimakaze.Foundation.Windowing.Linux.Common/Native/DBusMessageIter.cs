using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Linux.Common.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct DBusMessageIter
{
    public nint Dummy1;
    public nint Dummy2;
    public uint Dummy3;
    public int Dummy4;
    public int Dummy5;
    public int Dummy6;
    public int Dummy7;
    public int Dummy8;
    public int Dummy9;
    public int Dummy10;
    public int Dummy11;
    public int Pad1;
    public nint Pad2;
    public nint Pad3;
}