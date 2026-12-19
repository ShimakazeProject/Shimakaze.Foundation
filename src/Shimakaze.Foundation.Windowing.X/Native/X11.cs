using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.X.Native;

internal static unsafe partial class X11
{
    private const string X11Lib = "libX11.so.6";
    private const string XrandrLib = "libXrandr.so.2";
    private const string XcursorLib = "libXcursor.so.1";
    private const string CLib = "libc";

    public const int KeyPress = 2;
    public const int KeyRelease = 3;
    public const int ButtonPress = 4;
    public const int ButtonRelease = 5;
    public const int MotionNotify = 6;
    public const int EnterNotify = 7;
    public const int LeaveNotify = 8;
    public const int FocusIn = 9;
    public const int FocusOut = 10;
    public const int PropertyNotify = 28;
    public const int ClientMessage = 33;
    public const int ConfigureNotify = 22;
    public const int DestroyNotify = 17;
    public const int MapNotify = 19;
    public const int UnmapNotify = 18;
    public const int SelectionRequest = 30;
    public const int SelectionNotify = 31;

    public const nuint XA_ATOM = 4;
    public const nuint XA_CARDINAL = 6;
    public const nuint XA_STRING = 31;
    public const int PropModeReplace = 0;
    public const long PMinSize = 1L << 4;
    public const long PMaxSize = 1L << 5;

    public const long KeyPressMask = 1L << 0;
    public const long KeyReleaseMask = 1L << 1;
    public const long ButtonPressMask = 1L << 2;
    public const long ButtonReleaseMask = 1L << 3;
    public const long EnterWindowMask = 1L << 4;
    public const long LeaveWindowMask = 1L << 5;
    public const long PointerMotionMask = 1L << 6;
    public const long StructureNotifyMask = 1L << 17;
    public const long FocusChangeMask = 1L << 21;
    public const long PropertyChangeMask = 1L << 22;

    [StructLayout(LayoutKind.Sequential)]
    public struct XWindowAttributes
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

    [StructLayout(LayoutKind.Explicit, Size = 192)]
    public struct XEvent
    {
        [FieldOffset(0)] public int Type;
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
    public struct XSelectionRequestEvent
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
    public struct XSelectionEvent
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
    public struct XKeyEvent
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
    public struct XButtonEvent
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
    public struct XMotionEvent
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
    public struct XAnyEvent
    {
        public int Type;
        public nuint Serial;
        public int SendEvent;
        public nint Display;
        public nuint Window;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct XConfigureEvent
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
    public struct XPropertyEvent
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
    public struct XClientMessageEvent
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

    [LibraryImport(X11Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint XOpenDisplay(string? display_name);

    [LibraryImport(X11Lib)]
    internal static partial int XCloseDisplay(nint display);

    [LibraryImport(X11Lib)]
    internal static partial int XDefaultScreen(nint display);

    [LibraryImport(X11Lib)]
    internal static partial nuint XRootWindow(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial nuint XBlackPixel(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial nuint XWhitePixel(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial nuint XCreateSimpleWindow(
        nint display,
        nuint parent,
        int x,
        int y,
        uint width,
        uint height,
        uint border_width,
        nuint border,
        nuint background);

    [LibraryImport(X11Lib)]
    internal static partial int XDestroyWindow(nint display, nuint w);

    [LibraryImport(X11Lib)]
    internal static partial int XMapWindow(nint display, nuint w);

    [LibraryImport(X11Lib)]
    internal static partial int XUnmapWindow(nint display, nuint w);

    [LibraryImport(X11Lib)]
    internal static partial int XIconifyWindow(nint display, nuint w, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial int XMoveWindow(nint display, nuint w, int x, int y);

    [LibraryImport(X11Lib)]
    internal static partial int XResizeWindow(nint display, nuint w, uint width, uint height);

    [LibraryImport(X11Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int XStoreName(nint display, nuint w, string window_name);

    [LibraryImport(X11Lib)]
    internal static partial int XFetchName(nint display, nuint w, out nint window_name_return);

    [LibraryImport(X11Lib)]
    internal static partial int XFree(nint data);

    [LibraryImport(X11Lib)]
    internal static partial int XGetWindowAttributes(nint display, nuint w, out XWindowAttributes window_attributes_return);

    [LibraryImport(X11Lib)]
    internal static partial int XSelectInput(nint display, nuint w, long event_mask);

    [LibraryImport(X11Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nuint XInternAtom(nint display, string atom_name, [MarshalAs(UnmanagedType.Bool)] bool only_if_exists);

    [LibraryImport(X11Lib)]
    internal static partial int XSetWMProtocols(nint display, nuint w, nuint* protocols, int count);

    [LibraryImport(X11Lib)]
    internal static partial int XSendEvent(nint display, nuint w, [MarshalAs(UnmanagedType.Bool)] bool propagate, long event_mask, ref XEvent event_send);

    [LibraryImport(X11Lib)]
    internal static partial int XPending(nint display);

    [LibraryImport(X11Lib)]
    internal static partial int XNextEvent(nint display, out XEvent event_return);

    [LibraryImport(X11Lib)]
    internal static partial int XFlush(nint display);

    [LibraryImport(X11Lib)]
    internal static partial nuint XLookupKeysym(ref XKeyEvent key_event, int index);

    [LibraryImport(X11Lib)]
    internal static partial nuint XDefaultRootWindow(nint display);

    [LibraryImport(X11Lib)]
    internal static partial nuint XGetSelectionOwner(nint display, nuint selection);

    [LibraryImport(X11Lib)]
    internal static partial int XSetSelectionOwner(nint display, nuint selection, nuint owner, nuint time);

    [LibraryImport(X11Lib)]
    internal static partial int XConvertSelection(nint display, nuint selection, nuint target, nuint property, nuint requestor, nuint time);

    [LibraryImport(X11Lib)]
    internal static partial int XChangeProperty(nint display, nuint w, nuint property, nuint type, int format, int mode, byte* data, int nelements);

    [LibraryImport(X11Lib)]
    internal static partial int XGetWindowProperty(
        nint display,
        nuint w,
        nuint property,
        long long_offset,
        long long_length,
        [MarshalAs(UnmanagedType.Bool)] bool delete,
        nuint req_type,
        out nuint actual_type_return,
        out int actual_format_return,
        out nuint nitems_return,
        out nuint bytes_after_return,
        out nint prop_return);

    [LibraryImport(X11Lib)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool XCheckTypedWindowEvent(nint display, nuint w, int event_type, out XEvent event_return);

    [StructLayout(LayoutKind.Sequential)]
    internal struct XRRMonitorInfo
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

    [LibraryImport(X11Lib)]
    internal static partial int XDisplayWidth(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial int XDisplayHeight(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial nint XGetAtomName(nint display, nuint atom);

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

    [LibraryImport(X11Lib)]
    internal static partial void XSetWMNormalHints(nint display, nuint w, XSizeHints* hints);

    [LibraryImport(X11Lib)]
    internal static partial int XDeleteProperty(nint display, nuint w, nuint property);

    [LibraryImport(XrandrLib)]
    internal static partial XRRMonitorInfo* XRRGetMonitors(
        nint dpy,
        nuint window,
        [MarshalAs(UnmanagedType.Bool)] bool get_active,
        out int nmonitors);

    [StructLayout(LayoutKind.Sequential)]
    internal struct XcursorImage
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

    [LibraryImport(X11Lib)]
    internal static partial int XDefineCursor(nint display, nuint w, nuint cursor);

    [LibraryImport(X11Lib)]
    internal static partial int XFreeCursor(nint display, nuint cursor);

    [LibraryImport(X11Lib)]
    internal static partial int XGrabKey(
        nint display,
        int keycode,
        uint modifiers,
        nuint grab_window,
        [MarshalAs(UnmanagedType.Bool)] bool owner_events,
        int pointer_mode,
        int keyboard_mode);

    [LibraryImport(X11Lib)]
    internal static partial int XUngrabKey(nint display, int keycode, uint modifiers, nuint grab_window);

    [StructLayout(LayoutKind.Sequential)]
    internal struct XPoint
    {
        public short X;
        public short Y;
    }

    [LibraryImport(CLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint setlocale(int category, string locale);

    [LibraryImport(X11Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint XSetLocaleModifiers(string modifier_list);

    [LibraryImport(X11Lib)]
    internal static partial nint XOpenIM(nint display, nint rdb, nint res_name, nint res_class);

    [LibraryImport(X11Lib)]
    internal static partial int XCloseIM(nint im);

    [LibraryImport(X11Lib)]
    internal static partial nint XCreateIC(
        nint im,
        [MarshalAs(UnmanagedType.LPStr)] string attr1,
        nuint val1,
        [MarshalAs(UnmanagedType.LPStr)] string attr2,
        nuint val2,
        [MarshalAs(UnmanagedType.LPStr)] string attr3,
        nuint val3,
        nint terminator);

    [LibraryImport(X11Lib)]
    internal static partial void XDestroyIC(nint ic);

    [LibraryImport(X11Lib)]
    internal static partial void XSetICFocus(nint ic);

    [LibraryImport(X11Lib)]
    internal static partial void XUnsetICFocus(nint ic);

    [LibraryImport(X11Lib)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool XFilterEvent(ref XEvent ev, nuint window);

    [LibraryImport(X11Lib)]
    internal static partial int Xutf8LookupString(
        nint ic,
        ref XKeyEvent ev,
        byte* buffer_return,
        int bytes_buffer,
        out nuint keysym_return,
        out int status_return);

    [LibraryImport(X11Lib)]
    internal static partial nint XVaCreateNestedList(
        int unused,
        [MarshalAs(UnmanagedType.LPStr)] string attr1,
        ref XPoint val1,
        nint terminator);

    [LibraryImport(X11Lib)]
    internal static partial nint XSetICValues(
        nint ic,
        [MarshalAs(UnmanagedType.LPStr)] string attr1,
        nint val1,
        nint terminator);

    [LibraryImport(X11Lib)]
    internal static partial byte XKeysymToKeycode(nint display, nuint keysym);

    [LibraryImport(XcursorLib)]
    internal static partial XcursorImage* XcursorImageCreate(int width, int height);

    [LibraryImport(XcursorLib)]
    internal static partial nuint XcursorImageLoadCursor(nint dpy, XcursorImage* image);

    [LibraryImport(XcursorLib)]
    internal static partial void XcursorImageDestroy(XcursorImage* image);

    [LibraryImport(XrandrLib)]
    internal static partial void XRRFreeMonitors(XRRMonitorInfo* monitors);
}