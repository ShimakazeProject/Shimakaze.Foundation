using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

using Shimakaze.Foundation.Windowing.Wayland.Native;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 Wayland 协议的 <see cref="IClipboard"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed unsafe partial class WaylandClipboard : IClipboard, IDisposable
{
    private const string Utf8MimeType = "text/plain;charset=utf-8";
    private const string PlainMimeType = "text/plain";
    private const string HtmlMimeType = "text/html";
    private const string PngMimeType = "image/png";
    private const string UriListMimeType = "text/uri-list";
    private const short PollIn = 0x0001;
    private const short PollHup = 0x0010;
    private const short PollErr = 0x0008;

    private readonly WaylandApplication _application;
    private readonly GCHandle _selfHandle;
    private readonly nint* _dataDeviceListener;
    private readonly nint* _dataOfferListener;
    private readonly nint* _dataSourceListener;
    private readonly Dictionary<nint, HashSet<string>> _offerMimeTypes = [];
    private readonly Dictionary<string, byte[]> _pendingData = [];
    private bool _disposed;

    private nint _dataDevice;
    private nint _currentOffer;
    private nint _currentSource;
    private nint _dndOffer;
    private nint _dndSurface;
    private LogicalPoint _dndPosition;

    /// <summary>
    /// 初始化 <see cref="WaylandClipboard"/> 类的新实例。
    /// </summary>
    /// <param name="application">
    /// 所属的 <see cref="WaylandApplication"/> 实例。
    /// </param>
    public WaylandClipboard(WaylandApplication application)
    {
        _application = application;
        _selfHandle = GCHandle.Alloc(this);

        _dataDeviceListener = (nint*)NativeMemory.AllocZeroed((nuint)(6 * sizeof(nint)));
        _dataDeviceListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnDataOffer;
        _dataDeviceListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, nint, int, int, nint, void>)&OnDataDeviceEnter;
        _dataDeviceListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnDataDeviceLeave;
        _dataDeviceListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, int, int, void>)&OnDataDeviceMotion;
        _dataDeviceListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnDataDeviceDrop;
        _dataDeviceListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, nint, void>)&OnSelection;

        _dataOfferListener = (nint*)NativeMemory.AllocZeroed((nuint)(3 * sizeof(nint)));
        _dataOfferListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnOfferMimeType;
        _dataOfferListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnOfferSourceActions;
        _dataOfferListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnOfferAction;

        _dataSourceListener = (nint*)NativeMemory.AllocZeroed((nuint)(6 * sizeof(nint)));
        _dataSourceListener[0] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, void>)&OnSourceTarget;
        _dataSourceListener[1] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, byte*, int, void>)&OnSourceSend;
        _dataSourceListener[2] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnSourceCancelled;
        _dataSourceListener[3] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnSourceDndDropPerformed;
        _dataSourceListener[4] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, void>)&OnSourceDndFinished;
        _dataSourceListener[5] = (nint)(delegate* unmanaged[Cdecl]<nint, nint, uint, void>)&OnSourceAction;

        // 拖放（DND）事件依赖 wl_data_device，必须在应用启动时就创建，不能等到第一次剪贴板操作。
        EnsureDataDevice();
    }

    /// <summary>
    /// 获取一个值，指示当前平台是否支持 HTML 富文本剪贴板操作。
    /// </summary>
    public bool IsHtmlSupported => true;

    /// <summary>
    /// 获取一个值，指示当前平台是否支持图像剪贴板操作。
    /// </summary>
    public bool IsImageSupported => true;

    /// <summary>
    /// 从剪贴板获取纯文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的文本；如果剪贴板为空或不包含文本，则返回 <see langword="null"/>。
    /// </returns>
    public string? GetText()
    {
        byte[]? bytes = ReceiveBytes(Utf8MimeType, PlainMimeType);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// 将纯文本内容写入剪贴板。
    /// </summary>
    /// <param name="text">
    /// 要写入剪贴板的文本。
    /// </param>
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        SetData((Utf8MimeType, bytes), (PlainMimeType, bytes));
    }

    /// <summary>
    /// 从剪贴板获取 HTML 富文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的 HTML 文本；如果剪贴板为空或不包含 HTML，则返回 <see langword="null"/>。
    /// </returns>
    public string? GetHtml()
    {
        byte[]? bytes = ReceiveBytes(HtmlMimeType);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// 将 HTML 富文本内容写入剪贴板。
    /// </summary>
    /// <param name="html">
    /// 要写入剪贴板的 HTML 文本。
    /// </param>
    public void SetHtml(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        SetData((HtmlMimeType, Encoding.UTF8.GetBytes(html)));
    }

    /// <summary>
    /// 从剪贴板获取图像数据（PNG 编码字节）。
    /// </summary>
    /// <returns>
    /// 剪贴板中的图像字节数据；如果剪贴板为空或不包含图像，则返回 <see langword="null"/>。
    /// </returns>
    public byte[]? GetImage() => ReceiveBytes(PngMimeType);

    /// <summary>
    /// 将图像数据写入剪贴板（PNG 编码字节）。
    /// </summary>
    /// <param name="imageData">
    /// 要写入剪贴板的图像字节数据。
    /// </param>
    public void SetImage(byte[] imageData)
    {
        ArgumentNullException.ThrowIfNull(imageData);
        SetData((PngMimeType, imageData));
    }

    /// <summary>
    /// 清空剪贴板内容。
    /// </summary>
    public void Clear()
    {
        EnsureDataDevice();
        if (_dataDevice is 0)
            return;

        _pendingData.Clear();
        WaylandClient.wl_proxy_marshal_flags(_dataDevice, 1, null, WaylandClient.wl_proxy_get_version(_dataDevice), 0, (nint)0, _application.LastSerial);
        if (_currentSource is not 0)
        {
            WaylandClient.wl_proxy_destroy(_currentSource);
            _currentSource = 0;
        }

        _ = WaylandClient.wl_display_flush(_application.Display);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_currentOffer is not 0)
        {
            WaylandClient.wl_proxy_destroy(_currentOffer);
            _currentOffer = 0;
        }

        if (_currentSource is not 0)
        {
            WaylandClient.wl_proxy_destroy(_currentSource);
            _currentSource = 0;
        }

        if (_dataDevice is not 0)
        {
            WaylandClient.wl_proxy_destroy(_dataDevice);
            _dataDevice = 0;
        }

        NativeMemory.Free(_dataDeviceListener);
        NativeMemory.Free(_dataOfferListener);
        NativeMemory.Free(_dataSourceListener);

        if (_selfHandle.IsAllocated)
            _selfHandle.Free();
    }

    private byte[]? ReceiveBytes(params string[] candidateMimeTypes)
    {
        EnsureDataDevice();
        if (_application.Display is 0)
            return null;

        _ = WaylandClient.wl_display_roundtrip(_application.Display);
        return ReceiveBytesFromOffer(_currentOffer, candidateMimeTypes);
    }

    private byte[]? ReceiveBytesFromOffer(nint offer, params string[] candidateMimeTypes)
    {
        if (offer is 0 || !_offerMimeTypes.TryGetValue(offer, out var mimeTypes))
            return null;

        string? selectedMime = null;
        foreach (string candidate in candidateMimeTypes)
        {
            if (mimeTypes.Contains(candidate))
            {
                selectedMime = candidate;
                break;
            }
        }

        if (selectedMime is null)
            return null;

        int* fds = stackalloc int[2];
        if (pipe(fds) is not 0)
            return null;

        WaylandClient.wl_proxy_marshal_flags(
            offer,
            1,
            null,
            WaylandClient.wl_proxy_get_version(offer),
            0,
            selectedMime,
            fds[1]);
        _ = close(fds[1]);
        _ = WaylandClient.wl_display_flush(_application.Display);

        using MemoryStream ms = new();
        byte[] buffer = new byte[4096];
        fixed (byte* ptr = buffer)
        {
            while (WaitForData(fds[0]))
            {
                nint bytesRead = read(fds[0], ptr, (nuint)buffer.Length);
                if (bytesRead <= 0)
                    break;

                ms.Write(buffer, 0, (int)bytesRead);
            }
        }

        _ = close(fds[0]);
        return ms.ToArray();
    }

    private bool WaitForData(int pipeFd)
    {
        WaylandClient.PollFd* pollFds = stackalloc WaylandClient.PollFd[2];

        while (true)
        {
            _ = WaylandClient.wl_display_dispatch_pending(_application.Display);

            pollFds[0].Fd = pipeFd;
            pollFds[0].Events = PollIn;
            pollFds[1].Fd = WaylandClient.wl_display_get_fd(_application.Display);
            pollFds[1].Events = PollIn;

            int ret = WaylandClient.Poll(pollFds, 2, -1);
            if (ret == 0)
                continue;
            if (ret < 0)
            {
                if (System.Runtime.InteropServices.Marshal.GetLastPInvokeError() == 4) // EINTR
                    continue;
                return false;
            }

            if ((pollFds[1].Revents & PollIn) != 0)
            {
                if (WaylandClient.wl_display_roundtrip(_application.Display) < 0)
                    return false;
            }

            if ((pollFds[0].Revents & (PollIn | PollHup | PollErr)) != 0)
                return true;
        }
    }

    private void SetData(params (string MimeType, byte[] Data)[] offers)
    {
        EnsureDataDevice();
        if (_application.DataDeviceManager is 0 || _dataDevice is 0)
            return;

        _pendingData.Clear();
        foreach ((string mimeType, byte[] data) in offers)
            _pendingData[mimeType] = data;

        if (_currentSource is not 0)
        {
            WaylandClient.wl_proxy_destroy(_currentSource);
            _currentSource = 0;
        }

        _currentSource = WaylandClient.wl_proxy_marshal_flags(
            _application.DataDeviceManager,
            0,
            WaylandInterfaces.WlDataSource,
            WaylandClient.wl_proxy_get_version(_application.DataDeviceManager),
            0,
            (nint)0);
        if (_currentSource is 0)
            return;

        _ = WaylandClient.wl_proxy_add_listener(_currentSource, _dataSourceListener, GCHandle.ToIntPtr(_selfHandle));
        foreach ((string mimeType, _) in offers)
            WaylandClient.wl_proxy_marshal_flags(_currentSource, 0, null, WaylandClient.wl_proxy_get_version(_currentSource), 0, mimeType);

        WaylandClient.wl_proxy_marshal_flags(_dataDevice, 1, null, WaylandClient.wl_proxy_get_version(_dataDevice), 0, _currentSource, _application.LastSerial);
        _ = WaylandClient.wl_display_flush(_application.Display);
    }

    internal void EnsureDataDevice()
    {
        if (_dataDevice is not 0)
            return;

        if (_application.DataDeviceManager is 0 || _application.Seat is 0)
            return;

        _dataDevice = WaylandClient.wl_proxy_marshal_flags(
            _application.DataDeviceManager,
            1,
            WaylandInterfaces.WlDataDevice,
            WaylandClient.wl_proxy_get_version(_application.DataDeviceManager),
            0,
            (nint)0,
            _application.Seat);
        if (_dataDevice is not 0)
            _ = WaylandClient.wl_proxy_add_listener(_dataDevice, _dataDeviceListener, GCHandle.ToIntPtr(_selfHandle));
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDataOffer(nint data, nint dataDevice, nint id)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard || id is 0)
            return;

        clipboard._offerMimeTypes[id] = [];
        _ = WaylandClient.wl_proxy_add_listener(id, clipboard._dataOfferListener, data);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDataDeviceEnter(nint data, nint dataDevice, uint serial, nint surface, int x, int y, nint id)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        clipboard._dndOffer = id;
        clipboard._dndSurface = surface;
        clipboard._dndPosition = new LogicalPoint(x >> 8, y >> 8);
        if (id is 0)
            return;

        uint version = WaylandClient.wl_proxy_get_version(id);
        WaylandClient.wl_proxy_marshal_flags(id, 0, null, version, 0, serial, UriListMimeType);
        if (version >= 3)
            WaylandClient.wl_proxy_marshal_flags(id, 4, null, version, 0, 1u, 1u);

        _ = WaylandClient.wl_display_flush(clipboard._application.Display);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDataDeviceLeave(nint data, nint dataDevice)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        if (clipboard._dndOffer is not 0 && clipboard._dndOffer != clipboard._currentOffer)
        {
            clipboard._offerMimeTypes.Remove(clipboard._dndOffer);
            WaylandClient.wl_proxy_destroy(clipboard._dndOffer);
        }

        clipboard._dndOffer = 0;
        clipboard._dndSurface = 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDataDeviceMotion(nint data, nint dataDevice, uint time, int x, int y)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandClipboard clipboard)
            clipboard._dndPosition = new LogicalPoint(x >> 8, y >> 8);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnDataDeviceDrop(nint data, nint dataDevice)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        nint offer = clipboard._dndOffer;
        nint surface = clipboard._dndSurface;
        if (offer is 0 || surface is 0)
            return;

        byte[]? bytes = clipboard.ReceiveBytesFromOffer(offer, UriListMimeType);

        // 等待数据期间可能已收到 leave 事件并销毁了 offer，仅当 offer 仍有效时发送 finish。
        if (clipboard._dndOffer == offer)
        {
            uint version = WaylandClient.wl_proxy_get_version(offer);
            if (version >= 3)
            {
                WaylandClient.wl_proxy_marshal_flags(offer, 3, null, version, 0);
                _ = WaylandClient.wl_display_flush(clipboard._application.Display);
            }
        }

        if (bytes is not null
            && clipboard._application.Windows.TryGetValue(surface, out var window))
        {
            var files = ParseUriList(bytes);
            if (files.Count > 0)
                window.RaiseFileDrop(files, clipboard._dndPosition);
        }
    }

    private static List<string> ParseUriList(byte[] data)
    {
        List<string> files = [];
        string text = Encoding.UTF8.GetString(data);
        string[] lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length is 0 || line.StartsWith('#'))
                continue;

            if (Uri.TryCreate(line, UriKind.Absolute, out var uri) && uri.IsFile)
                files.Add(uri.LocalPath);
        }

        return files;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSelection(nint data, nint dataDevice, nint id)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        if (clipboard._currentOffer is not 0 && clipboard._currentOffer != id)
        {
            clipboard._offerMimeTypes.Remove(clipboard._currentOffer);
            WaylandClient.wl_proxy_destroy(clipboard._currentOffer);
        }

        clipboard._currentOffer = id;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOfferMimeType(nint data, nint offer, byte* mimeType)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        string? mime = Marshal.PtrToStringUTF8((nint)mimeType);
        if (mime is not null && clipboard._offerMimeTypes.TryGetValue(offer, out var mimeTypes))
            mimeTypes.Add(mime);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOfferSourceActions(nint data, nint offer, uint sourceActions)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnOfferAction(nint data, nint offer, uint dndAction)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceTarget(nint data, nint source, byte* mimeType)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceSend(nint data, nint source, byte* mimeType, int fd)
    {
        if (GCHandle.FromIntPtr(data).Target is WaylandClipboard clipboard)
        {
            string? mime = Marshal.PtrToStringUTF8((nint)mimeType);
            if (mime is not null && clipboard._pendingData.TryGetValue(mime, out byte[]? bytes))
            {
                fixed (byte* ptr = bytes)
                {
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        nint written = write(fd, ptr + offset, (nuint)(bytes.Length - offset));
                        if (written <= 0)
                            break;

                        offset += (int)written;
                    }
                }
            }
        }

        _ = close(fd);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceCancelled(nint data, nint source)
    {
        if (GCHandle.FromIntPtr(data).Target is not WaylandClipboard clipboard)
            return;

        if (clipboard._currentSource == source)
            clipboard._currentSource = 0;

        WaylandClient.wl_proxy_destroy(source);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceDndDropPerformed(nint data, nint source)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceDndFinished(nint data, nint source)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSourceAction(nint data, nint source, uint dndAction)
    {
    }

    [LibraryImport("libc", EntryPoint = "pipe")]
    private static partial int pipe(int* fds);

    [LibraryImport("libc", EntryPoint = "read")]
    private static partial nint read(int fd, byte* buf, nuint count);

    [LibraryImport("libc", EntryPoint = "write")]
    private static partial nint write(int fd, byte* buf, nuint count);

    [LibraryImport("libc", EntryPoint = "close")]
    private static partial int close(int fd);
}
