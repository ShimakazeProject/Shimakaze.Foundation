using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 通过 XDG Desktop Portal (<c>org.freedesktop.portal.Settings</c>) 读取并监听系统深浅色主题。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class XdgPortalTheme : IDisposable
{
    private const string PortalDest = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";
    private const string SettingsInterface = "org.freedesktop.portal.Settings";
    private const string AppearanceNamespace = "org.freedesktop.appearance";
    private const string ColorSchemeKey = "color-scheme";

    private const string SettingChangedMatchRule = $"type='signal',interface='{SettingsInterface}',member='SettingChanged'";
    private readonly Action<SystemTheme> _onThemeChanged;
    private SystemTheme _lastTheme;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="XdgPortalTheme"/> 类的新实例并启动主题变更监听。
    /// </summary>
    /// <param name="onThemeChanged">主题变更回调。</param>
    public XdgPortalTheme(Action<SystemTheme> onThemeChanged)
    {
        _onThemeChanged = onThemeChanged;
        _lastTheme = GetCurrentTheme();
        if (XdgDBusLoop.Instance.IsConnected)
        {
            XdgDBusLoop.Instance.AddMatch(SettingChangedMatchRule);
            XdgDBusLoop.Instance.MessageReceived += OnMessageReceived;
        }
    }

    /// <summary>
    /// 读取当前系统主题（通过 <c>org.freedesktop.portal.Settings.Read</c>）。
    /// </summary>
    /// <returns>当前 <see cref="SystemTheme"/>。</returns>
    public static SystemTheme GetCurrentTheme()
    {
        if (!XdgDBusLoop.Instance.IsConnected)
            return SystemTheme.Unknown;

        nint msg = LibDBus.dbus_message_new_method_call(PortalDest, PortalPath, SettingsInterface, "Read");
        if (msg is 0)
            return SystemTheme.Unknown;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            AppendString(iter, AppearanceNamespace);
            AppendString(iter, ColorSchemeKey);

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 3000);
            if (reply is 0)
                return SystemTheme.Unknown;

            try
            {
                if (LibDBus.dbus_message_iter_init(reply, out var replyIter) is 0)
                    return SystemTheme.Unknown;

                return ReadColorSchemeVariant(replyIter);
            }
            finally
            {
                LibDBus.dbus_message_unref(reply);
            }
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        XdgDBusLoop.Instance.MessageReceived -= OnMessageReceived;
        if (XdgDBusLoop.Instance.IsConnected)
            XdgDBusLoop.Instance.RemoveMatch(SettingChangedMatchRule);
    }

    private void OnMessageReceived(object? sender, nint msg)
    {
        if (LibDBus.dbus_message_is_signal(msg, SettingsInterface, "SettingChanged") is not 0)
            HandleSettingChanged(msg);
    }

    private unsafe void HandleSettingChanged(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
        {
            return;
        }

        nint nsPtr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&nsPtr));
        if (Marshal.PtrToStringUTF8(nsPtr) != AppearanceNamespace)
            return;

        if (LibDBus.dbus_message_iter_next(iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
        {
            return;
        }

        nint keyPtr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&keyPtr));
        if (Marshal.PtrToStringUTF8(keyPtr) != ColorSchemeKey)
            return;

        if (LibDBus.dbus_message_iter_next(iter) is 0)
            return;

        var theme = ReadColorSchemeVariant(iter);
        if (theme != _lastTheme)
        {
            _lastTheme = theme;
            Application.Current?.Dispatcher.InvokeAsync(Threading.DispatcherPriority.Normal, () => _onThemeChanged(theme));
        }
    }

    private static unsafe SystemTheme ReadColorSchemeVariant(in DBusMessageIter iter)
    {
        var current = iter;
        while (LibDBus.dbus_message_iter_get_arg_type(current) == LibDBus.TypeVariant)
        {
            LibDBus.dbus_message_iter_recurse(current, out var inner);
            current = inner;
        }

        if (LibDBus.dbus_message_iter_get_arg_type(current) != LibDBus.TypeUint32)
            return SystemTheme.Unknown;

        uint value = 0;
        LibDBus.dbus_message_iter_get_basic(current, (nint)(&value));
        return value switch
        {
            1 => SystemTheme.Dark,
            2 => SystemTheme.Light,
            _ => SystemTheme.Unknown,
        };
    }

    private static unsafe void AppendString(in DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
        }
    }
}