namespace Shimakaze.Foundation;

/// <summary>
/// 表示视觉树根节点（通常为窗口宿主）向后代元素提供的调度与输入捕获服务。
/// </summary>
internal interface IVisualRoot
{
    /// <summary>
    /// 获取当前持有指针捕获的元素。
    /// </summary>
    UIElement? CapturedElement { get; }

    /// <summary>
    /// 获取当前拥有键盘焦点的元素。
    /// </summary>
    UIElement? FocusedElement { get; }

    /// <summary>
    /// 请求在下一帧执行批量布局更新与重绘。
    /// </summary>
    void ScheduleLayout();

    /// <summary>
    /// 请求在下一帧重新录制场景并提交渲染。
    /// </summary>
    void ScheduleRender();

    /// <summary>
    /// 将指针输入捕获到指定元素。
    /// </summary>
    void CapturePointer(UIElement element);

    /// <summary>
    /// 释放指定元素的指针输入捕获。
    /// </summary>
    void ReleasePointerCapture(UIElement element);

    /// <summary>
    /// 将键盘焦点设置到指定元素；传入 <see langword="null"/> 可清除当前焦点。
    /// </summary>
    bool SetFocus(UIElement? element);

    /// <summary>
    /// 更新底层平台窗口的输入法（IME）候选框参考位置（窗口客户区逻辑坐标）。
    /// </summary>
    void UpdateImePosition(Point windowPosition);

    /// <summary>
    /// 设置底层平台窗口是否启用输入法（IME）。
    /// </summary>
    void SetImeEnabled(bool enabled);
}