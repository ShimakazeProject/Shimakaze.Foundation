using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Wayland;

[SupportedOSPlatform("linux")]
internal static class WaylandInput
{
    public static MouseButton MapMouseButton(uint button) => button switch
    {
        0x110 => MouseButton.Left,     // BTN_LEFT
        0x111 => MouseButton.Right,    // BTN_RIGHT
        0x112 => MouseButton.Middle,   // BTN_MIDDLE
        0x113 => MouseButton.XButton1, // BTN_SIDE
        0x114 => MouseButton.XButton2, // BTN_EXTRA
        >= 0x115 => (MouseButton)(button - 0x110 + 1),
        _ => MouseButton.None,
    };

    public static KeyModifiers MapModifiers(uint modsDepressed)
    {
        var modifiers = KeyModifiers.None;
        if ((modsDepressed & (1u << 0)) is not 0) // Shift
            modifiers |= KeyModifiers.Shift;
        if ((modsDepressed & (1u << 2)) is not 0) // Control
            modifiers |= KeyModifiers.Control;
        if ((modsDepressed & (1u << 3)) is not 0) // Mod1 (Alt)
            modifiers |= KeyModifiers.Alt;
        if ((modsDepressed & (1u << 6)) is not 0) // Mod4 (Super)
            modifiers |= KeyModifiers.Super;
        return modifiers;
    }

    public static Key MapEvdevKey(uint key) => key switch
    {
        1 => Key.Escape,
        >= 2 and <= 10 => (Key)(Key.D1 + (byte)(key - 2)),
        11 => Key.D0,
        12 => Key.Minus,
        13 => Key.Equal,
        14 => Key.Backspace,
        15 => Key.Tab,
        16 => Key.Q,
        17 => Key.W,
        18 => Key.E,
        19 => Key.R,
        20 => Key.T,
        21 => Key.Y,
        22 => Key.U,
        23 => Key.I,
        24 => Key.O,
        25 => Key.P,
        26 => Key.LeftBracket,
        27 => Key.RightBracket,
        28 => Key.Enter,
        29 => Key.LeftControl,
        30 => Key.A,
        31 => Key.S,
        32 => Key.D,
        33 => Key.F,
        34 => Key.G,
        35 => Key.H,
        36 => Key.J,
        37 => Key.K,
        38 => Key.L,
        39 => Key.Semicolon,
        40 => Key.Apostrophe,
        41 => Key.Grave,
        42 => Key.LeftShift,
        43 => Key.Backslash,
        44 => Key.Z,
        45 => Key.X,
        46 => Key.C,
        47 => Key.V,
        48 => Key.B,
        49 => Key.N,
        50 => Key.M,
        51 => Key.Comma,
        52 => Key.Period,
        53 => Key.Slash,
        54 => Key.RightShift,
        56 => Key.LeftAlt,
        57 => Key.Space,
        58 => Key.CapsLock,
        >= 59 and <= 68 => (Key)(Key.F1 + (byte)(key - 59)),
        87 => Key.F11,
        88 => Key.F12,
        >= 183 and <= 194 => (Key)(Key.F13 + (byte)(key - 183)),
        97 => Key.RightControl,
        100 => Key.RightAlt,
        102 => Key.Home,
        103 => Key.Up,
        104 => Key.PageUp,
        105 => Key.Left,
        106 => Key.Right,
        107 => Key.End,
        108 => Key.Down,
        109 => Key.PageDown,
        110 => Key.Insert,
        111 => Key.Delete,
        125 => Key.LeftSuper,
        126 => Key.RightSuper,
        _ => Key.None,
    };
}
