using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Linux.Common;
using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 Wayland (libwayland-client) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe partial class WaylandApplication : Application
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private const short PollIn = 0x0001;
    private const int EfdNonblock = 0x00000800;
    private const int EfdCloexec = 0x00080000;
    private GCHandle _selfHandle;
    private int _wakeEventFd = -1;
    private readonly nint* _registryListener;
    private readonly nint* _xdgWmBaseListener;
    private readonly nint* _seatListener;
    private readonly nint* _pointerListener;
    private readonly nint* _keyboardListener;
    private readonly nint* _outputListener;
    private readonly nint* _textInputListener;
    private readonly Dictionary<nint, WaylandOutputState> _outputs = [];
    private readonly List<nint> _outputOrder = [];

    internal readonly ConcurrentDictionary<nint, WaylandWindow> Windows = new();
    internal readonly ConcurrentDictionary<nint, (WaylandWindow Window, int Part)> DecorationSurfaces = new();
    internal nint Display { get; private set; }
    internal nint Registry { get; private set; }
    internal nint Compositor { get; private set; }
    internal nint Subcompositor { get; private set; }
    internal nint XdgWmBase { get; private set; }
    internal nint Seat { get; private set; }
    internal nint Pointer { get; private set; }
    internal nint Keyboard { get; private set; }
    internal nint DataDeviceManager { get; private set; }
    internal nint Shm { get; private set; }
    internal nint TextInputManager { get; private set; }
    internal nint TextInput { get; private set; }
    internal nint DecorationManager { get; private set; }
    internal uint LastSerial { get; private set; }
    internal WindowCapabilities WindowCapabilities { get; }

    private readonly WaylandClipboard _clipboard;
    private readonly XdgPortalTheme _themeMonitor;
    private readonly XdgGlobalShortcuts _globalShortcuts = new();
    private readonly Dictionary<int, XdgGlobalShortcuts.ShortcutRegistration> _hotkeyRegistrations = [];
    private WaylandWindow? _pointerWindow;
    private WaylandWindow? _decorationPointerWindow;
    private int _decorationPointerPart;
    private LogicalPoint _decorationPointerPosition;
    private WaylandWindow? _keyboardWindow;
    private WaylandWindow? _imeWindow;
    private bool _imeComposing;
    private bool _disposed;
    private string? _pendingPreeditText;
    private int _pendingPreeditCursor;
    private string? _pendingCommitText;
    private LogicalPoint _pointerPosition;
    private KeyModifiers _modifiers;

    /// <summary>
    /// 初始化 <see cref="WaylandApplication"/> 类的新实例并连接到默认 Wayland 合成器。
    /// </summary>
    /// <exception cref="InvalidOperationException">当无法连接到 Wayland 合成器时抛出。</exception>
    public WaylandApplication()
        : base()
    {
        Display = WaylandClient.wl_display_connect(null);
        if (Display is 0)
            throw new InvalidOperationException("无法连接到 Wayland 合成器。");

        try
        {
            _wakeEventFd = WaylandClient.EventFd(0, EfdNonblock | EfdCloexec);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            _wakeEventFd = -1;
        }

        _selfHandle = GCHandle.Alloc(this);
        Registry = WaylandClient.wl_proxy_marshal_flags(
            Display,
            1,
            WaylandInterfaces.WlRegistry,
            WaylandClient.wl_proxy_get_version(Display),
            0,
            0);

        _registryListener = (nint*)NativeMemory.AllocZeroed((nuint)(2 * sizeof(nint)));
        _registryListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, byte*, uint, void>)&OnRegistryGlobal;
        _registryListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnRegistryGlobalRemove;
        _ = WaylandClient.wl_proxy_add_listener(Registry, _registryListener, GCHandle.ToIntPtr(_selfHandle));

        _xdgWmBaseListener = (nint*)NativeMemory.AllocZeroed((nuint)sizeof(nint));
        _xdgWmBaseListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnXdgWmBasePing;

        _seatListener = (nint*)NativeMemory.AllocZeroed((nuint)(2 * sizeof(nint)));
        _seatListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnSeatCapabilities;
        _seatListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnSeatName;

        _pointerListener = (nint*)NativeMemory.AllocZeroed((nuint)(9 * sizeof(nint)));
        _pointerListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, int, int, void>)&OnPointerEnter;
        _pointerListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, void>)&OnPointerLeave;
        _pointerListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, int, void>)&OnPointerMotion;
        _pointerListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, void>)&OnPointerButton;
        _pointerListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, int, void>)&OnPointerAxis;
        _pointerListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnPointerFrame;
        _pointerListener[6] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnPointerAxisSource;
        _pointerListener[7] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, void>)&OnPointerAxisStop;
        _pointerListener[8] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, int, void>)&OnPointerAxisDiscrete;

        _keyboardListener = (nint*)NativeMemory.AllocZeroed((nuint)(6 * sizeof(nint)));
        _keyboardListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, uint, void>)&OnKeyboardKeymap;
        _keyboardListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, nint, void>)&OnKeyboardEnter;
        _keyboardListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, void>)&OnKeyboardLeave;
        _keyboardListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, void>)&OnKeyboardKey;
        _keyboardListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, uint, void>)&OnKeyboardModifiers;
        _keyboardListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, int, int, void>)&OnKeyboardRepeatInfo;

        _outputListener = (nint*)NativeMemory.AllocZeroed((nuint)(6 * sizeof(nint)));
        _outputListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, int, int, int, int, int, byte*, byte*, int, void>)&OnOutputGeometry;
        _outputListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, int, int, void>)&OnOutputMode;
        _outputListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnOutputDone;
        _outputListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, int, void>)&OnOutputScale;
        _outputListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnOutputName;
        _outputListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnOutputDescription;

        _textInputListener = (nint*)NativeMemory.AllocZeroed((nuint)(6 * sizeof(nint)));
        _textInputListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnTextInputEnter;
        _textInputListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnTextInputLeave;
        _textInputListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, int, int, void>)&OnTextInputPreeditString;
        _textInputListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnTextInputCommitString;
        _textInputListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, void>)&OnTextInputDeleteSurroundingText;
        _textInputListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnTextInputDone;

        _ = WaylandClient.wl_display_roundtrip(Display);
        _clipboard = new(this);
        _themeMonitor = new(theme => OnSystemThemeChanged(new(theme)));

        Capabilities = ProbeApplicationCapabilities();
        WindowCapabilities = ProbeWindowCapabilities();
    }

    private ApplicationCapabilities ProbeApplicationCapabilities()
    {
        var capabilities = XdgDBusLoop.Instance.GetAvailableCapabilities(includeGlobalShortcuts: true);
        if (DataDeviceManager is not 0 && Seat is not 0)
            capabilities |= ApplicationCapabilities.Clipboard;
        if (_outputOrder.Count > 0)
            capabilities |= ApplicationCapabilities.Monitors;
        return capabilities;
    }

    private WindowCapabilities ProbeWindowCapabilities()
    {
        var capabilities = WindowCapabilities.MinMaxSize | WindowCapabilities.Fullscreen;
        if (DecorationManager is not 0)
            capabilities |= WindowCapabilities.Borderless;
        if (Compositor is not 0 && Shm is not 0 && Pointer is not 0)
            capabilities |= WindowCapabilities.CustomCursor;
        if (TextInput is not 0)
            capabilities |= WindowCapabilities.Ime;
        if (DataDeviceManager is not 0 && Seat is not 0)
            capabilities |= WindowCapabilities.FileDrop;
        return capabilities;
    }

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <summary>
    /// 向 <see cref="WindowingPlatform"/> 注册 Wayland 后端。
    /// </summary>
    public static void Initialize()
        => WindowingPlatform.Register(
            "Wayland",
            static () => OperatingSystem.IsLinux()
                && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"))
                && WaylandClient.IsAvailable(),
            static () => OperatingSystem.IsLinux()
                ? new WaylandApplication()
                : throw new PlatformNotSupportedException());

    /// <inheritdoc />
    public override ApplicationCapabilities Capabilities { get; }

    /// <inheritdoc />
    protected override Window CreateWindowCore() => new WaylandWindow();

    /// <inheritdoc />
    protected override void RunCore()
    {
        var budget = TimeSpan.FromMilliseconds(8);
        var pollFds = stackalloc WaylandClient.PollFd[2];
        while (!_cancellationTokenSource.IsCancellationRequested)
        {
            bool worked = ProcessDispatcherQueue(budget);

            if (Display is not 0)
            {
                // 先把已入队的 Wayland 事件派发掉；队列非空时 prepare_read 会失败。
                while (WaylandClient.wl_display_prepare_read(Display) != 0)
                {
                    if (WaylandClient.wl_display_dispatch_pending(Display) < 0)
                        return;
                }

                _ = WaylandClient.wl_display_flush(Display);

                nuint nfds = 0;
                pollFds[nfds++] = new()
                {
                    Fd = WaylandClient.wl_display_get_fd(Display),
                    Events = PollIn,
                };
                if (_wakeEventFd >= 0)
                {
                    pollFds[nfds++] = new()
                    {
                        Fd = _wakeEventFd,
                        Events = PollIn,
                    };
                }

                int timeout = worked ? 0 : (_wakeEventFd >= 0 ? -1 : 1);
                if (WaylandClient.Poll(pollFds, nfds, timeout) > 0)
                {
                    if ((pollFds[0].Revents & PollIn) != 0)
                    {
                        if (WaylandClient.wl_display_read_events(Display) < 0)
                            return;
                        if (WaylandClient.wl_display_dispatch_pending(Display) > 0)
                            worked = true;
                    }
                    else
                    {
                        WaylandClient.wl_display_cancel_read(Display);
                    }

                    if (nfds > 1 && (pollFds[1].Revents & PollIn) != 0)
                    {
                        ulong value = 0;
                        _ = WaylandClient.Read(_wakeEventFd, &value, sizeof(ulong));
                    }
                }
                else
                {
                    WaylandClient.wl_display_cancel_read(Display);
                }
            }

            if (!worked && _wakeEventFd < 0)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    protected override void WakeUpMainLoop()
    {
        if (_wakeEventFd >= 0)
        {
            ulong value = 1;
            _ = WaylandClient.Write(_wakeEventFd, &value, sizeof(ulong));
        }
    }

    /// <inheritdoc />
    protected override void ShutdownCore()
        => _cancellationTokenSource.Cancel();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            foreach (var registration in _hotkeyRegistrations.Values)
                registration.Dispose();
            _hotkeyRegistrations.Clear();

            _globalShortcuts.Dispose();
            _themeMonitor.Dispose();
            _clipboard.Dispose();
            _cancellationTokenSource.Dispose();
        }

        if (DataDeviceManager is not 0)
        {
            WaylandClient.wl_proxy_destroy(DataDeviceManager);
            DataDeviceManager = 0;
        }

        if (XdgWmBase is not 0)
        {
            WaylandClient.wl_proxy_destroy(XdgWmBase);
            XdgWmBase = 0;
        }

        if (Subcompositor is not 0)
        {
            WaylandClient.wl_proxy_destroy(Subcompositor);
            Subcompositor = 0;
        }

        if (Compositor is not 0)
        {
            WaylandClient.wl_proxy_destroy(Compositor);
            Compositor = 0;
        }

        foreach (nint output in _outputOrder)
            WaylandClient.wl_proxy_destroy(output);

        _outputs.Clear();
        _outputOrder.Clear();

        if (TextInput is not 0)
        {
            WaylandClient.wl_proxy_destroy(TextInput);
            TextInput = 0;
        }

        if (TextInputManager is not 0)
        {
            WaylandClient.wl_proxy_destroy(TextInputManager);
            TextInputManager = 0;
        }

        if (DecorationManager is not 0)
        {
            WaylandClient.wl_proxy_destroy(DecorationManager);
            DecorationManager = 0;
        }

        if (Pointer is not 0)
        {
            WaylandClient.wl_proxy_destroy(Pointer);
            Pointer = 0;
        }

        if (Keyboard is not 0)
        {
            WaylandClient.wl_proxy_destroy(Keyboard);
            Keyboard = 0;
        }

        if (Seat is not 0)
        {
            WaylandClient.wl_proxy_destroy(Seat);
            Seat = 0;
        }

        if (Shm is not 0)
        {
            WaylandClient.wl_proxy_destroy(Shm);
            Shm = 0;
        }

        if (Registry is not 0)
        {
            WaylandClient.wl_proxy_destroy(Registry);
            Registry = 0;
        }

        if (Display is not 0)
        {
            WaylandClient.wl_display_disconnect(Display);
            Display = 0;
        }

        if (_wakeEventFd >= 0)
        {
            _ = WaylandClient.Close(_wakeEventFd);
            _wakeEventFd = -1;
        }

        NativeMemory.Free(_registryListener);
        NativeMemory.Free(_xdgWmBaseListener);
        NativeMemory.Free(_seatListener);
        NativeMemory.Free(_pointerListener);
        NativeMemory.Free(_keyboardListener);
        NativeMemory.Free(_outputListener);
        NativeMemory.Free(_textInputListener);

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
            _selfHandle = default;
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    public override IFileDialog? FileDialog => XdgPortalFileDialog.Instance;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => XdgNotificationMessageBox.Instance;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => new XdgTrayIcon();

    /// <inheritdoc />
    protected override bool RegisterHotkeyCore(int id, Key key, KeyModifiers modifiers)
    {
        string? trigger = WaylandInput.FormatTrigger(key, modifiers);
        if (trigger is null)
            return false;

        string shortcutId = $"shimakaze_hotkey_{id}";
        var registration = _globalShortcuts.Register(
            shortcutId,
            $"Shimakaze.Foundation hotkey {trigger}",
            trigger,
            () => _ = Dispatcher.InvokeAsync(Threading.DispatcherPriority.Normal, () => RaiseHotkey(id)));
        if (registration is null)
            return false;

        _hotkeyRegistrations[id] = registration;
        return true;
    }

    /// <inheritdoc />
    protected override void UnregisterHotkeyCore(int id)
    {
        if (_hotkeyRegistrations.Remove(id, out var registration))
            registration.Dispose();
    }

    /// <inheritdoc />
    public override SystemTheme SystemTheme => XdgPortalTheme.GetCurrentTheme();

    /// <inheritdoc />
    public override IReadOnlyList<MonitorInfo> GetMonitors()
    {
        if (Display is not 0)
            _ = WaylandClient.wl_display_roundtrip(Display);

        List<MonitorInfo> monitors = [with(_outputOrder.Count)];
        for (int i = 0; i < _outputOrder.Count; i++)
        {
            nint handle = _outputOrder[i];
            if (!_outputs.TryGetValue(handle, out var state))
                continue;

            LogicalRect bounds = new(state.X, state.Y, state.Width, state.Height);
            monitors.Add(new MonitorInfo
            {
                Handle = handle,
                Name = state.Name,
                Bounds = bounds,
                WorkingArea = bounds,
                ScaleFactor = state.Scale,
                RefreshRate = state.RefreshRate,
                IsPrimary = i == 0
            });
        }

        return monitors;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgWmBasePing(nint data, nint xdgWmBase, uint serial)
        => WaylandClient.wl_proxy_marshal_flags(xdgWmBase, 3, null, WaylandClient.wl_proxy_get_version(xdgWmBase), 0, serial);
}