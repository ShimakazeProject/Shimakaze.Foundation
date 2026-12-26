using Shimakaze.Foundation.Media;

namespace Shimakaze.Foundation.Rendering;

/// <summary>
/// 描述控件或浮层的投影参数（偏移、模糊半径、阴影颜色与外扩半径）。
/// </summary>
/// <param name="OffsetX">阴影水平偏移量（逻辑像素）。</param>
/// <param name="OffsetY">阴影垂直偏移量（逻辑像素）。</param>
/// <param name="BlurRadius">阴影高斯模糊标准差（逻辑像素）。</param>
/// <param name="Color">阴影颜色（含透明度）。</param>
/// <param name="Spread">阴影外扩半径（逻辑像素，可为负值）。</param>
public readonly record struct BoxShadow(
    double OffsetX,
    double OffsetY,
    double BlurRadius,
    Color Color,
    double Spread = 0)
{
    /// <summary>
    /// 获取一个值，指示该阴影是否可见。
    /// </summary>
    public bool IsVisible => Color.A > 0 && (BlurRadius > 0 || OffsetX is not 0 || OffsetY is not 0 || Spread > 0);
}