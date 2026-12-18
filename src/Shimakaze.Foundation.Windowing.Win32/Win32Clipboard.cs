using System;
using System.Runtime.Versioning;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Memory;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 API 的 <see cref="IClipboard"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed class Win32Clipboard : IClipboard
{
    private const uint CfUnicodeText = 13u;

    /// <inheritdoc />
    public unsafe string? GetText()
    {
        if (!PInvoke.IsClipboardFormatAvailable(CfUnicodeText))
            return null;

        if (!PInvoke.OpenClipboard(HWND.Null))
            return null;

        try
        {
            HANDLE handle = PInvoke.GetClipboardData(CfUnicodeText);
            if (handle.IsNull)
                return null;

            HGLOBAL hGlobal = new(handle.Value);
            void* ptr = PInvoke.GlobalLock(hGlobal);
            if (ptr is null)
                return null;

            try
            {
                return new string((char*)ptr);
            }
            finally
            {
                PInvoke.GlobalUnlock(hGlobal);
            }
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }

    /// <inheritdoc />
    public unsafe void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!PInvoke.OpenClipboard(HWND.Null))
            return;

        try
        {
            PInvoke.EmptyClipboard();

            nuint byteCount = (nuint)((text.Length + 1) * sizeof(char));
            HGLOBAL hGlobal = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, byteCount);
            if (hGlobal.IsNull)
                return;

            void* ptr = PInvoke.GlobalLock(hGlobal);
            if (ptr is null)
            {
                PInvoke.GlobalFree(hGlobal);
                return;
            }

            try
            {
                char* chars = (char*)ptr;
                text.AsSpan().CopyTo(new Span<char>(chars, text.Length));
                chars[text.Length] = '\0';
            }
            finally
            {
                PInvoke.GlobalUnlock(hGlobal);
            }

            HANDLE result = PInvoke.SetClipboardData(CfUnicodeText, new HANDLE(hGlobal.Value));
            if (result.IsNull)
                PInvoke.GlobalFree(hGlobal);
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        if (!PInvoke.OpenClipboard(HWND.Null))
            return;

        try
        {
            PInvoke.EmptyClipboard();
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }
}
