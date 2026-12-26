namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 通过附加坐标属性（<c>Canvas.Left</c> / <c>Top</c> / <c>Right</c> / <c>Bottom</c>）
/// 以绝对位置精确定位子元素的布局面板。
/// </summary>
public class Canvas : Panel
{
    /// <summary>
    /// 标识子元素距画布左边缘逻辑距离的附加属性。
    /// </summary>
    public static readonly AttachedProperty<double> LeftProperty =
        FoundationProperty.RegisterAttached<Canvas, double>(
            "Left",
            double.NaN,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 标识子元素距画布顶边缘逻辑距离的附加属性。
    /// </summary>
    public static readonly AttachedProperty<double> TopProperty =
        FoundationProperty.RegisterAttached<Canvas, double>(
            "Top",
            double.NaN,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 标识子元素距画布右边缘逻辑距离的附加属性。
    /// </summary>
    public static readonly AttachedProperty<double> RightProperty =
        FoundationProperty.RegisterAttached<Canvas, double>(
            "Right",
            double.NaN,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 标识子元素距画布底边缘逻辑距离的附加属性。
    /// </summary>
    public static readonly AttachedProperty<double> BottomProperty =
        FoundationProperty.RegisterAttached<Canvas, double>(
            "Bottom",
            double.NaN,
            PropertyMetadataOptions.AffectsArrange);

    /// <summary>
    /// 读取指定元素的 <see cref="LeftProperty"/> 附加属性值。
    /// </summary>
    public static double GetLeft(ShimakazeObject element) => element.GetValue(LeftProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="LeftProperty"/> 附加属性值。
    /// </summary>
    public static void SetLeft(ShimakazeObject element, double value) => element.SetValue(LeftProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="TopProperty"/> 附加属性值。
    /// </summary>
    public static double GetTop(ShimakazeObject element) => element.GetValue(TopProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="TopProperty"/> 附加属性值。
    /// </summary>
    public static void SetTop(ShimakazeObject element, double value) => element.SetValue(TopProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="RightProperty"/> 附加属性值。
    /// </summary>
    public static double GetRight(ShimakazeObject element) => element.GetValue(RightProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="RightProperty"/> 附加属性值。
    /// </summary>
    public static void SetRight(ShimakazeObject element, double value) => element.SetValue(RightProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="BottomProperty"/> 附加属性值。
    /// </summary>
    public static double GetBottom(ShimakazeObject element) => element.GetValue(BottomProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="BottomProperty"/> 附加属性值。
    /// </summary>
    public static void SetBottom(ShimakazeObject element, double value) => element.SetValue(BottomProperty, value);

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            if (child.IsVisible)
                child.Measure(Size.Infinity);
        }

        return Size.Empty;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            var desired = child.DesiredSize;
            double x = 0;
            double y = 0;

            double left = GetLeft(child);
            if (!double.IsNaN(left))
            {
                x = left;
            }
            else
            {
                double right = GetRight(child);
                if (!double.IsNaN(right))
                    x = finalSize.Width - desired.Width - right;
            }

            double top = GetTop(child);
            if (!double.IsNaN(top))
            {
                y = top;
            }
            else
            {
                double bottom = GetBottom(child);
                if (!double.IsNaN(bottom))
                    y = finalSize.Height - desired.Height - bottom;
            }

            child.Arrange(new(x, y, desired.Width, desired.Height));
        }

        return finalSize;
    }
}