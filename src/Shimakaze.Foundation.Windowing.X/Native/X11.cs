using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.X.Native;

internal static unsafe partial class X11
{
    private const string X11Lib = "libX11.so.6";
    private const string XrandrLib = "libXrandr.so.2";
    private const string XcursorLib = "libXcursor.so.1";
    private const string CLib = "libc";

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
    internal static partial int XPeekEvent(nint display, out XEvent event_return);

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


    [LibraryImport(X11Lib)]
    internal static partial int XDisplayWidth(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial int XDisplayHeight(nint display, int screen_number);

    [LibraryImport(X11Lib)]
    internal static partial nint XGetAtomName(nint display, nuint atom);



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


    [LibraryImport(CLib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint setlocale(int category, string locale);

    [LibraryImport(X11Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial nint XSetLocaleModifiers(string modifier_list);

    [LibraryImport(X11Lib)]
    internal static partial nint XOpenIM(nint display, nint rdb, nint res_name, nint res_class);

    [LibraryImport(X11Lib)]
    internal static partial int XCloseIM(nint im);

    [LibraryImport(X11Lib)]
    internal static partial int XConnectionNumber(nint display);

    [StructLayout(LayoutKind.Sequential)]
    internal struct PollFd
    {
        public int Fd;
        public short Events;
        public short Revents;
    }

    [LibraryImport(CLib, EntryPoint = "poll", SetLastError = true)]
    internal static partial int Poll(PollFd* fds, nuint nfds, int timeout);

    [LibraryImport(CLib, EntryPoint = "eventfd", SetLastError = true)]
    internal static partial int EventFd(uint initval, int flags);

    [LibraryImport(CLib, EntryPoint = "read", SetLastError = true)]
    internal static partial nint Read(int fd, void* buf, nuint count);

    [LibraryImport(CLib, EntryPoint = "write", SetLastError = true)]
    internal static partial nint Write(int fd, void* buf, nuint count);

    [LibraryImport(CLib, EntryPoint = "close", SetLastError = true)]
    internal static partial int Close(int fd);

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

    internal const int ZPixmap = 2;

    [StructLayout(LayoutKind.Sequential)]
    internal struct XImageHeader
    {
        public int Width;
        public int Height;
        public int XOffset;
        public int Format;
        public nint Data;
    }

    [LibraryImport(X11Lib)]
    internal static partial nint XDefaultVisual(nint display, int screenNumber);

    [LibraryImport(X11Lib)]
    internal static partial int XDefaultDepth(nint display, int screenNumber);

    [LibraryImport(X11Lib)]
    internal static partial nint XCreateGC(nint display, nuint drawable, nuint valueMask, nint values);

    [LibraryImport(X11Lib)]
    internal static partial int XFreeGC(nint display, nint gc);

    [LibraryImport(X11Lib)]
    internal static partial XImageHeader* XCreateImage(
        nint display,
        nint visual,
        uint depth,
        int format,
        int offset,
        byte* data,
        uint width,
        uint height,
        int bitmapPad,
        int bytesPerLine);

    [LibraryImport(X11Lib)]
    internal static partial int XPutImage(
        nint display,
        nuint drawable,
        nint gc,
        XImageHeader* image,
        int srcX,
        int srcY,
        int destX,
        int destY,
        uint width,
        uint height);

    [LibraryImport(X11Lib)]
    internal static partial int XDestroyImage(XImageHeader* image);
}