using System.Collections.Frozen;
using System.Collections.Generic;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Cocoa;

[SupportedOSPlatform("macos")]
internal static class CocoaInput
{
    private static readonly FrozenDictionary<Key, uint> KeyToVirtualKeyCode = BuildReverseKeyMap();

    private static FrozenDictionary<Key, uint> BuildReverseKeyMap()
    {
        Dictionary<Key, uint> map = [];
        for (ushort code = 0; code <= 0x80; code++)
        {
            var key = MapKey(code);
            if (key is not Key.None)
                map.TryAdd(key, code);
        }

        return map.ToFrozenDictionary();
    }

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
        0x0A => Key.NonUsBackslash,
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
        0x72 => Key.Insert,
        0x73 => Key.Home,
        0x74 => Key.PageUp,
        0x75 => Key.Delete,
        0x77 => Key.End,
        0x79 => Key.PageDown,
        0x7B => Key.Left,
        0x7C => Key.Right,
        0x7D => Key.Down,
        0x7E => Key.Up,
        0x47 => Key.NumLock,
        0x4B => Key.KeypadDivide,
        0x43 => Key.KeypadMultiply,
        0x4E => Key.KeypadSubtract,
        0x45 => Key.KeypadAdd,
        0x4C => Key.KeypadEnter,
        0x53 => Key.Keypad1,
        0x54 => Key.Keypad2,
        0x55 => Key.Keypad3,
        0x56 => Key.Keypad4,
        0x57 => Key.Keypad5,
        0x58 => Key.Keypad6,
        0x59 => Key.Keypad7,
        0x5B => Key.Keypad8,
        0x5C => Key.Keypad9,
        0x52 => Key.Keypad0,
        0x41 => Key.KeypadPeriod,
        0x51 => Key.KeypadEqual,
        0x6E => Key.Application,
        0x48 => Key.VolumeUp,
        0x49 => Key.VolumeDown,
        0x4A => Key.Mute,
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

    public static bool TryMapToVirtualKeyCode(Key key, out uint keyCode)
        => KeyToVirtualKeyCode.TryGetValue(key, out keyCode);

    public static nuint GetModifierBitForKey(Key key)
    {
        if (key is Key.LeftShift)
            return 0x0002u;
        if (key is Key.RightShift)
            return 0x0004u;
        if (key is Key.LeftControl)
            return 0x0001u;
        if (key is Key.RightControl)
            return 0x2000u;
        if (key is Key.LeftAlt)
            return 0x0020u;
        if (key is Key.RightAlt)
            return 0x0040u;
        if (key is Key.LeftSuper)
            return 0x0008u;
        if (key is Key.RightSuper)
            return 0x0010u;
        if (key is Key.CapsLock)
            return 1u << 16;

        return 0;
    }
}