namespace Shimakaze.Foundation;

/// <summary>
/// 指定属性值的优先级（数值越小优先级越高），用于在动画、本地赋值、绑定、样式与继承之间裁决生效值。
/// </summary>
public enum BindingPriority : byte
{
    /// <summary>
    /// 动画层优先级（最高）。
    /// </summary>
    Animation = 0,

    /// <summary>
    /// 本地显式赋值或本地数据绑定优先级。
    /// </summary>
    LocalValue = 1,

    /// <summary>
    /// 样式触发器优先级。
    /// </summary>
    StyleTrigger = 2,

    /// <summary>
    /// 样式表优先级。
    /// </summary>
    Style = 3,

    /// <summary>
    /// 控件模板默认值优先级。
    /// </summary>
    Template = 4,

    /// <summary>
    /// 未设置值（占位）。
    /// </summary>
    Unset = byte.MaxValue,
}

/// <summary>
/// 表示属性未设置有效值时的哨兵对象。
/// </summary>
public sealed class UnsetValueType
{
    private UnsetValueType()
    {
    }

    /// <summary>
    /// 获取全局唯一的未设置值哨兵实例。
    /// </summary>
    public static UnsetValueType Instance { get; } = new();

    /// <inheritdoc />
    public override string ToString() => "(unset)";
}

/// <summary>
/// 提供属性系统使用的特殊哨兵常量。
/// </summary>
public static class FoundationPropertyValue
{
    /// <summary>
    /// 表示属性在当前优先级上未设置值。
    /// </summary>
    public static readonly object UnsetValue = UnsetValueType.Instance;
}