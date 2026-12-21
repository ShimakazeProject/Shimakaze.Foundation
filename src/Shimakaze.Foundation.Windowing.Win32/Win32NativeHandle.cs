namespace Shimakaze.Foundation.Windowing.Win32;

/// <summary>
/// 表示 Win32 后端的原生窗口句柄。
/// </summary>
/// <remarks>
/// <para>
/// 本实例不转移 <c>HWND</c> 或 <c>HINSTANCE</c> 的所有权，调用方不得调用 <c>DestroyWindow</c> 或 <c>FreeLibrary</c>。
/// </para>
/// <para>
/// 在销毁所属 <see cref="Win32Window"/> 之前，图形消费方必须先失效/解绑与该 <c>HWND</c> 关联的表面或上下文。
/// </para>
/// <para>
/// 在窗口存活期内，读取 <see cref="Hwnd"/> 与 <see cref="Hinstance"/> 没有严格主线程亲和性限制；
/// 若在窗口销毁后访问，底层句柄可能已失效（为 <c>0</c>）。
/// </para>
/// </remarks>
/// <param name="hwnd">原生窗口句柄（<c>HWND</c>）。</param>
/// <param name="hinstance">所属模块实例句柄（<c>HINSTANCE</c>）。</param>
public sealed class Win32NativeHandle(nint hwnd, nint hinstance) : IWindowNativeHandle
{
    /// <inheritdoc />
    public NativeWindowBackendKind BackendKind => NativeWindowBackendKind.Win32;

    /// <summary>
    /// 获取 Win32 窗口句柄（<c>HWND</c>）。
    /// </summary>
    public nint Hwnd { get; } = hwnd;

    /// <summary>
    /// 获取创建窗口时使用的模块实例句柄（<c>HINSTANCE</c>）。
    /// </summary>
    public nint Hinstance { get; } = hinstance;
}