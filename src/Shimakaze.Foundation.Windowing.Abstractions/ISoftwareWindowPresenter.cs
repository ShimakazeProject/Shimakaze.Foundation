using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示将 CPU 渲染完成的 BGRA8888 像素缓冲区提交到原生窗口的软件呈现器契约。
/// </summary>
/// <remarks>
/// 调用方必须在销毁所属 <see cref="Window"/> 之前释放本实例，以确保底层呈现资源在窗口句柄失效前完成释放。
/// </remarks>
public interface ISoftwareWindowPresenter : IDisposable
{
    /// <summary>
    /// 将指定 BGRA8888（预乘 Alpha）像素缓冲区呈现到目标窗口。
    /// </summary>
    /// <param name="pixels">指向首行像素数据的非托管指针。</param>
    /// <param name="width">图像物理像素宽度。</param>
    /// <param name="height">图像物理像素高度。</param>
    /// <param name="rowBytes">每行像素占用的字节数。</param>
    void PresentBgra8888(nint pixels, int width, int height, int rowBytes);
}