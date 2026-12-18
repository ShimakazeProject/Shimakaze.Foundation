using System;
using System.Collections.Generic;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;

using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示窗口应用程序的抽象基类。在整个应用程序生命周期中仅存在唯一实例。
/// </summary>
public abstract class Application : IDisposable
{
    private static Application? s_current;

    /// <summary>
    /// 获取当前应用程序域中唯一的 <see cref="Application"/> 实例。
    /// </summary>
    /// <exception cref="InvalidOperationException">当 <see cref="Application"/> 尚未初始化时抛出。</exception>
    public static Application Current => s_current ?? throw new InvalidOperationException("Application 尚未初始化。");

    /// <summary>
    /// 获取与当前应用程序关联的 UI 线程调度器。
    /// </summary>
    public Dispatcher Dispatcher { get; } = new();

    /// <summary>
    /// 获取或设置应用程序的主窗口。
    /// </summary>
    /// <summary>
    /// 获取当前应用程序的主窗口。
    /// </summary>
    public virtual Window? MainWindow { get; set; }

    /// <summary>
    /// 获取系统剪贴板实例。
    /// </summary>
    /// <summary>
    /// 获取系统剪贴板实例。
    /// </summary>
    public virtual IClipboard? Clipboard => null;

    /// <summary>
    /// 获取当前系统中的所有显示器信息。
    /// </summary>
    /// <returns>
    /// 包含所有显示器信息的只读列表。
    /// </returns>
    public virtual IReadOnlyList<MonitorInfo> GetMonitors() => [];

    /// <summary>
    /// 获取系统原生文件与文件夹对话框服务。
    /// </summary>
    public virtual IFileDialog? FileDialog => null;

    /// <summary>
    /// 获取系统原生消息框服务。
    /// </summary>
    public virtual IMessageBox? MessageBox => null;

    /// <summary>
    /// 获取当前系统的颜色主题。
    /// </summary>
    public virtual SystemTheme SystemTheme => SystemTheme.Unknown;

    /// <summary>
    /// 当系统颜色主题发生变更时发生。
    /// </summary>
    public event EventHandler<SystemThemeChangedEventArgs>? SystemThemeChanged;

    /// <summary>
    /// 引发 <see cref="SystemThemeChanged"/> 事件。
    /// </summary>
    /// <param name="e">
    /// 包含事件数据的 <see cref="SystemThemeChangedEventArgs"/>。
    /// </param>
    protected virtual void OnSystemThemeChanged(SystemThemeChangedEventArgs e)
        => SystemThemeChanged?.Invoke(this, e);

    /// <summary>
    /// 创建一个新的系统托盘图标实例。
    /// </summary>
    /// <returns>
    /// 新创建的 <see cref="ITrayIcon"/> 实例；如果当前平台不支持则返回 <see langword="null"/>。
    /// </returns>
    public virtual ITrayIcon? CreateTrayIcon() => null;

    /// <summary>
    /// 当已注册的全局热键被按下时发生。
    /// </summary>
    public event EventHandler<GlobalHotkeyEventArgs>? HotkeyPressed;

    /// <summary>
    /// 注册一个系统级全局热键。
    /// </summary>
    /// <param name="id">
    /// 热键的唯一标识符。
    /// </param>
    /// <param name="key">
    /// 主按键。
    /// </param>
    /// <param name="modifiers">
    /// 修饰键组合。
    /// </param>
    /// <returns>
    /// 如果注册成功则返回 <see langword="true"/>；否则返回 <see langword="false"/>。
    /// </returns>
    public virtual bool RegisterHotkey(int id, Key key, KeyModifiers modifiers) => false;

    /// <summary>
    /// 注销已注册的系统级全局热键。
    /// </summary>
    /// <param name="id">
    /// 热键的唯一标识符。
    /// </param>
    /// <returns>
    /// 如果注销成功则返回 <see langword="true"/>；否则返回 <see langword="false"/>。
    /// </returns>
    public virtual bool UnregisterHotkey(int id) => false;

    /// <summary>
    /// 引发 <see cref="HotkeyPressed"/> 事件。
    /// </summary>
    /// <param name="e">
    /// 包含事件数据的 <see cref="GlobalHotkeyEventArgs"/>。
    /// </param>
    protected virtual void OnHotkeyPressed(GlobalHotkeyEventArgs e)
        => HotkeyPressed?.Invoke(this, e);

    /// <summary>
    /// 初始化 <see cref="Application"/> 类的新实例，并将其注册为全局唯一实例。
    /// </summary>
    /// <exception cref="InvalidOperationException">当已存在另一个 <see cref="Application"/> 实例时抛出。</exception>
    protected Application()
    {
        if (Interlocked.CompareExchange(ref s_current, this, null) is not null)
        {
            throw new InvalidOperationException("Application 是全局单例，不能创建多个实例。");
        }
    }

    /// <summary>
    /// 启动应用程序主循环并开始处理消息与窗口事件。
    /// </summary>
    /// <summary>
    /// 根据当前运行环境自动创建匹配的 <see cref="Application"/> 实例。
    /// </summary>
    /// <returns>
    /// 新创建的 <see cref="Application"/> 实例。
    /// </returns>
    public static Application Create() => WindowingPlatform.CreateApplication();

    /// <summary>
    /// 创建一个新的平台窗口实例。
    /// </summary>
    /// <returns>
    /// 新创建的 <see cref="Window"/> 实例。
    /// </returns>
    public abstract Window CreateWindow();

    /// <summary>
    /// 运行应用程序主消息循环。
    /// </summary>
    public abstract void Run();

    /// <summary>
    /// 请求关闭应用程序并退出主循环。
    /// </summary>
    public abstract void Shutdown();

    /// <summary>
    /// 释放应用程序占用的资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源与非托管资源；若为 <see langword="false"/>，则仅释放非托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Interlocked.CompareExchange(ref s_current, null, this);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}