using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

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
    public bool IsHtmlSupported => true;

    /// <inheritdoc />
    public bool IsImageSupported => true;

    /// <inheritdoc />
    public string? GetText() => GetStringForType(PasteboardTypeString);

    /// <inheritdoc />
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeString);
        nint nsValue = NSStringMarshaller.ConvertToUnmanaged(text);
        _ = ObjC.Call(pasteboard, "setString:forType:", nsValue, nsType);
    }

    /// <inheritdoc />
    public string? GetHtml() => GetStringForType(PasteboardTypeHtml);

    /// <inheritdoc />
    public void SetHtml(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        // 保留剪贴板上当前可能已写入的纯文本备用项，使同一粘贴周期内文本与 HTML 可共存（如示例 F9 同时写入 Text 和 HTML）。
        string? existingText = GetStringForType(PasteboardTypeString);
        ObjC.Call(pasteboard, "clearContents");

        nint nsHtmlType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeHtml);
        nint nsHtmlValue = NSStringMarshaller.ConvertToUnmanaged(html);
        _ = ObjC.Call(pasteboard, "setString:forType:", nsHtmlValue, nsHtmlType);

        if (!string.IsNullOrEmpty(existingText))
        {
            nint nsTextType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeString);
            nint nsTextValue = NSStringMarshaller.ConvertToUnmanaged(existingText);
            _ = ObjC.Call(pasteboard, "setString:forType:", nsTextValue, nsTextType);
        }
    }

    /// <inheritdoc />
    public byte[]? GetImage()
    {
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return null;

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

    /// <inheritdoc />
    public unsafe void SetImage(byte[] imageData)
    {
        ArgumentNullException.ThrowIfNull(imageData);
        using AutoReleasePool pool = new();

        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        if (imageData.Length is 0)
            return;

        fixed (byte* pBytes = imageData)
        {
            nint nsDataClass = ObjC.GetClass("NSData");
            nint nsData = ObjC.Call(nsDataClass, "dataWithBytes:length:", (nint)pBytes, imageData.Length);
            if (nsData is not 0)
            {
                nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypePng);
                _ = ObjC.Call(pasteboard, "setData:forType:", nsData, nsType);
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

    private static string? GetStringForType(string pasteboardType)
    {
        using AutoReleasePool pool = new();
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return null;

        nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
        nint nsString = ObjC.Call(pasteboard, "stringForType:", nsType);
        return NSStringMarshaller.ConvertToManaged(nsString);
    }
}