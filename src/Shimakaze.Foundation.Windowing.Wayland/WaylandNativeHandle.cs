namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示 Wayland 后端的原生窗口句柄。
/// </summary>
/// <remarks>
/// <para>
/// 本实例不转移 <c>wl_display*</c> 或 <c>wl_surface*</c> 的所有权，调用方不得销毁它们。
/// </para>
/// <para>
/// 在销毁所属 <see cref="WaylandWindow"/> 之前，图形消费方必须先失效/解绑与该 <c>wl_surface*</c> 关联的 Vulkan/EGL/Dawn 表面或上下文。
/// </para>
/// <para>
/// <c>wl_display*</c> 与 <c>wl_surface*</c> 通常具有主线程亲和性，应在创建和派发事件队列的线程上读取与使用。
/// </para>
/// </remarks>
/// <param name="display">Wayland 显示连接指针（<c>wl_display*</c>）。</param>
/// <param name="surface">Wayland 表面指针（<c>wl_surface*</c>）。</param>
public sealed class WaylandNativeHandle(nint display, nint surface) : IWindowNativeHandle
{
    /// <inheritdoc />
    public NativeWindowBackendKind BackendKind => NativeWindowBackendKind.Wayland;

    /// <summary>
    /// 获取 Wayland 显示连接指针（<c>wl_display*</c>）。
    /// </summary>
    public nint Display { get; } = display;

    /// <summary>
    /// 获取 Wayland 表面指针（<c>wl_surface*</c>）。
    /// </summary>
    public nint Surface { get; } = surface;
}