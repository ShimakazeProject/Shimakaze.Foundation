using System;

namespace Shimakaze.Foundation.Windowing.Input;

/// <summary>
/// 为键盘按键事件提供数据。
/// </summary>
/// <param name="key">触发事件的按键。</param>
/// <param name="modifiers">当前按下的修饰键组合。</param>
/// <param name="isRepeat">指示是否为按住不放产生的重复触发。</param>
/// <param name="source">产生该事件的输入模式。</param>
public sealed class KeyEventArgs(Key key, KeyModifiers modifiers, bool isRepeat = false, InputMode source = InputMode.Standard) : EventArgs
{
    /// <summary>
    /// 获取触发事件的按键。
    /// </summary>
    public Key Key { get; } = key;

    /// <summary>
    /// 获取当前按下的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取一个值，该值指示是否为按住不放产生的重复触发。
    /// </summary>
    public bool IsRepeat { get; } = isRepeat;

    /// <summary>
    /// 获取产生该事件的输入模式（标准输入或原始输入）。
    /// </summary>
    public InputMode Source { get; } = source;
}

/// <summary>
/// 为鼠标按键事件提供数据。
/// </summary>
/// <param name="button">触发事件的鼠标按键。</param>
/// <param name="position">事件发生时鼠标相对于窗口客户区的坐标。</param>
/// <param name="modifiers">当前按下的修饰键组合。</param>
/// <param name="source">产生该事件的输入模式。</param>
public sealed class MouseButtonEventArgs(MouseButton button, LogicalPoint position, KeyModifiers modifiers, InputMode source = InputMode.Standard) : EventArgs
{
    /// <summary>
    /// 获取触发事件的鼠标按键。
    /// </summary>
    public MouseButton Button { get; } = button;

    /// <summary>
    /// 获取事件发生时鼠标相对于窗口客户区的逻辑坐标。
    /// </summary>
    public LogicalPoint Position { get; } = position;

    /// <summary>
    /// 获取当前按下的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取产生该事件的输入模式（标准输入或原始输入）。
    /// </summary>
    public InputMode Source { get; } = source;
}

/// <summary>
/// 为鼠标移动事件提供数据。
/// </summary>
/// <param name="position">鼠标相对于窗口客户区的新坐标。</param>
/// <param name="modifiers">当前按下的修饰键组合。</param>
/// <param name="deltaX">水平相对位移（原始输入模式下有效）。</param>
/// <param name="deltaY">垂直相对位移（原始输入模式下有效）。</param>
/// <param name="source">产生该事件的输入模式。</param>
public sealed class MouseMoveEventArgs(LogicalPoint position, KeyModifiers modifiers, float deltaX = 0, float deltaY = 0, InputMode source = InputMode.Standard) : EventArgs
{
    /// <summary>
    /// 获取鼠标相对于窗口客户区的新逻辑坐标。
    /// </summary>
    public LogicalPoint Position { get; } = position;

    /// <summary>
    /// 获取当前按下的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取水平相对位移（原始输入模式下有效）。
    /// </summary>
    public float DeltaX { get; } = deltaX;

    /// <summary>
    /// 获取垂直相对位移（原始输入模式下有效）。
    /// </summary>
    public float DeltaY { get; } = deltaY;

    /// <summary>
    /// 获取产生该事件的输入模式（标准输入或原始输入）。
    /// </summary>
    public InputMode Source { get; } = source;
}

/// <summary>
/// 为鼠标滚轮事件提供数据。
/// </summary>
/// <param name="position">事件发生时鼠标相对于窗口客户区的坐标。</param>
/// <param name="deltaX">水平滚动增量。</param>
/// <param name="deltaY">垂直滚动增量。</param>
/// <param name="modifiers">当前按下的修饰键组合。</param>
/// <param name="source">产生该事件的输入模式。</param>
public sealed class MouseWheelEventArgs(LogicalPoint position, float deltaX, float deltaY, KeyModifiers modifiers, InputMode source = InputMode.Standard) : EventArgs
{
    /// <summary>
    /// 获取事件发生时鼠标相对于窗口客户区的逻辑坐标。
    /// </summary>
    public LogicalPoint Position { get; } = position;

    /// <summary>
    /// 获取水平滚动增量。
    /// </summary>
    public float DeltaX { get; } = deltaX;

    /// <summary>
    /// 获取垂直滚动增量。
    /// </summary>
    public float DeltaY { get; } = deltaY;

    /// <summary>
    /// 获取当前按下的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取产生该事件的输入模式（标准输入或原始输入）。
    /// </summary>
    public InputMode Source { get; } = source;
}

/// <summary>
/// 为文本输入事件提供数据（已处理键盘布局与 IME 输入法组合）。
/// </summary>
/// <param name="text">输入的文本内容。</param>
public sealed class TextInputEventArgs(string text) : EventArgs
{
    /// <summary>
    /// 获取输入的文本内容。
    /// </summary>
    public string Text { get; } = text;
}