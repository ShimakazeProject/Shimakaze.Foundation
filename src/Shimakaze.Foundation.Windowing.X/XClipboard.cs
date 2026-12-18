using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;

using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 X11 Selection 的 <see cref="IClipboard"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed unsafe class XClipboard : IClipboard, IDisposable
{
    private readonly XApplication _application;
    private readonly nuint _clipboardAtom;
    private readonly nuint _utf8StringAtom;
    private readonly nuint _targetsAtom;
    private readonly nuint _propertyAtom;
    private nuint _helperWindow;
    private string? _text;

    /// <summary>
    /// 初始化 <see cref="XClipboard"/> 类的新实例。
    /// </summary>
    /// <param name="application">
    /// 所属的 <see cref="XApplication"/> 实例。
    /// </param>
    public XClipboard(XApplication application)
    {
        _application = application;
        nint display = application.Display;
        _clipboardAtom = X11.XInternAtom(display, "CLIPBOARD", false);
        _utf8StringAtom = X11.XInternAtom(display, "UTF8_STRING", false);
        _targetsAtom = X11.XInternAtom(display, "TARGETS", false);
        _propertyAtom = X11.XInternAtom(display, "SHIMAKAZE_CLIPBOARD", false);

        nuint root = X11.XDefaultRootWindow(display);
        _helperWindow = X11.XCreateSimpleWindow(display, root, 0, 0, 1, 1, 0, 0, 0);
    }

    /// <inheritdoc />
    public string? GetText()
    {
        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return null;

        nuint owner = X11.XGetSelectionOwner(display, _clipboardAtom);
        if (owner is 0)
            return null;

        if (owner == _helperWindow)
            return _text;

        _ = X11.XConvertSelection(display, _clipboardAtom, _utf8StringAtom, _propertyAtom, _helperWindow, 0);
        _ = X11.XFlush(display);

        X11.XEvent ev = default;
        bool received = false;
        for (int i = 0; i < 500; i++)
        {
            if (X11.XCheckTypedWindowEvent(display, _helperWindow, X11.SelectionNotify, out ev))
            {
                received = true;
                break;
            }

            Thread.Sleep(1);
        }

        if (!received || ev.Selection.Property is 0)
            return null;

        _ = X11.XGetWindowProperty(
            display,
            _helperWindow,
            ev.Selection.Property,
            0,
            long.MaxValue / 4,
            true,
            0,
            out _,
            out int actualFormat,
            out nuint nitems,
            out _,
            out nint propData);

        if (propData is 0)
            return null;

        string? result = actualFormat is 8 && nitems > 0
            ? Marshal.PtrToStringUTF8(propData, (int)nitems)
            : null;

        _ = X11.XFree(propData);
        return result;
    }

    /// <inheritdoc />
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return;

        _text = text;
        _ = X11.XSetSelectionOwner(display, _clipboardAtom, _helperWindow, 0);
        _ = X11.XFlush(display);
    }

    /// <inheritdoc />
    public void Clear()
    {
        nint display = _application.Display;
        if (display is 0)
            return;

        _text = null;
        _ = X11.XSetSelectionOwner(display, _clipboardAtom, 0, 0);
        _ = X11.XFlush(display);
    }

    /// <summary>
    /// 处理来自其他 X11 客户端的剪贴板选区请求事件。
    /// </summary>
    /// <param name="request">
    /// X11 选区请求事件数据。
    /// </param>
    internal void ProcessSelectionRequest(in X11.XSelectionRequestEvent request)
    {
        nint display = _application.Display;
        if (display is 0)
            return;

        nuint property = request.Property is not 0 ? request.Property : request.Target;
        X11.XEvent notify = new()
        {
            Selection = new X11.XSelectionEvent
            {
                Type = X11.SelectionNotify,
                SendEvent = 1,
                Display = request.Display,
                Requestor = request.Requestor,
                Selection = request.Selection,
                Target = request.Target,
                Property = 0,
                Time = request.Time
            }
        };

        if (request.Target == _targetsAtom)
        {
            nuint* targets = stackalloc nuint[3];
            targets[0] = _targetsAtom;
            targets[1] = _utf8StringAtom;
            targets[2] = X11.XA_STRING;

            _ = X11.XChangeProperty(
                display,
                request.Requestor,
                property,
                X11.XA_ATOM,
                32,
                X11.PropModeReplace,
                (byte*)targets,
                3);
            notify.Selection.Property = property;
        }
        else if ((request.Target == _utf8StringAtom || request.Target == X11.XA_STRING) && _text is not null)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(_text);
            fixed (byte* ptr = bytes)
            {
                _ = X11.XChangeProperty(
                    display,
                    request.Requestor,
                    property,
                    request.Target,
                    8,
                    X11.PropModeReplace,
                    ptr,
                    bytes.Length);
            }

            notify.Selection.Property = property;
        }

        _ = X11.XSendEvent(display, request.Requestor, false, 0, ref notify);
        _ = X11.XFlush(display);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_helperWindow is not 0 && _application.Display is not 0)
        {
            _ = X11.XDestroyWindow(_application.Display, _helperWindow);
            _helperWindow = 0;
        }
    }
}
