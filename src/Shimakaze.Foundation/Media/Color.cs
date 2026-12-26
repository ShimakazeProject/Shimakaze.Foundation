using SkiaSharp;

namespace Shimakaze.Foundation.Media;

/// <summary>
/// 表示以 ARGB 8 位通道编码的 sRGB 颜色值。
/// </summary>
/// <param name="A">不透明度通道（0 为完全透明，255 为完全不透明）。</param>
/// <param name="R">红色通道。</param>
/// <param name="G">绿色通道。</param>
/// <param name="B">蓝色通道。</param>
public readonly record struct Color(byte A, byte R, byte G, byte B)
{
    /// <summary>
    /// 完全透明色。
    /// </summary>
    public static readonly Color Transparent = new(0x00, 0x00, 0x00, 0x00);

    /// <summary>
    /// 纯黑色。
    /// </summary>
    public static readonly Color Black = new(0xFF, 0x00, 0x00, 0x00);

    /// <summary>
    /// 纯白色。
    /// </summary>
    public static readonly Color White = new(0xFF, 0xFF, 0xFF, 0xFF);

    /// <summary>
    /// 使用不透明 RGB 分量创建颜色。
    /// </summary>
    public static Color FromRgb(byte r, byte g, byte b) => new(0xFF, r, g, b);

    /// <summary>
    /// 使用 ARGB 分量创建颜色。
    /// </summary>
    public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);

    /// <summary>
    /// 从 32 位 <c>0xAARRGGBB</c> 十六进制整数创建颜色。
    /// </summary>
    public static Color FromUInt32(uint argb)
        => new(
            (byte)(argb >> 24),
            (byte)(argb >> 16),
            (byte)(argb >> 8),
            (byte)argb);

    /// <summary>
    /// 转换为 Skia 使用的 <see cref="SKColor"/>。
    /// </summary>
    internal SKColor ToSKColor() => new(R, G, B, A);
}