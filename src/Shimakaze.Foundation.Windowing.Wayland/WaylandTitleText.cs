using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 使用系统 FreeType 在客户端装饰的标题栏上绘制窗口标题。
/// </summary>
internal sealed unsafe class WaylandTitleText : IDisposable
{
    private const int FontPixelSize = 14;
    private const int FtLoadRender = 1 << 2;
    private const int FtPixelModeGray = 2;

    private nint _library;
    private nint _face;
    private bool _disposed;

    public WaylandTitleText()
    {
        try
        {
            Initialize();
        }
        catch (DllNotFoundException ex)
        {
            Console.Error.WriteLine($"[WaylandTitleText] 无法加载 FreeType 库，窗口标题将不会绘制: {ex.Message}");
        }
    }

    private void Initialize()
    {
        if (FreeType.FT_Init_FreeType(out _library) is not 0)
            return;

        string? fontPath = FindSystemFontPath("sans-serif", "zh-cn") ?? FindSystemFontPath("sans-serif", null);
        if (!string.IsNullOrEmpty(fontPath) && File.Exists(fontPath))
            _ = TryOpenFace(fontPath);

        if (_face is 0)
        {
            Console.Error.WriteLine($"[WaylandTitleText] 未能加载系统字体（路径: {fontPath ?? "<null>"}），窗口标题将不会绘制。");
            _ = FreeType.FT_Done_FreeType(_library);
            _library = 0;
            return;
        }

        _ = FreeType.FT_Set_Pixel_Sizes(_face, 0, FontPixelSize);
    }

    private static string? FindSystemFontPath(string family, string? lang)
    {
        try
        {
            nint config = FontConfig.FcInitLoadConfigAndFonts();
            if (config is 0)
                return null;

            try
            {
                nint pattern = FontConfig.FcPatternCreate();
                if (pattern is 0)
                    return null;

                try
                {
                    _ = FontConfig.FcPatternAddString(pattern, "family", family);
                    if (!string.IsNullOrEmpty(lang))
                        _ = FontConfig.FcPatternAddString(pattern, "lang", lang);

                    _ = FontConfig.FcConfigSubstitute(config, pattern, FontConfig.FcMatchPattern);
                    FontConfig.FcDefaultSubstitute(pattern);

                    nint match = FontConfig.FcFontMatch(config, pattern, out int result);
                    if (match is 0 || result != FontConfig.FcResultMatch)
                        return null;

                    try
                    {
                        if (FontConfig.FcPatternGetString(match, "file", 0, out nint filePtr) == FontConfig.FcResultMatch && filePtr is not 0)
                            return Marshal.PtrToStringUTF8(filePtr);
                    }
                    finally
                    {
                        FontConfig.FcPatternDestroy(match);
                    }
                }
                finally
                {
                    FontConfig.FcPatternDestroy(pattern);
                }
            }
            finally
            {
                FontConfig.FcConfigDestroy(config);
            }
        }
        catch (DllNotFoundException ex)
        {
            Console.Error.WriteLine($"[WaylandTitleText] 无法加载 fontconfig 库，无法动态查询系统字体: {ex.Message}");
        }

        return null;
    }

    private bool TryOpenFace(string path)
    {
        if (FreeType.FT_New_Face(_library, path, 0, out nint first) is not 0)
            return false;

        if (IsSimplifiedChinese(first))
        {
            _face = first;
            return true;
        }

        long faceCount = Math.Max(1, ((FtFace*)first)->NumFaces);
        for (long index = 1; index < faceCount; index++)
        {
            if (FreeType.FT_New_Face(_library, path, index, out nint face) is not 0)
                continue;
            if (IsSimplifiedChinese(face))
            {
                _ = FreeType.FT_Done_Face(first);
                _face = face;
                return true;
            }

            _ = FreeType.FT_Done_Face(face);
        }

        _face = first;
        return true;
    }

    private static bool IsSimplifiedChinese(nint face)
    {
        byte* name = (byte*)FreeType.FT_Get_Postscript_Name(face);
        if (name == null)
            return false;

        string? value = Marshal.PtrToStringUTF8((nint)name);
        return value is not null && value.Contains("SC", StringComparison.OrdinalIgnoreCase);
    }

    public void Draw(Span<uint> pixels, int width, int titleHeight, int maxX, string title, uint color = 0xFF000000u)
    {
        if (_face is 0 || string.IsNullOrEmpty(title) || titleHeight < 15)
            return;

        FtFace* face = (FtFace*)_face;
        double scale = (double)FontPixelSize / Math.Max(1, (int)face->UnitsPerEm);
        double ascent = face->Ascender * scale;
        double descent = -face->Descender * scale;
        double baseline = ((titleHeight - (ascent + descent)) / 2.0) + ascent;

        int minX = 12;
        int limitX = Math.Max(minX, maxX);
        double penX = minX;
        foreach (Rune rune in title.EnumerateRunes())
        {
            uint glyphIndex = FreeType.FT_Get_Char_Index(_face, (ulong)rune.Value);
            if (FreeType.FT_Load_Glyph(_face, glyphIndex, FtLoadRender) is not 0)
                continue;

            FtGlyphSlot* slot = (FtGlyphSlot*)face->Glyph;
            FtBitmap* bitmap = &slot->Bitmap;
            if (bitmap->PixelMode is FtPixelModeGray && bitmap->Buffer is not 0 && bitmap->Rows > 0 && bitmap->Width > 0)
            {
                int originX = (int)Math.Round(penX) + slot->BitmapLeft;
                int originY = (int)Math.Round(baseline) - slot->BitmapTop;
                for (int row = 0; row < (int)bitmap->Rows; row++)
                {
                    int y = originY + row;
                    if (y < 1 || y >= titleHeight - 1)
                        continue;

                    byte* source = (byte*)bitmap->Buffer + (row * bitmap->Pitch);
                    int rowOffset = y * width;
                    for (int column = 0; column < (int)bitmap->Width; column++)
                    {
                        uint alpha = source[column];
                        if (alpha is 0)
                            continue;

                        int x = originX + column;
                        if (x < minX || x >= limitX)
                            continue;

                        pixels[rowOffset + x] = BlendColor(pixels[rowOffset + x], color, alpha);
                    }
                }
            }

            penX += slot->AdvanceX / 64.0;
        }
    }

    private static uint BlendColor(uint destination, uint color, uint alpha)
    {
        uint inverse = 255 - alpha;
        uint srcR = (color >> 16) & 0xFF;
        uint srcG = (color >> 8) & 0xFF;
        uint srcB = color & 0xFF;
        uint red = ((((destination >> 16) & 0xFF) * inverse) + (srcR * alpha)) / 255;
        uint green = ((((destination >> 8) & 0xFF) * inverse) + (srcG * alpha)) / 255;
        uint blue = (((destination & 0xFF) * inverse) + (srcB * alpha)) / 255;
        return 0xFF000000u | (red << 16) | (green << 8) | blue;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_face is not 0)
        {
            _ = FreeType.FT_Done_Face(_face);
            _face = 0;
        }

        if (_library is not 0)
        {
            _ = FreeType.FT_Done_FreeType(_library);
            _library = 0;
        }
    }
}