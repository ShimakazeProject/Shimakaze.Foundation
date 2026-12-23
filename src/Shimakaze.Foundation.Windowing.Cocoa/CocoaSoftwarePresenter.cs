using System;
using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 使用 CoreGraphics 与 QuartzCore <c>CALayer.contents</c> 将 BGRA8888 像素缓冲区提交到 Cocoa 窗口的软件呈现器。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed unsafe class CocoaSoftwarePresenter : ISoftwareWindowPresenter
{
    private const uint BitmapInfoBgraPremul = 0x2000u | 2u; // kCGBitmapByteOrder32Little | kCGImageAlphaPremultipliedFirst

    private readonly nint _layer;
    private readonly nint _caTransactionClass;
    private nint _colorSpace;
    private bool _disposed;

    public CocoaSoftwarePresenter(nint nsView, nint metalLayer)
    {
        AppKit.EnsureLoaded();

        nint layer = metalLayer;
        if (layer is 0
            && nsView is not 0)
        {
            layer = ObjC.Call(nsView, "layer");
        }

        if (layer is 0)
            throw new InvalidOperationException("Cocoa 原生窗口未关联有效的 CALayer。");

        _layer = layer;
        _caTransactionClass = ObjC.GetClass("CATransaction");
        _colorSpace = AppKit.CGColorSpaceCreateDeviceRGB();
        if (_colorSpace is 0)
            throw new InvalidOperationException("无法创建 CoreGraphics RGB 色彩空间。");
    }

    public void PresentBgra8888(nint pixels, int width, int height, int rowBytes)
    {
        if (_disposed
            || _colorSpace is 0
            || pixels is 0
            || width is <= 0
            || height is <= 0)
        {
            return;
        }

        using AutoReleasePool pool = new();
        nint context = AppKit.CGBitmapContextCreate(
            (void*)pixels,
            (nuint)width,
            (nuint)height,
            8,
            (nuint)rowBytes,
            _colorSpace,
            BitmapInfoBgraPremul);

        if (context is 0)
            return;

        try
        {
            nint cgImage = AppKit.CGBitmapContextCreateImage(context);
            if (cgImage is 0)
                return;

            try
            {
                if (_caTransactionClass is not 0)
                {
                    _ = ObjC.Call(_caTransactionClass, "begin");
                    _ = ObjC.Call(_caTransactionClass, "setDisableActions:", true);
                }

                _ = ObjC.Call(_layer, "setContents:", cgImage);

                if (_caTransactionClass is not 0)
                {
                    _ = ObjC.Call(_caTransactionClass, "commit");
                    _ = ObjC.Call(_caTransactionClass, "flush");
                }
            }
            finally
            {
                AppKit.CGImageRelease(cgImage);
            }
        }
        finally
        {
            AppKit.CGContextRelease(context);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_colorSpace is not 0)
        {
            AppKit.CGColorSpaceRelease(_colorSpace);
            _colorSpace = 0;
        }
    }
}