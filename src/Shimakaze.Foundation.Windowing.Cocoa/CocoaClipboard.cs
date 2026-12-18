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

    /// <inheritdoc />
    public bool IsHtmlSupported => true;

    /// <inheritdoc />
    public bool IsImageSupported => true;

    /// <inheritdoc />
    public string? GetText() => GetStringForType(PasteboardTypeString);

    /// <inheritdoc />
    public void SetText(string text) => SetStringForType(PasteboardTypeString, text);

    /// <inheritdoc />
    public string? GetHtml() => GetStringForType(PasteboardTypeHtml);

    /// <inheritdoc />
    public void SetHtml(string html) => SetStringForType(PasteboardTypeHtml, html);

    /// <inheritdoc />
    public byte[]? GetImage()
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return null;

        nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypePng);
        nint nsData = ObjC.Call(pasteboard, "dataForType:", nsType);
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
    public void SetImage(byte[] imageData)
    {
        ArgumentNullException.ThrowIfNull(imageData);

        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        if (imageData.Length is 0)
            return;

        GCHandle handle = GCHandle.Alloc(imageData, GCHandleType.Pinned);
        try
        {
            nint nsDataClass = ObjC.GetClass("NSData");
            nint nsData = ObjC.Call(nsDataClass, "dataWithBytes:length:", handle.AddrOfPinnedObject(), (nint)imageData.Length);
            if (nsData is not 0)
            {
                nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypePng);
                ObjC.Call(pasteboard, "setData:forType:", nsData, nsType);
            }
        }
        finally
        {
            handle.Free();
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
    }

    private static string? GetStringForType(string pasteboardType)
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return null;

        nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
        nint nsString = ObjC.Call(pasteboard, "stringForType:", nsType);
        return NSStringMarshaller.ConvertToManaged(nsString);
    }

    private static void SetStringForType(string pasteboardType, string value)
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        nint nsType = NSStringMarshaller.ConvertToUnmanaged(pasteboardType);
        nint nsValue = NSStringMarshaller.ConvertToUnmanaged(value);
        ObjC.Call(pasteboard, "setString:forType:", nsValue, nsType);
    }
}
