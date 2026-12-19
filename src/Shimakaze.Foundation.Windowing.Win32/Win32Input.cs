using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Input;

using Windows.Win32;

namespace Shimakaze.Foundation.Windowing.Win32;

[SupportedOSPlatform("windows5.1.2600")]
internal static class Win32Input
{
    private const nint ExtendedKeyFlag = 1 << 24;

    /// <summary>
    /// 由 <see cref="MapKey"/> 反向生成的 <see cref="Key"/> → 虚拟键码映射表，保证正反映射只维护一份。
    /// 按虚拟键码升序生成并保留首个匹配，因此左右键会优先映射到通用虚拟键（如 VK_CONTROL）。
    /// </summary>
    private static readonly FrozenDictionary<Key, uint> KeyToVirtualKey = BuildReverseMap();

    private static FrozenDictionary<Key, uint> BuildReverseMap()
    {
        Dictionary<Key, uint> map = [];
        for (uint vk = 1; vk < 0xFF; vk++)
        {
            foreach (nint lParam in (ReadOnlySpan<nint>)[0, ExtendedKeyFlag])
            {
                var key = MapKey(vk, lParam);
                if (key is not Key.None)
                    map.TryAdd(key, vk);
            }
        }

        return map.ToFrozenDictionary();
    }

    /// <summary>
    /// 将 <see cref="Key"/> 映射为 Win32 虚拟键码。
    /// </summary>
    /// <param name="key">要映射的按键。</param>
    /// <returns>对应的虚拟键码；无法映射时返回 0。</returns>
    public static uint ToVirtualKey(Key key)
        => KeyToVirtualKey.TryGetValue(key, out uint vk) ? vk : 0;

    public static KeyModifiers GetModifiers()
    {
        var modifiers = KeyModifiers.None;
        if ((PInvoke.GetKeyState(0x10) & 0x8000) is not 0) // VK_SHIFT
            modifiers |= KeyModifiers.Shift;
        if ((PInvoke.GetKeyState(0x11) & 0x8000) is not 0) // VK_CONTROL
            modifiers |= KeyModifiers.Control;
        if ((PInvoke.GetKeyState(0x12) & 0x8000) is not 0) // VK_MENU
            modifiers |= KeyModifiers.Alt;
        if (((PInvoke.GetKeyState(0x5B) | PInvoke.GetKeyState(0x5C)) & 0x8000) is not 0) // VK_LWIN | VK_RWIN
            modifiers |= KeyModifiers.Super;
        return modifiers;
    }

    public static Key MapKey(nuint virtualKey, nint lParam)
    {
        bool isExtended = (lParam & ExtendedKeyFlag) is not 0;
        return virtualKey switch
        {
            >= 0x41 and <= 0x5A => Key.A + (byte)(virtualKey - 0x41), // 'A'..'Z'
            >= 0x31 and <= 0x39 => Key.D1 + (byte)(virtualKey - 0x31), // '1'..'9'
            0x30 => Key.D0, // '0'
            >= 0x70 and <= 0x7B => Key.F1 + (byte)(virtualKey - 0x70), // F1..F12
            >= 0x7C and <= 0x87 => Key.F13 + (byte)(virtualKey - 0x7C), // F13..F24
            >= 0x61 and <= 0x69 => Key.Keypad1 + (byte)(virtualKey - 0x61), // VK_NUMPAD1..9
            0x60 => Key.Keypad0,
            0x6A => Key.KeypadMultiply,
            0x6B => Key.KeypadAdd,
            0x6D => Key.KeypadSubtract,
            0x6E => Key.KeypadPeriod,
            0x6F => Key.KeypadDivide,
            0x08 => Key.Backspace,
            0x09 => Key.Tab,
            0x0D => isExtended ? Key.KeypadEnter : Key.Enter,
            0x10 => Key.LeftShift,
            0x11 => isExtended ? Key.RightControl : Key.LeftControl,
            0x12 => isExtended ? Key.RightAlt : Key.LeftAlt,
            0x13 => Key.Pause,
            0x14 => Key.CapsLock,
            0x1B => Key.Escape,
            0x20 => Key.Space,
            0x21 => Key.PageUp,
            0x22 => Key.PageDown,
            0x23 => Key.End,
            0x24 => Key.Home,
            0x25 => Key.Left,
            0x26 => Key.Up,
            0x27 => Key.Right,
            0x28 => Key.Down,
            0x2C => Key.PrintScreen,
            0x2D => Key.Insert,
            0x2E => Key.Delete,
            0x5B => Key.LeftSuper,
            0x5C => Key.RightSuper,
            0x5D => Key.Application,
            0x90 => Key.NumLock,
            0x91 => Key.ScrollLock,
            0xA0 => Key.LeftShift,
            0xA1 => Key.RightShift,
            0xA2 => Key.LeftControl,
            0xA3 => Key.RightControl,
            0xA4 => Key.LeftAlt,
            0xA5 => Key.RightAlt,
            0xBA => Key.Semicolon,
            0xBB => Key.Equal,
            0xBC => Key.Comma,
            0xBD => Key.Minus,
            0xBE => Key.Period,
            0xBF => Key.Slash,
            0xC0 => Key.Grave,
            0xDB => Key.LeftBracket,
            0xDC => Key.Backslash,
            0xDD => Key.RightBracket,
            0xDE => Key.Apostrophe,
            0xAD => Key.Mute,
            0xAE => Key.VolumeDown,
            0xAF => Key.VolumeUp,
            _ => Key.None,
        };
    }
}