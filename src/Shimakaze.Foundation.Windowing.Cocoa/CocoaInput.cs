using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Cocoa;

[SupportedOSPlatform("macos")]
internal static class CocoaInput
{
    public static KeyModifiers MapModifiers(nuint flags)
    {
        var modifiers = KeyModifiers.None;
        if ((flags & (1u << 17)) is not 0) // NSEventModifierFlagShift
            modifiers |= KeyModifiers.Shift;
        if ((flags & (1u << 18)) is not 0) // NSEventModifierFlagControl
            modifiers |= KeyModifiers.Control;
        if ((flags & (1u << 19)) is not 0) // NSEventModifierFlagOption
            modifiers |= KeyModifiers.Alt;
        if ((flags & (1u << 20)) is not 0) // NSEventModifierFlagCommand
            modifiers |= KeyModifiers.Super;
        return modifiers;
    }

    public static MouseButton MapMouseButton(nint buttonNumber) => buttonNumber switch
    {
        0 => MouseButton.Left,
        1 => MouseButton.Right,
        2 => MouseButton.Middle,
        3 => MouseButton.XButton1,
        4 => MouseButton.XButton2,
        >= 0 => (MouseButton)(buttonNumber + 1),
        _ => MouseButton.None,
    };

    public static Key MapKey(ushort keyCode) => keyCode switch
    {
        0x00 => Key.A,
        0x0B => Key.B,
        0x08 => Key.C,
        0x02 => Key.D,
        0x0E => Key.E,
        0x03 => Key.F,
        0x05 => Key.G,
        0x04 => Key.H,
        0x22 => Key.I,
        0x26 => Key.J,
        0x28 => Key.K,
        0x25 => Key.L,
        0x2E => Key.M,
        0x2D => Key.N,
        0x1F => Key.O,
        0x23 => Key.P,
        0x0C => Key.Q,
        0x0F => Key.R,
        0x01 => Key.S,
        0x11 => Key.T,
        0x20 => Key.U,
        0x09 => Key.V,
        0x0D => Key.W,
        0x07 => Key.X,
        0x10 => Key.Y,
        0x06 => Key.Z,
        0x12 => Key.D1,
        0x13 => Key.D2,
        0x14 => Key.D3,
        0x15 => Key.D4,
        0x17 => Key.D5,
        0x16 => Key.D6,
        0x1A => Key.D7,
        0x1C => Key.D8,
        0x19 => Key.D9,
        0x1D => Key.D0,
        0x24 => Key.Enter,
        0x35 => Key.Escape,
        0x33 => Key.Backspace,
        0x30 => Key.Tab,
        0x31 => Key.Space,
        0x1B => Key.Minus,
        0x18 => Key.Equal,
        0x21 => Key.LeftBracket,
        0x1E => Key.RightBracket,
        0x2A => Key.Backslash,
        0x29 => Key.Semicolon,
        0x27 => Key.Apostrophe,
        0x32 => Key.Grave,
        0x2B => Key.Comma,
        0x2F => Key.Period,
        0x2C => Key.Slash,
        0x39 => Key.CapsLock,
        0x7A => Key.F1,
        0x78 => Key.F2,
        0x63 => Key.F3,
        0x76 => Key.F4,
        0x60 => Key.F5,
        0x61 => Key.F6,
        0x62 => Key.F7,
        0x64 => Key.F8,
        0x65 => Key.F9,
        0x6D => Key.F10,
        0x67 => Key.F11,
        0x6F => Key.F12,
        0x69 => Key.F13,
        0x6B => Key.F14,
        0x71 => Key.F15,
        0x6A => Key.F16,
        0x40 => Key.F17,
        0x4F => Key.F18,
        0x50 => Key.F19,
        0x5A => Key.F20,
        0x7B => Key.Left,
        0x7C => Key.Right,
        0x7D => Key.Down,
        0x7E => Key.Up,
        0x75 => Key.Delete,
        0x73 => Key.Home,
        0x77 => Key.End,
        0x74 => Key.PageUp,
        0x79 => Key.PageDown,
        0x38 => Key.LeftShift,
        0x3C => Key.RightShift,
        0x3B => Key.LeftControl,
        0x3E => Key.RightControl,
        0x3A => Key.LeftAlt,
        0x3D => Key.RightAlt,
        0x37 => Key.LeftSuper,
        0x36 => Key.RightSuper,
        _ => Key.None,
    };
}
