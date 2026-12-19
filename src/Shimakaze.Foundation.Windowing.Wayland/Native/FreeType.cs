using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

internal static unsafe partial class FreeType
{
    private const string Lib = "libfreetype.so.6";

    [LibraryImport(Lib)]
    internal static partial int FT_Init_FreeType(out nint library);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int FT_New_Face(nint library, string filepathname, long faceIndex, out nint face);

    [LibraryImport(Lib)]
    internal static partial int FT_Set_Pixel_Sizes(nint face, uint pixelWidth, uint pixelHeight);

    [LibraryImport(Lib)]
    internal static partial uint FT_Get_Char_Index(nint face, ulong charCode);

    [LibraryImport(Lib)]
    internal static partial int FT_Load_Glyph(nint face, uint glyphIndex, int loadFlags);

    [LibraryImport(Lib)]
    internal static partial nint FT_Get_Postscript_Name(nint face);

    [LibraryImport(Lib)]
    internal static partial int FT_Done_Face(nint face);

    [LibraryImport(Lib)]
    internal static partial int FT_Done_FreeType(nint library);
}

[StructLayout(LayoutKind.Explicit)]
internal struct FtFace
{
    [FieldOffset(0)]
    internal long NumFaces;

    [FieldOffset(136)]
    internal ushort UnitsPerEm;

    [FieldOffset(138)]
    internal short Ascender;

    [FieldOffset(140)]
    internal short Descender;

    [FieldOffset(152)]
    internal nint Glyph;
}

[StructLayout(LayoutKind.Explicit)]
internal struct FtGlyphSlot
{
    [FieldOffset(128)]
    internal long AdvanceX;

    [FieldOffset(152)]
    internal FtBitmap Bitmap;

    [FieldOffset(192)]
    internal int BitmapLeft;

    [FieldOffset(196)]
    internal int BitmapTop;
}

[StructLayout(LayoutKind.Explicit, Size = 40)]
internal struct FtBitmap
{
    [FieldOffset(0)]
    internal uint Rows;

    [FieldOffset(4)]
    internal uint Width;

    [FieldOffset(8)]
    internal int Pitch;

    [FieldOffset(16)]
    internal nint Buffer;

    [FieldOffset(26)]
    internal byte PixelMode;
}