using System.Runtime.InteropServices;

namespace Shimakaze.Foundation.Windowing.Wayland.Native;

internal static partial class FontConfig
{
    private const string Lib = "libfontconfig.so.1";

    internal const int FcMatchPattern = 0;
    internal const int FcResultMatch = 0;

    [LibraryImport(Lib)]
    internal static partial nint FcInitLoadConfigAndFonts();

    [LibraryImport(Lib)]
    internal static partial void FcConfigDestroy(nint config);

    [LibraryImport(Lib)]
    internal static partial nint FcPatternCreate();

    [LibraryImport(Lib)]
    internal static partial void FcPatternDestroy(nint pattern);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int FcPatternAddString(nint pattern, string @object, string value);

    [LibraryImport(Lib)]
    internal static partial int FcConfigSubstitute(nint config, nint pattern, int kind);

    [LibraryImport(Lib)]
    internal static partial void FcDefaultSubstitute(nint pattern);

    [LibraryImport(Lib)]
    internal static partial nint FcFontMatch(nint config, nint pattern, out int result);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int FcPatternGetString(nint pattern, string @object, int n, out nint value);
}
