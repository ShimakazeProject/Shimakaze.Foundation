using System;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.X.Native;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 使用独立 X11 显示连接与 <c>XPutImage</c> 将 BGRA8888 像素缓冲区提交到 X11 窗口的软件呈现器。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed unsafe class XSoftwarePresenter : ISoftwareWindowPresenter
{
    private nint _display;
    private readonly nuint _window;
    private readonly nint _visual;
    private readonly int _depth;
    private nint _gc;
    private bool _disposed;

    public XSoftwarePresenter(nuint window, int screen)
    {
        if (window is 0)
            throw new InvalidOperationException("X11 窗口句柄无效。");

        // 打开独立的 X11 Display 连接，避免在独立渲染线程调用 XPutImage 时与 UI 线程的事件循环产生竞态。
        _display = X11.XOpenDisplay(null);
        if (_display is 0)
            throw new InvalidOperationException("无法为 CPU 渲染打开 X11 显示连接。");

        try
        {
            _window = window;
            _visual = X11.XDefaultVisual(_display, screen);
            _depth = X11.XDefaultDepth(_display, screen);
            _gc = X11.XCreateGC(_display, _window, 0, 0);
            if (_gc is 0)
                throw new InvalidOperationException("无法创建 X11 图形上下文（GC）。");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void PresentBgra8888(nint pixels, int width, int height, int rowBytes)
    {
        if (_disposed
            || _display is 0
            || _gc is 0
            || pixels is 0
            || width is <= 0
            || height is <= 0)
        {
            return;
        }

        var image = X11.XCreateImage(
            _display,
            _visual,
            (uint)_depth,
            X11.ZPixmap,
            0,
            (byte*)pixels,
            (uint)width,
            (uint)height,
            32,
            rowBytes);

        if (image is null)
            return;

        try
        {
            _ = X11.XPutImage(_display, _window, _gc, image, 0, 0, 0, 0, (uint)width, (uint)height);
            _ = X11.XFlush(_display);
        }
        finally
        {
            // 像素缓冲区由调用方持有，置空 Data 以防止 XDestroyImage 释放非 Xlib 分配的内存。
            image->Data = 0;
            _ = X11.XDestroyImage(image);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_display is not 0)
        {
            if (_gc is not 0)
            {
                _ = X11.XFreeGC(_display, _gc);
                _gc = 0;
            }

            _ = X11.XCloseDisplay(_display);
            _display = 0;
        }
    }
}