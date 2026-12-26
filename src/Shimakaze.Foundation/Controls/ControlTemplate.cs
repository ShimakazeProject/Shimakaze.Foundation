using System;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示零反射、强类型的控件视觉树模板，通过工厂委托为 <see cref="TemplatedControl"/> 构建内部视觉子树。
/// </summary>
/// <param name="factory">根据所属模板化控件实例构建根视觉元素的工厂委托。</param>
/// <param name="targetType">可选的目标控件类型元数据。</param>
public sealed class ControlTemplate(
    Func<TemplatedControl, UIElement> factory,
    Type? targetType = null)
{
    /// <summary>
    /// 获取可选的目标控件类型元数据。
    /// </summary>
    public Type? TargetType { get; } = targetType;

    /// <summary>
    /// 为指定类型的 <see cref="TemplatedControl"/> 创建强类型控件模板，全程零反射且兼容 NativeAOT。
    /// </summary>
    public static ControlTemplate Create<TControl>(Func<TControl, UIElement> factory)
        where TControl : TemplatedControl
        => new(
            control => control is TControl typed
                ? factory(typed)
                : throw new InvalidOperationException(
                    $"控件模板目标类型为 {typeof(TControl).Name}，但实际控件类型为 {control.GetType().Name}。"),
            typeof(TControl));

    /// <summary>
    /// 为指定的模板化控件构建视觉树根元素。
    /// </summary>
    public UIElement Build(TemplatedControl parent) => factory(parent);
}