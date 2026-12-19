namespace Shimakaze.Foundation.Windowing.X.Native;

internal enum XEventType : int
{
    KeyPress = 2,
    KeyRelease = 3,
    ButtonPress = 4,
    ButtonRelease = 5,
    MotionNotify = 6,
    EnterNotify = 7,
    LeaveNotify = 8,
    FocusIn = 9,
    FocusOut = 10,
    DestroyNotify = 17,
    UnmapNotify = 18,
    MapNotify = 19,
    ConfigureNotify = 22,
    PropertyNotify = 28,
    SelectionRequest = 30,
    SelectionNotify = 31,
    ClientMessage = 33,
}