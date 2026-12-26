using System;

using Shimakaze.Foundation.Media;

using SkiaSharp;

namespace Shimakaze.Foundation.Rendering;

/// <summary>
/// 表示由 UI 线程录制完成并提交给渲染线程回放的不可变帧快照。
/// </summary>
internal sealed class RenderFrame(SKPicture picture, Color background, long version) : IDisposable
{
    private bool _disposed;

    /// <summary>
    /// 获取已录制的 Skia 绘图指令集。
    /// </summary>
    public SKPicture Picture { get; } = picture;

    /// <summary>
    /// 获取帧背景清屏颜色。
    /// </summary>
    public Color Background { get; } = background;

    /// <summary>
    /// 获取单调递增的帧版本号。
    /// </summary>
    public long Version { get; } = version;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Picture.Dispose();
    }
}