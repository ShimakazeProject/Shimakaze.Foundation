using Shimakaze.Foundation.Controls;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示可容纳多个子元素并通过 <see cref="Children"/> 集合自动同步视觉树父子关系的容器基类。
/// </summary>
public abstract class ChildrenElement : UIElement
{
    /// <summary>
    /// 初始化 <see cref="ChildrenElement"/> 类的新实例，并建立 <see cref="Children"/> 与视觉树的同步钩子。
    /// </summary>
    protected ChildrenElement()
        => Children = new(
            OnChildAdded,
            OnChildRemoved,
            OnChildrenCleared);

    /// <summary>
    /// 获取当前容器包含的子元素集合。
    /// </summary>
    public UIElementCollection Children { get; }

    /// <summary>
    /// 当子元素加入 <see cref="Children"/> 集合时调用；默认将其附加到视觉树。
    /// </summary>
    protected virtual void OnChildAdded(UIElement child) => AddVisualChild(child);

    /// <summary>
    /// 当子元素从 <see cref="Children"/> 集合移除时调用；默认将其从视觉树分离。
    /// </summary>
    protected virtual void OnChildRemoved(UIElement child) => RemoveVisualChild(child);

    /// <summary>
    /// 当 <see cref="Children"/> 集合被清空时调用；默认移除全部视觉子节点。
    /// </summary>
    protected virtual void OnChildrenCleared() => ClearVisualChildren();
}