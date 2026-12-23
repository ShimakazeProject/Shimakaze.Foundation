using System;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 使用 Win32 GDI 将 BGRA8888 像素缓冲区直接提交到 <c>HWND</c> 的软件呈现器。
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed unsafe class Win32SoftwarePresenter : ISoftwareWindowPresenter
{
    private readonly HWND _hwnd;

    public Win32SoftwarePresenter(HWND hwnd)
    {
        if (hwnd.IsNull)
            throw new InvalidOperationException("Win32 窗口句柄（HWND）无效。");

        _hwnd = hwnd;
    }

    public void PresentBgra8888(nint pixels, int width, int height, int rowBytes)
    {
        if (pixels is 0
            || width is <= 0
            || height is <= 0)
        {
            return;
        }

        var hdc = PInvoke.GetDC(_hwnd);
        if (hdc.IsNull)
            return;

        try
        {
            int stridePixels = rowBytes >= width * 4
                ? rowBytes / 4
                : width;

            BITMAPINFO bmi = new()
            {
                bmiHeader = new()
                {
                    biSize = (uint)Unsafe.SizeOf<BITMAPINFOHEADER>(),
                    biWidth = stridePixels,
                    biHeight = -height,
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0, // BI_RGB
                },
            };

            _ = PInvoke.SetDIBitsToDevice(
                hdc,
                0,
                0,
                (uint)width,
                (uint)height,
                0,
                0,
                0,
                (uint)height,
                (void*)pixels,
                &bmi,
                DIB_USAGE.DIB_RGB_COLORS);
        }
        finally
        {
            _ = PInvoke.ReleaseDC(_hwnd, hdc);
        }
    }

    public void Dispose()
    {
    }
}