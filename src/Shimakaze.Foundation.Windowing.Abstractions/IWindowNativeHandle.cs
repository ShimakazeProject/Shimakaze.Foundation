namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示平台无关的原生窗口句柄契约，仅暴露无法从主句柄稳定推导或跨线程/跨后端必须显式持有的底层标识。
/// </summary>
/// <remarks>
/// <para>
/// 实现不转移底层原生资源的所有权，调用方不得销毁或释放返回的句柄或指针。
/// </para>
/// <para>
/// 在销毁 <see cref="Window"/> 之前，消费方（如 Dawn、Vulkan、OpenGL）必须先使图形表面或交换链失效并解绑相关图形上下文。
/// </para>
/// <para>
/// 各平台读取线程亲和性不同：Win32 句柄与实例在窗口存活期内可跨线程读取；
/// X11 的 <c>Display*</c> 默认不保证线程安全；
/// Wayland 的 <c>wl_display*</c> 与 <c>wl_surface*</c> 通常应在创建和派发事件的主线程读取；
/// Cocoa 的 <c>NSWindow*</c> 与 <c>NSView*</c> 应在主线程读取。
/// </para>
/// </remarks>
public interface IWindowNativeHandle
{
    /// <summary>
    /// 获取当前原生窗口句柄所属的平台后端类型。
    /// </summary>
    NativeWindowBackendKind BackendKind { get; }
}