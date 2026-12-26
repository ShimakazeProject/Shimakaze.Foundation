using System;

using SkiaSharp;

namespace Shimakaze.Foundation.Media;

/// <summary>
/// 表示可由 <c>Path</c> 控件绘制的矢量路径几何图形，支持解析标准 SVG 路径语法。
/// </summary>
public sealed class PathGeometry : IDisposable
{
    private SKPath? _path;
    private bool _disposed;

    private PathGeometry(SKPath path)
    {
        _path = path;
        var bounds = path.TightBounds;
        Bounds = new(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
    }

    /// <summary>
    /// 获取路径的紧致逻辑包围盒。
    /// </summary>
    public Rect Bounds { get; }

    /// <summary>
    /// 解析标准 SVG 路径数据字符串（例如 <c>"M 10,10 L 90,10 L 50,80 Z"</c>）并创建 <see cref="PathGeometry"/>。
    /// </summary>
    public static PathGeometry Parse(string svgPathData)
    {
        var path = SKPath.ParseSvgPathData(svgPathData)
            ?? throw new FormatException($"无效的 SVG 路径数据：{svgPathData}");
        return new(path);
    }

    /// <summary>
    /// 获取底层 Skia 路径实例。
    /// </summary>
    internal SKPath? GetSkiaPath() => _disposed ? null : _path;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _path?.Dispose();
        _path = null;
    }
}