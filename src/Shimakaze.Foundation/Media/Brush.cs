using System;
using System.Collections.Generic;

using SkiaSharp;

namespace Shimakaze.Foundation.Media;

/// <summary>
/// 表示用于填充区域或绘制描边的画刷抽象基类。
/// </summary>
public abstract class Brush
{
    /// <summary>
    /// 获取或设置画刷的不透明度（范围 <c>0.0</c> 到 <c>1.0</c>）。
    /// </summary>
    public double Opacity
    {
        get;
        set => field = Math.Clamp(value, 0, 1);
    } = 1.0;

    /// <summary>
    /// 将当前画刷的着色配置应用到目标 <see cref="SKPaint"/>，并返回需要在绘制结束后释放的临时资源（如有）。
    /// </summary>
    internal abstract IDisposable? ApplyToPaint(SKPaint paint, Rect bounds);

    /// <summary>
    /// 支持从 <see cref="Color"/> 隐式转换为 <see cref="SolidColorBrush"/>，简化 C# 代码书写。
    /// </summary>
    public static implicit operator Brush(Color color) => new SolidColorBrush(color);
}

/// <summary>
/// 使用单一纯色填充或描边的画刷。
/// </summary>
/// <param name="color">纯色值。</param>
public sealed class SolidColorBrush(Color color) : Brush
{
    /// <summary>
    /// 获取或设置画刷颜色。
    /// </summary>
    public Color Color { get; set; } = color;

    /// <inheritdoc />
    internal override IDisposable? ApplyToPaint(SKPaint paint, Rect bounds)
    {
        byte alpha = (byte)Math.Round(Color.A * Opacity);
        paint.Shader = null;
        paint.Color = new(Color.R, Color.G, Color.B, alpha);
        return null;
    }

    /// <summary>
    /// 支持从 <see cref="Color"/> 隐式转换为 <see cref="SolidColorBrush"/>。
    /// </summary>
    public static implicit operator SolidColorBrush(Color color) => new(color);
}

/// <summary>
/// 表示渐变画刷中的一个颜色停靠点。
/// </summary>
/// <param name="Color">停靠点颜色。</param>
/// <param name="Offset">归一化位置（范围 <c>0.0</c> 到 <c>1.0</c>）。</param>
public readonly record struct GradientStop(Color Color, double Offset);

/// <summary>
/// 沿相对起止点线性插值颜色的渐变画刷。
/// </summary>
public sealed class LinearGradientBrush : Brush
{
    /// <summary>
    /// 获取或设置渐变起点（相对于绘制边界的归一化坐标，默认 <c>(0, 0)</c>）。
    /// </summary>
    public Point StartPoint { get; set; } = new(0, 0);

    /// <summary>
    /// 获取或设置渐变终点（相对于绘制边界的归一化坐标，默认 <c>(1, 1)</c>）。
    /// </summary>
    public Point EndPoint { get; set; } = new(1, 1);

    /// <summary>
    /// 获取渐变停靠点集合。
    /// </summary>
    public IList<GradientStop> GradientStops { get; } = [];

    /// <inheritdoc />
    internal override IDisposable? ApplyToPaint(SKPaint paint, Rect bounds)
    {
        if (GradientStops.Count is 0)
        {
            paint.Shader = null;
            paint.Color = SKColors.Transparent;
            return null;
        }

        var colors = new SKColor[GradientStops.Count];
        float[] positions = new float[GradientStops.Count];
        for (int i = 0; i < GradientStops.Count; i++)
        {
            var stop = GradientStops[i];
            byte alpha = (byte)Math.Round(stop.Color.A * Opacity);
            colors[i] = new(stop.Color.R, stop.Color.G, stop.Color.B, alpha);
            positions[i] = (float)Math.Clamp(stop.Offset, 0, 1);
        }

        SKPoint start = new(
            (float)(bounds.X + (bounds.Width * StartPoint.X)),
            (float)(bounds.Y + (bounds.Height * StartPoint.Y)));
        SKPoint end = new(
            (float)(bounds.X + (bounds.Width * EndPoint.X)),
            (float)(bounds.Y + (bounds.Height * EndPoint.Y)));

        var shader = SKShader.CreateLinearGradient(start, end, colors, positions, SKShaderTileMode.Clamp);
        paint.Color = SKColors.White;
        paint.Shader = shader;
        return shader;
    }
}

/// <summary>
/// 从相对圆心向外径向插值颜色的渐变画刷。
/// </summary>
public sealed class RadialGradientBrush : Brush
{
    /// <summary>
    /// 获取或设置渐变圆心（相对于绘制边界的归一化坐标，默认 <c>(0.5, 0.5)</c>）。
    /// </summary>
    public Point Center { get; set; } = new(0.5, 0.5);

    /// <summary>
    /// 获取或设置渐变半径比例（相对于绘制边界最小边长，默认 <c>0.5</c>）。
    /// </summary>
    public double Radius { get; set; } = 0.5;

    /// <summary>
    /// 获取渐变停靠点集合。
    /// </summary>
    public IList<GradientStop> GradientStops { get; } = [];

    /// <inheritdoc />
    internal override IDisposable? ApplyToPaint(SKPaint paint, Rect bounds)
    {
        if (GradientStops.Count is 0)
        {
            paint.Shader = null;
            paint.Color = SKColors.Transparent;
            return null;
        }

        var colors = new SKColor[GradientStops.Count];
        float[] positions = new float[GradientStops.Count];
        for (int i = 0; i < GradientStops.Count; i++)
        {
            var stop = GradientStops[i];
            byte alpha = (byte)Math.Round(stop.Color.A * Opacity);
            colors[i] = new(stop.Color.R, stop.Color.G, stop.Color.B, alpha);
            positions[i] = (float)Math.Clamp(stop.Offset, 0, 1);
        }

        SKPoint center = new(
            (float)(bounds.X + (bounds.Width * Center.X)),
            (float)(bounds.Y + (bounds.Height * Center.Y)));
        float radius = (float)Math.Max(0.5, Math.Min(bounds.Width, bounds.Height) * Radius);

        var shader = SKShader.CreateRadialGradient(center, radius, colors, positions, SKShaderTileMode.Clamp);
        paint.Color = SKColors.White;
        paint.Shader = shader;
        return shader;
    }
}