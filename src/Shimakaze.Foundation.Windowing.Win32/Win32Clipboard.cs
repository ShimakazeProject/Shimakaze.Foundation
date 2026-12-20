using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Versioning;
using System.Text;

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
    private const string MediaTypePlainText = "text/plain";
    private const string MediaTypeHtml = "text/html";
    private const string MediaTypePng = "image/png";

    private static readonly uint CfHtml = PInvoke.RegisterClipboardFormat("HTML Format");
    private static readonly uint CfPng = PInvoke.RegisterClipboardFormat("PNG");

    /// <inheritdoc />
    public bool IsHtmlSupported => true;

    /// <inheritdoc />
    public bool IsImageSupported => true;

    /// <inheritdoc />
    public IEnumerable<ClipboardPayload> GetPayloads()
    {
        if (!PInvoke.OpenClipboard(HWND.Null))
            return [];

        try
        {
            List<ClipboardPayload> payloads = [];

            if (PInvoke.IsClipboardFormatAvailable(CfUnicodeText))
            {
                string? text = ReadUnicodeText();
                if (text is not null)
                    payloads.Add(new(MediaTypePlainText, Encoding.UTF8.GetBytes(text)));
            }

            if (CfHtml is not 0
                && PInvoke.IsClipboardFormatAvailable(CfHtml))
            {
                string? html = ReadCfHtml();
                if (html is not null)
                    payloads.Add(new(MediaTypeHtml, Encoding.UTF8.GetBytes(html)));
            }

            if (CfPng is not 0
                && PInvoke.IsClipboardFormatAvailable(CfPng))
            {
                byte[]? png = ReadRawFormat(CfPng);
                if (png is not null)
                    payloads.Add(new(MediaTypePng, png));
            }

            return payloads;
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }

    /// <inheritdoc />
    public void SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads)
    {
        if (!PInvoke.OpenClipboard(HWND.Null))
            return;

        try
        {
            PInvoke.EmptyClipboard();

            foreach (var payload in payloads)
            {
                switch (payload.MediaType)
                {
                    case MediaTypePlainText:
                        WriteUnicodeText(Encoding.UTF8.GetString(payload.Data.Span));
                        break;
                    case MediaTypeHtml when CfHtml is not 0:
                        WriteNullTerminatedBytes(CfHtml, FormatCfHtml(Encoding.UTF8.GetString(payload.Data.Span)));
                        break;
                    case MediaTypePng when CfPng is not 0:
                        WriteRawBytes(CfPng, payload.Data.Span);
                        break;
                    default:
                        break;
                }
            }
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

    private static unsafe string? ReadUnicodeText()
    {
        var handle = PInvoke.GetClipboardData(CfUnicodeText);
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

    private static unsafe string? ReadCfHtml()
    {
        var handle = PInvoke.GetClipboardData(CfHtml);
        if (handle.IsNull)
            return null;

        HGLOBAL hGlobal = new(handle.Value);
        nuint size = PInvoke.GlobalSize(hGlobal);
        if (size is 0)
            return null;

        void* ptr = PInvoke.GlobalLock(hGlobal);
        if (ptr is null)
            return null;

        try
        {
            ReadOnlySpan<byte> bytes = new(ptr, (int)size);
            int nullIndex = bytes.IndexOf((byte)0);
            if (nullIndex >= 0)
                bytes = bytes[..nullIndex];

            return ParseCfHtml(bytes);
        }
        finally
        {
            PInvoke.GlobalUnlock(hGlobal);
        }
    }

    private static unsafe byte[]? ReadRawFormat(uint format)
    {
        var handle = PInvoke.GetClipboardData(format);
        if (handle.IsNull)
            return null;

        HGLOBAL hGlobal = new(handle.Value);
        nuint size = PInvoke.GlobalSize(hGlobal);
        if (size is 0)
            return null;

        void* ptr = PInvoke.GlobalLock(hGlobal);
        if (ptr is null)
            return null;

        try
        {
            byte[] buffer = new byte[(int)size];
            new ReadOnlySpan<byte>(ptr, (int)size).CopyTo(buffer);
            return buffer;
        }
        finally
        {
            PInvoke.GlobalUnlock(hGlobal);
        }
    }

    private static unsafe void WriteUnicodeText(string text)
    {
        nuint byteCount = (nuint)((text.Length + 1) * sizeof(char));
        var hGlobal = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, byteCount);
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

        var result = PInvoke.SetClipboardData(CfUnicodeText, new HANDLE(hGlobal.Value));
        if (result.IsNull)
            PInvoke.GlobalFree(hGlobal);
    }

    private static unsafe void WriteNullTerminatedBytes(uint format, ReadOnlySpan<byte> payload)
    {
        var hGlobal = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, (nuint)(payload.Length + 1));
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
            Span<byte> target = new(ptr, payload.Length + 1);
            payload.CopyTo(target);
            target[payload.Length] = 0;
        }
        finally
        {
            PInvoke.GlobalUnlock(hGlobal);
        }

        var result = PInvoke.SetClipboardData(format, new HANDLE(hGlobal.Value));
        if (result.IsNull)
            PInvoke.GlobalFree(hGlobal);
    }

    private static unsafe void WriteRawBytes(uint format, ReadOnlySpan<byte> data)
    {
        var hGlobal = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, (nuint)data.Length);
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
            data.CopyTo(new Span<byte>(ptr, data.Length));
        }
        finally
        {
            PInvoke.GlobalUnlock(hGlobal);
        }

        var result = PInvoke.SetClipboardData(format, new HANDLE(hGlobal.Value));
        if (result.IsNull)
            PInvoke.GlobalFree(hGlobal);
    }

    /// <summary>
    /// 从 CF_HTML 字节序列中解析片段内容。
    /// </summary>
    /// <param name="bytes">
    /// CF_HTML 格式的 UTF-8 字节序列。
    /// </param>
    /// <returns>
    /// 解析出的 HTML 片段字符串。
    /// </returns>
    private static string ParseCfHtml(ReadOnlySpan<byte> bytes)
    {
        string raw = Encoding.UTF8.GetString(bytes);
        if (TryParseHeaderOffset(raw, "StartFragment:", out int startFragment)
            && TryParseHeaderOffset(raw, "EndFragment:", out int endFragment)
            && startFragment >= 0
            && endFragment >= startFragment
            && endFragment <= bytes.Length)
        {
            return Encoding.UTF8.GetString(bytes[startFragment..endFragment]);
        }

        return raw;
    }

    /// <summary>
    /// 从 CF_HTML 头部文本中解析指定字段的字节偏移量。
    /// </summary>
    /// <param name="text">
    /// CF_HTML 头部文本。
    /// </param>
    /// <param name="key">
    /// 要查找的字段前缀。
    /// </param>
    /// <param name="offset">
    /// 解析得到的字节偏移量。
    /// </param>
    /// <returns>
    /// 如果成功解析则返回 <see langword="true"/>；否则返回 <see langword="false"/>。
    /// </returns>
    private static bool TryParseHeaderOffset(string text, string key, out int offset)
    {
        offset = 0;
        int index = text.IndexOf(key, StringComparison.Ordinal);
        if (index < 0)
            return false;

        int valueStart = index + key.Length;
        int lineEnd = text.IndexOfAny(['\r', '\n'], valueStart);
        string slice = lineEnd >= 0
            ? text[valueStart..lineEnd]
            : text[valueStart..];

        return int.TryParse(slice.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out offset);
    }

    /// <summary>
    /// 将 HTML 片段格式化为 CF_HTML 协议的 UTF-8 字节序列。
    /// </summary>
    /// <param name="html">
    /// 要格式化的 HTML 片段。
    /// </param>
    /// <returns>
    /// 包含 CF_HTML 头部的 UTF-8 字节数组。
    /// </returns>
    private static byte[] FormatCfHtml(string html)
    {
        const string headerTemplate =
            "Version:0.9\r\n" +
            "StartHTML:0000000000\r\n" +
            "EndHTML:0000000000\r\n" +
            "StartFragment:0000000000\r\n" +
            "EndFragment:0000000000\r\n";

        const string prefix = "<html><body><!--StartFragment-->";
        const string suffix = "<!--EndFragment--></body></html>";

        int startHtml = Encoding.UTF8.GetByteCount(headerTemplate);
        int startFragment = startHtml + Encoding.UTF8.GetByteCount(prefix);
        int endFragment = startFragment + Encoding.UTF8.GetByteCount(html);
        int endHtml = endFragment + Encoding.UTF8.GetByteCount(suffix);

        string header = string.Create(
            CultureInfo.InvariantCulture,
            $"Version:0.9\r\nStartHTML:{startHtml:D10}\r\nEndHTML:{endHtml:D10}\r\nStartFragment:{startFragment:D10}\r\nEndFragment:{endFragment:D10}\r\n");

        return Encoding.UTF8.GetBytes($"{header}{prefix}{html}{suffix}");
    }
}
