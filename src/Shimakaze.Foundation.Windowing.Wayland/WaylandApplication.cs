using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;
using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 Wayland (libwayland-client) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe class WaylandApplication : Application
{
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly GCHandle _selfHandle;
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
    internal nint Display { get; private set; }
    internal nint Registry { get; private set; }
    internal nint Compositor { get; private set; }
    internal nint XdgWmBase { get; private set; }
    internal nint Seat { get; private set; }
    internal nint Pointer { get; private set; }
    internal nint Keyboard { get; private set; }
    internal nint DataDeviceManager { get; private set; }
    internal nint Shm { get; private set; }
    internal nint TextInputManager { get; private set; }
    internal nint TextInput { get; private set; }
    internal uint LastSerial { get; private set; }

    private readonly WaylandClipboard _clipboard;
    private readonly WaylandFileDialog _fileDialog = new();
    private readonly WaylandMessageBox _messageBox = new();
    private WaylandWindow? _pointerWindow;
    private WaylandWindow? _keyboardWindow;
    private WaylandWindow? _imeWindow;
    private bool _imeComposing;
    private string? _pendingPreeditText;
    private int _pendingPreeditCursor;
    private string? _pendingCommitText;
    private Point _pointerPosition;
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

        _selfHandle = GCHandle.Alloc(this);
        Registry = WaylandClient.wl_proxy_marshal_flags(
            Display,
            1,
            WaylandInterfaces.WlRegistry,
            WaylandClient.wl_proxy_get_version(Display),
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

        _pointerListener = (nint*)NativeMemory.AllocZeroed((nuint)(5 * sizeof(nint)));
        _pointerListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, int, int, void>)&OnPointerEnter;
        _pointerListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, void>)&OnPointerLeave;
        _pointerListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, int, void>)&OnPointerMotion;
        _pointerListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, void>)&OnPointerButton;
        _pointerListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, int, void>)&OnPointerAxis;

        _keyboardListener = (nint*)NativeMemory.AllocZeroed((nuint)(5 * sizeof(nint)));
        _keyboardListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, uint, void>)&OnKeyboardKeymap;
        _keyboardListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, nint, void>)&OnKeyboardEnter;
        _keyboardListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, void>)&OnKeyboardLeave;
        _keyboardListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, void>)&OnKeyboardKey;
        _keyboardListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, uint, uint, uint, uint, void>)&OnKeyboardModifiers;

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
    }

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <summary>
    /// 向 <see cref="WindowingPlatform"/> 注册 Wayland 后端。
    /// </summary>
    public static void Initialize()
        => WindowingPlatform.Register(
            "Wayland",
            static () => OperatingSystem.IsLinux() && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")),
            static () => OperatingSystem.IsLinux()
                ? new WaylandApplication()
                : throw new PlatformNotSupportedException());

    /// <inheritdoc />
    public override Window CreateWindow() => new WaylandWindow();

    /// <inheritdoc />
    public override void Run()
    {
        while (!_cancellationTokenSource.IsCancellationRequested)
        {
            bool worked = false;

            if (Dispatcher.Dequeue(out var task))
            {
                worked = true;
                if (!task.CancellationToken.IsCancellationRequested)
                    task.Invoke();
            }

            if (Display is not 0 && WaylandClient.wl_display_dispatch_pending(Display) > 0)
                worked = true;

            if (Display is not 0)
                _ = WaylandClient.wl_display_flush(Display);

            if (!worked)
                Thread.Sleep(1);
        }
    }

    /// <inheritdoc />
    public override void Shutdown()
        => _cancellationTokenSource.Cancel();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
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

        NativeMemory.Free(_registryListener);
        NativeMemory.Free(_xdgWmBaseListener);
        NativeMemory.Free(_seatListener);
        NativeMemory.Free(_pointerListener);
        NativeMemory.Free(_keyboardListener);
        NativeMemory.Free(_outputListener);
        NativeMemory.Free(_textInputListener);

        if (_selfHandle.IsAllocated)
            _selfHandle.Free();

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => null;

    /// <inheritdoc />
    public override bool RegisterHotkey(int id, Key key, KeyModifiers modifiers) => false;

    /// <inheritdoc />
    public override bool UnregisterHotkey(int id) => false;

    /// <inheritdoc />
    public override SystemTheme SystemTheme
    {
        get
        {
            try
            {
                ProcessStartInfo startInfo = new()
                {
                    FileName = "gsettings",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                startInfo.ArgumentList.Add("get");
                startInfo.ArgumentList.Add("org.gnome.desktop.interface");
                startInfo.ArgumentList.Add("color-scheme");

                using Process? process = Process.Start(startInfo);
                if (process is null)
                    return SystemTheme.Unknown;

                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode is not 0)
                    return SystemTheme.Unknown;

                return output.Contains("dark", StringComparison.OrdinalIgnoreCase)
                    ? SystemTheme.Dark
                    : SystemTheme.Light;
            }
            catch
            {
                return SystemTheme.Unknown;
            }
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<MonitorInfo> GetMonitors()
    {
        if (Display is not 0)
            _ = WaylandClient.wl_display_roundtrip(Display);

        List<MonitorInfo> monitors = [with(_outputOrder.Count)];
        for (int i = 0; i < _outputOrder.Count; i++)
        {
            nint handle = _outputOrder[i];
            if (!_outputs.TryGetValue(handle, out WaylandOutputState? state))
                continue;

            Rectangle bounds = new(state.X, state.Y, state.Width, state.Height);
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
    private static void OnRegistryGlobal(nint data, nint registry, uint name, byte* @interface, uint version)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        string? ifaceName = Marshal.PtrToStringUTF8((nint)@interface);
        if (ifaceName is "wl_compositor")
        {
            app.Compositor = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlCompositor,
                Math.Min(version, 4u),
                0,
                name,
                "wl_compositor",
                Math.Min(version, 4u),
                0);
        }
        else if (ifaceName is "xdg_wm_base")
        {
            app.XdgWmBase = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.XdgWmBase,
                Math.Min(version, 2u),
                0,
                name,
                "xdg_wm_base",
                Math.Min(version, 2u),
                0);
            _ = WaylandClient.wl_proxy_add_listener(app.XdgWmBase, app._xdgWmBaseListener, data);
        }
        else if (ifaceName is "wl_seat")
        {
            app.Seat = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlSeat,
                Math.Min(version, 5u),
                0,
                name,
                "wl_seat",
                Math.Min(version, 5u),
                0);
            _ = WaylandClient.wl_proxy_add_listener(app.Seat, app._seatListener, data);
            app.EnsureTextInput();
        }
        else if (ifaceName is "wl_data_device_manager")
        {
            app.DataDeviceManager = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlDataDeviceManager,
                Math.Min(version, 3u),
                0,
                name,
                "wl_data_device_manager",
                Math.Min(version, 3u),
                0);
        }
        else if (ifaceName is "wl_shm")
        {
            app.Shm = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlShm,
                Math.Min(version, 1u),
                0,
                name,
                "wl_shm",
                Math.Min(version, 1u),
                0);
        }
        else if (ifaceName is "zwp_text_input_manager_v3")
        {
            app.TextInputManager = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.ZwpTextInputManagerV3,
                Math.Min(version, 1u),
                0,
                name,
                "zwp_text_input_manager_v3",
                Math.Min(version, 1u),
                0);
            app.EnsureTextInput();
        }
        else if (ifaceName is "wl_output")
        {
            nint output = WaylandClient.wl_proxy_marshal_flags(
                registry,
                0,
                WaylandInterfaces.WlOutput,
                Math.Min(version, 4u),
                0,
                name,
                "wl_output",
                Math.Min(version, 4u),
                0);
            if (output is not 0)
            {
                app._outputs[output] = new WaylandOutputState(output, name);
                app._outputOrder.Add(output);
                _ = WaylandClient.wl_proxy_add_listener(output, app._outputListener, data);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnRegistryGlobalRemove(nint data, nint registry, uint name)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        for (int i = app._outputOrder.Count - 1; i >= 0; i--)
        {
            nint handle = app._outputOrder[i];
            if (app._outputs.TryGetValue(handle, out WaylandOutputState? state) && state.GlobalName == name)
            {
                _ = app._outputs.Remove(handle);
                app._outputOrder.RemoveAt(i);
                WaylandClient.wl_proxy_destroy(handle);
            }
        }
    }

    internal void SetImeEnabled(bool enabled)
    {
        if (TextInput is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(TextInput);
        _ = WaylandClient.wl_proxy_marshal_flags(TextInput, enabled ? 1u : 2u, null, version, 0);
        _ = WaylandClient.wl_proxy_marshal_flags(TextInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(Display);
    }

    internal void SetImeCursorRectangle(int x, int y, int width, int height)
    {
        if (TextInput is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(TextInput);
        _ = WaylandClient.wl_proxy_marshal_flags(TextInput, 5, null, version, 0, x, y, width, height);
        _ = WaylandClient.wl_proxy_marshal_flags(TextInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(Display);
    }

    private void EnsureTextInput()
    {
        if (TextInput is not 0 || TextInputManager is 0 || Seat is 0)
            return;

        TextInput = WaylandClient.wl_proxy_marshal_flags(
            TextInputManager,
            1,
            WaylandInterfaces.ZwpTextInputV3,
            WaylandClient.wl_proxy_get_version(TextInputManager),
            0,
            Seat);
        if (TextInput is not 0)
            _ = WaylandClient.wl_proxy_add_listener(TextInput, _textInputListener, GCHandle.ToIntPtr(_selfHandle));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputEnter(nint data, nint textInput, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app.Windows.TryGetValue(surface, out WaylandWindow? window))
            return;

        app._imeWindow = window;
        uint version = WaylandClient.wl_proxy_get_version(textInput);
        _ = WaylandClient.wl_proxy_marshal_flags(textInput, 1, null, version, 0);
        _ = WaylandClient.wl_proxy_marshal_flags(textInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(app.Display);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputLeave(nint data, nint textInput, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._imeComposing && app._imeWindow is not null)
        {
            app._imeWindow.RaiseImeCompositionEnd();
            app._imeComposing = false;
        }

        app._imeWindow = null;
        uint version = WaylandClient.wl_proxy_get_version(textInput);
        _ = WaylandClient.wl_proxy_marshal_flags(textInput, 2, null, version, 0);
        _ = WaylandClient.wl_proxy_marshal_flags(textInput, 7, null, version, 0);
        _ = WaylandClient.wl_display_flush(app.Display);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputPreeditString(nint data, nint textInput, byte* text, int cursorBegin, int cursorEnd)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app._pendingPreeditText = Marshal.PtrToStringUTF8((nint)text);
        app._pendingPreeditCursor = cursorBegin;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputCommitString(nint data, nint textInput, byte* text)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        app._pendingCommitText = Marshal.PtrToStringUTF8((nint)text);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputDeleteSurroundingText(nint data, nint textInput, uint beforeLength, uint afterLength)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTextInputDone(nint data, nint textInput, uint serial)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._imeWindow is not null)
        {
            if (app._pendingPreeditText is not null)
            {
                if (!app._imeComposing)
                {
                    app._imeComposing = true;
                    app._imeWindow.RaiseImeCompositionStart();
                }

                app._imeWindow.RaiseImeCompositionUpdate(app._pendingPreeditText, Math.Max(0, app._pendingPreeditCursor));
            }
            else if (app._imeComposing)
            {
                app._imeComposing = false;
                app._imeWindow.RaiseImeCompositionEnd();
            }

            if (app._pendingCommitText is not null)
                app._imeWindow.RaiseTextInput(new(app._pendingCommitText));
        }

        app._pendingPreeditText = null;
        app._pendingPreeditCursor = 0;
        app._pendingCommitText = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputGeometry(nint data, nint output, int x, int y, int physicalWidth, int physicalHeight, int subpixel, byte* make, byte* model, int transform)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app._outputs.TryGetValue(output, out WaylandOutputState? state))
            return;

        state.X = x;
        state.Y = y;
        if (string.IsNullOrEmpty(state.Name))
        {
            string? modelName = Marshal.PtrToStringUTF8((nint)model);
            if (!string.IsNullOrEmpty(modelName))
                state.Name = modelName;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputMode(nint data, nint output, uint flags, int width, int height, int refresh)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (!app._outputs.TryGetValue(output, out WaylandOutputState? state))
            return;

        if ((flags & 1u) is not 0)
        {
            state.Width = width;
            state.Height = height;
            state.RefreshRate = refresh > 0 ? refresh / 1000 : 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputDone(nint data, nint output)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._outputs.TryGetValue(output, out WaylandOutputState? state))
            state.Done = true;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputScale(nint data, nint output, int factor)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if (app._outputs.TryGetValue(output, out WaylandOutputState? state) && factor > 0)
            state.Scale = factor;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputName(nint data, nint output, byte* name)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        string? outputName = Marshal.PtrToStringUTF8((nint)name);
        if (outputName is not null && app._outputs.TryGetValue(output, out WaylandOutputState? state))
            state.Name = outputName;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOutputDescription(nint data, nint output, byte* description)
    {
    }

    private sealed class WaylandOutputState(nint handle, uint globalName)
    {
        public nint Handle { get; } = handle;
        public uint GlobalName { get; } = globalName;
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshRate { get; set; }
        public double Scale { get; set; } = 1.0;
        public string Name { get; set; } = string.Empty;
        public bool Done { get; set; }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnXdgWmBasePing(nint data, nint xdgWmBase, uint serial)
        => _ = WaylandClient.wl_proxy_marshal_flags(xdgWmBase, 3, null, WaylandClient.wl_proxy_get_version(xdgWmBase), 0, serial);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSeatCapabilities(nint data, nint seat, uint capabilities)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app)
            return;

        if ((capabilities & 1u) is not 0 && app.Pointer is 0)
        {
            app.Pointer = WaylandClient.wl_proxy_marshal_flags(seat, 0, WaylandInterfaces.WlPointer, WaylandClient.wl_proxy_get_version(seat), 0);
            _ = WaylandClient.wl_proxy_add_listener(app.Pointer, app._pointerListener, data);
        }

        if ((capabilities & 2u) is not 0 && app.Keyboard is 0)
        {
            app.Keyboard = WaylandClient.wl_proxy_marshal_flags(seat, 1, WaylandInterfaces.WlKeyboard, WaylandClient.wl_proxy_get_version(seat), 0);
            _ = WaylandClient.wl_proxy_add_listener(app.Keyboard, app._keyboardListener, data);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSeatName(nint data, nint seat, byte* name)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerEnter(nint data, nint pointer, uint serial, nint surface, int sx, int sy)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app && app.Windows.TryGetValue(surface, out var window))
        {
            app._pointerWindow = window;
            app._pointerPosition = new(sx >> 8, sy >> 8);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerLeave(nint data, nint pointer, uint serial, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app)
            app._pointerWindow = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerMotion(nint data, nint pointer, uint time, int sx, int sy)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._pointerWindow is null)
            return;

        app._pointerPosition = new(sx >> 8, sy >> 8);
        app._pointerWindow.RaiseMouseMove(new(app._pointerPosition, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerButton(nint data, nint pointer, uint serial, uint time, uint button, uint state)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._pointerWindow is null)
            return;

        app.LastSerial = serial;
        var mapped = WaylandInput.MapMouseButton(button);
        if (state is 1)
            app._pointerWindow.RaiseMouseDown(new(mapped, app._pointerPosition, app._modifiers));
        else
            app._pointerWindow.RaiseMouseUp(new(mapped, app._pointerPosition, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPointerAxis(nint data, nint pointer, uint time, uint axis, int value)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._pointerWindow is null)
            return;

        float delta = value / 256f;
        if (axis is 0)
            app._pointerWindow.RaiseMouseWheel(new(app._pointerPosition, 0, -delta, app._modifiers));
        else
            app._pointerWindow.RaiseMouseWheel(new(app._pointerPosition, delta, 0, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardKeymap(nint data, nint keyboard, uint format, int fd, uint size)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardEnter(nint data, nint keyboard, uint serial, nint surface, nint keys)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app && app.Windows.TryGetValue(surface, out var window))
        {
            app.LastSerial = serial;
            app._keyboardWindow = window;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardLeave(nint data, nint keyboard, uint serial, nint surface)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app)
            app._keyboardWindow = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardKey(nint data, nint keyboard, uint serial, uint time, uint key, uint state)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandApplication app || app._keyboardWindow is null)
            return;

        app.LastSerial = serial;
        var mapped = WaylandInput.MapEvdevKey(key);
        if (state is 1)
            app._keyboardWindow.RaiseKeyDown(new(mapped, app._modifiers));
        else if (state is 0)
            app._keyboardWindow.RaiseKeyUp(new(mapped, app._modifiers));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnKeyboardModifiers(nint data, nint keyboard, uint serial, uint modsDepressed, uint modsLatched, uint modsLocked, uint group)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandApplication app)
            app._modifiers = WaylandInput.MapModifiers(modsDepressed);
    }
}