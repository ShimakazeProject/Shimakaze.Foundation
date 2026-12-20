using System;
using System.Collections.Generic;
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
    private readonly nuint _htmlAtom;
    private readonly nuint _pngAtom;
    private readonly nuint _targetsAtom;
    private readonly nuint _propertyAtom;
    private nuint _helperWindow;
    private readonly Dictionary<string, byte[]> _payloads = new(StringComparer.OrdinalIgnoreCase);
    private string? _text;
    private string? _html;
    private byte[]? _imageData;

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
        _htmlAtom = X11.XInternAtom(display, "text/html", false);
        _pngAtom = X11.XInternAtom(display, "image/png", false);
        _targetsAtom = X11.XInternAtom(display, "TARGETS", false);
        _propertyAtom = X11.XInternAtom(display, "SHIMAKAZE_CLIPBOARD", false);

        nuint root = X11.XDefaultRootWindow(display);
        _helperWindow = X11.XCreateSimpleWindow(display, root, 0, 0, 1, 1, 0, 0, 0);
    }

    /// <inheritdoc />
    public bool IsHtmlSupported => true;

    /// <inheritdoc />
    public bool IsImageSupported => true;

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

        byte[]? bytes = RequestSelectionBytes(display, _utf8StringAtom);
        return bytes is not null ? Encoding.UTF8.GetString(bytes) : null;
    }

    /// <inheritdoc />
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return;

        _text = text;
        _html = null;
        _imageData = null;
        UpdateSelectionOwner(display);
    }

    /// <inheritdoc />
    public string? GetHtml()
    {
        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return null;

        nuint owner = X11.XGetSelectionOwner(display, _clipboardAtom);
        if (owner is 0)
            return null;

        if (owner == _helperWindow)
            return _html;

        byte[]? bytes = RequestSelectionBytes(display, _htmlAtom);
        return bytes is not null ? Encoding.UTF8.GetString(bytes) : null;
    }

    /// <inheritdoc />
    public void SetHtml(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return;

        _text = null;
        _html = html;
        _imageData = null;
        UpdateSelectionOwner(display);
    }

    /// <inheritdoc />
    public byte[]? GetImage()
    {
        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return null;

        nuint owner = X11.XGetSelectionOwner(display, _clipboardAtom);
        if (owner is 0)
            return null;

        if (owner == _helperWindow)
            return _imageData;

        return RequestSelectionBytes(display, _pngAtom);
    }

    /// <inheritdoc />
    public void SetImage(byte[] imageData)
    {
        ArgumentNullException.ThrowIfNull(imageData);

        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return;

        _text = null;
        _html = null;
        _imageData = imageData;
        UpdateSelectionOwner(display);
    }

    /// <inheritdoc />
    public IEnumerable<ClipboardPayload> GetPayloads()
    {
        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return [];

        nuint owner = X11.XGetSelectionOwner(display, _clipboardAtom);
        if (owner is 0)
            return [];

        if (owner == _helperWindow)
        {
            List<ClipboardPayload> owned = new(_payloads.Count);
            foreach (var (mediaType, data) in _payloads)
                owned.Add(new ClipboardPayload(mediaType, data));
            return owned;
        }

        List<ClipboardPayload> results = [];
        byte[]? textBytes = RequestSelectionBytes(display, _utf8StringAtom);
        if (textBytes is not null)
            results.Add(new ClipboardPayload("text/plain", textBytes));

        byte[]? htmlBytes = RequestSelectionBytes(display, _htmlAtom);
        if (htmlBytes is not null)
            results.Add(new ClipboardPayload("text/html", htmlBytes));

        byte[]? pngBytes = RequestSelectionBytes(display, _pngAtom);
        if (pngBytes is not null)
            results.Add(new ClipboardPayload("image/png", pngBytes));

        return results;
    }

    /// <inheritdoc />
    public void SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads)
    {
        nint display = _application.Display;
        if (display is 0 || _helperWindow is 0)
            return;

        _payloads.Clear();
        _text = null;
        _html = null;
        _imageData = null;

        foreach (ClipboardPayload payload in payloads)
        {
            if (string.IsNullOrEmpty(payload.MediaType))
                continue;

            byte[] data = payload.Data.ToArray();
            _payloads[payload.MediaType] = data;

            if (payload.MediaType.StartsWith("text/plain", StringComparison.OrdinalIgnoreCase))
                _text = Encoding.UTF8.GetString(data);
            else if (string.Equals(payload.MediaType, "text/html", StringComparison.OrdinalIgnoreCase))
                _html = Encoding.UTF8.GetString(data);
            else if (string.Equals(payload.MediaType, "image/png", StringComparison.OrdinalIgnoreCase))
                _imageData = data;
        }

        if (_payloads.Count is 0)
            Clear();
        else
            UpdateSelectionOwner(display);
    }

    /// <inheritdoc />
    public void Clear()
    {
        nint display = _application.Display;
        if (display is 0)
            return;

        _payloads.Clear();
        _text = null;
        _html = null;
        _imageData = null;
        _ = X11.XSetSelectionOwner(display, _clipboardAtom, 0, 0);
        _ = X11.XFlush(display);
    }

    /// <summary>
    /// 处理来自其他 X11 客户端的剪贴板选区请求事件。
    /// </summary>
    /// <param name="request">
    /// X11 选区请求事件数据。
    /// </param>
    internal void ProcessSelectionRequest(in XSelectionRequestEvent request)
    {
        nint display = _application.Display;
        if (display is 0)
            return;

        nuint property = request.Property is not 0 ? request.Property : request.Target;
        XEvent notify = new()
        {
            Selection = new XSelectionEvent
            {
                Type = (int)XEventType.SelectionNotify,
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
            nuint* targets = stackalloc nuint[5];
            targets[0] = _targetsAtom;
            targets[1] = _utf8StringAtom;
            targets[2] = X11.XA_STRING;
            targets[3] = _htmlAtom;
            targets[4] = _pngAtom;

            _ = X11.XChangeProperty(
                display,
                request.Requestor,
                property,
                X11.XA_ATOM,
                32,
                X11.PropModeReplace,
                (byte*)targets,
                5);
            notify.Selection.Property = property;
        }
        else if ((request.Target == _utf8StringAtom || request.Target == X11.XA_STRING)
            && _text is not null)
        {
            SetSelectionProperty(display, request.Requestor, property, request.Target, Encoding.UTF8.GetBytes(_text));
            notify.Selection.Property = property;
        }
        else if (request.Target == _htmlAtom && _html is not null)
        {
            SetSelectionProperty(display, request.Requestor, property, request.Target, Encoding.UTF8.GetBytes(_html));
            notify.Selection.Property = property;
        }
        else if (request.Target == _pngAtom && _imageData is not null)
        {
            SetSelectionProperty(display, request.Requestor, property, request.Target, _imageData);
            notify.Selection.Property = property;
        }

        X11.XSendEvent(display, request.Requestor, false, 0, ref notify);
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

    private byte[]? RequestSelectionBytes(nint display, nuint targetAtom)
    {
        _ = X11.XConvertSelection(display, _clipboardAtom, targetAtom, _propertyAtom, _helperWindow, 0);
        _ = X11.XFlush(display);

        XEvent ev = default;
        bool received = false;
        for (int i = 0; i < 500; i++)
        {
            if (X11.XCheckTypedWindowEvent(display, _helperWindow, (int)XEventType.SelectionNotify, out ev))
            {
                received = true;
                break;
            }

            Thread.Sleep(1);
        }

        if (!received || ev.Selection.Property is 0)
            return null;

        X11.XGetWindowProperty(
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

        byte[]? result = actualFormat is 8 && nitems > 0 ? new byte[(int)nitems] : null;
        if (result is not null)
            Marshal.Copy(propData, result, 0, result.Length);

        _ = X11.XFree(propData);
        return result;
    }

    private void UpdateSelectionOwner(nint display)
    {
        _ = X11.XSetSelectionOwner(display, _clipboardAtom, _helperWindow, 0);
        _ = X11.XFlush(display);
    }

    private static void SetSelectionProperty(nint display, nuint requestor, nuint property, nuint target, byte[] bytes)
    {
        fixed (byte* ptr = bytes)
        {
            _ = X11.XChangeProperty(
                display,
                requestor,
                property,
                target,
                8,
                X11.PropModeReplace,
                ptr,
                bytes.Length);
        }
    }
}