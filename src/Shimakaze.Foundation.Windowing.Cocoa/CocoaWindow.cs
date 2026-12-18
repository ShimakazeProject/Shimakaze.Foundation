using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSWindow) 的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
public sealed unsafe partial class CocoaWindow : Window
{
    private nint _handle;
    private Size _minSize;
    private Size _maxSize;

    /// <summary>
    /// 初始化 <see cref="CocoaWindow"/> 类的新实例并创建底层 <c>NSWindow</c>。
    /// </summary>
    /// <param name="title">窗口标题。</param>
    /// <param name="width">窗口初始宽度（以点为单位）。</param>
    /// <param name="height">窗口初始高度（以点为单位）。</param>
    public CocoaWindow(string title = "Shimakaze Window", int width = 800, int height = 600)
    {
        nint windowClass = EnsureWindowClass();
        nint allocated = ObjC.Call(windowClass, "alloc");
        var styleMask = NSWindowStyleMask.Titled | NSWindowStyleMask.Closable | NSWindowStyleMask.Miniaturizable | NSWindowStyleMask.Resizable;

        _handle = ObjC.Call(
            allocated,
            "initWithContentRect:styleMask:backing:defer:",
            new CGRect(0, 0, width, height),
            (nuint)styleMask,
            NSBackingStoreBuffered,
            false);

        Windows[_handle] = this;
        ObjC.Call(_handle, "setAcceptsMouseMovedEvents:", true);

        nint dragType = NSStringMarshaller.ConvertToUnmanaged("NSFilenamesPboardType");
        nint dragTypes = ObjC.Call(ObjC.GetClass("NSArray"), "arrayWithObject:", dragType);
        ObjC.Call(_handle, "registerForDraggedTypes:", dragTypes);

        Title = title;
    }

    /// <inheritdoc />
    public override void SetIcon(byte[] rgbaData, int width, int height)
    {
        EnsureNotDestroyed();
        nint image = CreateNSImageFromRgba(rgbaData, width, height);
        if (image is 0)
            return;

        nint app = AppKit.Call("NSApplication", "sharedApplication");
        ObjC.Call(app, "setApplicationIconImage:", image);
    }

    /// <inheritdoc />
    public override void SetCustomCursor(byte[] rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
        EnsureNotDestroyed();
        nint image = CreateNSImageFromRgba(rgbaData, width, height);
        if (image is 0)
            return;

        nint cursor = ObjC.Call(
            ObjC.Call(AppKit.GetClass("NSCursor"), "alloc"),
            "initWithImage:hotSpot:",
            image,
            new CGPoint(hotX, hotY));

        if (cursor is not 0)
            ObjC.Call(cursor, "set");
    }

    internal static nint CreateNSImageFromRgba(byte[] rgbaData, int width, int height)
    {
        if (rgbaData is not { Length: > 0 }
            || width <= 0
            || height <= 0)
        {
            return 0;
        }

        GCHandle handle = GCHandle.Alloc(rgbaData, GCHandleType.Pinned);
        try
        {
            nint dataPtr = handle.AddrOfPinnedObject();
            nint colorSpace = NSStringMarshaller.ConvertToUnmanaged("NSCalibratedRGBColorSpace");
            nint rep = ObjC.CallBitmapRep(
                ObjC.Call(AppKit.GetClass("NSBitmapImageRep"), "alloc"),
                "initWithBitmapDataPlanes:pixelsWide:pixelsHigh:bitsPerSample:samplesPerPixel:hasAlpha:isPlanar:colorSpaceName:bytesPerRow:bitsPerPixel:",
                (nint)(&dataPtr),
                width,
                height,
                8,
                4,
                true,
                false,
                colorSpace,
                width * 4,
                32);

            if (rep is 0)
                return 0;

            nint image = ObjC.Call(
                ObjC.Call(AppKit.GetClass("NSImage"), "alloc"),
                "initWithSize:",
                new CGSize(width, height));

            if (image is not 0)
                ObjC.Call(image, "addRepresentation:", rep);

            return image;
        }
        finally
        {
            handle.Free();
        }
    }

    private Point _imePosition;
    private bool _isImeEnabled = true;
    private bool _hasMarkedText;
    private string _markedText = string.Empty;

    /// <inheritdoc />
    public override bool IsImeEnabled
    {
        get => _isImeEnabled;
        set
        {
            _isImeEnabled = value;
            if (!value && _hasMarkedText)
            {
                _hasMarkedText = false;
                _markedText = string.Empty;
                OnImeCompositionEnd();
            }
        }
    }

    /// <inheritdoc />
    public override void SetImePosition(Point position) => _imePosition = position;

    /// <inheritdoc />
    public override nint Handle => _handle;

    /// <inheritdoc />
    public override bool IsBorderless
    {
        get
        {
            EnsureNotDestroyed();
            return (ObjC.CallNUInt(_handle, "styleMask") & (nuint)NSWindowStyleMask.Titled) is 0;
        }
        set
        {
            EnsureNotDestroyed();
            nuint current = ObjC.CallNUInt(_handle, "styleMask");
            nuint fullscreen = current & (1 << 14);
            nuint baseMask = value
                ? 0
                : (nuint)(NSWindowStyleMask.Titled | NSWindowStyleMask.Closable | NSWindowStyleMask.Miniaturizable | NSWindowStyleMask.Resizable);
            ObjC.Call(_handle, "setStyleMask:", baseMask | fullscreen);
        }
    }

    /// <inheritdoc />
    public override bool IsTopMost
    {
        get
        {
            EnsureNotDestroyed();
            return ObjC.Call(_handle, "level") >= 3;
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setLevel:", (nint)(value ? 3 : 0));
        }
    }

    /// <inheritdoc />
    public override double Opacity
    {
        get
        {
            EnsureNotDestroyed();
            return ObjC.CallDouble(_handle, "alphaValue");
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setAlphaValue:", Math.Clamp(value, 0.0, 1.0));
        }
    }

    /// <inheritdoc />
    public override Size MinSize
    {
        get => _minSize;
        set
        {
            EnsureNotDestroyed();
            _minSize = value;
            ObjC.Call(_handle, "setMinSize:", new CGSize(value.Width, value.Height));
        }
    }

    /// <inheritdoc />
    public override Size MaxSize
    {
        get => _maxSize;
        set
        {
            EnsureNotDestroyed();
            _maxSize = value;
            CGSize cgSize = value is { Width: > 0, Height: > 0 }
                ? new(value.Width, value.Height)
                : new(double.MaxValue, double.MaxValue);
            ObjC.Call(_handle, "setMaxSize:", cgSize);
        }
    }

    /// <inheritdoc />
    public override bool IsFullscreen
    {
        get
        {
            EnsureNotDestroyed();
            return (ObjC.CallNUInt(_handle, "styleMask") & (1 << 14)) is not 0;
        }
        set
        {
            EnsureNotDestroyed();
            if (value != IsFullscreen)
                ObjC.Call(_handle, "toggleFullScreen:", 0);
        }
    }

    /// <inheritdoc />
    public override string Title
    {
        get
        {
            EnsureNotDestroyed();
            return ObjC.CallString(_handle, "title");
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setTitle:", value);
        }
    }

    /// <inheritdoc />
    public override Point Location
    {
        get
        {
            EnsureNotDestroyed();
            var frame = System.Runtime.InteropServices.Marshal.PtrToStructure<CGRect>(ObjC.Call(_handle, "frame"));
            return new((int)frame.Origin.X, (int)frame.Origin.Y);
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setFrameOrigin:", new CGPoint(value.X, value.Y));
        }
    }

    /// <inheritdoc />
    public override Size Size
    {
        get
        {
            EnsureNotDestroyed();
            var frame = System.Runtime.InteropServices.Marshal.PtrToStructure<CGRect>(ObjC.Call(_handle, "frame"));
            return new((int)frame.Size.Width, (int)frame.Size.Height);
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setContentSize:", new CGSize(value.Width, value.Height));
        }
    }

    /// <inheritdoc />
    public override bool IsVisible => _handle is not 0 && ObjC.Call(_handle, "isVisible") is not 0;

    /// <inheritdoc />
    public override WindowState WindowState
    {
        get
        {
            EnsureNotDestroyed();
            if (ObjC.Call(_handle, "isMiniaturized") is not 0)
                return WindowState.Minimized;

            if (ObjC.Call(_handle, "isZoomed") is not 0)
                return WindowState.Maximized;

            return WindowState.Normal;
        }
        set
        {
            switch (value)
            {
                case WindowState.Normal:
                    Restore();
                    break;
                case WindowState.Minimized:
                    Minimize();
                    break;
                case WindowState.Maximized:
                    Maximize();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, null);
            }
        }
    }

    /// <inheritdoc />
    public override void Show()
    {
        EnsureNotDestroyed();
        ObjC.Call(_handle, "makeKeyAndOrderFront:", _handle);
    }

    /// <inheritdoc />
    public override void Hide()
    {
        EnsureNotDestroyed();
        ObjC.Call(_handle, "orderOut:", _handle);
    }

    /// <inheritdoc />
    public override void Minimize()
    {
        EnsureNotDestroyed();
        ObjC.Call(_handle, "miniaturize:", _handle);
    }

    /// <inheritdoc />
    public override void Maximize()
    {
        EnsureNotDestroyed();
        if (ObjC.Call(_handle, "isZoomed") is 0)
            ObjC.Call(_handle, "zoom:", _handle);
    }

    /// <inheritdoc />
    public override void Restore()
    {
        EnsureNotDestroyed();
        if (ObjC.Call(_handle, "isMiniaturized") is not 0)
            ObjC.Call(_handle, "deminiaturize:", _handle);
        else if (ObjC.Call(_handle, "isZoomed") is not 0)
            ObjC.Call(_handle, "zoom:", _handle);
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (_handle is not 0)
            ObjC.Call(_handle, "performClose:", _handle);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_handle is not 0)
        {
            Windows.TryRemove(_handle, out _);
            ObjC.Call(_handle, "close");
            _handle = 0;
        }

        base.Dispose(disposing);
    }

    private void EnsureNotDestroyed()
        => ObjectDisposedException.ThrowIf(_handle is 0, this);
}