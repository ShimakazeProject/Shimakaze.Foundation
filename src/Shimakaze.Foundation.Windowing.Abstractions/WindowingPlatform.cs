using System;
using System.Threading;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 提供窗口平台后端的自动注册与创建支持。
/// </summary>
public static class WindowingPlatform
{
    private static (string Name, Func<bool> IsSupported, Func<Application> Factory)[] s_backends = [];

    /// <summary>
    /// 注册一个窗口平台后端。通常由各后端程序集的模块初始化器调用。
    /// </summary>
    /// <param name="name">
    /// 后端名称（例如 <c>"Win32"</c>、<c>"Cocoa"</c>、<c>"Wayland"</c>、<c>"X11"</c>）。
    /// </param>
    /// <param name="isSupported">
    /// 用于检测当前运行环境是否支持该后端的委托。
    /// </param>
    /// <param name="factory">
    /// 用于创建对应 <see cref="Application"/> 实例的工厂委托。
    /// </param>
    public static void Register(string name, Func<bool> isSupported, Func<Application> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(isSupported);
        ArgumentNullException.ThrowIfNull(factory);

        var entry = (name, isSupported, factory);
        while (true)
        {
            var current = Volatile.Read(ref s_backends);
            var updated = new (string Name, Func<bool> IsSupported, Func<Application> Factory)[current.Length + 1];
            Array.Copy(current, updated, current.Length);
            updated[current.Length] = entry;
            if (Interlocked.CompareExchange(ref s_backends, updated, current) == current)
                return;
        }
    }

    /// <summary>
    /// 根据当前运行环境自动选择并创建可用的 <see cref="Application"/> 实例。
    /// </summary>
    /// <returns>
    /// 新创建的 <see cref="Application"/> 实例。
    /// </returns>
    /// <exception cref="PlatformNotSupportedException">
    /// 当没有已注册且支持当前运行环境的后端时抛出。
    /// </exception>
    public static Application CreateApplication()
    {
        var backends = Volatile.Read(ref s_backends);
        foreach ((string _, var isSupported, var factory) in backends)
        {
            if (isSupported())
                return factory();
        }

        throw new PlatformNotSupportedException("当前运行环境没有可用的窗口平台后端。");
    }
}