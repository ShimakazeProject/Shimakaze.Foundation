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

    /// <inheritdoc />
    public string? GetText()
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return null;

        nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeString);
        nint nsString = ObjC.Call(pasteboard, "stringForType:", nsType);
        return NSStringMarshaller.ConvertToManaged(nsString);
    }

    /// <inheritdoc />
    public void SetText(string text)
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
        nint nsType = NSStringMarshaller.ConvertToUnmanaged(PasteboardTypeString);
        nint nsText = NSStringMarshaller.ConvertToUnmanaged(text);
        ObjC.Call(pasteboard, "setString:forType:", nsText, nsType);
    }

    /// <inheritdoc />
    public void Clear()
    {
        nint pasteboard = AppKit.Call("NSPasteboard", "generalPasteboard");
        if (pasteboard is 0)
            return;

        ObjC.Call(pasteboard, "clearContents");
    }
}
