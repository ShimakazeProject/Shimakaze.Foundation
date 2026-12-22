using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示基于 Win32 <c>Shell_NotifyIconW</c> 的 <see cref="ITrayIcon"/> 实现。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe partial class Win32TrayIcon : ITrayIcon
{
    private const uint TrayCallbackMessage = 0x8000u + 1u; // WM_APP + 1
    private const string MessageWindowClassName = "Shimakaze_Win32_TrayIcon_WindowClass";

    private static readonly ConcurrentDictionary<nint, Win32TrayIcon> Instances = new();
    private static readonly Lock ClassLock = new();
    private static bool s_classRegistered;

    private HWND _hwnd;
    private HICON _icon;
    private bool _isAdded;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="Win32TrayIcon"/> 类的新实例。
    /// </summary>
    public Win32TrayIcon()
    {
        EnsureClassRegistered();

        HINSTANCE hInstance = new(PInvoke.GetModuleHandle((PCWSTR)null).Value);
        fixed (char* pClassName = MessageWindowClassName)
        {
            _hwnd = PInvoke.CreateWindowEx(
                0,
                pClassName,
                (PCWSTR)null,
                0,
                0,
                0,
                0,
                0,
                new HWND((void*)-3),
                HMENU.Null,
                hInstance,
                null);
        }

        if (!_hwnd.IsNull)
            Instances[(nint)_hwnd.Value] = this;
    }

    /// <inheritdoc />
    public string Tooltip
    {
        get;
        set
        {
            field = value ?? string.Empty;
            if (_isAdded)
                UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY);
        }
    } = string.Empty;

    /// <inheritdoc />
    public bool IsVisible
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            if (value)
            {
                if (!_isAdded)
                    _isAdded = UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_ADD);
            }
            else if (_isAdded)
            {
                UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_DELETE);
                _isAdded = false;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? Clicked;

    /// <inheritdoc />
    public event EventHandler? RightClicked;

    /// <inheritdoc />
    public void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        var newIcon = Win32Window.CreateIconOrCursor(rgbaData, width, height, true, 0, 0);
        if (newIcon.IsNull)
            return;

        var oldIcon = _icon;
        _icon = newIcon;

        if (_isAdded)
            UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY);

        if (!oldIcon.IsNull)
            PInvoke.DestroyIcon(oldIcon);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_isAdded)
        {
            UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_DELETE);
            _isAdded = false;
        }

        if (!_icon.IsNull)
        {
            PInvoke.DestroyIcon(_icon);
            _icon = HICON.Null;
        }

        if (!_hwnd.IsNull)
        {
            Instances.TryRemove((nint)_hwnd.Value, out _);
            PInvoke.DestroyWindow(_hwnd);
            _hwnd = HWND.Null;
        }
    }

    private bool UpdateNotifyIcon(NOTIFY_ICON_MESSAGE message)
    {
        if (_hwnd.IsNull)
            return false;

        if (IntPtr.Size == 4)
        {
            NOTIFYICONDATAW_X86 data32 = new()
            {
                CbSize = (uint)Unsafe.SizeOf<NOTIFYICONDATAW_X86>(),
                HWND = _hwnd,
                UID = 1,
                UFlags = NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP,
                UCallbackMessage = TrayCallbackMessage,
                HICON = _icon
            };

            if (!string.IsNullOrEmpty(Tooltip))
            {
                int maxLen = Math.Min(Tooltip.Length, 127);
                Tooltip.AsSpan(0, maxLen).CopyTo(new Span<char>(data32.SzTip, 128));
                data32.SzTip[maxLen] = '\0';
            }

            return Shell_NotifyIconW((uint)message, &data32);
        }

        NOTIFYICONDATAW data = new()
        {
            CbSize = (uint)Unsafe.SizeOf<NOTIFYICONDATAW>(),
            HWND = _hwnd,
            UID = 1,
            UFlags = NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP,
            UCallbackMessage = TrayCallbackMessage,
            HICON = _icon
        };

        if (!string.IsNullOrEmpty(Tooltip))
        {
            int maxLen = Math.Min(Tooltip.Length, 127);
            Tooltip.AsSpan(0, maxLen).CopyTo(new Span<char>(data.SzTip, 128));
            data.SzTip[maxLen] = '\0';
        }

        return Shell_NotifyIconW((uint)message, &data);
    }

    private static void EnsureClassRegistered()
    {
        if (Volatile.Read(ref s_classRegistered))
            return;

        using (ClassLock.EnterScope())
        {
            if (s_classRegistered)
                return;

            HINSTANCE hInstance = new(PInvoke.GetModuleHandle((PCWSTR)null).Value);
            fixed (char* pClassName = MessageWindowClassName)
            {
                WNDCLASSEXW wc = new()
                {
                    cbSize = (uint)Unsafe.SizeOf<WNDCLASSEXW>(),
                    lpfnWndProc = &WndProcCallback,
                    hInstance = hInstance,
                    lpszClassName = pClassName
                };

                PInvoke.RegisterClassEx(in wc);
                Volatile.Write(ref s_classRegistered, true);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static LRESULT WndProcCallback(HWND hwnd, uint msg, WPARAM wParam, LPARAM lParam)
    {
        if (msg is TrayCallbackMessage && Instances.TryGetValue((nint)hwnd.Value, out var trayIcon))
        {
            uint mouseMsg = (uint)(lParam.Value & 0xFFFF);
            if (mouseMsg is PInvoke.WM_LBUTTONUP)
                trayIcon.Clicked?.Invoke(trayIcon, EventArgs.Empty);
            else if (mouseMsg is PInvoke.WM_RBUTTONUP)
                trayIcon.RightClicked?.Invoke(trayIcon, EventArgs.Empty);

            return default;
        }

        return PInvoke.DefWindowProc(hwnd, msg, wParam, lParam);
    }

    [LibraryImport("shell32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Shell_NotifyIconW(uint dwMessage, NOTIFYICONDATAW* lpData);

    [LibraryImport("shell32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool Shell_NotifyIconW(uint dwMessage, NOTIFYICONDATAW_X86* lpData);

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW_X86
    {
        public uint CbSize;
        public HWND HWND;
        public uint UID;
        public NOTIFY_ICON_DATA_FLAGS UFlags;
        public uint UCallbackMessage;
        public HICON HICON;
        public fixed char SzTip[128];
        public uint DwState;
        public uint DwStateMask;
        public fixed char SzInfo[256];
        public uint UTimeoutOrVersion;
        public fixed char SzInfoTitle[64];
        public uint DwInfoFlags;
        public Guid GuidItem;
        public HICON HBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint CbSize;
        public HWND HWND;
        public uint UID;
        public NOTIFY_ICON_DATA_FLAGS UFlags;
        public uint UCallbackMessage;
        public HICON HICON;
        public fixed char SzTip[128];
        public uint DwState;
        public uint DwStateMask;
        public fixed char SzInfo[256];
        public uint UTimeoutOrVersion;
        public fixed char SzInfoTitle[64];
        public uint DwInfoFlags;
        public Guid GuidItem;
        public HICON HBalloonIcon;
    }
}