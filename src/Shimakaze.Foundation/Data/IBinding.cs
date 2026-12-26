using System;

namespace Shimakaze.Foundation.Data;

/// <summary>
/// 表示可附加到 <see cref="ShimakazeObject"/> 属性上的数据绑定表达式契约。
/// </summary>
public interface IBinding
{
    /// <summary>
    /// 将当前绑定附加到指定目标对象与属性上，并返回用于解除订阅的句柄。
    /// </summary>
    IDisposable Initiate(
        ShimakazeObject target,
        FoundationProperty targetProperty,
        BindingPriority priority);
}

/// <summary>
/// 表示零装箱、NativeAOT 友好的强类型绑定值转换器。
/// </summary>
/// <typeparam name="TSource">源属性类型。</typeparam>
/// <typeparam name="TTarget">目标属性类型。</typeparam>
public interface IValueConverter<TSource, TTarget>
{
    /// <summary>
    /// 将源值转换为目标属性值。
    /// </summary>
    TTarget Convert(TSource value);

    /// <summary>
    /// 将目标属性值反向转换为源值（仅在双向或反向绑定时调用）。
    /// </summary>
    TSource ConvertBack(TTarget value)
        => throw new NotSupportedException($"转换器 {GetType().Name} 不支持反向转换。");
}