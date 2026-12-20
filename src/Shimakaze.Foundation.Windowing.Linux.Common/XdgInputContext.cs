using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Linux.Common.Native;

namespace Shimakaze.Foundation.Windowing.Linux.Common;

/// <summary>
/// 基于 D-Bus（当前支持 Fcitx5）的跨 X11/Wayland 输入法上下文。
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class XdgInputContext : IDisposable
{
    private const string Fcitx5ImPath = "/org/freedesktop/portal/inputmethod";
    private const string Fcitx5ImInterface = "org.fcitx.Fcitx.InputMethod1";
    private const string Fcitx5IcInterface = "org.fcitx.Fcitx.InputContext1";

    private readonly string _serviceName;
    private readonly string _objectPath;
    private readonly string _matchRule;
    private bool _composing;
    private bool _disposed;

    /// <summary>
    /// 当输入法提交上屏文本时触发。
    /// </summary>
    public event EventHandler<string>? TextCommitted;

    /// <summary>
    /// 当输入法开始组合输入时触发。
    /// </summary>
    public event EventHandler? CompositionStarted;

    /// <summary>
    /// 当输入法更新组合文本或光标位置时触发。
    /// </summary>
    public event EventHandler<ImeCompositionEventArgs>? CompositionUpdated;

    /// <summary>
    /// 当输入法结束组合输入时触发。
    /// </summary>
    public event EventHandler? CompositionEnded;

    private XdgInputContext(string serviceName, string objectPath)
    {
        _serviceName = serviceName;
        _objectPath = objectPath;
        _matchRule = $"type='signal',interface='{Fcitx5IcInterface}',path='{_objectPath}'";

        XdgDBusLoop.Instance.AddMatch(_matchRule);
        XdgDBusLoop.Instance.MessageReceived += OnMessageReceived;
    }

    /// <summary>
    /// 尝试创建 D-Bus 输入法上下文（当前支持 Fcitx5）；若不可用则返回 <see langword="null"/>。
    /// </summary>
    /// <returns>创建的 <see cref="XdgInputContext"/>，或 <see langword="null"/>。</returns>
    public static XdgInputContext? TryCreate()
    {
        string? backend = XdgInputMethod.DetectBackend();
        if (backend is not "fcitx5")
            return null;

        nint msg = LibDBus.dbus_message_new_method_call(
            XdgInputMethod.Fcitx5ServiceName,
            Fcitx5ImPath,
            Fcitx5ImInterface,
            "CreateInputContext");
        if (msg is 0)
            return null;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            LibDBus.dbus_message_iter_open_container(iter, LibDBus.TypeArray, "(ss)", out var arr);
            AppendPair(arr, "program", "shimakaze");
            LibDBus.dbus_message_iter_close_container(iter, arr);

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 1000);
            if (reply is 0)
                return null;

            try
            {
                string? path = ReadFirstString(reply);
                if (string.IsNullOrEmpty(path))
                    return null;

                return new XdgInputContext(XdgInputMethod.Fcitx5ServiceName, path);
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

    /// <summary>
    /// 通知输入法窗口获得焦点。
    /// </summary>
    public void FocusIn() => CallSimpleMethod("FocusIn");

    /// <summary>
    /// 通知输入法窗口失去焦点。
    /// </summary>
    public void FocusOut() => CallSimpleMethod("FocusOut");

    /// <summary>
    /// 更新输入法候选框光标位置。
    /// </summary>
    /// <param name="x">X 坐标。</param>
    /// <param name="y">Y 坐标。</param>
    /// <param name="width">光标宽度。</param>
    /// <param name="height">光标高度。</param>
    public unsafe void SetCursorRect(int x, int y, int width = 0, int height = 0)
    {
        if (_disposed || !XdgDBusLoop.Instance.IsConnected)
            return;

        nint msg = LibDBus.dbus_message_new_method_call(_serviceName, _objectPath, Fcitx5IcInterface, "SetCursorRect");
        if (msg is 0)
            return;

        try
        {
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeInt32, (nint)(&x));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeInt32, (nint)(&y));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeInt32, (nint)(&width));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeInt32, (nint)(&height));
            XdgDBusLoop.Instance.Send(msg);
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }

    /// <summary>
    /// 将按键事件转发给输入法处理。
    /// </summary>
    /// <param name="keyval">X11 KeySym。</param>
    /// <param name="keycode">硬件 KeyCode。</param>
    /// <param name="state">修饰键掩码。</param>
    /// <param name="isRelease">是否为释放事件。</param>
    /// <returns>如果输入法已消费该按键则返回 <see langword="true"/>。</returns>
    public unsafe bool ProcessKeyEvent(uint keyval, uint keycode, uint state, bool isRelease)
    {
        if (_disposed || !XdgDBusLoop.Instance.IsConnected)
            return false;

        nint msg = LibDBus.dbus_message_new_method_call(_serviceName, _objectPath, Fcitx5IcInterface, "ProcessKeyEvent");
        if (msg is 0)
            return false;

        try
        {
            int release = isRelease ? 1 : 0;
            uint time = 0;
            LibDBus.dbus_message_iter_init_append(msg, out var iter);
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&keyval));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&keycode));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&state));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeBoolean, (nint)(&release));
            LibDBus.dbus_message_iter_append_basic(iter, LibDBus.TypeUint32, (nint)(&time));

            nint reply = XdgDBusLoop.Instance.SendWithReplyAndBlock(msg, 200);
            if (reply is 0)
                return false;

            try
            {
                if (LibDBus.dbus_message_iter_init(reply, out var replyIter) is 0
                    || LibDBus.dbus_message_iter_get_arg_type(replyIter) != LibDBus.TypeBoolean)
                {
                    return false;
                }

                int handled = 0;
                LibDBus.dbus_message_iter_get_basic(replyIter, (nint)(&handled));
                return handled is not 0;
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
            XdgDBusLoop.Instance.RemoveMatch(_matchRule);
        CallSimpleMethod("DestroyIC");
    }

    private void CallSimpleMethod(string method)
    {
        if (!XdgDBusLoop.Instance.IsConnected)
            return;

        nint msg = LibDBus.dbus_message_new_method_call(_serviceName, _objectPath, Fcitx5IcInterface, method);
        if (msg is 0)
            return;

        try
        {
            XdgDBusLoop.Instance.Send(msg);
        }
        finally
        {
            LibDBus.dbus_message_unref(msg);
        }
    }

    private void OnMessageReceived(object? sender, nint msg)
    {
        string? path = Marshal.PtrToStringUTF8(LibDBus.dbus_message_get_path(msg));
        if (path != _objectPath)
            return;

        if (LibDBus.dbus_message_is_signal(msg, Fcitx5IcInterface, "CommitString") is not 0)
        {
            string? text = ReadFirstString(msg);
            if (!string.IsNullOrEmpty(text))
            {
                Application.Current?.Dispatcher.InvokeAsync(
                    Threading.DispatcherPriority.Normal,
                    () => TextCommitted?.Invoke(this, text));
            }
        }
        else if (LibDBus.dbus_message_is_signal(msg, Fcitx5IcInterface, "UpdateFormattedPreedit") is not 0)
        {
            HandleUpdatePreedit(msg);
        }
    }

    private unsafe void HandleUpdatePreedit(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0
            || LibDBus.dbus_message_iter_get_arg_type(iter) != LibDBus.TypeArray)
        {
            return;
        }

        StringBuilder sb = new();
        LibDBus.dbus_message_iter_recurse(iter, out var arr);
        while (LibDBus.dbus_message_iter_get_arg_type(arr) == LibDBus.TypeStruct)
        {
            LibDBus.dbus_message_iter_recurse(arr, out var st);
            if (LibDBus.dbus_message_iter_get_arg_type(st) == LibDBus.TypeString)
            {
                nint ptr = 0;
                LibDBus.dbus_message_iter_get_basic(st, (nint)(&ptr));
                sb.Append(Marshal.PtrToStringUTF8(ptr));
            }

            LibDBus.dbus_message_iter_next(arr);
        }

        int cursor = 0;
        if (LibDBus.dbus_message_iter_next(iter) is not 0
            && LibDBus.dbus_message_iter_get_arg_type(iter) == LibDBus.TypeInt32)
        {
            LibDBus.dbus_message_iter_get_basic(iter, (nint)(&cursor));
        }

        int cursorPos = cursor;
        string text = sb.ToString();
        Application.Current?.Dispatcher.InvokeAsync(Threading.DispatcherPriority.Normal, () =>
        {
            if (!string.IsNullOrEmpty(text))
            {
                if (!_composing)
                {
                    _composing = true;
                    CompositionStarted?.Invoke(this, EventArgs.Empty);
                }

                CompositionUpdated?.Invoke(this, new(text, cursorPos));
            }
            else if (_composing)
            {
                _composing = false;
                CompositionEnded?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    private static void AppendPair(in DBusMessageIter arr, string key, string value)
    {
        LibDBus.dbus_message_iter_open_container(arr, LibDBus.TypeStruct, null, out var st);
        AppendString(st, key);
        AppendString(st, value);
        LibDBus.dbus_message_iter_close_container(arr, st);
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

    private static unsafe string? ReadFirstString(nint msg)
    {
        if (LibDBus.dbus_message_iter_init(msg, out var iter) is 0)
            return null;

        nint ptr = 0;
        LibDBus.dbus_message_iter_get_basic(iter, (nint)(&ptr));
        return Marshal.PtrToStringUTF8(ptr);
    }
}