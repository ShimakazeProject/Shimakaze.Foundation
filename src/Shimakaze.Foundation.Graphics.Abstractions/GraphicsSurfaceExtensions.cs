using System;

using SkiaSharp;

namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 提供 <see cref="IGraphicsSurface"/> 的便捷绘制扩展方法。
/// </summary>
public static class GraphicsSurfaceExtensions
{
    /// <summary>
    /// 使用指定绘制回调执行一次完整的帧绘制与呈现。
    /// </summary>
    /// <param name="surface">目标图形渲染表面。</param>
    /// <param name="draw">接收当前帧 <see cref="SKCanvas"/> 的绘制回调。</param>
    public static void Render(this IGraphicsSurface surface, Action<SKCanvas> draw)
    {
        using var frame = surface.BeginFrame();
        if (frame is null)
            return;

        draw(frame.Canvas);
        frame.Present();
    }
}