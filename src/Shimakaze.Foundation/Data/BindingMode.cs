namespace Shimakaze.Foundation.Data;

/// <summary>
/// 指定数据绑定在源对象与目标属性之间的数据流方向。
/// </summary>
public enum BindingMode : byte
{
    /// <summary>
    /// 仅在绑定建立（或 <c>DataContext</c> 切换）时从源读取一次，不持续监听源变更。
    /// </summary>
    OneTime,

    /// <summary>
    /// 单向绑定：源变更自动更新目标属性。
    /// </summary>
    OneWay,

    /// <summary>
    /// 双向绑定：源与目标任意一方变更都会同步到另一方。
    /// </summary>
    TwoWay,

    /// <summary>
    /// 反向单向绑定：仅在目标属性变更时回写到源对象。
    /// </summary>
    OneWayToSource,
}