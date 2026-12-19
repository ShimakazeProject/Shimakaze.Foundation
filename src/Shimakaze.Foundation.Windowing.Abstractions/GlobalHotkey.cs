using System;
using System.Threading;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示已注册的系统级全局热键。释放该对象可注销热键。
/// </summary>
public sealed class GlobalHotkey : IDisposable
{
    private readonly Action<int> _unregister;
    private int _disposed;

    internal GlobalHotkey(int id, Key key, KeyModifiers modifiers, Action<int> unregister)
    {
        Id = id;
        Key = key;
        Modifiers = modifiers;
        _unregister = unregister;
    }

    /// <summary>
    /// 获取框架分配的热键唯一标识符。
    /// </summary>
    public int Id { get; }

    /// <summary>
    /// 获取热键的主按键。
    /// </summary>
    public Key Key { get; }

    /// <summary>
    /// 获取热键的修饰键组合。
    /// </summary>
    public KeyModifiers Modifiers { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) is 0)
            _unregister(Id);
    }
}