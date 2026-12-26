using System;

namespace Shimakaze.Foundation.Data;

/// <summary>
/// 定义将数据对象映射为可视化 <see cref="UIElement"/> 子树的数据模板契约。
/// </summary>
public interface IDataTemplate
{
    /// <summary>
    /// 判断当前模板是否适用于指定的数据项。
    /// </summary>
    bool Match(object? data);

    /// <summary>
    /// 根据指定的数据项构建对应的可视化元素；若不适用则返回 <see langword="null"/>。
    /// </summary>
    UIElement? Build(object? data);
}

/// <summary>
/// 基于强类型委托实现的零反射、NativeAOT 友好数据模板。
/// </summary>
/// <typeparam name="TItem">模板匹配的数据项类型。</typeparam>
/// <param name="build">将数据项转换为可视化元素的构建委托。</param>
/// <param name="match">可选的附加匹配谓词；未指定时只要数据项可转换为 <typeparamref name="TItem"/> 即视为匹配。</param>
public sealed class FuncDataTemplate<TItem>(
    Func<TItem, UIElement?> build,
    Func<TItem, bool>? match = null) : IDataTemplate
{
    /// <inheritdoc />
    public bool Match(object? data)
        => data is TItem item
            && (match is null || match(item));

    /// <inheritdoc />
    public UIElement? Build(object? data)
        => data is TItem item ? build(item) : null;
}