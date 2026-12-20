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
        >= 2 and <= 10 => Key.D1 + (byte)(key - 2),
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
        55 => Key.KeypadMultiply,
        56 => Key.LeftAlt,
        57 => Key.Space,
        58 => Key.CapsLock,
        >= 59 and <= 68 => Key.F1 + (byte)(key - 59),
        69 => Key.NumLock,
        70 => Key.ScrollLock,
        71 => Key.Keypad7,
        72 => Key.Keypad8,
        73 => Key.Keypad9,
        74 => Key.KeypadSubtract,
        75 => Key.Keypad4,
        76 => Key.Keypad5,
        77 => Key.Keypad6,
        78 => Key.KeypadAdd,
        79 => Key.Keypad1,
        80 => Key.Keypad2,
        81 => Key.Keypad3,
        82 => Key.Keypad0,
        83 => Key.KeypadPeriod,
        87 => Key.F11,
        88 => Key.F12,
        96 => Key.KeypadEnter,
        >= 183 and <= 194 => Key.F13 + (byte)(key - 183),
        97 => Key.RightControl,
        98 => Key.KeypadDivide,
        99 => Key.PrintScreen,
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
        117 => Key.KeypadEqual,
        119 => Key.Pause,
        125 => Key.LeftSuper,
        126 => Key.RightSuper,
        _ => Key.None,
    };

    public static string? FormatTrigger(Key key, KeyModifiers modifiers)
    {
        string? keysym = MapKeySym(key);
        if (keysym is null)
            return null;

        string trigger = string.Empty;
        if (modifiers.HasFlag(KeyModifiers.Control))
            trigger += "CTRL+";
        if (modifiers.HasFlag(KeyModifiers.Alt))
            trigger += "ALT+";
        if (modifiers.HasFlag(KeyModifiers.Shift))
            trigger += "SHIFT+";
        if (modifiers.HasFlag(KeyModifiers.Super))
            trigger += "LOGO+";

        return trigger + keysym;
    }

    private static string? MapKeySym(Key key) => (int)key switch
    {
        >= (int)Key.A and <= (int)Key.Z => ((char)('a' + ((int)key - (int)Key.A))).ToString(),
        >= (int)Key.D1 and <= (int)Key.D9 => ((char)('1' + ((int)key - (int)Key.D1))).ToString(),
        (int)Key.D0 => "0",
        >= (int)Key.F1 and <= (int)Key.F12 => $"F{(int)key - (int)Key.F1 + 1}",
        >= (int)Key.F13 and <= (int)Key.F24 => $"F{(int)key - (int)Key.F13 + 13}",
        (int)Key.Enter => "Return",
        (int)Key.Escape => "Escape",
        (int)Key.Backspace => "BackSpace",
        (int)Key.Tab => "Tab",
        (int)Key.Space => "space",
        (int)Key.Minus => "minus",
        (int)Key.Equal => "equal",
        (int)Key.LeftBracket => "bracketleft",
        (int)Key.RightBracket => "bracketright",
        (int)Key.Backslash => "backslash",
        (int)Key.Semicolon => "semicolon",
        (int)Key.Apostrophe => "apostrophe",
        (int)Key.Grave => "grave",
        (int)Key.Comma => "comma",
        (int)Key.Period => "period",
        (int)Key.Slash => "slash",
        (int)Key.CapsLock => "Caps_Lock",
        (int)Key.PrintScreen => "Print",
        (int)Key.ScrollLock => "Scroll_Lock",
        (int)Key.Pause => "Pause",
        (int)Key.Insert => "Insert",
        (int)Key.Home => "Home",
        (int)Key.PageUp => "Prior",
        (int)Key.Delete => "Delete",
        (int)Key.End => "End",
        (int)Key.PageDown => "Next",
        (int)Key.Right => "Right",
        (int)Key.Left => "Left",
        (int)Key.Down => "Down",
        (int)Key.Up => "Up",
        (int)Key.NumLock => "Num_Lock",
        (int)Key.KeypadDivide => "KP_Divide",
        (int)Key.KeypadMultiply => "KP_Multiply",
        (int)Key.KeypadSubtract => "KP_Subtract",
        (int)Key.KeypadAdd => "KP_Add",
        (int)Key.KeypadEnter => "KP_Enter",
        >= (int)Key.Keypad1 and <= (int)Key.Keypad9 => $"KP_{(int)key - (int)Key.Keypad1 + 1}",
        (int)Key.Keypad0 => "KP_0",
        (int)Key.KeypadPeriod => "KP_Decimal",
        (int)Key.KeypadEqual => "KP_Equal",
        _ => null,
    };
}