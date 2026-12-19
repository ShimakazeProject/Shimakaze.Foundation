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

    private readonly nint _handle;
    private readonly CocoaClipboard _clipboard = new();
    private readonly CocoaFileDialog _fileDialog = new();
    private readonly CocoaMessageBox _messageBox = new();
    private readonly ConcurrentDictionary<int, (nint HotKeyRef, Key Key, KeyModifiers Modifiers)> _hotkeys = new();
    private nint _hotKeyHandlerRef;
    private bool _running;

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override SystemTheme SystemTheme
    {
        get
        {
            nint appearance = ObjC.Call(_handle, "effectiveAppearance");
            if (appearance is 0)
                return SystemTheme.Light;

            nint nsName = ObjC.Call(appearance, "name");
            string? name = NSStringMarshaller.ConvertToManaged(nsName);
            return name?.Contains("Dark", StringComparison.OrdinalIgnoreCase) is true
                ? SystemTheme.Dark
                : SystemTheme.Light;
        }
    }

    /// <summary>
    /// 初始化 <see cref="CocoaApplication"/> 类的新实例。
    /// </summary>
    public CocoaApplication()
        : base()
    {
        _handle = AppKit.Call("NSApplication", "sharedApplication");
        ObjC.Call(_handle, "setActivationPolicy:", (nuint)0);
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
        ObjC.Call(_handle, "activateIgnoringOtherApps:", true);
        ObjC.Call(_handle, "finishLaunching");
        _running = true;

        nint nsDefaultRunLoopMode = NSStringMarshaller.ConvertToUnmanaged("kCFRunLoopDefaultMode");
        nint nsDateClass = ObjC.GetClass("NSDate");
        var budget = TimeSpan.FromMilliseconds(8);

        while (_running)
        {
            nint untilDate = ObjC.Call(nsDateClass, "distantPast");
            nint nsEvent = ObjC.CallNextEvent(_handle, "nextEventMatchingMask:untilDate:inMode:dequeue:", ulong.MaxValue, untilDate, nsDefaultRunLoopMode, true);
            while (nsEvent is not 0)
            {
                ObjC.Call(_handle, "sendEvent:", nsEvent);
                ObjC.Call(_handle, "updateWindows");
                untilDate = ObjC.Call(nsDateClass, "distantPast");
                nsEvent = ObjC.CallNextEvent(_handle, "nextEventMatchingMask:untilDate:inMode:dequeue:", ulong.MaxValue, untilDate, nsDefaultRunLoopMode, true);
            }

            if (!ProcessDispatcherQueue(budget))
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    protected override void WakeUpMainLoop()
    {
    }

    /// <inheritdoc />
    protected override void ShutdownCore()
    {
        _running = false;
        ObjC.Call(_handle, "terminate:", _handle);
    }

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => new CocoaTrayIcon();

    /// <inheritdoc />
    protected override bool RegisterHotkeyCore(int id, Key key, KeyModifiers modifiers)
    {
        if (_hotkeys.ContainsKey(id))
            return false;

        EnsureHotKeyHandler();
        uint keyCode = MapToVirtualKeyCode(key);
        uint carbonMods = MapToCarbonModifiers(modifiers);
        EventHotKeyID hotKeyId = new(HotKeySignature, (uint)id);
        int status = RegisterEventHotKey(keyCode, carbonMods, hotKeyId, GetApplicationEventTarget(), 0, out nint hotKeyRef);
        if (status is not 0 || hotKeyRef is 0)
            return false;

        _hotkeys[id] = (hotKeyRef, key, modifiers);
        return true;
    }

    /// <inheritdoc />
    protected override void UnregisterHotkeyCore(int id)
    {
        if (_hotkeys.TryRemove(id, out var entry))
            _ = UnregisterEventHotKey(entry.HotKeyRef);
    }

    private void EnsureHotKeyHandler()
    {
        if (_hotKeyHandlerRef is not 0)
            return;

        EventTypeSpec eventType = new(EventClassKeyboard, EventHotKeyPressed);
        nint selfPtr = (nint)GCHandle.Alloc(this);
        InstallEventHandler(
            GetApplicationEventTarget(),
            &OnHotKeyPressedNative,
            1,
            &eventType,
            selfPtr,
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
            0x686B6964, // kEventParamDirectObject ('hkid')
            0x686B6964, // typeEventHotKeyID ('hkid')
            0,
            (uint)sizeof(EventHotKeyID),
            0,
            out var hotKeyId);

        if (status is 0 && app._hotkeys.ContainsKey((int)hotKeyId.Id))
            app.RaiseHotkey((int)hotKeyId.Id);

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

    private static readonly Dictionary<Key, uint> VirtualKeyCodes = new()
    {
        [Key.A] = 0x00,
        [Key.S] = 0x01,
        [Key.D] = 0x02,
        [Key.F] = 0x03,
        [Key.H] = 0x04,
        [Key.G] = 0x05,
        [Key.Z] = 0x06,
        [Key.X] = 0x07,
        [Key.C] = 0x08,
        [Key.V] = 0x09,
        [Key.B] = 0x0B,
        [Key.Q] = 0x0C,
        [Key.W] = 0x0D,
        [Key.E] = 0x0E,
        [Key.R] = 0x0F,
        [Key.Y] = 0x10,
        [Key.T] = 0x11,
        [Key.D1] = 0x12,
        [Key.D2] = 0x13,
        [Key.D3] = 0x14,
        [Key.D4] = 0x15,
        [Key.D6] = 0x16,
        [Key.D5] = 0x17,
        [Key.D9] = 0x19,
        [Key.D7] = 0x1A,
        [Key.D8] = 0x1C,
        [Key.D0] = 0x1D,
        [Key.O] = 0x1F,
        [Key.U] = 0x20,
        [Key.I] = 0x22,
        [Key.P] = 0x23,
        [Key.Enter] = 0x24,
        [Key.L] = 0x25,
        [Key.J] = 0x26,
        [Key.K] = 0x28,
        [Key.N] = 0x2D,
        [Key.M] = 0x2E,
        [Key.Tab] = 0x30,
        [Key.Space] = 0x31,
        [Key.Backspace] = 0x33,
        [Key.Escape] = 0x35,
        [Key.F1] = 0x7A,
        [Key.F2] = 0x78,
        [Key.F3] = 0x63,
        [Key.F4] = 0x76,
        [Key.F5] = 0x60,
        [Key.F6] = 0x61,
        [Key.F7] = 0x62,
        [Key.F8] = 0x64,
        [Key.F9] = 0x65,
        [Key.F10] = 0x6D,
        [Key.F11] = 0x67,
        [Key.F12] = 0x6F,
    };

    private static uint MapToVirtualKeyCode(Key key) => VirtualKeyCodes.TryGetValue(key, out uint code) ? code : (uint)key;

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
    private static partial int GetEventParameter(
        nint inEvent,
        uint inName,
        uint inDesiredType,
        nint outActualType,
        uint inBufferSize,
        nint outActualSize,
        out EventHotKeyID outData);

    /// <inheritdoc />
    public override IReadOnlyList<MonitorInfo> GetMonitors()
    {
        nint screens = AppKit.Call("NSScreen", "screens");
        if (screens is 0)
            return [];

        nint count = ObjC.Call(screens, "count");
        if (count <= 0)
            return [];

        List<MonitorInfo> monitors = [with((int)count)];
        for (int i = 0; i < (int)count; i++)
        {
            nint screen = ObjC.Call(screens, "objectAtIndex:", (nuint)i);
            if (screen is 0)
                continue;

            var frame = ObjC.CallRect(screen, "frame");
            var visibleFrame = ObjC.CallRect(screen, "visibleFrame");
            double scaleFactor = ObjC.CallDouble(screen, "backingScaleFactor");
            nint nsName = ObjC.Call(screen, "localizedName");
            string name = NSStringMarshaller.ConvertToManaged(nsName) ?? string.Empty;

            monitors.Add(new()
            {
                Handle = screen,
                Name = name,
                Bounds = new((int)frame.Origin.X, (int)frame.Origin.Y, (int)frame.Size.Width, (int)frame.Size.Height),
                WorkingArea = new((int)visibleFrame.Origin.X, (int)visibleFrame.Origin.Y, (int)visibleFrame.Size.Width, (int)visibleFrame.Size.Height),
                ScaleFactor = scaleFactor,
                IsPrimary = i is 0
            });
        }

        return monitors;
    }
}