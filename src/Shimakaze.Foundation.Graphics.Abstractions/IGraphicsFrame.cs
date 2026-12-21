using System;

using SkiaSharp;

namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 表示单帧可绘制上下文，持有当前帧的 <see cref="SKCanvas"/> 并在提交后呈现到目标表面。
/// </summary>
/// <remarks>
/// 调用方应在同一线程内完成绘制并调用 <see cref="Present"/>，最后释放本实例；
/// 若在未调用 <see cref="Present"/> 的情况下释放，则放弃本次帧提交并回收临时资源。
/// </remarks>
public interface IGraphicsFrame : IDisposable
{
    /// <summary>
    /// 获取当前帧的物理像素宽度。
    /// </summary>
    int Width { get; }

    /// <summary>
    /// 获取当前帧的物理像素高度。
    /// </summary>
    int Height { get; }

    /// <summary>
    /// 获取用于向当前帧发布 2D 绘图指令的 Skia 画布。
    /// </summary>
    SKCanvas Canvas { get; }

    /// <summary>
    /// 提交当前帧的绘图指令并将其呈现到目标图形表面。
    /// </summary>
    void Present();
}