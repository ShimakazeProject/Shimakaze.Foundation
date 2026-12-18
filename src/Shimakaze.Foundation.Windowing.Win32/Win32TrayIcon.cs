using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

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
    private static readonly WNDPROC StaticWndProc = WndProcCallback;
    private static bool _classRegistered;

    private HWND _hwnd;
    private HICON _icon;
    private string _tooltip = string.Empty;
    private bool _isVisible;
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
        get => _tooltip;
        set
        {
            _tooltip = value ?? string.Empty;
            if (_isAdded)
                UpdateNotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY);
        }
    }

    /// <inheritdoc />
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible == value)
                return;

            _isVisible = value;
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
    public void SetIcon(byte[] rgbaData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(rgbaData);

        HICON newIcon = Win32Window.CreateIconOrCursor(rgbaData, width, height, true, 0, 0);
        if (newIcon.IsNull)
            return;

        HICON oldIcon = _icon;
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

        NOTIFYICONDATAW data = new()
        {
            cbSize = (uint)Unsafe.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP,
            uCallbackMessage = TrayCallbackMessage,
            hIcon = _icon
        };

        if (!string.IsNullOrEmpty(_tooltip))
        {
            int maxLen = Math.Min(_tooltip.Length, 127);
            _tooltip.AsSpan(0, maxLen).CopyTo(new Span<char>(data.szTip, 128));
            data.szTip[maxLen] = '\0';
        }

        return Shell_NotifyIconW((uint)message, ref data);
    }

    private static void EnsureClassRegistered()
    {
        if (_classRegistered)
            return;

        HINSTANCE hInstance = new(PInvoke.GetModuleHandle((PCWSTR)null).Value);
        fixed (char* pClassName = MessageWindowClassName)
        {
            WNDCLASSEXW wc = new()
            {
                cbSize = (uint)Unsafe.SizeOf<WNDCLASSEXW>(),
                lpfnWndProc = StaticWndProc,
                hInstance = hInstance,
                lpszClassName = pClassName
            };

            PInvoke.RegisterClassEx(in wc);
            _classRegistered = true;
        }
    }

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
    private static partial bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public HWND hWnd;
        public uint uID;
        public NOTIFY_ICON_DATA_FLAGS uFlags;
        public uint uCallbackMessage;
        public HICON hIcon;
        public fixed char szTip[128];
        public uint dwState;
        public uint dwStateMask;
        public fixed char szInfo[256];
        public uint uTimeoutOrVersion;
        public fixed char szInfoTitle[64];
        public uint dwInfoFlags;
        public Guid guidItem;
        public HICON hBalloonIcon;
    }
}
