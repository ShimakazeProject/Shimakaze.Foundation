namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示与 DPI 无关的逻辑坐标点。
/// </summary>
/// <param name="X">逻辑 X 坐标。</param>
/// <param name="Y">逻辑 Y 坐标。</param>
public readonly record struct LogicalPoint(double X, double Y);

/// <summary>
/// 表示与 DPI 无关的逻辑尺寸。
/// </summary>
/// <param name="Width">逻辑宽度。</param>
/// <param name="Height">逻辑高度。</param>
public readonly record struct LogicalSize(double Width, double Height);

/// <summary>
/// 表示与 DPI 无关的逻辑矩形区域。
/// </summary>
/// <param name="X">逻辑 X 坐标。</param>
/// <param name="Y">逻辑 Y 坐标。</param>
/// <param name="Width">逻辑宽度。</param>
/// <param name="Height">逻辑高度。</param>
public readonly record struct LogicalRect(double X, double Y, double Width, double Height);

/// <summary>
/// 表示以物理像素为单位的尺寸。
/// </summary>
/// <param name="Width">像素宽度。</param>
/// <param name="Height">像素高度。</param>
public readonly record struct PixelSize(int Width, int Height);