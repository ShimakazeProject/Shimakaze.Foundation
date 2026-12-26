using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace Shimakaze.Foundation.Rendering;

/// <summary>
/// 表示单行经过 HarfBuzz 塑形后的文本块及其度量信息。
/// </summary>
internal sealed class ShapedTextLine(SKTextBlob? blob, double width, double baselineOffset, double height) : IDisposable
{
    private bool _disposed;

    /// <summary>
    /// 获取塑形后的 Skia 文本块；空行时为 <see langword="null"/>。
    /// </summary>
    public SKTextBlob? Blob { get; } = blob;

    /// <summary>
    /// 获取该行文本的逻辑宽度。
    /// </summary>
    public double Width { get; } = width;

    /// <summary>
    /// 获取从该行顶部到文字基线的垂直偏移量。
    /// </summary>
    public double BaselineOffset { get; } = baselineOffset;

    /// <summary>
    /// 获取该行文本的逻辑行高。
    /// </summary>
    public double Height { get; } = height;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Blob?.Dispose();
    }
}

/// <summary>
/// 表示多行塑形文本的布局缓存结果。
/// </summary>
internal sealed class ShapedTextLayout(ShapedTextLine[] lines, Size size) : IDisposable
{
    private bool _disposed;

    /// <summary>
    /// 获取按行拆分的塑形文本集合。
    /// </summary>
    public ShapedTextLine[] Lines { get; } = lines;

    /// <summary>
    /// 获取整体文本块的逻辑包围尺寸。
    /// </summary>
    public Size Size { get; } = size;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        foreach (var line in Lines)
            line.Dispose();
    }
}

/// <summary>
/// 提供跨平台的默认字体解析与 HarfBuzz 文本塑形能力。
/// </summary>
internal static class TextShaperService
{
    private static readonly Lock SyncRoot = new();
    private static SKTypeface? s_defaultTypeface;
    private static SKShaper? s_defaultShaper;

    /// <summary>
    /// 使用默认字体与 HarfBuzz 对多行文本进行塑形与测量，支持按最大宽度自动换行或省略号截断。
    /// </summary>
    public static ShapedTextLayout Shape(
        string text,
        double fontSize,
        double maxWidth = double.PositiveInfinity,
        TextWrapping textWrapping = TextWrapping.NoWrap,
        TextTrimming textTrimming = TextTrimming.None)
    {
        float clampedSize = (float)Math.Max(1.0, fontSize);
        using (SyncRoot.EnterScope())
        {
            s_defaultTypeface ??= SKFontManager.Default.MatchCharacter('中') ?? SKTypeface.Default;
            s_defaultShaper ??= new(s_defaultTypeface);

            using SKFont font = new(s_defaultTypeface, clampedSize)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias,
            };
            var metrics = font.Metrics;
            double baselineOffset = -metrics.Ascent;
            double lineHeight = Math.Max(clampedSize, metrics.Descent - metrics.Ascent + metrics.Leading);

            if (text.Length is 0)
                return new([], new(0, lineHeight));

            bool hasFiniteMaxWidth = double.IsFinite(maxWidth);
            double effectiveMaxWidth = hasFiniteMaxWidth ? Math.Max(0, maxWidth) : double.PositiveInfinity;

            string[] rawLines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            List<ShapedTextLine> shapedLines = [with(rawLines.Length)];
            double widestLine = 0;

            foreach (string rawLine in rawLines)
            {
                if (rawLine.Length is 0)
                {
                    shapedLines.Add(new(null, 0, baselineOffset, lineHeight));
                    continue;
                }

                if (textWrapping is TextWrapping.Wrap
                    && hasFiniteMaxWidth)
                {
                    ShapeWrappedParagraph(
                        s_defaultShaper,
                        font,
                        rawLine,
                        effectiveMaxWidth,
                        baselineOffset,
                        lineHeight,
                        shapedLines,
                        ref widestLine);
                }
                else if (textWrapping is TextWrapping.NoWrap
                    && textTrimming is TextTrimming.CharacterEllipsis
                    && hasFiniteMaxWidth)
                {
                    var trimmedLine = ShapeTrimmedLine(
                        s_defaultShaper,
                        font,
                        rawLine,
                        effectiveMaxWidth,
                        baselineOffset,
                        lineHeight);
                    if (trimmedLine.Width > widestLine)
                        widestLine = trimmedLine.Width;

                    shapedLines.Add(trimmedLine);
                }
                else
                {
                    var shapedLine = ShapeSingleLine(
                        s_defaultShaper,
                        font,
                        rawLine,
                        baselineOffset,
                        lineHeight);
                    if (shapedLine.Width > widestLine)
                        widestLine = shapedLine.Width;

                    shapedLines.Add(shapedLine);
                }
            }

            double totalHeight = shapedLines.Count * lineHeight;
            return new([.. shapedLines], new(widestLine, totalHeight));
        }
    }

    private static ShapedTextLine BuildShapedLine(
        SKShaper.Result result,
        SKFont font,
        double baselineOffset,
        double lineHeight)
    {
        if (result.Codepoints.Length is 0)
            return new(null, 0, baselineOffset, lineHeight);

        using SKTextBlobBuilder builder = new();
        var run = builder.AllocatePositionedRun(font, result.Codepoints.Length);
        var glyphs = run.Glyphs;
        var positions = run.Positions;
        for (int i = 0; i < result.Codepoints.Length; i++)
        {
            glyphs[i] = (ushort)result.Codepoints[i];
            positions[i] = result.Points[i];
        }

        var blob = builder.Build();
        return new(blob, result.Width, baselineOffset, lineHeight);
    }

    private static ShapedTextLine ShapeSingleLine(
        SKShaper shaper,
        SKFont font,
        string lineText,
        double baselineOffset,
        double lineHeight)
    {
        if (lineText.Length is 0)
            return new(null, 0, baselineOffset, lineHeight);

        var result = shaper.Shape(lineText, font);
        return BuildShapedLine(result, font, baselineOffset, lineHeight);
    }

    private static ShapedTextLine ShapeTrimmedLine(
        SKShaper shaper,
        SKFont font,
        string rawLine,
        double maxWidth,
        double baselineOffset,
        double lineHeight)
    {
        var fullResult = shaper.Shape(rawLine, font);
        if (fullResult.Width <= maxWidth)
            return BuildShapedLine(fullResult, font, baselineOffset, lineHeight);

        if (maxWidth <= 0)
            return new(null, 0, baselineOffset, lineHeight);

        const string ellipsis = "...";
        var ellipsisResult = shaper.Shape(ellipsis, font);
        if (ellipsisResult.Width > maxWidth)
            return new(null, 0, baselineOffset, lineHeight);

        var boundaries = GetGraphemeBoundaries(rawLine);
        int low = 0;
        int high = boundaries.Count - 2;
        int best = 0;

        while (low <= high)
        {
            int mid = low + ((high - low) / 2);
            string candidate = mid is 0 ? ellipsis : rawLine[..boundaries[mid]] + ellipsis;
            double candidateWidth = shaper.Shape(candidate, font).Width;
            if (candidateWidth <= maxWidth)
            {
                best = mid;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        while (best > 0
            && char.IsWhiteSpace(rawLine[boundaries[best] - 1]))
        {
            best--;
        }

        string trimmedText = best is 0 ? ellipsis : rawLine[..boundaries[best]] + ellipsis;
        var trimmedResult = shaper.Shape(trimmedText, font);
        return BuildShapedLine(trimmedResult, font, baselineOffset, lineHeight);
    }

    private static void ShapeWrappedParagraph(
        SKShaper shaper,
        SKFont font,
        string rawLine,
        double maxWidth,
        double baselineOffset,
        double lineHeight,
        List<ShapedTextLine> output,
        ref double widestLine)
    {
        var fullResult = shaper.Shape(rawLine, font);
        if (fullResult.Width <= maxWidth)
        {
            var singleLine = BuildShapedLine(fullResult, font, baselineOffset, lineHeight);
            if (singleLine.Width > widestLine)
                widestLine = singleLine.Width;

            output.Add(singleLine);
            return;
        }

        var boundaries = GetGraphemeBoundaries(rawLine);
        int startBoundary = 0;
        int lastBoundary = boundaries.Count - 1;

        while (startBoundary < lastBoundary)
        {
            int startChar = boundaries[startBoundary];
            string remaining = rawLine[startChar..];
            var remainingResult = shaper.Shape(remaining, font);
            if (remainingResult.Width <= maxWidth)
            {
                var finalLine = BuildShapedLine(remainingResult, font, baselineOffset, lineHeight);
                if (finalLine.Width > widestLine)
                    widestLine = finalLine.Width;

                output.Add(finalLine);
                break;
            }

            // 二分查找不超过 maxWidth 的最大字素边界（至少前进 1 个字素，避免单字宽于 maxWidth 时死循环）
            int best = startBoundary + 1;
            int low = startBoundary + 1;
            int high = lastBoundary - 1;
            while (low <= high)
            {
                int mid = low + ((high - low) / 2);
                string candidate = rawLine[startChar..boundaries[mid]];
                double candidateWidth = shaper.Shape(candidate, font).Width;
                if (candidateWidth <= maxWidth)
                {
                    best = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            // 若在拉丁单词内部断行，优先回退到当前行内最近的空白或非拉丁边界
            if (best < lastBoundary
                && IsWordBreakAvoided(rawLine, boundaries[best]))
            {
                int wordBreak = FindPreferredBreakBoundary(rawLine, boundaries, startBoundary, best);
                if (wordBreak > startBoundary)
                    best = wordBreak;
            }

            // 去除软换行行尾的尾随空白，避免居中/右对齐出现多余偏移
            int emitEnd = best;
            while (emitEnd > startBoundary + 1
                && char.IsWhiteSpace(rawLine[boundaries[emitEnd] - 1]))
            {
                emitEnd--;
            }

            string segment = rawLine[startChar..boundaries[emitEnd]];
            var shapedLine = ShapeSingleLine(shaper, font, segment, baselineOffset, lineHeight);
            if (shapedLine.Width > widestLine)
                widestLine = shapedLine.Width;

            output.Add(shapedLine);

            // 跳过软换行后下一行开头的前导空白
            startBoundary = best;
            while (startBoundary < lastBoundary
                && char.IsWhiteSpace(rawLine[boundaries[startBoundary]]))
            {
                startBoundary++;
            }
        }
    }

    private static List<int> GetGraphemeBoundaries(string text)
    {
        List<int> boundaries = [with(text.Length + 1)];
        boundaries.Add(0);
        int index = 0;
        var span = text.AsSpan();
        while (index < span.Length)
        {
            int elementLength = StringInfo.GetNextTextElementLength(span[index..]);
            if (elementLength <= 0)
                elementLength = 1;

            index += elementLength;
            boundaries.Add(index);
        }

        return boundaries;
    }

    private static bool IsWordBreakAvoided(string text, int splitCharIndex)
        => splitCharIndex > 0
            && splitCharIndex < text.Length
            && IsLatinWordChar(text[splitCharIndex - 1])
            && IsLatinWordChar(text[splitCharIndex]);

    private static int FindPreferredBreakBoundary(
        string text,
        List<int> boundaries,
        int startBoundary,
        int maxBoundary)
    {
        for (int i = maxBoundary - 1; i > startBoundary; i--)
        {
            char prev = text[boundaries[i] - 1];
            if (char.IsWhiteSpace(prev))
                return i;

            if (!IsLatinWordChar(prev))
            {
                return prev is '(' or '（' or '[' or '【'
                    && i - 1 > startBoundary
                    ? i - 1
                    : i;
            }
        }

        return -1;
    }

    private static bool IsLatinWordChar(char c)
        => char.IsAsciiLetterOrDigit(c)
            || c is '_' or '\'' or '-';

    /// <summary>
    /// 获取指定字号下的基线偏移与行高。
    /// </summary>
    public static (double BaselineOffset, double LineHeight) GetLineMetrics(double fontSize)
    {
        float clampedSize = (float)Math.Max(1.0, fontSize);
        using (SyncRoot.EnterScope())
        {
            s_defaultTypeface ??= SKFontManager.Default.MatchCharacter('中') ?? SKTypeface.Default;
            using SKFont font = new(s_defaultTypeface, clampedSize)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias,
            };
            var metrics = font.Metrics;
            double baselineOffset = -metrics.Ascent;
            double lineHeight = Math.Max(clampedSize, metrics.Descent - metrics.Ascent + metrics.Leading);
            return (baselineOffset, lineHeight);
        }
    }

    /// <summary>
    /// 使用 HarfBuzz 测量单行文本前 <paramref name="charCount"/> 个字符的逻辑宽度。
    /// </summary>
    public static double MeasurePrefixWidth(string lineText, int charCount, double fontSize)
    {
        int clampedCount = Math.Clamp(charCount, 0, lineText.Length);
        if (clampedCount is 0)
            return 0;

        float clampedSize = (float)Math.Max(1.0, fontSize);
        string slice = clampedCount == lineText.Length ? lineText : lineText[..clampedCount];

        using (SyncRoot.EnterScope())
        {
            s_defaultTypeface ??= SKFontManager.Default.MatchCharacter('中') ?? SKTypeface.Default;
            s_defaultShaper ??= new(s_defaultTypeface);

            using SKFont font = new(s_defaultTypeface, clampedSize)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias,
            };
            return s_defaultShaper.Shape(slice, font).Width;
        }
    }

    /// <summary>
    /// 根据单行内的水平逻辑坐标，通过 HarfBuzz 塑形宽度二分查找最接近的字符光标索引。
    /// </summary>
    public static int HitTestLine(string lineText, double x, double fontSize)
    {
        if (lineText.Length is 0
            || x <= 0)
        {
            return 0;
        }

        float clampedSize = (float)Math.Max(1.0, fontSize);
        using (SyncRoot.EnterScope())
        {
            s_defaultTypeface ??= SKFontManager.Default.MatchCharacter('中') ?? SKTypeface.Default;
            s_defaultShaper ??= new(s_defaultTypeface);

            using SKFont font = new(s_defaultTypeface, clampedSize)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias,
            };

            double fullWidth = s_defaultShaper.Shape(lineText, font).Width;
            if (x >= fullWidth)
                return lineText.Length;

            // 收集所有合法的 UTF-16 字符边界，避免光标落在代理对中间
            List<int> boundaries = [0];
            for (int i = 0; i < lineText.Length; i++)
            {
                if (char.IsHighSurrogate(lineText[i])
                    && i + 1 < lineText.Length
                    && char.IsLowSurrogate(lineText[i + 1]))
                {
                    i++;
                }

                boundaries.Add(i + 1);
            }

            int low = 0;
            int high = boundaries.Count - 1;
            while (low + 1 < high)
            {
                int mid = (low + high) / 2;
                int charIndex = boundaries[mid];
                double width = charIndex is 0 ? 0 : s_defaultShaper.Shape(lineText[..charIndex], font).Width;
                if (width < x)
                    low = mid;
                else
                    high = mid;
            }

            int leftChar = boundaries[low];
            int rightChar = boundaries[high];
            double leftWidth = leftChar is 0 ? 0 : s_defaultShaper.Shape(lineText[..leftChar], font).Width;
            double rightWidth = s_defaultShaper.Shape(lineText[..rightChar], font).Width;
            return (x - leftWidth) <= (rightWidth - x) ? leftChar : rightChar;
        }
    }
}