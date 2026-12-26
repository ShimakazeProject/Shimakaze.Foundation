namespace Shimakaze.Foundation.Styling;

/// <summary>
/// 表示向目标 <see cref="ShimakazeObject"/> 的指定属性写入预设值的样式设置器。
/// </summary>
/// <param name="property">目标属性描述符。</param>
/// <param name="value">要写入的属性值。</param>
public class Setter(FoundationProperty property, object? value)
{
    /// <summary>
    /// 获取目标属性描述符。
    /// </summary>
    public FoundationProperty Property { get; } = property;

    /// <summary>
    /// 获取要写入目标属性的装箱值。
    /// </summary>
    public object? Value { get; } = value;

    /// <summary>
    /// 创建强类型 <see cref="Setter{TValue}"/> 实例的便捷工厂方法。
    /// </summary>
    public static Setter<TValue> Create<TValue>(StyledProperty<TValue> property, TValue value)
        => new(property, value);

    /// <summary>
    /// 将当前设置器的值按指定优先级应用到目标对象。
    /// </summary>
    public virtual void Apply(ShimakazeObject target, BindingPriority priority)
        => target.SetValue(Property, Value, priority);

    /// <summary>
    /// 撤销当前设置器在目标对象指定优先级上写入的值。
    /// </summary>
    public virtual void Revert(ShimakazeObject target, BindingPriority priority)
        => target.ClearValue(Property, priority);
}

/// <summary>
/// 表示零反射、强类型的样式设置器，避免不必要的装箱与类型转换。
/// </summary>
/// <typeparam name="TValue">属性值的强类型。</typeparam>
/// <param name="property">强类型样式属性描述符。</param>
/// <param name="value">要写入的强类型属性值。</param>
public sealed class Setter<TValue>(StyledProperty<TValue> property, TValue value)
    : Setter(property, value)
{
    /// <summary>
    /// 获取强类型样式属性描述符。
    /// </summary>
    public new StyledProperty<TValue> Property { get; } = property;

    /// <summary>
    /// 获取要写入目标属性的强类型值。
    /// </summary>
    public new TValue Value { get; } = value;

    /// <inheritdoc />
    public override void Apply(ShimakazeObject target, BindingPriority priority)
        => target.SetValue(Property, Value, priority);
}