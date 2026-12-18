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
    private static readonly Lock ClassLock = new();
    private static readonly ConcurrentDictionary<nint, CocoaTrayIcon> Targets = new();
    private static nint s_targetClass;

    private nint _statusItem;
    private nint _button;
    private nint _target;
    private string _tooltip = string.Empty;
    private bool _isVisible = true;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="CocoaTrayIcon"/> 类的新实例。
    /// </summary>
    public CocoaTrayIcon()
    {
        nint statusBar = AppKit.Call("NSStatusBar", "systemStatusBar");
        _statusItem = ObjC.Call(statusBar, "statusItemWithLength:", -1.0);
        if (_statusItem is 0)
            return;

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
            }
        }
    }

    /// <inheritdoc />
    public string Tooltip
    {
        get => _tooltip;
        set
        {
            _tooltip = value;
            if (_button is not 0)
                ObjC.Call(_button, "setToolTip:", value);
        }
    }

    /// <inheritdoc />
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            _isVisible = value;
            if (_statusItem is not 0)
                ObjC.Call(_statusItem, "setVisible:", value);
        }
    }

    /// <inheritdoc />
    public event EventHandler? Clicked;

    /// <inheritdoc />
    public event EventHandler? RightClicked;

    /// <inheritdoc />
    public void SetIcon(byte[] rgbaData, int width, int height)
    {
        if (_button is 0)
            return;

        nint image = CocoaWindow.CreateNSImageFromRgba(rgbaData, width, height);
        if (image is not 0)
            ObjC.Call(_button, "setImage:", image);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_statusItem is not 0)
        {
            nint statusBar = AppKit.Call("NSStatusBar", "systemStatusBar");
            ObjC.Call(statusBar, "removeStatusItem:", _statusItem);
            _statusItem = 0;
            _button = 0;
        }

        if (_target is not 0)
        {
            Targets.TryRemove(_target, out _);
            _target = 0;
        }
    }

    private static nint EnsureTargetClass()
    {
        if (s_targetClass is not 0)
            return s_targetClass;

        lock (ClassLock)
        {
            if (s_targetClass is not 0)
                return s_targetClass;

            nint baseClass = ObjC.GetClass("NSObject");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeStatusItemTarget");
            ObjC.AddMethod(cls, "onStatusItemClicked:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnStatusItemClickedNative, "v@:@");
            ObjC.RegisterClassPair(cls);
            s_targetClass = cls;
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
            if (eventType is 3 or 4)
            {
                trayIcon.RightClicked?.Invoke(trayIcon, EventArgs.Empty);
                return;
            }
        }

        trayIcon.Clicked?.Invoke(trayIcon, EventArgs.Empty);
    }
}
