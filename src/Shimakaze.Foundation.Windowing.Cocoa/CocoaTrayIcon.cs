using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSStatusBar / NSStatusItem) 的 <see cref="ITrayIcon"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed unsafe class CocoaTrayIcon : ITrayIcon
{
    // NSEventMaskLeftMouseUp (1 << 2) | NSEventMaskRightMouseUp (1 << 4)
    private const nuint ActionEventMask = (1u << 2) | (1u << 4);
    private const nuint NSEventTypeRightMouseDown = 3;
    private const nuint NSEventTypeRightMouseUp = 4;
    private const nuint NSEventModifierFlagControl = 1u << 18;

    private static readonly Lock ClassLock = new();
    private static readonly ConcurrentDictionary<nint, CocoaTrayIcon> Targets = new();
    private static nint s_targetClass;

    private nint _statusItem;
    private nint _button;
    private nint _target;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="CocoaTrayIcon"/> 类的新实例。
    /// </summary>
    public CocoaTrayIcon()
    {
        using AutoReleasePool pool = new();
        AppKit.EnsureLoaded();
        nint statusBar = AppKit.Call("NSStatusBar", "systemStatusBar");
        if (statusBar is 0)
            return;

        _statusItem = ObjC.Call(statusBar, "statusItemWithLength:", -1.0); // NSVariableStatusItemLength
        if (_statusItem is 0)
            return;

        ObjC.Call(_statusItem, "retain");
        _button = ObjC.Call(_statusItem, "button");
        if (_button is not 0)
        {
            nint targetClass = EnsureTargetClass();
            _target = ObjC.Call(targetClass, "new");
            if (_target is not 0)
            {
                Targets[_target] = this;
                ObjC.Call(_button, "setTarget:", _target);
                ObjC.Call(_button, "setAction:", ObjC.RegisterSelector("onStatusItemClicked:"));
                _ = ObjC.Call(_button, "sendActionOn:", ActionEventMask);
            }
        }
    }

    /// <inheritdoc />
    public string Tooltip
    {
        get;
        set
        {
            field = value ?? string.Empty;
            if (_button is not 0)
            {
                using AutoReleasePool pool = new();
                ObjC.Call(_button, "setToolTip:", field);
            }
        }
    } = string.Empty;

    /// <inheritdoc />
    public bool IsVisible
    {
        get;
        set
        {
            field = value;
            if (_statusItem is not 0)
            {
                using AutoReleasePool pool = new();
                ObjC.Call(_statusItem, "setVisible:", value);
            }
        }
    } = true;

    /// <inheritdoc />
    public event EventHandler? Clicked;

    /// <inheritdoc />
    public event EventHandler? RightClicked;

    /// <inheritdoc />
    public void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        if (_button is 0)
            return;

        using AutoReleasePool pool = new();
        nint image = CocoaWindow.CreateNSImageFromRgba(rgbaData, width, height);
        if (image is not 0)
        {
            try
            {
                ObjC.Call(image, "setSize:", new CGSize(18, 18));
                ObjC.Call(_button, "setImage:", image);
            }
            finally
            {
                ObjC.Call(image, "release");
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        using AutoReleasePool pool = new();

        if (_button is not 0)
        {
            ObjC.Call(_button, "setTarget:", 0);
            _button = 0;
        }

        if (_statusItem is not 0)
        {
            nint statusBar = AppKit.Call("NSStatusBar", "systemStatusBar");
            if (statusBar is not 0)
                ObjC.Call(statusBar, "removeStatusItem:", _statusItem);
            ObjC.Call(_statusItem, "release");
            _statusItem = 0;
        }

        if (_target is not 0)
        {
            Targets.TryRemove(_target, out _);
            ObjC.Call(_target, "release");
            _target = 0;
        }
    }

    private static nint EnsureTargetClass()
    {
        nint existing = Volatile.Read(ref s_targetClass);
        if (existing is not 0)
            return existing;

        using (ClassLock.EnterScope())
        {
            if (s_targetClass is not 0)
                return s_targetClass;

            nint baseClass = ObjC.GetClass("NSObject");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeStatusItemTarget");
            ObjC.AddMethod(cls, "onStatusItemClicked:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnStatusItemClickedNative, "v@:@");
            ObjC.RegisterClassPair(cls);
            Volatile.Write(ref s_targetClass, cls);
            return cls;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnStatusItemClickedNative(nint self, nint op, nint sender)
    {
        if (!Targets.TryGetValue(self, out var trayIcon))
            return;

        nint app = AppKit.Call("NSApplication", "sharedApplication");
        nint currentEvent = ObjC.Call(app, "currentEvent");
        if (currentEvent is not 0)
        {
            nuint eventType = ObjC.CallNUInt(currentEvent, "type");
            nuint modifiers = ObjC.CallNUInt(currentEvent, "modifierFlags");
            if (eventType is NSEventTypeRightMouseDown or NSEventTypeRightMouseUp
                || (modifiers & NSEventModifierFlagControl) is not 0)
            {
                trayIcon.RightClicked?.Invoke(trayIcon, EventArgs.Empty);
                return;
            }
        }

        trayIcon.Clicked?.Invoke(trayIcon, EventArgs.Empty);
    }
}