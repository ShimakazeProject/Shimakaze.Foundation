namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示 macOS Cocoa 后端的原生窗口句柄。
/// </summary>
/// <remarks>
/// <para>
/// 本实例不转移 <c>NSWindow*</c>、<c>NSView*</c> 或 <c>CAMetalLayer*</c> 的所有权，调用方不得释放它们。
/// </para>
/// <para>
/// 在销毁所属 <see cref="Window"/> 之前，图形消费方必须先失效/解绑与该视图或图层关联的 Metal/Vulkan/OpenGL/Dawn 表面或上下文。
/// </para>
/// <para>
/// AppKit 对象具有主线程亲和性，<see cref="NsWindow"/>、<see cref="NsView"/> 与 <see cref="MetalLayer"/> 均应在主线程读取。
/// </para>
/// </remarks>
/// <param name="nsWindow">Cocoa 窗口指针（<c>NSWindow*</c>）。</param>
/// <param name="nsView">Cocoa 内容视图指针（<c>NSView*</c>）。</param>
/// <param name="metalLayer">绑定到内容视图的 Metal 图层指针（<c>CAMetalLayer*</c>）。</param>
public sealed class CocoaNativeHandle(nint nsWindow, nint nsView, nint metalLayer = 0) : IWindowNativeHandle
{
    /// <inheritdoc />
    public NativeWindowBackendKind BackendKind => NativeWindowBackendKind.Cocoa;

    /// <summary>
    /// 获取 Cocoa 窗口指针（<c>NSWindow*</c>）。
    /// </summary>
    public nint NsWindow { get; } = nsWindow;

    /// <summary>
    /// 获取 Cocoa 内容视图指针（<c>NSView*</c>）。
    /// </summary>
    public nint NsView { get; } = nsView;

    /// <summary>
    /// 获取绑定到内容视图的 Metal 图层指针（<c>CAMetalLayer*</c>）。
    /// </summary>
    public nint MetalLayer { get; } = metalLayer;
}