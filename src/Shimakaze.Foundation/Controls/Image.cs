using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 显示位图图像资源并支持多种拉伸适配模式的媒体控件。
/// </summary>
public class Image : UIElement
{
    /// <summary>
    /// 标识 <see cref="Source"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<ImageSource?> SourceProperty =
        FoundationProperty.Register<Image, ImageSource?>(
            nameof(Source),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Stretch"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Stretch> StretchProperty =
        FoundationProperty.Register<Image, Stretch>(
            nameof(Stretch),
            Stretch.Uniform,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="StretchDirection"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<StretchDirection> StretchDirectionProperty =
        FoundationProperty.Register<Image, StretchDirection>(
            nameof(StretchDirection),
            StretchDirection.Both,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 获取或设置要显示的图像源。
    /// </summary>
    public ImageSource? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>
    /// 获取或设置图像的拉伸适配方式（默认 <see cref="Stretch.Uniform"/>）。
    /// </summary>
    public Stretch Stretch
    {
        get => GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    /// <summary>
    /// 获取或设置允许的缩放方向限制（默认 <see cref="StretchDirection.Both"/>）。
    /// </summary>
    public StretchDirection StretchDirection
    {
        get => GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var source = Source;
        if (source is null || source.PixelWidth <= 0 || source.PixelHeight <= 0)
            return Size.Empty;

        var contentSize = source.Size;
        var (scaleX, scaleY) = ComputeScaleFactor(availableSize, contentSize, Stretch, StretchDirection);
        return new(contentSize.Width * scaleX, contentSize.Height * scaleY);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var source = Source;
        if (source is null || source.PixelWidth <= 0 || source.PixelHeight <= 0)
            return Size.Empty;

        var contentSize = source.Size;
        var (scaleX, scaleY) = ComputeScaleFactor(finalSize, contentSize, Stretch, StretchDirection);
        return new(
            Math.Min(finalSize.Width, contentSize.Width * scaleX),
            Math.Min(finalSize.Height, contentSize.Height * scaleY));
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        var source = Source;
        if (source is null || source.PixelWidth <= 0 || source.PixelHeight <= 0)
            return;

        Rect viewport = new(Bounds.Size);
        if (viewport.Width <= 0 || viewport.Height <= 0)
            return;

        var contentSize = source.Size;
        var (scaleX, scaleY) = ComputeScaleFactor(viewport.Size, contentSize, Stretch, StretchDirection);
        double drawWidth = contentSize.Width * scaleX;
        double drawHeight = contentSize.Height * scaleY;
        double offsetX = (viewport.Width - drawWidth) * 0.5;
        double offsetY = (viewport.Height - drawHeight) * 0.5;

        Rect sourceRect = new(0, 0, source.PixelWidth, source.PixelHeight);
        Rect destRect = new(offsetX, offsetY, drawWidth, drawHeight);

        using var clipScope = context.PushClip(viewport);
        context.DrawImage(source, sourceRect, destRect);
    }

    internal static (double ScaleX, double ScaleY) ComputeScaleFactor(
        Size availableSize,
        Size contentSize,
        Stretch stretch,
        StretchDirection direction)
    {
        if (stretch is Stretch.None || contentSize.Width <= 0 || contentSize.Height <= 0)
            return (1.0, 1.0);

        bool isConstrainedW = !double.IsInfinity(availableSize.Width);
        bool isConstrainedH = !double.IsInfinity(availableSize.Height);

        if (!isConstrainedW && !isConstrainedH)
            return (1.0, 1.0);

        double scaleX = isConstrainedW ? availableSize.Width / contentSize.Width : 1.0;
        double scaleY = isConstrainedH ? availableSize.Height / contentSize.Height : 1.0;

        if (!isConstrainedW)
            scaleX = scaleY;
        else if (!isConstrainedH)
            scaleY = scaleX;
        else
        {
            switch (stretch)
            {
                case Stretch.Uniform:
                    double minScale = Math.Min(scaleX, scaleY);
                    scaleX = minScale;
                    scaleY = minScale;
                    break;
                case Stretch.UniformToFill:
                    double maxScale = Math.Max(scaleX, scaleY);
                    scaleX = maxScale;
                    scaleY = maxScale;
                    break;
            }
        }

        switch (direction)
        {
            case StretchDirection.UpOnly:
                scaleX = Math.Max(1.0, scaleX);
                scaleY = Math.Max(1.0, scaleY);
                break;
            case StretchDirection.DownOnly:
                scaleX = Math.Min(1.0, scaleX);
                scaleY = Math.Min(1.0, scaleY);
                break;
        }

        return (scaleX, scaleY);
    }
}