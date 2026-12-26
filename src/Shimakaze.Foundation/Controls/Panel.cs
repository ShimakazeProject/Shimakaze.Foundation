using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可容纳多个子元素并负责其布局排列的面板基类。
/// </summary>
public abstract class Panel : ChildrenElement
{
    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BackgroundProperty =
        FoundationProperty.Register<Panel, Color?>(
            nameof(Background),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 初始化 <see cref="Panel"/> 类的新实例。
    /// </summary>
    protected Panel() => ClipToBounds = true;

    /// <summary>
    /// 获取或设置面板的背景填充颜色；为 <see langword="null"/> 时不绘制背景且透明区域不拦截命中测试。
    /// </summary>
    public Color? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        if (Background is { } background)
            context.FillRectangle(new(Bounds.Size), background);
    }

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint)
        => Background is not null && base.HitTestCore(localPoint);
}