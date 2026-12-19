using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.X.Native;

[StructLayout(LayoutKind.Explicit, Size = 192)]
internal struct XEvent
{
    [FieldOffset(0)] public XEventType Type;
    [FieldOffset(0)] public XKeyEvent Key;
    [FieldOffset(0)] public XButtonEvent Button;
    [FieldOffset(0)] public XMotionEvent Motion;
    [FieldOffset(0)] public XConfigureEvent Configure;
    [FieldOffset(0)] public XClientMessageEvent ClientMessageEvent;
    [FieldOffset(0)] public XPropertyEvent Property;
    [FieldOffset(0)] public XSelectionRequestEvent SelectionRequest;
    [FieldOffset(0)] public XSelectionEvent Selection;
    [FieldOffset(0)] public XAnyEvent Any;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XSelectionRequestEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Owner;
    public nuint Requestor;
    public nuint Selection;
    public nuint Target;
    public nuint Property;
    public nuint Time;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XSelectionEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Requestor;
    public nuint Selection;
    public nuint Target;
    public nuint Property;
    public nuint Time;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XKeyEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
    public nuint Root;
    public nuint Subwindow;
    public nuint Time;
    public int X, Y;
    public int XRoot, YRoot;
    public uint State;
    public uint Keycode;
    public int SameScreen;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XButtonEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
    public nuint Root;
    public nuint Subwindow;
    public nuint Time;
    public int X, Y;
    public int XRoot, YRoot;
    public uint State;
    public uint Button;
    public int SameScreen;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XMotionEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
    public nuint Root;
    public nuint Subwindow;
    public nuint Time;
    public int X, Y;
    public int XRoot, YRoot;
    public uint State;
    public byte IsHint;
    public int SameScreen;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XAnyEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XConfigureEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Event;
    public nuint Window;
    public int X, Y;
    public int Width, Height;
    public int BorderWidth;
    public nuint Above;
    public int OverrideRedirect;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XPropertyEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
    public nuint Atom;
    public nuint Time;
    public int State;
}

[StructLayout(LayoutKind.Sequential)]
internal struct XClientMessageEvent
{
    public int Type;
    public nuint Serial;
    public int SendEvent;
    public nint Display;
    public nuint Window;
    public nuint MessageType;
    public int Format;
    public nint Data0;
    public nint Data1;
    public nint Data2;
    public nint Data3;
    public nint Data4;
}