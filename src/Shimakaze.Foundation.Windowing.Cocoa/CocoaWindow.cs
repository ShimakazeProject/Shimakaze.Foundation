using System;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSWindow) 的 <see cref="Window"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
public sealed partial class CocoaWindow : Window
{
    private nint _handle;
    private nint _view;
    private nint _metalLayer;
    private nint _delegate;
    private nint _customCursor;
    private LogicalSize _minSize;
    private LogicalSize _maxSize;
    private CursorType _cursorType = CursorType.Arrow;
    private InputMode _inputMode = InputMode.Standard;
    private WindowState _lastState = WindowState.Normal;
    private float _lastScaleFactor;
    private nuint _lastModifierFlags;
    private bool _isCursorHidden;
    private bool _isMouseCaptured;
    private bool _isClosing;
    private LogicalPoint _imePosition;
    private bool _isImeEnabled = true;
    private bool _hasMarkedText;
    private string _markedText = string.Empty;

    /// <summary>
    /// 初始化 <see cref="CocoaWindow"/> 类的新实例并创建底层 <c>NSWindow</c>。
    /// </summary>
    /// <param name="title">窗口标题。</param>
    /// <param name="width">窗口初始宽度（以点为单位）。</param>
    /// <param name="height">窗口初始高度（以点为单位）。</param>
    public CocoaWindow(string title = "Shimakaze Window", int width = 800, int height = 600)
    {
        using AutoReleasePool pool = new();
        AppKit.EnsureLoaded();

        nint windowClass = EnsureWindowClass();
        nint viewClass = EnsureViewClass();
        nint delegateClass = EnsureDelegateClass();

        var styleMask = NSWindowStyleMask.Titled
            | NSWindowStyleMask.Closable
            | NSWindowStyleMask.Miniaturizable
            | NSWindowStyleMask.Resizable;

        _handle = ObjC.Call(
            ObjC.Call(windowClass, "alloc"),
            "initWithContentRect:styleMask:backing:defer:",
            new CGRect(100, 100, width, height),
            (nuint)styleMask,
            NSBackingStoreBuffered,
            false);

        if (_handle is 0)
            throw new InvalidOperationException("创建 Cocoa NSWindow 失败。");

        // 禁止窗口在调用 close 时由 AppKit 自动二次释放，交由托管生命周期显式管理。
        ObjC.Call(_handle, "setReleasedWhenClosed:", false);
        ObjC.Call(_handle, "setAcceptsMouseMovedEvents:", true);
        ObjC.Call(_handle, "center");

        _view = ObjC.Call(
            ObjC.Call(viewClass, "alloc"),
            "initWithFrame:",
            new CGRect(0, 0, width, height));

        if (_view is not 0)
        {
            Views[_view] = this;
            ObjC.Call(_view, "setAutoresizingMask:", (nuint)18); // NSViewWidthSizable | NSViewHeightSizable
            _metalLayer = AttachMetalLayer(_view);
            ObjC.Call(_handle, "setContentView:", _view);
            ObjC.Call(_handle, "makeFirstResponder:", _view);

            nint pasteboardTypeFileUrl = NSStringMarshaller.ConvertToUnmanaged("public.file-url");
            nint legacyFilenamesType = NSStringMarshaller.ConvertToUnmanaged("NSFilenamesPboardType");
            nint mutableTypes = ObjC.Call(ObjC.GetClass("NSMutableArray"), "arrayWithCapacity:", (nuint)2);
            if (mutableTypes is not 0)
            {
                if (pasteboardTypeFileUrl is not 0)
                    ObjC.Call(mutableTypes, "addObject:", pasteboardTypeFileUrl);
                if (legacyFilenamesType is not 0)
                    ObjC.Call(mutableTypes, "addObject:", legacyFilenamesType);
                ObjC.Call(_view, "registerForDraggedTypes:", mutableTypes);
            }

            UpdateViewTrackingArea(_view);
        }

        _delegate = ObjC.Call(delegateClass, "new");
        if (_delegate is not 0)
        {
            Delegates[_delegate] = this;
            ObjC.Call(_handle, "setDelegate:", _delegate);
        }

        Windows[_handle] = this;
        _lastScaleFactor = ScaleFactor;
        Title = title;
    }

    /// <inheritdoc />
    public override IWindowNativeHandle NativeHandle => new CocoaNativeHandle(_handle, _view, _metalLayer);

    /// <inheritdoc />
    public override ISoftwareWindowPresenter CreateSoftwarePresenter()
        => new CocoaSoftwarePresenter(_view, _metalLayer);

    /// <inheritdoc />
    public override WindowCapabilities Capabilities =>
        WindowCapabilities.Location
        | WindowCapabilities.Opacity
        | WindowCapabilities.TopMost
        | WindowCapabilities.Borderless
        | WindowCapabilities.Fullscreen
        | WindowCapabilities.MinMaxSize
        | WindowCapabilities.Icon
        | WindowCapabilities.CustomCursor
        | WindowCapabilities.MouseCapture
        | WindowCapabilities.Ime
        | WindowCapabilities.FileDrop;

    /// <inheritdoc />
    public override float ScaleFactor
    {
        get
        {
            if (_handle is 0)
                return 1.0f;

            double factor = ObjC.CallDouble(_handle, "backingScaleFactor");
            return factor > 0 ? (float)factor : 1.0f;
        }
    }

    /// <inheritdoc />
    public override PixelSize ClientPixelSize
    {
        get
        {
            EnsureNotDestroyed();
            if (_view is not 0)
            {
                var bounds = ObjC.CallRect(_view, "bounds");
                var backing = ObjC.CallRect(_view, "convertRectToBacking:", bounds);
                return new(
                    Math.Max(0, (int)Math.Round(Math.Abs(backing.Size.Width))),
                    Math.Max(0, (int)Math.Round(Math.Abs(backing.Size.Height))));
            }

            return base.ClientPixelSize;
        }
    }

    /// <inheritdoc />
    public override bool IsVisible
        => _handle is not 0
            && ObjC.CallBool(_handle, "isVisible");

    /// <inheritdoc />
    public override bool IsFocused
        => _handle is not 0
            && ObjC.CallBool(_handle, "isKeyWindow");

    /// <inheritdoc />
    public override CursorType Cursor
    {
        get => _cursorType;
        set
        {
            EnsureNotDestroyed();
            _cursorType = value;
            ReleaseCustomCursor();
            ApplyCurrentCursor();
        }
    }

    /// <inheritdoc />
    public override InputMode InputMode
    {
        get => _inputMode;
        set
        {
            EnsureNotDestroyed();
            if (_inputMode == value)
                return;

            _inputMode = value;
            UpdateMouseAssociation();
        }
    }

    /// <inheritdoc />
    public override bool IsImeEnabled
    {
        get => _isImeEnabled;
        set
        {
            if (_isImeEnabled == value)
                return;

            _isImeEnabled = value;
            if (!value)
            {
                if (_hasMarkedText)
                {
                    _hasMarkedText = false;
                    _markedText = string.Empty;
                    OnImeCompositionEnd();
                }

                if (_view is not 0)
                {
                    using AutoReleasePool pool = new();
                    nint inputContext = ObjC.Call(_view, "inputContext");
                    if (inputContext is not 0)
                        ObjC.Call(inputContext, "discardMarkedText");
                }
            }
        }
    }

    /// <inheritdoc />
    public override void SetImePosition(LogicalPoint position)
    {
        _imePosition = position;
        if (_view is not 0)
        {
            using AutoReleasePool pool = new();
            nint inputContext = ObjC.Call(_view, "inputContext");
            if (inputContext is not 0)
                ObjC.Call(inputContext, "invalidateCharacterCoordinates");
        }
    }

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
            using AutoReleasePool pool = new();
            nuint current = ObjC.CallNUInt(_handle, "styleMask");
            nuint fullscreen = current & (nuint)NSWindowStyleMask.FullScreen;
            nuint baseMask = value
                ? (nuint)NSWindowStyleMask.Borderless
                : (nuint)(NSWindowStyleMask.Titled | NSWindowStyleMask.Closable | NSWindowStyleMask.Miniaturizable | NSWindowStyleMask.Resizable);
            ObjC.Call(_handle, "setStyleMask:", baseMask | fullscreen);
            if (_view is not 0)
                ObjC.Call(_handle, "makeFirstResponder:", _view);
        }
    }

    /// <inheritdoc />
    public override bool IsTopMost
    {
        get
        {
            EnsureNotDestroyed();
            return ObjC.Call(_handle, "level") >= 3; // NSFloatingWindowLevel
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setLevel:", value ? 3 : 0);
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
            double clamped = Math.Clamp(value, 0.0, 1.0);
            ObjC.Call(_handle, "setOpaque:", clamped >= 1.0);
            ObjC.Call(_handle, "setAlphaValue:", clamped);
        }
    }

    /// <inheritdoc />
    public override LogicalSize MinSize
    {
        get => _minSize;
        set
        {
            EnsureNotDestroyed();
            _minSize = value;
            CGSize cgSize = new(Math.Max(0, value.Width), Math.Max(0, value.Height));
            ObjC.Call(_handle, "setContentMinSize:", cgSize);
        }
    }

    /// <inheritdoc />
    public override LogicalSize MaxSize
    {
        get => _maxSize;
        set
        {
            EnsureNotDestroyed();
            _maxSize = value;
            double maxW = value.Width > 0 ? value.Width : 100000.0;
            double maxH = value.Height > 0 ? value.Height : 100000.0;
            ObjC.Call(_handle, "setContentMaxSize:", new CGSize(maxW, maxH));
        }
    }

    /// <inheritdoc />
    public override bool IsFullscreen
    {
        get
        {
            EnsureNotDestroyed();
            return (ObjC.CallNUInt(_handle, "styleMask") & (nuint)NSWindowStyleMask.FullScreen) is not 0;
        }
        set
        {
            EnsureNotDestroyed();
            if (value != IsFullscreen)
            {
                using AutoReleasePool pool = new();
                ObjC.Call(_handle, "toggleFullScreen:", 0);
            }
        }
    }

    /// <inheritdoc />
    public override string Title
    {
        get
        {
            EnsureNotDestroyed();
            using AutoReleasePool pool = new();
            return ObjC.CallString(_handle, "title") ?? string.Empty;
        }
        set
        {
            EnsureNotDestroyed();
            using AutoReleasePool pool = new();
            ObjC.Call(_handle, "setTitle:", value ?? string.Empty);
        }
    }

    /// <inheritdoc />
    public override LogicalPoint Location
    {
        get
        {
            EnsureNotDestroyed();
            var frame = ObjC.CallRect(_handle, "frame");
            double primaryHeight = CocoaApplication.GetPrimaryScreenHeight();
            double topY = primaryHeight > 0
                ? primaryHeight - frame.Origin.Y - frame.Size.Height
                : frame.Origin.Y;
            return new(frame.Origin.X, topY);
        }
        set
        {
            EnsureNotDestroyed();
            double primaryHeight = CocoaApplication.GetPrimaryScreenHeight();
            if (primaryHeight > 0)
            {
                // setFrameTopLeftPoint: 接受的是窗口左上角在 macOS 屏幕坐标系中的位置
                ObjC.Call(_handle, "setFrameTopLeftPoint:", new CGPoint(value.X, primaryHeight - value.Y));
            }
            else
            {
                ObjC.Call(_handle, "setFrameOrigin:", new CGPoint(value.X, value.Y));
            }
        }
    }

    /// <inheritdoc />
    public override LogicalSize Size
    {
        get
        {
            EnsureNotDestroyed();
            if (_view is not 0)
            {
                var bounds = ObjC.CallRect(_view, "bounds");
                return new(bounds.Size.Width, bounds.Size.Height);
            }

            var frame = ObjC.CallRect(_handle, "frame");
            var content = ObjC.CallRect(_handle, "contentRectForFrameRect:", frame);
            return new(content.Size.Width, content.Size.Height);
        }
        set
        {
            EnsureNotDestroyed();
            ObjC.Call(_handle, "setContentSize:", new CGSize(Math.Max(1, value.Width), Math.Max(1, value.Height)));
        }
    }

    /// <inheritdoc />
    public override WindowState WindowState
    {
        get
        {
            EnsureNotDestroyed();
            if (ObjC.CallBool(_handle, "isMiniaturized"))
                return WindowState.Minimized;

            if (ObjC.CallBool(_handle, "isZoomed"))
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
    /// <remarks>
    /// 在 macOS 上，此方法修改的是全局应用程序 Dock 图标（<c>NSApplication.sharedApplication.applicationIconImage</c>），而非单个窗口的图标。
    /// </remarks>
    public override void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        nint image = CreateNSImageFromRgba(rgbaData, width, height);
        if (image is 0)
            return;

        try
        {
            nint app = AppKit.Call("NSApplication", "sharedApplication");
            ObjC.Call(app, "setApplicationIconImage:", image);
        }
        finally
        {
            ObjC.Call(image, "release");
        }
    }

    /// <inheritdoc />
    public override void SetCustomCursor(ReadOnlySpan<byte> rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        ReleaseCustomCursor();

        if (rgbaData.IsEmpty
            || width <= 0
            || height <= 0)
        {
            ApplyCurrentCursor();
            return;
        }

        nint image = CreateNSImageFromRgba(rgbaData, width, height);
        if (image is 0)
            return;

        try
        {
            nint cursor = ObjC.Call(
                ObjC.Call(AppKit.GetClass("NSCursor"), "alloc"),
                "initWithImage:hotSpot:",
                image,
                new CGPoint(hotX, hotY));

            if (cursor is not 0)
            {
                _customCursor = cursor;
                EnsureCursorVisible(true);
                ObjC.Call(cursor, "set");
                if (_handle is not 0
                    && _view is not 0)
                {
                    ObjC.Call(_handle, "invalidateCursorRectsForView:", _view);
                }
            }
        }
        finally
        {
            ObjC.Call(image, "release");
        }
    }

    /// <inheritdoc />
    public override void CaptureMouse()
    {
        EnsureNotDestroyed();
        _isMouseCaptured = true;
        UpdateMouseAssociation();
    }

    /// <inheritdoc />
    public override void ReleaseMouseCapture()
    {
        EnsureNotDestroyed();
        _isMouseCaptured = false;
        UpdateMouseAssociation();
    }

    /// <inheritdoc />
    public override void Show()
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        ObjC.Call(_handle, "makeKeyAndOrderFront:", 0);
        if (_view is not 0)
            ObjC.Call(_handle, "makeFirstResponder:", _view);
    }

    /// <inheritdoc />
    public override void Hide()
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        ObjC.Call(_handle, "orderOut:", 0);
    }

    /// <inheritdoc />
    public override void Minimize()
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        ObjC.Call(_handle, "miniaturize:", 0);
    }

    /// <inheritdoc />
    public override void Maximize()
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        if (ObjC.CallBool(_handle, "isMiniaturized"))
            ObjC.Call(_handle, "deminiaturize:", 0);
        if (!ObjC.CallBool(_handle, "isZoomed"))
            ObjC.Call(_handle, "zoom:", 0);
    }

    /// <inheritdoc />
    public override void Restore()
    {
        EnsureNotDestroyed();
        using AutoReleasePool pool = new();
        if (ObjC.CallBool(_handle, "isMiniaturized"))
            ObjC.Call(_handle, "deminiaturize:", 0);
        else if (ObjC.CallBool(_handle, "isZoomed"))
            ObjC.Call(_handle, "zoom:", 0);
    }

    /// <inheritdoc />
    public override void Close()
    {
        if (_handle is 0
            || _isClosing)
        {
            return;
        }

        if (!RequestClose())
            return;

        DestroyNativeWindow(raiseClosed: true);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        DestroyNativeWindow(raiseClosed: false);
        base.Dispose(disposing);
    }

    internal static unsafe nint CreateNSImageFromRgba(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        if (rgbaData.IsEmpty
            || width <= 0
            || height <= 0
            || rgbaData.Length < width * height * 4)
        {
            return 0;
        }

        // 传入 planes = 0 让 NSBitmapImageRep 自行分配并持有像素缓冲区，然后拷贝 RGBA 数据，避免栈指针悬垂。
        nint colorSpace = NSStringMarshaller.ConvertToUnmanaged("NSDeviceRGBColorSpace");
        nint rep = ObjC.CallBitmapRep(
            ObjC.Call(AppKit.GetClass("NSBitmapImageRep"), "alloc"),
            "initWithBitmapDataPlanes:pixelsWide:pixelsHigh:bitsPerSample:samplesPerPixel:hasAlpha:isPlanar:colorSpaceName:bytesPerRow:bitsPerPixel:",
            0,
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

        try
        {
            nint bitmapData = ObjC.Call(rep, "bitmapData");
            if (bitmapData is 0)
                return 0;

            rgbaData[..(width * height * 4)].CopyTo(new Span<byte>((void*)bitmapData, width * height * 4));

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
            ObjC.Call(rep, "release");
        }
    }

    private bool RequestClose()
    {
        if (_isClosing)
            return false;

        _isClosing = true;
        try
        {
            System.ComponentModel.CancelEventArgs args = new();
            OnClosing(args);
            return !args.Cancel;
        }
        finally
        {
            _isClosing = false;
        }
    }

    private void DestroyNativeWindow(bool raiseClosed)
    {
        if (_handle is 0)
            return;

        using AutoReleasePool pool = new();

        if (_isMouseCaptured
            || _inputMode is InputMode.Raw)
        {
            _isMouseCaptured = false;
            _inputMode = InputMode.Standard;
            _ = AppKit.CGAssociateMouseAndMouseCursorPosition(1);
        }

        EnsureCursorVisible(true);
        ReleaseCustomCursor();

        nint windowHandle = _handle;
        _handle = 0;

        Windows.TryRemove(windowHandle, out _);

        if (_view is not 0)
        {
            Views.TryRemove(_view, out _);
            ObjC.Call(_view, "release");
            _view = 0;
        }

        _metalLayer = 0;

        ObjC.Call(windowHandle, "setDelegate:", 0);
        if (_delegate is not 0)
        {
            Delegates.TryRemove(_delegate, out _);
            ObjC.Call(_delegate, "release");
            _delegate = 0;
        }

        ObjC.Call(windowHandle, "orderOut:", 0);
        ObjC.Call(windowHandle, "close");
        ObjC.Call(windowHandle, "release");

        if (raiseClosed)
            OnClosed(EventArgs.Empty);
    }

    private void ReleaseCustomCursor()
    {
        if (_customCursor is not 0)
        {
            ObjC.Call(_customCursor, "release");
            _customCursor = 0;
        }
    }

    private void EnsureCursorVisible(bool visible)
    {
        if (visible)
        {
            if (_isCursorHidden)
            {
                _isCursorHidden = false;
                AppKit.Call("NSCursor", "unhide");
            }
        }
        else if (!_isCursorHidden)
        {
            _isCursorHidden = true;
            AppKit.Call("NSCursor", "hide");
        }
    }

    private void ApplyCurrentCursor()
    {
        using AutoReleasePool pool = new();
        if (_customCursor is not 0)
        {
            EnsureCursorVisible(true);
            ObjC.Call(_customCursor, "set");
            return;
        }

        if (_cursorType is CursorType.None)
        {
            EnsureCursorVisible(false);
            return;
        }

        EnsureCursorVisible(true);
        nint nsCursor = ResolveSystemCursor(_cursorType);
        if (nsCursor is not 0)
            ObjC.Call(nsCursor, "set");
    }

    private static nint AttachMetalLayer(nint view)
    {
        nint metalLayerClass = ObjC.GetClass("CAMetalLayer");
        if (metalLayerClass is 0)
            return 0;

        nint existingLayer = ObjC.Call(view, "layer");
        if (existingLayer is not 0
            && ObjC.CallBool(existingLayer, "isKindOfClass:", metalLayerClass))
        {
            return existingLayer;
        }

        nint metalLayer = ObjC.Call(metalLayerClass, "layer");
        if (metalLayer is 0)
            return 0;

        ObjC.Call(view, "setWantsLayer:", true);
        ObjC.Call(view, "setLayer:", metalLayer);
        return metalLayer;
    }

    private static nint ResolveSystemCursor(CursorType cursorType)
    {
        nint cursorClass = AppKit.GetClass("NSCursor");
        if (cursorClass is 0)
            return 0;

        string selector = cursorType switch
        {
            CursorType.IBeam => "IBeamCursor",
            CursorType.Crosshair => "crosshairCursor",
            CursorType.Hand => "pointingHandCursor",
            CursorType.SizeNS => "resizeUpDownCursor",
            CursorType.SizeWE => "resizeLeftRightCursor",
            CursorType.SizeAll => "openHandCursor",
            CursorType.No => "operationNotAllowedCursor",
            CursorType.Arrow or CursorType.Wait or CursorType.SizeNWSE or CursorType.SizeNESW or CursorType.None or _ => "arrowCursor",
        };

        return ObjC.CallBool(cursorClass, "respondsToSelector:", ObjC.RegisterSelector(selector))
            ? ObjC.Call(cursorClass, selector)
            : ObjC.Call(cursorClass, "arrowCursor");
    }

    private void UpdateMouseAssociation()
    {
        bool disassociate = _inputMode is InputMode.Raw
            && _isMouseCaptured;
        _ = AppKit.CGAssociateMouseAndMouseCursorPosition(disassociate ? 0 : 1);
    }

    private void UpdateWindowStateIfChanged()
    {
        if (_handle is 0)
            return;

        var current = WindowState;
        if (current == _lastState)
            return;

        _lastState = current;
        OnStateChanged(new(current));
    }

    private void EnsureNotDestroyed()
        => ObjectDisposedException.ThrowIf(_handle is 0, this);
}