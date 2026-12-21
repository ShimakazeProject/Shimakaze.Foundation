namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示 macOS Cocoa 后端的原生窗口句柄。
/// </summary>
/// <remarks>
/// <para>
/// 本实例不转移 <c>NSWindow*</c> 或 <c>NSView*</c> 的所有权，调用方不得释放它们。
/// </para>
/// <para>
/// 在销毁所属 <see cref="CocoaWindow"/> 之前，图形消费方必须先失效/解绑与该视图关联的 Metal/Vulkan/OpenGL/Dawn 表面或上下文。
/// </para>
/// <para>
/// AppKit 对象具有主线程亲和性，<see cref="NsWindow"/> 与 <see cref="NsView"/> 均应在主线程读取。
/// </para>
/// </remarks>
/// <param name="nsWindow">Cocoa 窗口指针（<c>NSWindow*</c>）。</param>
/// <param name="nsView">Cocoa 内容视图指针（<c>NSView*</c>）。</param>
public sealed class CocoaNativeHandle(nint nsWindow, nint nsView) : IWindowNativeHandle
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
}