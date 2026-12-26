using System;
using System.Threading;

using Shimakaze.Foundation.Graphics;

using PlatformApplication = Shimakaze.Foundation.Windowing.Application;
using PlatformWindow = Shimakaze.Foundation.Windowing.Window;
using UiWindow = Shimakaze.Foundation.Controls.Window;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示 Shimakaze.Foundation UI 应用程序宿主，负责管理平台窗口应用程序与图形表面工厂并运行主窗口消息循环。
/// </summary>
public sealed class UiApplication : IDisposable
{
    private static UiApplication? s_current;

    private readonly PlatformApplication _platformApp;
    private readonly Func<PlatformWindow, GraphicsSurfaceOptions, IGraphicsSurface> _surfaceFactory;
    private readonly bool _ownsPlatformApp;
    private bool _disposed;

    /// <summary>
    /// 获取当前应用程序域中唯一的 <see cref="UiApplication"/> 实例。
    /// </summary>
    /// <exception cref="InvalidOperationException">当 <see cref="UiApplication"/> 尚未初始化时抛出。</exception>
    public static UiApplication Current => s_current ?? throw new InvalidOperationException("UiApplication 尚未初始化。");

    /// <summary>
    /// 使用已注册的窗口平台后端初始化 <see cref="UiApplication"/> 实例。
    /// </summary>
    /// <remarks>
    /// 调用方需在构造前通过 <see cref="Windowing.WindowingPlatform.Register"/> 或具体后端初始化入口完成窗口平台后端注册。
    /// </remarks>
    /// <param name="surfaceFactory">用于为底层平台窗口创建 <see cref="IGraphicsSurface"/> 的工厂委托。</param>
    public UiApplication(Func<PlatformWindow, GraphicsSurfaceOptions, IGraphicsSurface> surfaceFactory)
        : this(CreatePlatformApplication(), surfaceFactory, ownsPlatformApplication: true)
    {
    }

    /// <summary>
    /// 使用指定的平台应用程序与图形表面工厂初始化 <see cref="UiApplication"/> 实例。
    /// </summary>
    /// <param name="platformApplication">底层平台窗口应用程序实例。</param>
    /// <param name="surfaceFactory">用于为底层平台窗口创建 <see cref="IGraphicsSurface"/> 的工厂委托。</param>
    /// <param name="ownsPlatformApplication">
    /// 指定在释放 <see cref="UiApplication"/> 时是否同时释放 <paramref name="platformApplication"/>。
    /// </param>
    public UiApplication(
        PlatformApplication platformApplication,
        Func<PlatformWindow, GraphicsSurfaceOptions, IGraphicsSurface> surfaceFactory,
        bool ownsPlatformApplication = false)
    {
        if (Interlocked.CompareExchange(ref s_current, this, null) is not null)
        {
            if (ownsPlatformApplication)
                platformApplication.Dispose();

            throw new InvalidOperationException("UiApplication 是全局单例，不能创建多个实例。");
        }

        _platformApp = platformApplication;
        _surfaceFactory = surfaceFactory;
        _ownsPlatformApp = ownsPlatformApplication;
    }

    /// <summary>
    /// 显示主窗口并运行 UI 主线程消息循环，直到主窗口关闭。
    /// </summary>
    public void Run(UiWindow mainWindow)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        mainWindow.Closed += OnMainWindowClosed;
        try
        {
            mainWindow.Show();
            _platformApp.MainWindow = mainWindow.PlatformWindow;
            _platformApp.Run();
        }
        finally
        {
            mainWindow.Closed -= OnMainWindowClosed;
        }
    }

    /// <summary>
    /// 请求退出应用程序消息循环。
    /// </summary>
    public void Shutdown() => _platformApp.Shutdown();

    internal IGraphicsSurface CreateGraphicsSurface(PlatformWindow window, GraphicsSurfaceOptions options)
        => _surfaceFactory(window, options);

    private static PlatformApplication CreatePlatformApplication() => PlatformApplication.Create();

    private void OnMainWindowClosed(object? sender, EventArgs e) => _platformApp.Shutdown();

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Interlocked.CompareExchange(ref s_current, null, this);

        if (_ownsPlatformApp)
            _platformApp.Dispose();
    }
}