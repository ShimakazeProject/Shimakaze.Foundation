using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 使用 HarfBuzz 文本塑形与 Skia 绘制轻量化文本的控件。
/// </summary>
public class TextBlock : UIElement
{
    /// <summary>
    /// 标识 <see cref="Text"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        FoundationProperty.Register<TextBlock, string>(
            nameof(Text),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<TextBlock, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<TextBlock, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TextAlignment"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        FoundationProperty.Register<TextBlock, TextAlignment>(
            nameof(TextAlignment),
            TextAlignment.Left,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TextWrapping"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<TextWrapping> TextWrappingProperty =
        FoundationProperty.Register<TextBlock, TextWrapping>(
            nameof(TextWrapping),
            TextWrapping.Wrap,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="TextTrimming"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<TextTrimming> TextTrimmingProperty =
        FoundationProperty.Register<TextBlock, TextTrimming>(
            nameof(TextTrimming),
            TextTrimming.CharacterEllipsis,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    private ShapedTextLayout? _cachedLayout;
    private string? _cachedText;
    private double _cachedFontSize;
    private double _cachedMaxWidth = double.NaN;
    private TextWrapping _cachedTextWrapping;
    private TextTrimming _cachedTextTrimming;

    /// <summary>
    /// 获取或设置显示的文本内容（支持 <c>\n</c> 显式换行）。
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// 获取或设置逻辑字号（单位为 DIP），默认 14。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置文本前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置文本在其布局宽度内的水平对齐方式。
    /// </summary>
    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>
    /// 获取或设置文本超出可用宽度时的换行策略，默认为 <see cref="TextWrapping.Wrap"/>。
    /// </summary>
    public TextWrapping TextWrapping
    {
        get => GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    /// <summary>
    /// 获取或设置单行文本（<see cref="TextWrapping.NoWrap"/>）超出可用宽度时的截断省略策略，
    /// 默认为 <see cref="TextTrimming.CharacterEllipsis"/>。
    /// </summary>
    public TextTrimming TextTrimming
    {
        get => GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    private ShapedTextLayout EnsureTextLayout(double maxWidth)
    {
        string currentText = Text;
        double currentFontSize = FontSize;
        var currentWrapping = TextWrapping;
        var currentTrimming = currentWrapping is TextWrapping.Wrap
            ? TextTrimming.None
            : TextTrimming;
        double normalizedMaxWidth = (currentWrapping is TextWrapping.NoWrap
            && currentTrimming is TextTrimming.None)
            || !double.IsFinite(maxWidth)
            ? double.PositiveInfinity
            : Math.Max(0, maxWidth);

        if (_cachedLayout is not null
            && string.Equals(_cachedText, currentText, StringComparison.Ordinal)
            && _cachedFontSize.Equals(currentFontSize)
            && _cachedTextWrapping == currentWrapping
            && _cachedTextTrimming == currentTrimming
            && (_cachedMaxWidth.Equals(normalizedMaxWidth)
                || (normalizedMaxWidth <= _cachedMaxWidth
                    && _cachedLayout.Size.Width <= normalizedMaxWidth + 0.01)))
        {
            return _cachedLayout;
        }

        _cachedLayout?.Dispose();
        _cachedLayout = TextShaperService.Shape(
            currentText,
            currentFontSize,
            normalizedMaxWidth,
            currentWrapping,
            currentTrimming);
        _cachedText = currentText;
        _cachedFontSize = currentFontSize;
        _cachedMaxWidth = normalizedMaxWidth;
        _cachedTextWrapping = currentWrapping;
        _cachedTextTrimming = currentTrimming;
        return _cachedLayout;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double maxWidth = !double.IsInfinity(availableSize.Width)
            && (TextWrapping is TextWrapping.Wrap
                || TextTrimming is TextTrimming.CharacterEllipsis)
            ? availableSize.Width
            : double.PositiveInfinity;
        var layout = EnsureTextLayout(maxWidth);
        return layout.Size;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double width = double.IsFinite(finalSize.Width) ? Math.Max(0, finalSize.Width) : 0;
        double height = double.IsFinite(finalSize.Height) ? Math.Max(0, finalSize.Height) : 0;
        return new(width, height);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        if (Bounds.Width <= 0
            || Bounds.Height <= 0)
        {
            return;
        }

        var layout = EnsureTextLayout(Bounds.Width);
        double y = 0;
        double containerWidth = Bounds.Width;
        double containerHeight = Bounds.Height;
        var foreground = Foreground;
        var alignment = TextAlignment;

        using var clipScope = context.PushClip(new(Bounds.Size));
        foreach (var line in layout.Lines)
        {
            if (y >= containerHeight)
                break;

            if (line.Blob is not null)
            {
                double x = alignment switch
                {
                    TextAlignment.Center => Math.Max(0, (containerWidth - line.Width) * 0.5),
                    TextAlignment.Right => Math.Max(0, containerWidth - line.Width),
                    _ => 0,
                };
                context.DrawTextBlob(line.Blob, x, y + line.BaselineOffset, foreground);
            }

            y += line.Height;
        }
    }
}