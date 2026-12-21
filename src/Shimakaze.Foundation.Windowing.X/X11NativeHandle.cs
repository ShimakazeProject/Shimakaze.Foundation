namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示 X11 后端的原生窗口句柄。
/// </summary>
/// <remarks>
/// <para>
/// 本实例不转移 <c>Display*</c> 或 X11 <c>Window</c> 的所有权，调用方不得关闭连接或销毁窗口。
/// </para>
/// <para>
/// 在销毁所属 <see cref="XWindow"/> 之前，图形消费方必须先失效/解绑与该 <c>Window</c> 关联的 EGL/GLX/Vulkan 表面或上下文。
/// </para>
/// <para>
/// <c>Display*</c> 默认不是线程安全的；除非已显式调用 <c>XInitThreads</c> 并自行同步，否则应在创建与派发事件的主线程读取和使用。
/// </para>
/// </remarks>
/// <param name="display">X11 连接指针（<c>Display*</c>）。</param>
/// <param name="window">X11 窗口 XID（<c>Window</c>）。</param>
/// <param name="screen">窗口所属的 X11 屏幕索引。</param>
public sealed class X11NativeHandle(nint display, nint window, int screen) : IWindowNativeHandle
{
    /// <inheritdoc />
    public NativeWindowBackendKind BackendKind => NativeWindowBackendKind.X11;

    /// <summary>
    /// 获取 X11 连接指针（<c>Display*</c>）。
    /// </summary>
    public nint Display { get; } = display;

    /// <summary>
    /// 获取 X11 窗口 XID（<c>Window</c>）。
    /// </summary>
    public nint Window { get; } = window;

    /// <summary>
    /// 获取窗口所属的 X11 屏幕索引。
    /// </summary>
    public int Screen { get; } = screen;
}