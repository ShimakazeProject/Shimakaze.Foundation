using System;
using System.IO;

using SkiaSharp;

namespace Shimakaze.Foundation.Media;

/// <summary>
/// 指定图像或矢量图形在目标边界矩形内的缩放适配策略。
/// </summary>
public enum Stretch : byte
{
    /// <summary>
    /// 保持原始内容尺寸，不进行缩放。
    /// </summary>
    None,

    /// <summary>
    /// 非等比拉伸以完全填满目标区域。
    /// </summary>
    Fill,

    /// <summary>
    /// 等比缩放以完整显示在目标区域内（可能留白）。
    /// </summary>
    Uniform,

    /// <summary>
    /// 等比缩放以完全填满目标区域（超出部分将被裁剪）。
    /// </summary>
    UniformToFill,
}

/// <summary>
/// 指定媒体内容允许缩放的方向限制。
/// </summary>
public enum StretchDirection : byte
{
    /// <summary>
    /// 仅当内容小于目标区域时允许放大。
    /// </summary>
    UpOnly,

    /// <summary>
    /// 仅当内容大于目标区域时允许缩小。
    /// </summary>
    DownOnly,

    /// <summary>
    /// 允许放大与缩小。
    /// </summary>
    Both,
}

/// <summary>
/// 表示可由 <c>Image</c> 控件或 <c>DrawingContext</c> 绘制的图像源抽象基类。
/// </summary>
public abstract class ImageSource : IDisposable
{
    /// <summary>
    /// 获取图像的物理像素宽度。
    /// </summary>
    public abstract int PixelWidth { get; }

    /// <summary>
    /// 获取图像的物理像素高度。
    /// </summary>
    public abstract int PixelHeight { get; }

    /// <summary>
    /// 获取图像的逻辑尺寸（DIP）。
    /// </summary>
    public virtual Size Size => new(PixelWidth, PixelHeight);

    /// <summary>
    /// 获取底层只读 Skia 图像句柄。
    /// </summary>
    internal abstract SKImage? GetSkiaImage();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放托管与非托管图像资源。
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
    }
}

/// <summary>
/// 表示基于不可变 <see cref="SKImage"/> 的跨平台位图图像资源，可在 UI 线程与独立渲染线程间安全共享。
/// </summary>
public sealed class Bitmap : ImageSource
{
    private SKImage? _image;
    private bool _disposed;

    private Bitmap(SKImage image)
    {
        _image = image;
        PixelWidth = image.Width;
        PixelHeight = image.Height;
    }

    /// <inheritdoc />
    public override int PixelWidth { get; }

    /// <inheritdoc />
    public override int PixelHeight { get; }

    /// <summary>
    /// 从本地图像文件（PNG / JPEG / WebP 等）解码创建 <see cref="Bitmap"/>。
    /// </summary>
    public static Bitmap FromFile(string path)
    {
        using var data = SKData.Create(path)
            ?? throw new FileNotFoundException($"无法读取图像文件：{path}", path);
        var image = SKImage.FromEncodedData(data)
            ?? throw new InvalidDataException($"无法解码图像文件：{path}");
        return new(image);
    }

    /// <summary>
    /// 从编码字节流解码创建 <see cref="Bitmap"/>。
    /// </summary>
    public static Bitmap FromStream(Stream stream)
    {
        using var data = SKData.Create(stream)
            ?? throw new InvalidDataException("无法从流中读取图像数据。");
        var image = SKImage.FromEncodedData(data)
            ?? throw new InvalidDataException("无法解码流中的图像数据。");
        return new(image);
    }

    /// <summary>
    /// 从编码字节切片（PNG / JPEG / WebP 等）解码创建 <see cref="Bitmap"/>。
    /// </summary>
    public static Bitmap FromBytes(ReadOnlySpan<byte> encodedBytes)
    {
        using var data = SKData.CreateCopy(encodedBytes);
        var image = SKImage.FromEncodedData(data)
            ?? throw new InvalidDataException("无法解码字节切片中的图像数据。");
        return new(image);
    }

    /// <summary>
    /// 从原始 RGBA8888 像素缓冲创建 <see cref="Bitmap"/>。
    /// </summary>
    public static Bitmap FromRgbaPixels(ReadOnlySpan<byte> rgbaPixels, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        int expectedBytes = width * height * 4;
        if (rgbaPixels.Length < expectedBytes)
            throw new ArgumentException($"像素缓冲长度不足，期望至少 {expectedBytes} 字节，实际 {rgbaPixels.Length} 字节。", nameof(rgbaPixels));

        SKImageInfo info = new(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var data = SKData.CreateCopy(rgbaPixels[..expectedBytes]);
        var image = SKImage.FromPixels(info, data, width * 4)
            ?? throw new InvalidOperationException("无法从 RGBA8888 像素缓冲创建图像。");
        return new(image);
    }

    /// <inheritdoc />
    internal override SKImage? GetSkiaImage() => _disposed ? null : _image;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _image?.Dispose();
            _image = null;
        }

        base.Dispose(disposing);
    }
}