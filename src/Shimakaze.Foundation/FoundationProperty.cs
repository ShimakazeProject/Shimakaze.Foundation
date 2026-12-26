using System;
using System.Threading;

namespace Shimakaze.Foundation;

/// <summary>
/// 指定属性变更时对布局与渲染管线产生的副作用标记。
/// </summary>
[Flags]
public enum PropertyMetadataOptions : byte
{
    /// <summary>
    /// 无额外布局或渲染副作用。
    /// </summary>
    None = 0,

    /// <summary>
    /// 属性值会沿视觉/逻辑树自动向下继承。
    /// </summary>
    Inherits = 1 << 0,

    /// <summary>
    /// 属性变更时会触发 <see cref="Visual.InvalidateMeasure"/>。
    /// </summary>
    AffectsMeasure = 1 << 1,

    /// <summary>
    /// 属性变更时会触发 <see cref="Visual.InvalidateArrange"/>。
    /// </summary>
    AffectsArrange = 1 << 2,

    /// <summary>
    /// 属性变更时会触发 <see cref="Visual.InvalidateVisual"/>。
    /// </summary>
    AffectsRender = 1 << 3,
}

/// <summary>
/// 表示可被属性系统、数据绑定、样式与继承机制统一管理的属性描述符基类。
/// </summary>
/// <remarks>
/// 初始化 <see cref="FoundationProperty"/> 类的新实例。
/// </remarks>
public abstract class FoundationProperty(
    string name,
    Type ownerType,
    Type propertyType,
    PropertyMetadataOptions options)
{
    private static int s_nextId;

    /// <summary>
    /// 获取全局唯一的属性标识符。
    /// </summary>
    public int Id { get; } = Interlocked.Increment(ref s_nextId);

    /// <summary>
    /// 获取属性名称。
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// 获取注册该属性的所有者类型。
    /// </summary>
    public Type OwnerType { get; } = ownerType;

    /// <summary>
    /// 获取属性的值类型。
    /// </summary>
    public Type PropertyType { get; } = propertyType;

    /// <summary>
    /// 获取属性的行为元数据选项。
    /// </summary>
    public PropertyMetadataOptions Options { get; } = options;

    /// <summary>
    /// 获取一个值，指示该属性是否沿父子树向下继承。
    /// </summary>
    public bool Inherits => (Options & PropertyMetadataOptions.Inherits) is not 0;

    /// <summary>
    /// 获取一个值，指示该属性变更是否影响测量。
    /// </summary>
    public bool AffectsMeasure => (Options & PropertyMetadataOptions.AffectsMeasure) is not 0;

    /// <summary>
    /// 获取一个值，指示该属性变更是否影响排列。
    /// </summary>
    public bool AffectsArrange => (Options & PropertyMetadataOptions.AffectsArrange) is not 0;

    /// <summary>
    /// 获取一个值，指示该属性变更是否影响渲染。
    /// </summary>
    public bool AffectsRender => (Options & PropertyMetadataOptions.AffectsRender) is not 0;

    /// <summary>
    /// 注册一个新的 <see cref="StyledProperty{TValue}"/>。
    /// </summary>
    public static StyledProperty<TValue> Register<TOwner, TValue>(
        string name,
        TValue defaultValue = default!,
        PropertyMetadataOptions options = PropertyMetadataOptions.None,
        Func<ShimakazeObject, TValue, TValue>? coerce = null)
        => new(name, typeof(TOwner), defaultValue, options, coerce);

    /// <summary>
    /// 注册一个新的 <see cref="AttachedProperty{TValue}"/>。
    /// </summary>
    public static AttachedProperty<TValue> RegisterAttached<TOwner, TValue>(
        string name,
        TValue defaultValue = default!,
        PropertyMetadataOptions options = PropertyMetadataOptions.None,
        Func<ShimakazeObject, TValue, TValue>? coerce = null)
        => new(name, typeof(TOwner), defaultValue, options, coerce);

    /// <summary>
    /// 获取该属性在未赋值时的默认装箱值。
    /// </summary>
    internal abstract object? DefaultValueBoxed { get; }

    /// <summary>
    /// 对写入值执行约束/修正（Coercion）。
    /// </summary>
    internal virtual object? CoerceValueBoxed(ShimakazeObject owner, object? value) => value;

    /// <summary>
    /// 比较两个装箱值是否语义相等。
    /// </summary>
    internal abstract bool ValuesEqual(object? left, object? right);

    /// <inheritdoc />
    public override string ToString() => $"{OwnerType.Name}.{Name}";
}

/// <summary>
/// 表示支持优先级裁决、继承与数据绑定的强类型样式属性。
/// </summary>
/// <typeparam name="TValue">属性值的强类型。</typeparam>
public class StyledProperty<TValue> : FoundationProperty
{
    private readonly Func<ShimakazeObject, TValue, TValue>? _coerce;

    internal StyledProperty(
        string name,
        Type ownerType,
        TValue defaultValue,
        PropertyMetadataOptions options,
        Func<ShimakazeObject, TValue, TValue>? coerce)
        : base(name, ownerType, typeof(TValue), options)
    {
        DefaultValue = defaultValue;
        _coerce = coerce;
    }

    /// <summary>
    /// 获取该属性的强类型默认值。
    /// </summary>
    public TValue DefaultValue { get; }

    /// <inheritdoc />
    internal override object? DefaultValueBoxed => DefaultValue;

    /// <summary>
    /// 对强类型写入值执行约束/修正。
    /// </summary>
    internal TValue CoerceValue(ShimakazeObject owner, TValue value)
        => _coerce is not null ? _coerce(owner, value) : value;

    /// <inheritdoc />
    internal override object? CoerceValueBoxed(ShimakazeObject owner, object? value)
    {
        if (_coerce is null)
            return value;

        var typed = value is TValue v ? v : DefaultValue;
        return _coerce(owner, typed);
    }

    /// <inheritdoc />
    internal override bool ValuesEqual(object? left, object? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is TValue l && right is TValue r)
            return System.Collections.Generic.EqualityComparer<TValue>.Default.Equals(l, r);

        return Equals(left, right);
    }
}

/// <summary>
/// 表示可附加到任意 <see cref="ShimakazeObject"/> 上的附加属性（例如 <c>Grid.Row</c>）。
/// </summary>
/// <typeparam name="TValue">属性值的强类型。</typeparam>
public sealed class AttachedProperty<TValue> : StyledProperty<TValue>
{
    internal AttachedProperty(
        string name,
        Type ownerType,
        TValue defaultValue,
        PropertyMetadataOptions options,
        Func<ShimakazeObject, TValue, TValue>? coerce)
        : base(name, ownerType, defaultValue, options, coerce)
    {
    }
}

/// <summary>
/// 为 <see cref="ShimakazeObject.PropertyChanged"/> 事件提供属性变更数据。
/// </summary>
/// <param name="property">发生变更的属性描述符。</param>
/// <param name="oldValue">变更前的生效值。</param>
/// <param name="newValue">变更后的生效值。</param>
/// <param name="priority">触发本次变更的优先级来源。</param>
public sealed class FoundationPropertyChangedEventArgs(
    FoundationProperty property,
    object? oldValue,
    object? newValue,
    BindingPriority priority) : EventArgs
{
    /// <summary>
    /// 获取发生变更的属性描述符。
    /// </summary>
    public FoundationProperty Property { get; } = property;

    /// <summary>
    /// 获取变更前的生效值。
    /// </summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>
    /// 获取变更后的生效值。
    /// </summary>
    public object? NewValue { get; } = newValue;

    /// <summary>
    /// 获取触发本次变更的优先级来源。
    /// </summary>
    public BindingPriority Priority { get; } = priority;
}