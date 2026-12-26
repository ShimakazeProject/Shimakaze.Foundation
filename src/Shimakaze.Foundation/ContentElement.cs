namespace Shimakaze.Foundation;

/// <summary>
/// 表示可承载单个 <see cref="Content"/> 子元素的 UI 控件基类，统一维护内容变更时的视觉树挂载与默认测量/排列逻辑。
/// </summary>
public abstract class ContentElement : UIElement
{
    /// <summary>
    /// 获取或设置当前元素承载的单个内容元素。
    /// </summary>
    public UIElement? Content
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            var oldContent = field;
            field = value;
            OnContentChanged(oldContent, value);
        }
    }

    /// <summary>
    /// 当 <see cref="Content"/> 发生变更时调用；默认实现自动同步视觉子节点，派生类可重写以自定义挂载或动效行为。
    /// </summary>
    protected virtual void OnContentChanged(UIElement? oldContent, UIElement? newContent)
    {
        if (oldContent is not null)
            RemoveVisualChild(oldContent);

        if (newContent is not null)
            AddVisualChild(newContent);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Content is null || !Content.IsVisible)
            return Size.Empty;

        Content.Measure(availableSize);
        return Content.DesiredSize;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Content is not null && Content.IsVisible)
            Content.Arrange(new(finalSize));

        return finalSize;
    }
}