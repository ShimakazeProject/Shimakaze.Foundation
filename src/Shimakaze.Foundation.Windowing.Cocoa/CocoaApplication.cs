using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (AppKit) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
public sealed unsafe partial class CocoaApplication : Application
{
    private const string CarbonLib = "/System/Library/Frameworks/Carbon.framework/Carbon";
    private const uint EventClassKeyboard = 0x6B657962; // 'keyb'
    private const uint EventHotKeyPressed = 5;
    private const uint HotKeySignature = 0x534B5A48; // 'SKZH'
    private const nuint NSEventTypeApplicationDefined = 15;
    private const short WakeUpEventSubtype = 0x534B;

    private static readonly Lock ObserverClassLock = new();
    private static readonly TimeSpan DispatcherBudget = TimeSpan.FromMilliseconds(8);
    private static nint s_observerClass;

    private readonly nint _handle;
    private readonly CocoaClipboard _clipboard = new();
    private readonly CocoaFileDialog _fileDialog = new();
    private readonly CocoaMessageBox _messageBox = new();
    private readonly ConcurrentDictionary<int, (nint HotKeyRef, Key Key, KeyModifiers Modifiers)> _hotkeys = new();
    private GCHandle _selfHandle;
    private nint _hotKeyHandlerRef;
    private nint _observerTarget;
    private nint _dispatchTimer;
    private SystemTheme _lastTheme;
    private volatile bool _running;
    private bool _disposed;

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override SystemTheme SystemTheme => ReadCurrentSystemTheme(_handle);

    /// <summary>
    /// 初始化 <see cref="CocoaApplication"/> 类的新实例。
    /// </summary>
    public CocoaApplication()
        : base()
    {
        using AutoReleasePool pool = new();
        AppKit.EnsureLoaded();
        _selfHandle = GCHandle.Alloc(this);
        _handle = AppKit.Call("NSApplication", "sharedApplication");
        ObjC.Call(_handle, "setActivationPolicy:", (nuint)0); // NSApplicationActivationPolicyRegular

        _lastTheme = ReadCurrentSystemTheme(_handle);
        RegisterSystemObservers();
    }

    /// <summary>
    /// 向 <see cref="WindowingPlatform"/> 注册 Cocoa 后端。
    /// </summary>
    public static void Initialize()
        => WindowingPlatform.Register(
            "Cocoa",
            OperatingSystem.IsMacOS,
            static () => OperatingSystem.IsMacOS()
                ? new CocoaApplication()
                : throw new PlatformNotSupportedException());

    /// <inheritdoc />
    public override ApplicationCapabilities Capabilities =>
        ApplicationCapabilities.Clipboard
        | ApplicationCapabilities.FileDialog
        | ApplicationCapabilities.MessageBox
        | ApplicationCapabilities.TrayIcon
        | ApplicationCapabilities.GlobalHotkey
        | ApplicationCapabilities.SystemTheme
        | ApplicationCapabilities.Monitors;

    /// <inheritdoc />
    protected override Window CreateWindowCore() => new CocoaWindow();

    /// <inheritdoc />
    protected override void RunCore()
    {
        using (AutoReleasePool startupPool = new())
        {
            ObjC.Call(_handle, "finishLaunching");
            ObjC.Call(_handle, "activateIgnoringOtherApps:", true);
            StartCommonModeDispatchTimer();
        }

        _running = true;
        nint nsDateClass = ObjC.GetClass("NSDate");

        try
        {
            while (_running)
            {
                using AutoReleasePool loopPool = new();

                ProcessDispatcherQueue(DispatcherBudget);
                if (!_running)
                    break;

                nint runLoopMode = NSStringMarshaller.ConvertToUnmanaged("kCFRunLoopDefaultMode");
                nint untilDate = HasPendingDispatcherTasks
                    ? ObjC.Call(nsDateClass, "distantPast")
                    : ObjC.Call(nsDateClass, "distantFuture");

                nint nsEvent = ObjC.CallNextEvent(
                    _handle,
                    "nextEventMatchingMask:untilDate:inMode:dequeue:",
                    ulong.MaxValue,
                    untilDate,
                    runLoopMode,
                    true);

                while (nsEvent is not 0)
                {
                    if (!IsWakeUpEvent(nsEvent))
                    {
                        ObjC.Call(_handle, "sendEvent:", nsEvent);
                        ObjC.Call(_handle, "updateWindows");
                    }

                    if (!_running)
                        break;

                    nint pastDate = ObjC.Call(nsDateClass, "distantPast");
                    nsEvent = ObjC.CallNextEvent(
                        _handle,
                        "nextEventMatchingMask:untilDate:inMode:dequeue:",
                        ulong.MaxValue,
                        pastDate,
                        runLoopMode,
                        true);
                }
            }
        }
        finally
        {
            StopCommonModeDispatchTimer();
        }
    }

    /// <inheritdoc />
    protected override void WakeUpMainLoop()
    {
        if (_disposed
            || _handle is 0)
        {
            return;
        }

        using AutoReleasePool pool = new();
        nint nsEventClass = AppKit.GetClass("NSEvent");
        if (nsEventClass is 0)
            return;

        nint wakeEvent = ObjC.CallOtherEvent(
            nsEventClass,
            "otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:",
            NSEventTypeApplicationDefined,
            default,
            0,
            0.0,
            0,
            0,
            WakeUpEventSubtype,
            0,
            0);

        if (wakeEvent is not 0)
            ObjC.CallPostEvent(_handle, "postEvent:atStart:", wakeEvent, false);
    }

    /// <inheritdoc />
    protected override void ShutdownCore()
    {
        _running = false;
        if (_handle is not 0)
        {
            using AutoReleasePool pool = new();
            ObjC.Call(_handle, "stop:", 0);
        }

        WakeUpMainLoop();
    }

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => new CocoaTrayIcon();

    /// <inheritdoc />
    protected override bool RegisterHotkeyCore(int id, Key key, KeyModifiers modifiers)
    {
        if (_hotkeys.ContainsKey(id))
            return false;

        if (!CocoaInput.TryMapToVirtualKeyCode(key, out uint keyCode))
            return false;

        EnsureHotKeyHandler();
        uint carbonMods = MapToCarbonModifiers(modifiers);
        EventHotKeyID hotKeyId = new(HotKeySignature, (uint)id);
        int status = RegisterEventHotKey(keyCode, carbonMods, hotKeyId, GetApplicationEventTarget(), 0, out nint hotKeyRef);
        if (status is not 0
            || hotKeyRef is 0)
        {
            return false;
        }

        _hotkeys[id] = (hotKeyRef, key, modifiers);
        return true;
    }

    /// <inheritdoc />
    protected override void UnregisterHotkeyCore(int id)
    {
        if (_hotkeys.TryRemove(id, out var entry))
            _ = UnregisterEventHotKey(entry.HotKeyRef);
    }

    /// <inheritdoc />
    public override IReadOnlyList<MonitorInfo> GetMonitors()
    {
        using AutoReleasePool pool = new();
        nint screens = AppKit.Call("NSScreen", "screens");
        if (screens is 0)
            return [];

        nint count = ObjC.Call(screens, "count");
        if (count <= 0)
            return [];

        nint primaryScreen = ObjC.Call(screens, "objectAtIndex:", (nuint)0);
        double primaryHeight = primaryScreen is not 0
            ? ObjC.CallRect(primaryScreen, "frame").Size.Height
            : 0.0;

        nint nsScreenNumberKey = NSStringMarshaller.ConvertToUnmanaged("NSScreenNumber");
        List<MonitorInfo> monitors = [with((int)count)];
        for (int i = 0; i < (int)count; i++)
        {
            nint screen = ObjC.Call(screens, "objectAtIndex:", (nuint)i);
            if (screen is 0)
                continue;

            var frame = ObjC.CallRect(screen, "frame");
            var visibleFrame = ObjC.CallRect(screen, "visibleFrame");
            double scaleFactor = ObjC.CallDouble(screen, "backingScaleFactor");
            if (scaleFactor <= 0)
                scaleFactor = 1.0;

            nint nsName = ObjC.Call(screen, "localizedName");
            string name = NSStringMarshaller.ConvertToManaged(nsName) ?? $"Display {i + 1}";

            int refreshRate = GetScreenRefreshRate(screen, nsScreenNumberKey);

            // macOS 屏幕坐标原点位于主屏幕左下角，转换为统一的左上角原点逻辑坐标系。
            double boundsY = primaryHeight - frame.Origin.Y - frame.Size.Height;
            double workY = primaryHeight - visibleFrame.Origin.Y - visibleFrame.Size.Height;

            monitors.Add(new()
            {
                Handle = screen,
                Name = name,
                Bounds = new(frame.Origin.X, boundsY, frame.Size.Width, frame.Size.Height),
                WorkingArea = new(visibleFrame.Origin.X, workY, visibleFrame.Size.Width, visibleFrame.Size.Height),
                ScaleFactor = scaleFactor,
                RefreshRate = refreshRate,
                IsPrimary = i is 0,
            });
        }

        return monitors;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        _running = false;

        using (AutoReleasePool pool = new())
        {
            StopCommonModeDispatchTimer();
            UnregisterSystemObservers();
        }

        foreach (var entry in _hotkeys.Values)
            _ = UnregisterEventHotKey(entry.HotKeyRef);
        _hotkeys.Clear();

        if (_hotKeyHandlerRef is not 0)
        {
            _ = RemoveEventHandler(_hotKeyHandlerRef);
            _hotKeyHandlerRef = 0;
        }

        if (_selfHandle.IsAllocated)
            _selfHandle.Free();

        base.Dispose(disposing);
    }

    internal static double GetPrimaryScreenHeight()
    {
        nint screens = AppKit.Call("NSScreen", "screens");
        if (screens is 0
            || ObjC.Call(screens, "count") <= 0)
        {
            return 0.0;
        }

        nint primary = ObjC.Call(screens, "objectAtIndex:", (nuint)0);
        return primary is not 0 ? ObjC.CallRect(primary, "frame").Size.Height : 0.0;
    }

    private static bool IsWakeUpEvent(nint nsEvent)
        => ObjC.CallNUInt(nsEvent, "type") is NSEventTypeApplicationDefined
            && (short)ObjC.Call(nsEvent, "subtype") is WakeUpEventSubtype;

    private static SystemTheme ReadCurrentSystemTheme(nint appHandle)
    {
        using AutoReleasePool pool = new();
        if (appHandle is not 0)
        {
            nint appearance = ObjC.Call(appHandle, "effectiveAppearance");
            if (appearance is not 0)
            {
                nint nsName = ObjC.Call(appearance, "name");
                string? name = NSStringMarshaller.ConvertToManaged(nsName);
                if (!string.IsNullOrEmpty(name))
                {
                    return name.Contains("Dark", StringComparison.OrdinalIgnoreCase)
                        ? SystemTheme.Dark
                        : SystemTheme.Light;
                }
            }
        }

        nint defaults = ObjC.Call(ObjC.GetClass("NSUserDefaults"), "standardUserDefaults");
        if (defaults is not 0)
        {
            nint key = NSStringMarshaller.ConvertToUnmanaged("AppleInterfaceStyle");
            nint style = ObjC.Call(defaults, "stringForKey:", key);
            string? styleStr = NSStringMarshaller.ConvertToManaged(style);
            return string.Equals(styleStr, "Dark", StringComparison.OrdinalIgnoreCase)
                ? SystemTheme.Dark
                : SystemTheme.Light;
        }

        return SystemTheme.Light;
    }

    private static int GetScreenRefreshRate(nint screen, nint nsScreenNumberKey)
    {
        nint desc = ObjC.Call(screen, "deviceDescription");
        if (desc is 0)
            return 0;

        nint screenNumObj = ObjC.Call(desc, "objectForKey:", nsScreenNumberKey);
        if (screenNumObj is 0)
            return 0;

        uint displayId = ObjC.CallUInt(screenNumObj, "unsignedIntValue");
        if (displayId is 0)
            return 0;

        int refreshRate = 0;
        nint mode = AppKit.CGDisplayCopyDisplayMode(displayId);
        if (mode is not 0)
        {
            try
            {
                double rate = AppKit.CGDisplayModeGetRefreshRate(mode);
                if (rate > 0)
                    refreshRate = (int)Math.Round(rate);
            }
            finally
            {
                AppKit.CGDisplayModeRelease(mode);
            }
        }

        if (refreshRate <= 0
            && AppKit.CVDisplayLinkCreateWithCGDisplay(displayId, out nint displayLink) is 0
            && displayLink is not 0)
        {
            try
            {
                var period = AppKit.CVDisplayLinkGetNominalOutputVideoRefreshPeriod(displayLink);
                if ((period.Flags & 1) is 0
                    && period.TimeValue > 0
                    && period.TimeScale > 0)
                {
                    refreshRate = (int)Math.Round((double)period.TimeScale / period.TimeValue);
                }
            }
            finally
            {
                AppKit.CVDisplayLinkRelease(displayLink);
            }
        }

        if (refreshRate <= 0
            && ObjC.CallBool(screen, "respondsToSelector:", ObjC.RegisterSelector("maximumFramesPerSecond")))
        {
            nint maxFps = ObjC.Call(screen, "maximumFramesPerSecond");
            if (maxFps > 0)
                refreshRate = (int)maxFps;
        }

        return refreshRate > 0 ? refreshRate : 60;
    }

    private void RegisterSystemObservers()
    {
        nint observerCls = EnsureObserverClass();
        _observerTarget = ObjC.Call(observerCls, "new");
        if (_observerTarget is 0)
            return;

        nint distCenter = ObjC.Call(ObjC.GetClass("NSDistributedNotificationCenter"), "defaultCenter");
        if (distCenter is not 0)
        {
            nint notifName = NSStringMarshaller.ConvertToUnmanaged("AppleInterfaceThemeChangedNotification");
            ObjC.Call(
                distCenter,
                "addObserver:selector:name:object:",
                _observerTarget,
                ObjC.RegisterSelector("onThemeChanged:"),
                notifName,
                0);
        }
    }

    private void UnregisterSystemObservers()
    {
        if (_observerTarget is 0)
            return;

        nint distCenter = ObjC.Call(ObjC.GetClass("NSDistributedNotificationCenter"), "defaultCenter");
        if (distCenter is not 0)
            ObjC.Call(distCenter, "removeObserver:", _observerTarget);

        ObjC.Call(_observerTarget, "release");
        _observerTarget = 0;
    }

    /// <summary>
    /// 在 <c>NSRunLoopCommonModes</c> 下挂载轻量定时器，确保窗口拖动/缩放模态跟踪期间 <see cref="Application.Dispatcher"/> 任务与定时器仍持续触发。
    /// </summary>
    private void StartCommonModeDispatchTimer()
    {
        if (_dispatchTimer is not 0
            || _observerTarget is 0)
        {
            return;
        }

        nint timerClass = ObjC.GetClass("NSTimer");
        _dispatchTimer = ObjC.Call(
            timerClass,
            "timerWithTimeInterval:target:selector:userInfo:repeats:",
            0.016,
            _observerTarget,
            ObjC.RegisterSelector("onDispatchTimer:"),
            0,
            true);

        if (_dispatchTimer is not 0)
        {
            ObjC.Call(_dispatchTimer, "retain");
            nint mainRunLoop = ObjC.Call(ObjC.GetClass("NSRunLoop"), "mainRunLoop");
            nint commonModes = NSStringMarshaller.ConvertToUnmanaged("kCFRunLoopCommonModes");
            ObjC.Call(mainRunLoop, "addTimer:forMode:", _dispatchTimer, commonModes);
        }
    }

    private void StopCommonModeDispatchTimer()
    {
        if (_dispatchTimer is 0)
            return;

        ObjC.Call(_dispatchTimer, "invalidate");
        ObjC.Call(_dispatchTimer, "release");
        _dispatchTimer = 0;
    }

    private void NotifyThemeChangedIfNeeded()
    {
        var current = ReadCurrentSystemTheme(_handle);
        if (current == _lastTheme)
            return;

        _lastTheme = current;
        OnSystemThemeChanged(new(current));
    }

    private static nint EnsureObserverClass()
    {
        nint existing = Volatile.Read(ref s_observerClass);
        if (existing is not 0)
            return existing;

        using (ObserverClassLock.EnterScope())
        {
            if (s_observerClass is not 0)
                return s_observerClass;

            nint baseClass = ObjC.GetClass("NSObject");
            nint cls = ObjC.AllocateClassPair(baseClass, "ShimakazeApplicationObserver");
            ObjC.AddMethod(cls, "onThemeChanged:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnThemeChangedNative, "v@:@");
            ObjC.AddMethod(cls, "onDispatchTimer:", (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnDispatchTimerNative, "v@:@");
            ObjC.RegisterClassPair(cls);
            Volatile.Write(ref s_observerClass, cls);
            return cls;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnThemeChangedNative(nint self, nint op, nint notification)
    {
        if (Current is CocoaApplication { _disposed: false } app)
            app.NotifyThemeChangedIfNeeded();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDispatchTimerNative(nint self, nint op, nint timer)
    {
        if (Current is CocoaApplication { _running: true, HasPendingDispatcherTasks: true } app)
            app.ProcessDispatcherQueue(DispatcherBudget);
    }

    private void EnsureHotKeyHandler()
    {
        if (_hotKeyHandlerRef is not 0)
            return;

        EventTypeSpec eventType = new(EventClassKeyboard, EventHotKeyPressed);
        _ = InstallEventHandler(
            GetApplicationEventTarget(),
            &OnHotKeyPressedNative,
            1,
            &eventType,
            GCHandle.ToIntPtr(_selfHandle),
            out _hotKeyHandlerRef);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int OnHotKeyPressedNative(nint nextHandler, nint theEvent, nint userData)
    {
        if (userData is 0)
            return -9874; // eventNotHandledErr

        var handle = GCHandle.FromIntPtr(userData);
        if (handle.Target is not CocoaApplication app)
            return -9874;

        int status = GetEventParameter(
            theEvent,
            0x2D2D2D2D, // kEventParamDirectObject ('----')
            0x686B6964, // typeEventHotKeyID ('hkid')
            0,
            (uint)Unsafe.SizeOf<EventHotKeyID>(),
            0,
            out var hotKeyId);

        if (status is 0
            && hotKeyId.Signature == HotKeySignature
            && app._hotkeys.ContainsKey((int)hotKeyId.Id))
        {
            app.RaiseHotkey((int)hotKeyId.Id);
        }

        return 0;
    }

    private static uint MapToCarbonModifiers(KeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(KeyModifiers.Super))
            result |= 1u << 8;  // cmdKey
        if (modifiers.HasFlag(KeyModifiers.Shift))
            result |= 1u << 9;  // shiftKey
        if (modifiers.HasFlag(KeyModifiers.Alt))
            result |= 1u << 11; // optionKey
        if (modifiers.HasFlag(KeyModifiers.Control))
            result |= 1u << 12; // controlKey

        return result;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct EventHotKeyID(uint signature, uint id)
    {
        public readonly uint Signature = signature;
        public readonly uint Id = id;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct EventTypeSpec(uint eventClass, uint eventKind)
    {
        public readonly uint EventClass = eventClass;
        public readonly uint EventKind = eventKind;
    }

    [LibraryImport(CarbonLib)]
    private static partial nint GetApplicationEventTarget();

    [LibraryImport(CarbonLib)]
    private static partial int RegisterEventHotKey(
        uint inHotKeyCode,
        uint inHotKeyModifiers,
        EventHotKeyID inHotKeyID,
        nint inTarget,
        uint inOptions,
        out nint outRef);

    [LibraryImport(CarbonLib)]
    private static partial int UnregisterEventHotKey(nint inHotKey);

    [LibraryImport(CarbonLib)]
    private static partial int InstallEventHandler(
        nint inTarget,
        delegate* unmanaged[Cdecl]<nint, nint, nint, int> inHandler,
        uint inNumTypes,
        EventTypeSpec* inList,
        nint inUserData,
        out nint outRef);

    [LibraryImport(CarbonLib)]
    private static partial int RemoveEventHandler(nint inHandlerRef);

    [LibraryImport(CarbonLib)]
    private static partial int GetEventParameter(
        nint inEvent,
        uint inName,
        uint inDesiredType,
        nint outActualType,
        uint inBufferSize,
        nint outActualSize,
        out EventHotKeyID outData);
}