using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSPasteboard) 的 <see cref="IClipboard"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class CocoaClipboard : IClipboard
{
    private const string PasteboardTypeString = "public.utf8-plain-text";
    private const string PasteboardTypeHtml = "public.html";
    private const string PasteboardTypePng = "public.png";
    private const string PasteboardTypeTiff = "public.tiff";

    /// <inheritdoc />
    public IEnumerable<ClipboardPayload> GetPayloads()
    {
        List<ClipboardPayload> result = [];
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return result;

        string? text = GetStringForType(pasteboard, PasteboardTypeString);
        if (text is not null)
            result.Add(new(MediaTypes.TextPlain, Encoding.UTF8.GetBytes(text)));

        string? html = GetStringForType(pasteboard, PasteboardTypeHtml);
        if (html is not null)
            result.Add(new(MediaTypes.TextHtml, Encoding.UTF8.GetBytes(html)));

        byte[]? image = GetImageBytes(pasteboard);
        if (image is { Length: > 0 })
            result.Add(new(MediaTypes.ImagePng, image));

        return result;
    }

    /// <inheritdoc />
    public unsafe void SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads)
    {
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        if (payloads.IsEmpty)
            return;

        foreach (var payload in payloads)
        {
            if (payload.Data.IsEmpty)
                continue;

            string? pasteboardType = MapMediaTypeToPasteboardType(payload.MediaType);
            if (pasteboardType is null)
                continue;

            if (pasteboardType is PasteboardTypeString or PasteboardTypeHtml)
            {
                string value = Encoding.UTF8.GetString(payload.Data.Span);
                nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
                nint nsValue = NSStringMarshaller.ConvertToUnmanaged(value);
                _ = ObjC.Call(pasteboard, "setString:forType:", nsValue, nsType);
            }
            else
            {
                fixed (byte* pBytes = payload.Data.Span)
                {
                    nint nsDataClass = ObjC.GetClass("NSData");
                    nint nsData = ObjC.Call(nsDataClass, "dataWithBytes:length:", (nint)pBytes, payload.Data.Length);
                    if (nsData is not 0)
                    {
                        nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
                        _ = ObjC.Call(pasteboard, "setData:forType:", nsData, nsType);
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
    }

    private static string? MapMediaTypeToPasteboardType(string mediaType)
        => mediaType switch
        {
            MediaTypes.TextPlain => PasteboardTypeString,
            MediaTypes.TextHtml => PasteboardTypeHtml,
            MediaTypes.ImagePng => PasteboardTypePng,
            "image/tiff" => PasteboardTypeTiff,
            _ => null,
        };

    private static string? GetStringForType(nint pasteboard, string pasteboardType)
    {
        nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
        nint nsString = ObjC.Call(pasteboard, "stringForType:", nsType);
        return NSStringMarshaller.ConvertToManaged(nsString);
    }

    private static byte[]? GetImageBytes(nint pasteboard)
    {
        nint nsPngType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypePng);
        nint nsData = ObjC.Call(pasteboard, "dataForType:", nsPngType);

        // macOS 截图或复制图像时常以 TIFF 存入剪贴板，若无 PNG 则尝试将 TIFF 转为 PNG 字节返回。
        if (nsData is 0)
        {
            nint nsTiffType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeTiff);
            nint tiffData = ObjC.Call(pasteboard, "dataForType:", nsTiffType);
            if (tiffData is not 0)
            {
                nint bitmapRep = ObjC.Call(AppKit.GetClass("NSBitmapImageRep"), "imageRepWithData:", tiffData);
                if (bitmapRep is not 0)
                    nsData = ObjC.Call(bitmapRep, "representationUsingType:properties:", (nuint)4, 0); // NSBitmapImageFileTypePNG = 4
            }
        }

        if (nsData is 0)
            return null;

        nint length = ObjC.Call(nsData, "length");
        if (length <= 0)
            return null;

        nint bytesPtr = ObjC.Call(nsData, "bytes");
        if (bytesPtr is 0)
            return null;

        byte[] result = new byte[(int)length];
        Marshal.Copy(bytesPtr, result, 0, (int)length);
        return result;
    }

    private static class MediaTypes
    {
        public const string TextPlain = "text/plain";
        public const string TextHtml = "text/html";
        public const string ImagePng = "image/png";
    }
}
