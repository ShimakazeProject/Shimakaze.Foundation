using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.X;

[SupportedOSPlatform("linux")]
internal static class XInput
{
    public static KeyModifiers MapModifiers(uint state)
    {
        var modifiers = KeyModifiers.None;
        if ((state & (1u << 0)) is not 0) // ShiftMask
            modifiers |= KeyModifiers.Shift;
        if ((state & (1u << 2)) is not 0) // ControlMask
            modifiers |= KeyModifiers.Control;
        if ((state & (1u << 3)) is not 0) // Mod1Mask (Alt)
            modifiers |= KeyModifiers.Alt;
        if ((state & (1u << 6)) is not 0) // Mod4Mask (Super)
            modifiers |= KeyModifiers.Super;
        return modifiers;
    }

    public static MouseButton MapMouseButton(uint button) => button switch
    {
        1 => MouseButton.Left,
        2 => MouseButton.Middle,
        3 => MouseButton.Right,
        8 => MouseButton.XButton1,
        9 => MouseButton.XButton2,
        >= 10 => (MouseButton)(button - 4),
        _ => MouseButton.None,
    };

    public static Key MapKeySym(nuint keySym) => keySym switch
    {
        >= 0x61 and <= 0x7A => Key.A + (byte)(keySym - 0x61), // 'a'..'z'
        >= 0x41 and <= 0x5A => Key.A + (byte)(keySym - 0x41), // 'A'..'Z'
        >= 0x31 and <= 0x39 => Key.D1 + (byte)(keySym - 0x31), // '1'..'9'
        0x30 => Key.D0,
        >= 0xFFBE and <= 0xFFC9 => Key.F1 + (byte)(keySym - 0xFFBE), // XK_F1..XK_F12
        >= 0xFFCA and <= 0xFFD5 => Key.F13 + (byte)(keySym - 0xFFCA), // XK_F13..XK_F24
        0xFF08 => Key.Backspace,
        0xFF09 => Key.Tab,
        0xFF0D => Key.Enter,
        0xFF1B => Key.Escape,
        0x0020 => Key.Space,
        0xFF51 => Key.Left,
        0xFF52 => Key.Up,
        0xFF53 => Key.Right,
        0xFF54 => Key.Down,
        0xFF63 => Key.Insert,
        0xFFFF => Key.Delete,
        0xFF50 => Key.Home,
        0xFF57 => Key.End,
        0xFF55 => Key.PageUp,
        0xFF56 => Key.PageDown,
        0xFFE1 => Key.LeftShift,
        0xFFE2 => Key.RightShift,
        0xFFE3 => Key.LeftControl,
        0xFFE4 => Key.RightControl,
        0xFFE9 => Key.LeftAlt,
        0xFFEA => Key.RightAlt,
        0xFFEB => Key.LeftSuper,
        0xFFEC => Key.RightSuper,
        0x002D => Key.Minus,
        0x003D => Key.Equal,
        0x005B => Key.LeftBracket,
        0x005D => Key.RightBracket,
        0x005C => Key.Backslash,
        0x003B => Key.Semicolon,
        0x0027 => Key.Apostrophe,
        0x0060 => Key.Grave,
        0x002C => Key.Comma,
        0x002E => Key.Period,
        0x002F => Key.Slash,
        0xFFE5 => Key.CapsLock,
        0xFF7F => Key.NumLock,
        0xFF14 => Key.ScrollLock,
        0xFF61 => Key.PrintScreen,
        0xFF13 => Key.Pause,
        >= 0xFFB0 and <= 0xFFB9 => keySym == 0xFFB0 ? Key.Keypad0 : Key.Keypad1 + (byte)(keySym - 0xFFB1),
        0xFFAE => Key.KeypadPeriod,
        0xFFAF => Key.KeypadDivide,
        0xFFAA => Key.KeypadMultiply,
        0xFFAD => Key.KeypadSubtract,
        0xFFAB => Key.KeypadAdd,
        0xFF8D => Key.KeypadEnter,
        0xFFBD => Key.KeypadEqual,
        _ => Key.None,
    };
}