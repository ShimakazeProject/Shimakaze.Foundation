namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 表示平台无关的键盘按键（枚举值遵循 USB HID Usage Page 0x07 标准）。
/// </summary>
public enum Key : byte
{
    /// <summary>
    /// 未知或无按键。
    /// </summary>
    None = 0x00,

    /// <summary>
    /// A 键。
    /// </summary>
    A = 0x04,

    /// <summary>
    /// B 键。
    /// </summary>
    B = 0x05,

    /// <summary>
    /// C 键。
    /// </summary>
    C = 0x06,

    /// <summary>
    /// D 键。
    /// </summary>
    D = 0x07,

    /// <summary>
    /// E 键。
    /// </summary>
    E = 0x08,

    /// <summary>
    /// F 键。
    /// </summary>
    F = 0x09,

    /// <summary>
    /// G 键。
    /// </summary>
    G = 0x0A,

    /// <summary>
    /// H 键。
    /// </summary>
    H = 0x0B,

    /// <summary>
    /// I 键。
    /// </summary>
    I = 0x0C,

    /// <summary>
    /// J 键。
    /// </summary>
    J = 0x0D,

    /// <summary>
    /// K 键。
    /// </summary>
    K = 0x0E,

    /// <summary>
    /// L 键。
    /// </summary>
    L = 0x0F,

    /// <summary>
    /// M 键。
    /// </summary>
    M = 0x10,

    /// <summary>
    /// N 键。
    /// </summary>
    N = 0x11,

    /// <summary>
    /// O 键。
    /// </summary>
    O = 0x12,

    /// <summary>
    /// P 键。
    /// </summary>
    P = 0x13,

    /// <summary>
    /// Q 键。
    /// </summary>
    Q = 0x14,

    /// <summary>
    /// R 键。
    /// </summary>
    R = 0x15,

    /// <summary>
    /// S 键。
    /// </summary>
    S = 0x16,

    /// <summary>
    /// T 键。
    /// </summary>
    T = 0x17,

    /// <summary>
    /// U 键。
    /// </summary>
    U = 0x18,

    /// <summary>
    /// V 键。
    /// </summary>
    V = 0x19,

    /// <summary>
    /// W 键。
    /// </summary>
    W = 0x1A,

    /// <summary>
    /// X 键。
    /// </summary>
    X = 0x1B,

    /// <summary>
    /// Y 键。
    /// </summary>
    Y = 0x1C,

    /// <summary>
    /// Z 键。
    /// </summary>
    Z = 0x1D,

    /// <summary>
    /// 数字 1 键。
    /// </summary>
    D1 = 0x1E,

    /// <summary>
    /// 数字 2 键。
    /// </summary>
    D2 = 0x1F,

    /// <summary>
    /// 数字 3 键。
    /// </summary>
    D3 = 0x20,

    /// <summary>
    /// 数字 4 键。
    /// </summary>
    D4 = 0x21,

    /// <summary>
    /// 数字 5 键。
    /// </summary>
    D5 = 0x22,

    /// <summary>
    /// 数字 6 键。
    /// </summary>
    D6 = 0x23,

    /// <summary>
    /// 数字 7 键。
    /// </summary>
    D7 = 0x24,

    /// <summary>
    /// 数字 8 键。
    /// </summary>
    D8 = 0x25,

    /// <summary>
    /// 数字 9 键。
    /// </summary>
    D9 = 0x26,

    /// <summary>
    /// 数字 0 键。
    /// </summary>
    D0 = 0x27,

    /// <summary>
    /// 回车键。
    /// </summary>
    Enter = 0x28,

    /// <summary>
    /// Esc 键。
    /// </summary>
    Escape = 0x29,

    /// <summary>
    /// 退格键。
    /// </summary>
    Backspace = 0x2A,

    /// <summary>
    /// Tab 键。
    /// </summary>
    Tab = 0x2B,

    /// <summary>
    /// 空格键。
    /// </summary>
    Space = 0x2C,

    /// <summary>
    /// 减号/连字符键 (-)。
    /// </summary>
    Minus = 0x2D,

    /// <summary>
    /// 等号键 (=)。
    /// </summary>
    Equal = 0x2E,

    /// <summary>
    /// 左方括号键 ([)。
    /// </summary>
    LeftBracket = 0x2F,

    /// <summary>
    /// 右方括号键 (])。
    /// </summary>
    RightBracket = 0x30,

    /// <summary>
    /// 反斜杠键 (\)。
    /// </summary>
    Backslash = 0x31,

    /// <summary>
    /// 非美式键盘井号键 (#)。
    /// </summary>
    NonUsHash = 0x32,

    /// <summary>
    /// 分号键 (;)。
    /// </summary>
    Semicolon = 0x33,

    /// <summary>
    /// 单引号键 (')。
    /// </summary>
    Apostrophe = 0x34,

    /// <summary>
    /// 重音符/波浪号键 (`)。
    /// </summary>
    Grave = 0x35,

    /// <summary>
    /// 逗号键 (,)。
    /// </summary>
    Comma = 0x36,

    /// <summary>
    /// 句号键 (.)。
    /// </summary>
    Period = 0x37,

    /// <summary>
    /// 斜杠键 (/)。
    /// </summary>
    Slash = 0x38,

    /// <summary>
    /// 大写锁定键 (Caps Lock)。
    /// </summary>
    CapsLock = 0x39,

    /// <summary>
    /// F1 键。
    /// </summary>
    F1 = 0x3A,

    /// <summary>
    /// F2 键。
    /// </summary>
    F2 = 0x3B,

    /// <summary>
    /// F3 键。
    /// </summary>
    F3 = 0x3C,

    /// <summary>
    /// F4 键。
    /// </summary>
    F4 = 0x3D,

    /// <summary>
    /// F5 键。
    /// </summary>
    F5 = 0x3E,

    /// <summary>
    /// F6 键。
    /// </summary>
    F6 = 0x3F,

    /// <summary>
    /// F7 键。
    /// </summary>
    F7 = 0x40,

    /// <summary>
    /// F8 键。
    /// </summary>
    F8 = 0x41,

    /// <summary>
    /// F9 键。
    /// </summary>
    F9 = 0x42,

    /// <summary>
    /// F10 键。
    /// </summary>
    F10 = 0x43,

    /// <summary>
    /// F11 键。
    /// </summary>
    F11 = 0x44,

    /// <summary>
    /// F12 键。
    /// </summary>
    F12 = 0x45,

    /// <summary>
    /// Print Screen 键。
    /// </summary>
    PrintScreen = 0x46,

    /// <summary>
    /// Scroll Lock 键。
    /// </summary>
    ScrollLock = 0x47,

    /// <summary>
    /// Pause / Break 键。
    /// </summary>
    Pause = 0x48,

    /// <summary>
    /// Insert 键。
    /// </summary>
    Insert = 0x49,

    /// <summary>
    /// Home 键。
    /// </summary>
    Home = 0x4A,

    /// <summary>
    /// PageUp 键。
    /// </summary>
    PageUp = 0x4B,

    /// <summary>
    /// Delete 键。
    /// </summary>
    Delete = 0x4C,

    /// <summary>
    /// End 键。
    /// </summary>
    End = 0x4D,

    /// <summary>
    /// PageDown 键。
    /// </summary>
    PageDown = 0x4E,

    /// <summary>
    /// 右方向键。
    /// </summary>
    Right = 0x4F,

    /// <summary>
    /// 左方向键。
    /// </summary>
    Left = 0x50,

    /// <summary>
    /// 下方向键。
    /// </summary>
    Down = 0x51,

    /// <summary>
    /// 上方向键。
    /// </summary>
    Up = 0x52,

    /// <summary>
    /// 小键盘 Num Lock 键。
    /// </summary>
    NumLock = 0x53,

    /// <summary>
    /// 小键盘除号键 (/)。
    /// </summary>
    KeypadDivide = 0x54,

    /// <summary>
    /// 小键盘乘号键 (*)。
    /// </summary>
    KeypadMultiply = 0x55,

    /// <summary>
    /// 小键盘减号键 (-)。
    /// </summary>
    KeypadSubtract = 0x56,

    /// <summary>
    /// 小键盘加号键 (+)。
    /// </summary>
    KeypadAdd = 0x57,

    /// <summary>
    /// 小键盘回车键。
    /// </summary>
    KeypadEnter = 0x58,

    /// <summary>
    /// 小键盘 1 键。
    /// </summary>
    Keypad1 = 0x59,

    /// <summary>
    /// 小键盘 2 键。
    /// </summary>
    Keypad2 = 0x5A,

    /// <summary>
    /// 小键盘 3 键。
    /// </summary>
    Keypad3 = 0x5B,

    /// <summary>
    /// 小键盘 4 键。
    /// </summary>
    Keypad4 = 0x5C,

    /// <summary>
    /// 小键盘 5 键。
    /// </summary>
    Keypad5 = 0x5D,

    /// <summary>
    /// 小键盘 6 键。
    /// </summary>
    Keypad6 = 0x5E,

    /// <summary>
    /// 小键盘 7 键。
    /// </summary>
    Keypad7 = 0x5F,

    /// <summary>
    /// 小键盘 8 键。
    /// </summary>
    Keypad8 = 0x60,

    /// <summary>
    /// 小键盘 9 键。
    /// </summary>
    Keypad9 = 0x61,

    /// <summary>
    /// 小键盘 0 键。
    /// </summary>
    Keypad0 = 0x62,

    /// <summary>
    /// 小键盘小数点键 (.)。
    /// </summary>
    KeypadPeriod = 0x63,

    /// <summary>
    /// 非美式键盘反斜杠键 (\)。
    /// </summary>
    NonUsBackslash = 0x64,

    /// <summary>
    /// 应用程序菜单键 (Menu / Context)。
    /// </summary>
    Application = 0x65,

    /// <summary>
    /// 电源键。
    /// </summary>
    Power = 0x66,

    /// <summary>
    /// 小键盘等号键 (=)。
    /// </summary>
    KeypadEqual = 0x67,

    /// <summary>
    /// F13 键。
    /// </summary>
    F13 = 0x68,

    /// <summary>
    /// F14 键。
    /// </summary>
    F14 = 0x69,

    /// <summary>
    /// F15 键。
    /// </summary>
    F15 = 0x6A,

    /// <summary>
    /// F16 键。
    /// </summary>
    F16 = 0x6B,

    /// <summary>
    /// F17 键。
    /// </summary>
    F17 = 0x6C,

    /// <summary>
    /// F18 键。
    /// </summary>
    F18 = 0x6D,

    /// <summary>
    /// F19 键。
    /// </summary>
    F19 = 0x6E,

    /// <summary>
    /// F20 键。
    /// </summary>
    F20 = 0x6F,

    /// <summary>
    /// F21 键。
    /// </summary>
    F21 = 0x70,

    /// <summary>
    /// F22 键。
    /// </summary>
    F22 = 0x71,

    /// <summary>
    /// F23 键。
    /// </summary>
    F23 = 0x72,

    /// <summary>
    /// F24 键。
    /// </summary>
    F24 = 0x73,

    /// <summary>
    /// Execute 键。
    /// </summary>
    Execute = 0x74,

    /// <summary>
    /// Help 键。
    /// </summary>
    Help = 0x75,

    /// <summary>
    /// Menu 键。
    /// </summary>
    Menu = 0x76,

    /// <summary>
    /// Select 键。
    /// </summary>
    Select = 0x77,

    /// <summary>
    /// Stop 键。
    /// </summary>
    Stop = 0x78,

    /// <summary>
    /// Again 键。
    /// </summary>
    Again = 0x79,

    /// <summary>
    /// Undo 键。
    /// </summary>
    Undo = 0x7A,

    /// <summary>
    /// Cut 键。
    /// </summary>
    Cut = 0x7B,

    /// <summary>
    /// Copy 键。
    /// </summary>
    Copy = 0x7C,

    /// <summary>
    /// Paste 键。
    /// </summary>
    Paste = 0x7D,

    /// <summary>
    /// Find 键。
    /// </summary>
    Find = 0x7E,

    /// <summary>
    /// 静音键。
    /// </summary>
    Mute = 0x7F,

    /// <summary>
    /// 音量加键。
    /// </summary>
    VolumeUp = 0x80,

    /// <summary>
    /// 音量减键。
    /// </summary>
    VolumeDown = 0x81,

    /// <summary>
    /// 左 Control 键。
    /// </summary>
    LeftControl = 0xE0,

    /// <summary>
    /// 左 Shift 键。
    /// </summary>
    LeftShift = 0xE1,

    /// <summary>
    /// 左 Alt 键。
    /// </summary>
    LeftAlt = 0xE2,

    /// <summary>
    /// 左 Super (Windows / Command) 键。
    /// </summary>
    LeftSuper = 0xE3,

    /// <summary>
    /// 右 Control 键。
    /// </summary>
    RightControl = 0xE4,

    /// <summary>
    /// 右 Shift 键。
    /// </summary>
    RightShift = 0xE5,

    /// <summary>
    /// 右 Alt 键。
    /// </summary>
    RightAlt = 0xE6,

    /// <summary>
    /// 右 Super (Windows / Command) 键。
    /// </summary>
    RightSuper = 0xE7,
}
