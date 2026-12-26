using System;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Input;

/// <summary>
/// 为指针移动与悬停事件提供数据。
/// </summary>
/// <param name="windowPosition">指针相对于窗口客户区的逻辑坐标。</param>
/// <param name="localPosition">指针相对于目标元素自身局部坐标系的逻辑坐标。</param>
/// <param name="modifiers">事件发生时按下的键盘修饰键。</param>
public class PointerEventArgs(Point windowPosition, Point localPosition, KeyModifiers modifiers) : EventArgs
{
    /// <summary>
    /// 获取指针相对于窗口客户区的逻辑坐标。
    /// </summary>
    public Point WindowPosition { get; } = windowPosition;

    /// <summary>
    /// 获取指针相对于目标元素左上角的逻辑坐标。
    /// </summary>
    public Point LocalPosition { get; } = localPosition;

    /// <summary>
    /// 获取事件发生时按下的键盘修饰键。
    /// </summary>
    public KeyModifiers Modifiers { get; } = modifiers;

    /// <summary>
    /// 获取或设置一个值，指示该事件是否已被处理。
    /// </summary>
    public bool Handled { get; set; }
}

/// <summary>
/// 为指针按键按下与释放事件提供数据。
/// </summary>
/// <param name="button">触发事件的鼠标按键。</param>
/// <param name="windowPosition">指针相对于窗口客户区的逻辑坐标。</param>
/// <param name="localPosition">指针相对于目标元素自身局部坐标系的逻辑坐标。</param>
/// <param name="modifiers">事件发生时按下的键盘修饰键。</param>
public sealed class PointerButtonEventArgs(
    MouseButton button,
    Point windowPosition,
    Point localPosition,
    KeyModifiers modifiers)
    : PointerEventArgs(windowPosition, localPosition, modifiers)
{
    /// <summary>
    /// 获取触发事件的鼠标按键。
    /// </summary>
    public MouseButton Button { get; } = button;
}

/// <summary>
/// 为鼠标滚轮滚动事件提供数据。
/// </summary>
/// <param name="deltaX">水平滚动增量。</param>
/// <param name="deltaY">垂直滚动增量（向上滚通常为正，向下滚通常为负）。</param>
/// <param name="windowPosition">指针相对于窗口客户区的逻辑坐标。</param>
/// <param name="localPosition">指针相对于目标元素自身局部坐标系的逻辑坐标。</param>
/// <param name="modifiers">事件发生时按下的键盘修饰键。</param>
public sealed class PointerWheelEventArgs(
    double deltaX,
    double deltaY,
    Point windowPosition,
    Point localPosition,
    KeyModifiers modifiers)
    : PointerEventArgs(windowPosition, localPosition, modifiers)
{
    /// <summary>
    /// 获取水平滚动增量。
    /// </summary>
    public double DeltaX { get; } = deltaX;

    /// <summary>
    /// 获取垂直滚动增量。
    /// </summary>
    public double DeltaY { get; } = deltaY;
}