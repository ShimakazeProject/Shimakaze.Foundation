using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 表示基于 D-Bus <c>org.kde.StatusNotifierItem</c> (SNI) 协议的 Linux <see cref="ITrayIcon"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe partial class XdgTrayIcon : ITrayIcon
{

    private const string SniPath = "/StatusNotifierItem";
    private const string SniInterface = "org.kde.StatusNotifierItem";
    private const string WatcherDest = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";
    private const string WatcherInterface = "org.kde.StatusNotifierWatcher";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private readonly string _serviceName;
    private readonly string _sniPath;
    private bool _registered;
    private bool _disposed;
    private int _iconWidth;
    private int _iconHeight;
    private byte[]? _iconArgb;

    /// <summary>
    /// 初始化 <see cref="XdgTrayIcon"/> 类的新实例并启动 D-Bus 监听循环。
    /// </summary>
    public XdgTrayIcon()
    {
        int id = System.Threading.Interlocked.Increment(ref s_instanceCounter);
        _serviceName = $"org.kde.StatusNotifierItem-{Environment.ProcessId}-{id}";
        _sniPath = $"{SniPath}_{id}";
        if (XdgDBusLoop.Instance.IsConnected)
        {
            XdgDBusLoop.Instance.RequestName(_serviceName);
            XdgDBusLoop.Instance.MethodCallReceived += HandleMethodCall;
        }
    }

    private static int s_instanceCounter;

    /// <inheritdoc />
    public string Tooltip
    {
        get;
        set
        {
            field = value ?? string.Empty;
            EmitSignal("NewToolTip");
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
            if (value && !_registered)
                RegisterWithWatcher();

            EmitSignal("NewStatus");
        }
    }

    /// <inheritdoc />
    public event EventHandler? Clicked;

    /// <inheritdoc />
    public event EventHandler? RightClicked;

    /// <inheritdoc />
    public void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
        if (width <= 0 || height <= 0 || (long)width * height * 4 > rgbaData.Length)
            throw new ArgumentException("RGBA 数据长度不足或尺寸无效。", nameof(rgbaData));

        int pixelCount = width * height;

        // SNI IconPixmap expects network byte order (ARGB32).
        byte[] argb = new byte[pixelCount * 4];
        for (int i = 0; i < pixelCount; i++)
        {
            int offset = i * 4;
            argb[offset] = rgbaData[offset + 3]; // A
            argb[offset + 1] = rgbaData[offset]; // R
            argb[offset + 2] = rgbaData[offset + 1]; // G
            argb[offset + 3] = rgbaData[offset + 2]; // B
        }

        _iconWidth = width;
        _iconHeight = height;
        _iconArgb = argb;
        EmitSignal("NewIcon");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        XdgDBusLoop.Instance.MethodCallReceived -= HandleMethodCall;
        if (XdgDBusLoop.Instance.IsConnected)
            XdgDBusLoop.Instance.ReleaseName(_serviceName);
    }

    private void RegisterWithWatcher()
    {
        if (!XdgDBusLoop.Instance.IsConnected || _registered)
            return;

        nint msg = LibDBus.dbus_message_new_method_call(WatcherDest, WatcherPath, WatcherInterface, "RegisterStatusNotifierItem");
        if (msg is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            AppendString(iter, _serviceName);
            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 1000);
            if (reply is not 0)
            {
                LibDBus.dbus_message_unref(reply);
                _registered = true;
            }
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }

    private void EmitSignal(string member)
    {
        if (!XdgDBusLoop.Instance.IsConnected || !_registered)
            return;

        nint signal = LibDBus.dbus_message_new_signal(_sniPath, SniInterface, member);
        if (signal is 0)
            return;

        try
        {
            if (member == "NewStatus")
            {
                LibDBus.dbus_message_iter_init_append(signal, out var iter);
                AppendString(iter, IsVisible ? "Active" : "Passive");
            }

            XdgDBusLoop.Instance.Send(signal);
        }
        finally
        {
            LibDBus.dbus_message_unref(signal);
        }
    }

    private bool HandleMethodCall(nint msg)
    {
        string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(msg));
        if (path != _sniPath && path != SniPath)
            return false;

        if (LibDBus.dbus_message_is_method_call(msg, SniInterface, "Activate") is not 0)
        {
            SendEmptyReply(msg);
            Application.Current?.Dispatcher.InvokeAsync(Threading.DispatcherPriority.Normal, () => Clicked?.Invoke(this, EventArgs.Empty));
            return true;
        }

        if (LibDBus.dbus_message_is_method_call(msg, SniInterface, "ContextMenu") is not 0)
        {
            SendEmptyReply(msg);
            Application.Current?.Dispatcher.InvokeAsync(Threading.DispatcherPriority.Normal, () => RightClicked?.Invoke(this, EventArgs.Empty));
            return true;
        }

        if (LibDBus.dbus_message_is_method_call(msg, PropertiesInterface, "Get") is not 0)
        {
            HandlePropertyGet(msg);
            return true;
        }

        if (LibDBus.dbus_message_is_method_call(msg, PropertiesInterface, "GetAll") is not 0)
        {
            HandlePropertyGetAll(msg);
            return true;
        }

        return false;
    }

    private static void SendEmptyReply(nint msg)
    {
        nint reply = LibDBus.dbus_message_new_method_return(msg);
        if (reply is 0)
            return;

        try
        {
            XdgDBusLoop.Instance.Send(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(reply);
        }
    }

    private void HandlePropertyGet(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
            return;
        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeString)
            return;

        nint propPtr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&propPtr));
        string? propName = Marshal.PtrToStringUTF8(propPtr);

        nint reply = LibDBus.dbus_message_new_method_return(msg);
        if (reply is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(reply, out var replyIter);
            AppendPropertyVariant(replyIter, propName);
            XdgDBusLoop.Instance.Send(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(reply);
        }
    }

    private void HandlePropertyGetAll(nint msg)
    {
        nint reply = LibDBus.dbus_message_new_method_return(msg);
        if (reply is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(reply, out var replyIter);

            LibDBus.dbus_message_iter_open_container(replyIter, LibDBus.TypeArray, "{sv}", out var dict);
            AppendDictEntry(dict, "Category");
            AppendDictEntry(dict, "Id");
            AppendDictEntry(dict, "Title");
            AppendDictEntry(dict, "Status");
            AppendDictEntry(dict, "IconName");
            AppendDictEntry(dict, "IconPixmap");
            AppendDictEntry(dict, "ToolTip");
            AppendDictEntry(dict, "ItemIsMenu");
            LibDBus.dbus_message_iter_close_container(replyIter, dict);

            XdgDBusLoop.Instance.Send(reply);
        }
        finally
        {
            LibDBus.dbus_message_unref(reply);
        }
    }

    private void AppendDictEntry(in DBusMessageIter dict, string propName)
    {
        LibDBus.dbus_message_iter_open_container(dict, LibDBus.TypeDictEntry, null, out var entry);
        AppendString(entry, propName);
        AppendPropertyVariant(entry, propName);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }

    private void AppendPropertyVariant(in DBusMessageIter iter, string? propName)
    {
        DBusMessageIter variant;
        switch (propName)
        {
            case "Category":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, "ApplicationStatus");
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Id":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, _serviceName);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Title":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, Tooltip);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Status":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, IsVisible ? "Active" : "Passive");
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "IconName":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, string.Empty);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "ItemIsMenu":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "b", out variant);
                int isMenu = 0;
                LibDBus.dbus_message_iter_append_basic(variant, LibDBus.TypeBoolean, (nint)(&isMenu));
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "IconPixmap":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "a(iiay)", out variant);
                LibDBus.dbus_message_iter_open_container(variant, LibDBus.TypeArray, "(iiay)", out var pixArray);
                if (_iconArgb is { Length: > 0 } argb && _iconWidth > 0 && _iconHeight > 0)
                {
                    LibDBus.dbus_message_iter_open_container(pixArray, LibDBus.TypeStruct, null, out var pixStruct);
                    int w = _iconWidth;
                    int h = _iconHeight;
                    LibDBus.dbus_message_iter_append_basic(pixStruct, LibDBus.TypeInt32, (nint)(&w));
                    LibDBus.dbus_message_iter_append_basic(pixStruct, LibDBus.TypeInt32, (nint)(&h));
                    LibDBus.dbus_message_iter_open_container(pixStruct, LibDBus.TypeArray, "y", out var byteArr);
                    fixed (byte* p = argb)
                    {
                        byte* ptr = p;
                        LibDBus.dbus_message_iter_append_fixed_array(byteArr, LibDBus.TypeByte, (nint)(&ptr), argb.Length);
                    }
                    LibDBus.dbus_message_iter_close_container(pixStruct, byteArr);
                    LibDBus.dbus_message_iter_close_container(pixArray, pixStruct);
                }
                LibDBus.dbus_message_iter_close_container(variant, pixArray);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "ToolTip":
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "(sa(iiay)ss)", out variant);
                LibDBus.dbus_message_iter_open_container(variant, LibDBus.TypeStruct, null, out var tipStruct);
                AppendString(tipStruct, string.Empty); // icon name
                LibDBus.dbus_message_iter_open_container(tipStruct, LibDBus.TypeArray, "(iiay)", out var emptyPix);
                LibDBus.dbus_message_iter_close_container(tipStruct, emptyPix);
                AppendString(tipStruct, Tooltip); // title
                AppendString(tipStruct, string.Empty); // description
                LibDBus.dbus_message_iter_close_container(variant, tipStruct);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            default:
                LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeVariant, "s", out variant);
                AppendString(variant, string.Empty);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;
        }
    }

    private static void AppendString(in DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeString, (nint)(&ptr));
        }
    }
}