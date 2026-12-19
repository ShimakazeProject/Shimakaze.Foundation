using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;
using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 表示基于 D-Bus <c>org.kde.StatusNotifierItem</c> (SNI) 协议的 Linux <see cref="ITrayIcon"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed unsafe partial class XdgTrayIcon : ITrayIcon
{
    private const int DbusBusSession = 0;
    private const int DbusTypeString = 's';
    private const int DbusTypeInt32 = 'i';
    private const int DbusTypeByte = 'y';
    private const int DbusTypeBoolean = 'b';
    private const int DbusTypeArray = 'a';
    private const int DbusTypeStruct = 'r';
    private const int DbusTypeVariant = 'v';
    private const int DbusTypeDictEntry = 'e';

    private const string SniPath = "/StatusNotifierItem";
    private const string SniInterface = "org.kde.StatusNotifierItem";
    private const string WatcherDest = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";
    private const string WatcherInterface = "org.kde.StatusNotifierWatcher";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private readonly Dispatcher _dispatcher;
    private readonly CancellationTokenSource _cts = new();
    private readonly string _serviceName;
    private Thread? _dbusThread;
    private nint _connection;
    private bool _registered;
    private bool _disposed;
    private int _iconWidth;
    private int _iconHeight;
    private byte[]? _iconArgb;

    /// <summary>
    /// 初始化 <see cref="XdgTrayIcon"/> 类的新实例并启动 D-Bus 监听循环。
    /// </summary>
    /// <param name="dispatcher">用于派发点击事件的调度器。</param>
    public XdgTrayIcon(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _serviceName = $"org.kde.StatusNotifierItem-{Environment.ProcessId}-{GetHashCode()}";
        StartDbusLoop();
    }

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
    public void SetIcon(byte[] rgbaData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(rgbaData);

        int pixelCount = width * height;
        if (rgbaData.Length < pixelCount * 4)
            throw new ArgumentException("RGBA 数据长度不足。", nameof(rgbaData));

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
        _cts.Cancel();
        _dbusThread?.Join(500);
        _dbusThread = null;
        _cts.Dispose();
    }

    private void StartDbusLoop()
    {
        try
        {
            _connection = LibDBus.dbus_bus_get(DbusBusSession, 0);
        }
        catch (DllNotFoundException)
        {
            return;
        }

        if (_connection is 0)
            return;

        LibDBus.dbus_bus_request_name(_connection, _serviceName, 0, 0);
        LibDBus.dbus_connection_flush(_connection);

        _dbusThread = new Thread(DbusLoop)
        {
            IsBackground = true,
            Name = "XdgStatusNotifierItem DBus"
        };
        _dbusThread.Start();
    }

    private void RegisterWithWatcher()
    {
        if (_connection is 0 || _registered)
            return;

        nint msg = LibDBus.dbus_message_new_method_call(WatcherDest, WatcherPath, WatcherInterface, "RegisterStatusNotifierItem");
        if (msg is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            AppendString(iter, _serviceName);
            nint reply = LibDBus.dbus_connection_send_with_reply_and_block(_connection, msg, 1000, 0);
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
        if (_connection is 0 || !_registered)
            return;

        nint signal = LibDBus.dbus_message_new_signal(SniPath, SniInterface, member);
        if (signal is 0)
            return;

        try
        {
            if (member == "NewStatus")
            {
                LibDBus.dbus_message_iter_init_append(signal, out var iter);
                AppendString(iter, IsVisible ? "Active" : "Passive");
            }

            _ = LibDBus.dbus_connection_send(_connection, signal, 0);
            LibDBus.dbus_connection_flush(_connection);
        }
        finally
        {
            LibDBus.dbus_message_unref(signal);
        }
    }

    private void DbusLoop()
    {
        while (!_cts.IsCancellationRequested && LibDBus.dbus_connection_read_write(_connection, 50) is not 0)
        {
            nint msg = LibDBus.dbus_connection_pop_message(_connection);
            while (msg is not 0)
            {
                try
                {
                    HandleMessage(msg);
                }
                finally
                {
                    LibDBus.dbus_message_unref(msg);
                }

                msg = LibDBus.dbus_connection_pop_message(_connection);
            }
        }
    }

    private void HandleMessage(nint msg)
    {
        string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(msg));
        if (path != SniPath)
            return;

        if (LibDBus.dbus_message_is_method_call(msg, SniInterface, "Activate") is not 0)
        {
            SendEmptyReply(msg);
            _dispatcher.InvokeAsync(DispatcherPriority.Normal, () => Clicked?.Invoke(this, EventArgs.Empty));
        }
        else if (LibDBus.dbus_message_is_method_call(msg, SniInterface, "ContextMenu") is not 0)
        {
            SendEmptyReply(msg);
            _dispatcher.InvokeAsync(DispatcherPriority.Normal, () => RightClicked?.Invoke(this, EventArgs.Empty));
        }
        else if (LibDBus.dbus_message_is_method_call(msg, PropertiesInterface, "Get") is not 0)
        {
            HandlePropertyGet(msg);
        }
        else if (LibDBus.dbus_message_is_method_call(msg, PropertiesInterface, "GetAll") is not 0)
        {
            HandlePropertyGetAll(msg);
        }
    }

    private void SendEmptyReply(nint msg)
    {
        nint reply = LibDBus.dbus_message_new_method_return(msg);
        if (reply is 0)
            return;

        try
        {
            _ = LibDBus.dbus_connection_send(_connection, reply, 0);
            LibDBus.dbus_connection_flush(_connection);
        }
        finally
        {
            LibDBus.dbus_message_unref(reply);
        }
    }

    private void HandlePropertyGet(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeString)
            return;
        if (LibDBus.dbus_message_iter_next(iter) is 0 || LibDBus.dbus_message_iter_get_arg_type(iter) != DbusTypeString)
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
            _ = LibDBus.dbus_connection_send(_connection, reply, 0);
            LibDBus.dbus_connection_flush(_connection);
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

            LibDBus.dbus_message_iter_open_container(replyIter, DbusTypeArray, "{sv}", out var dict);
            AppendDictEntry(dict, "Category");
            AppendDictEntry(dict, "Id");
            AppendDictEntry(dict, "Title");
            AppendDictEntry(dict, "Status");
            AppendDictEntry(dict, "IconName");
            AppendDictEntry(dict, "IconPixmap");
            AppendDictEntry(dict, "ToolTip");
            AppendDictEntry(dict, "ItemIsMenu");
            LibDBus.dbus_message_iter_close_container(replyIter, dict);

            _ = LibDBus.dbus_connection_send(_connection, reply, 0);
            LibDBus.dbus_connection_flush(_connection);
        }
        finally
        {
            LibDBus.dbus_message_unref(reply);
        }
    }

    private void AppendDictEntry(in LibDBus.DBusMessageIter dict, string propName)
    {
        LibDBus.dbus_message_iter_open_container(dict, DbusTypeDictEntry, null, out var entry);
        AppendString(entry, propName);
        AppendPropertyVariant(entry, propName);
        LibDBus.dbus_message_iter_close_container(dict, entry);
    }

    private void AppendPropertyVariant(in LibDBus.DBusMessageIter iter, string? propName)
    {
        LibDBus.DBusMessageIter variant;
        switch (propName)
        {
            case "Category":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, "ApplicationStatus");
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Id":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, _serviceName);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Title":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, Tooltip);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "Status":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, IsVisible ? "Active" : "Passive");
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "IconName":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, string.Empty);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "ItemIsMenu":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "b", out variant);
                int isMenu = 0;
                LibDBus.dbus_message_iter_append_basic(variant, DbusTypeBoolean, (nint)(&isMenu));
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "IconPixmap":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "a(iiay)", out variant);
                LibDBus.dbus_message_iter_open_container(variant, DbusTypeArray, "(iiay)", out var pixArray);
                if (_iconArgb is { Length: > 0 } argb && _iconWidth > 0 && _iconHeight > 0)
                {
                    LibDBus.dbus_message_iter_open_container(pixArray, DbusTypeStruct, null, out var pixStruct);
                    int w = _iconWidth;
                    int h = _iconHeight;
                    LibDBus.dbus_message_iter_append_basic(pixStruct, DbusTypeInt32, (nint)(&w));
                    LibDBus.dbus_message_iter_append_basic(pixStruct, DbusTypeInt32, (nint)(&h));
                    LibDBus.dbus_message_iter_open_container(pixStruct, DbusTypeArray, "y", out var byteArr);
                    fixed (byte* p = argb)
                    {
                        byte* ptr = p;
                        LibDBus.dbus_message_iter_append_fixed_array(byteArr, DbusTypeByte, (nint)(&ptr), argb.Length);
                    }
                    LibDBus.dbus_message_iter_close_container(pixStruct, byteArr);
                    LibDBus.dbus_message_iter_close_container(pixArray, pixStruct);
                }
                LibDBus.dbus_message_iter_close_container(variant, pixArray);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            case "ToolTip":
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "(sa(iiay)ss)", out variant);
                LibDBus.dbus_message_iter_open_container(variant, DbusTypeStruct, null, out var tipStruct);
                AppendString(tipStruct, string.Empty); // icon name
                LibDBus.dbus_message_iter_open_container(tipStruct, DbusTypeArray, "(iiay)", out var emptyPix);
                LibDBus.dbus_message_iter_close_container(tipStruct, emptyPix);
                AppendString(tipStruct, Tooltip); // title
                AppendString(tipStruct, string.Empty); // description
                LibDBus.dbus_message_iter_close_container(variant, tipStruct);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;

            default:
                LibDBus.dbus_message_iter_open_container(iter, DbusTypeVariant, "s", out variant);
                AppendString(variant, string.Empty);
                LibDBus.dbus_message_iter_close_container(iter, variant);
                break;
        }
    }

    private static void AppendString(in LibDBus.DBusMessageIter iter, string value)
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(value + "\0");
        fixed (byte* p = utf8)
        {
            byte* ptr = p;
            LibDBus.dbus_message_iter_append_basic(iter, DbusTypeString, (nint)(&ptr));
        }
    }
}