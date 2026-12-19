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

    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/noto-cjk/NotoSansCJK-Regular.ttc",
        "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc",
        "/usr/share/fonts/truetype/noto/NotoSansCJK-Regular.ttc",
        "/usr/share/fonts/noto-cjk/NotoSansCJK-Medium.ttc",
        "/usr/share/fonts/truetype/wqy/wqy-microhei.ttc",
        "/usr/share/fonts/wenquanyi/wqy-microhei/wqy-microhei.ttc",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
    ];

    private nint _library;
    private nint _face;
    private bool _disposed;

    public WaylandTitleText()
    {
        try
        {
            Initialize();
        }
        catch (DllNotFoundException)
        {
        }
    }

    private void Initialize()
    {
        if (FreeType.FT_Init_FreeType(out nint library) is not 0)
            return;

        _library = library;
        foreach (string path in FontPaths)
        {
            if (!File.Exists(path))
                continue;
            if (TryOpenFace(path))
                break;
        }

        if (_face is 0)
        {
            _ = FreeType.FT_Done_FreeType(_library);
            _library = 0;
            return;
        }

        _ = FreeType.FT_Set_Pixel_Sizes(_face, 0, FontPixelSize);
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

    public void Draw(Span<uint> pixels, int width, int titleHeight, int maxX, string title)
    {
        if (_face is 0 || string.IsNullOrEmpty(title) || titleHeight < 15)
            return;

        FtFace* face = (FtFace*)_face;
        double scale = FontPixelSize / Math.Max(1, (int)face->UnitsPerEm);
        double ascent = face->Ascender * scale;
        double descent = -face->Descender * scale;
        double baseline = ((titleHeight - (ascent + descent)) / 2.0) + ascent;

        double totalWidth = 0;
        foreach (Rune rune in title.EnumerateRunes())
        {
            uint glyphIndex = FreeType.FT_Get_Char_Index(_face, (ulong)rune.Value);
            if (FreeType.FT_Load_Glyph(_face, glyphIndex, 0) is not 0)
                continue;
            totalWidth += ((FtGlyphSlot*)face->Glyph)->AdvanceX / 64.0;
        }

        int minX = 8;
        int limitX = Math.Max(minX, maxX);
        double penX = (width - totalWidth) / 2.0;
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

                        pixels[rowOffset + x] = BlendWhite(pixels[rowOffset + x], alpha);
                    }
                }
            }

            penX += slot->AdvanceX / 64.0;
        }
    }

    private static uint BlendWhite(uint destination, uint alpha)
    {
        uint inverse = 255 - alpha;
        uint red = ((((destination >> 16) & 0xFF) * inverse) + (255 * alpha)) / 255;
        uint green = ((((destination >> 8) & 0xFF) * inverse) + (255 * alpha)) / 255;
        uint blue = (((destination & 0xFF) * inverse) + (255 * alpha)) / 255;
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