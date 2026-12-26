using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Data;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示支持依赖属性存储、优先级裁决、父子属性继承与数据绑定的对象基类。
/// </summary>
public abstract class ShimakazeObject
{
    private readonly Dictionary<int, PropertySlot> _slots = [];
    private readonly List<ShimakazeObject> _inheritanceChildren = [];

    /// <summary>
    /// 当任意已注册属性的生效值发生变化时发生。
    /// </summary>
    public event EventHandler<FoundationPropertyChangedEventArgs>? PropertyChanged;

    /// <summary>
    /// 获取或设置用于属性继承（如 <c>DataContext</c>）的父对象。
    /// </summary>
    protected internal ShimakazeObject? InheritanceParent
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            var oldParent = field;
            oldParent?._inheritanceChildren.Remove(this);

            field = value;
            field?._inheritanceChildren.Add(this);

            NotifyInheritedPropertiesChanged(oldParent, value);
        }
    }

    /// <summary>
    /// 读取指定强类型属性的当前生效值。
    /// </summary>
    public TValue GetValue<TValue>(StyledProperty<TValue> property)
    {
        object? value = GetValue((FoundationProperty)property);
        return value is TValue typed ? typed : property.DefaultValue;
    }

    /// <summary>
    /// 读取指定属性的当前生效装箱值。
    /// </summary>
    public object? GetValue(FoundationProperty property)
    {
        if (_slots.TryGetValue(property.Id, out var slot)
            && slot.TryGetEffectiveValue(out object? value, out _))
        {
            return value;
        }

        if (property.Inherits && InheritanceParent is not null)
            return InheritanceParent.GetValue(property);

        return property.DefaultValueBoxed;
    }

    /// <summary>
    /// 在指定优先级上设置强类型属性的值（默认为 <see cref="BindingPriority.LocalValue"/>）。
    /// </summary>
    public void SetValue<TValue>(
        StyledProperty<TValue> property,
        TValue value,
        BindingPriority priority = BindingPriority.LocalValue)
    {
        var coerced = property.CoerceValue(this, value);
        SetValueInternal(property, coerced, priority, clearExistingBinding: priority is BindingPriority.LocalValue);
    }

    /// <summary>
    /// 在指定优先级上设置属性装箱值。
    /// </summary>
    public void SetValue(
        FoundationProperty property,
        object? value,
        BindingPriority priority = BindingPriority.LocalValue)
    {
        object? coerced = ReferenceEquals(value, FoundationPropertyValue.UnsetValue)
            ? value
            : property.CoerceValueBoxed(this, value);
        SetValueInternal(property, coerced, priority, clearExistingBinding: priority is BindingPriority.LocalValue);
    }

    /// <summary>
    /// 清除指定属性在本地优先级上的值与绑定，使其回落到样式、继承值或默认值。
    /// </summary>
    public void ClearValue(FoundationProperty property, BindingPriority priority = BindingPriority.LocalValue)
        => SetValueInternal(property, FoundationPropertyValue.UnsetValue, priority, clearExistingBinding: true);

    /// <summary>
    /// 将一个数据绑定表达式附加到当前对象的指定属性上。
    /// </summary>
    /// <returns>用于手动解除该绑定的 <see cref="IDisposable"/> 句柄。</returns>
    public IDisposable Bind(
        FoundationProperty property,
        IBinding binding,
        BindingPriority priority = BindingPriority.LocalValue)
    {
        var slot = GetOrCreateSlot(property);
        slot.DetachBinding(priority);

        var subscription = binding.Initiate(this, property, priority);
        slot.SetBinding(priority, subscription);
        return new BindingHandle(this, property, priority, subscription);
    }

    /// <summary>
    /// 由绑定引擎内部调用：写入绑定求值结果而不销毁当前活跃绑定句柄。
    /// </summary>
    internal void SetBindingValue(FoundationProperty property, object? value, BindingPriority priority)
    {
        object? coerced = ReferenceEquals(value, FoundationPropertyValue.UnsetValue)
            ? value
            : property.CoerceValueBoxed(this, value);
        SetValueInternal(property, coerced, priority, clearExistingBinding: false);
    }

    /// <summary>
    /// 在属性生效值发生变化时调用，派生类可重写以响应特定属性变更。
    /// </summary>
    protected virtual void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
    }

    private void SetValueInternal(
        FoundationProperty property,
        object? value,
        BindingPriority priority,
        bool clearExistingBinding)
    {
        object? oldValue = GetValue(property);
        var slot = GetOrCreateSlot(property);

        if (clearExistingBinding)
            slot.DetachBinding(priority);

        if (ReferenceEquals(value, FoundationPropertyValue.UnsetValue))
            slot.ClearValue(priority);
        else
            slot.SetValue(priority, value);

        if (slot.IsEmpty)
            _slots.Remove(property.Id);

        object? newValue = GetValue(property);
        if (property.ValuesEqual(oldValue, newValue))
            return;

        RaisePropertyChanged(property, oldValue, newValue, priority);
    }

    private void RaisePropertyChanged(
        FoundationProperty property,
        object? oldValue,
        object? newValue,
        BindingPriority priority)
    {
        FoundationPropertyChangedEventArgs args = new(property, oldValue, newValue, priority);
        // 先通知 PropertyChanged（确保 TwoWay / OneWayToSource 绑定已将新值回写到源对象），
        // 再调用 OnPropertyChanged 触发控件级业务事件（如 Toggled、Checked、ValueChanged 等）。
        PropertyChanged?.Invoke(this, args);
        OnPropertyChanged(args);

        if (property.Inherits && _inheritanceChildren.Count > 0)
        {
            foreach (var child in _inheritanceChildren)
                child.OnInheritedPropertyChanged(property, oldValue, newValue);
        }
    }

    private void OnInheritedPropertyChanged(
        FoundationProperty property,
        object? parentOldValue,
        object? parentNewValue)
    {
        // 如果当前节点在该属性上有自己的本地/样式值，则屏蔽父节点继承变化
        if (_slots.TryGetValue(property.Id, out var slot)
            && slot.TryGetEffectiveValue(out _, out _))
        {
            return;
        }

        if (property.ValuesEqual(parentOldValue, parentNewValue))
            return;

        RaisePropertyChanged(property, parentOldValue, parentNewValue, BindingPriority.Unset);
    }

    private void NotifyInheritedPropertiesChanged(ShimakazeObject? oldParent, ShimakazeObject? newParent)
    {
        HashSet<FoundationProperty> candidateProperties = [];
        CollectInheritedProperties(oldParent, candidateProperties);
        CollectInheritedProperties(newParent, candidateProperties);

        foreach (var property in candidateProperties)
        {
            if (_slots.TryGetValue(property.Id, out var slot)
                && slot.TryGetEffectiveValue(out _, out _))
            {
                continue;
            }

            object? oldValue = oldParent is not null ? oldParent.GetValue(property) : property.DefaultValueBoxed;
            object? newValue = newParent is not null ? newParent.GetValue(property) : property.DefaultValueBoxed;
            if (property.ValuesEqual(oldValue, newValue))
                continue;

            RaisePropertyChanged(property, oldValue, newValue, BindingPriority.Unset);
        }
    }

    private static void CollectInheritedProperties(
        ShimakazeObject? start,
        HashSet<FoundationProperty> target)
    {
        for (var current = start; current is not null; current = current.InheritanceParent)
        {
            foreach (var slot in current._slots.Values)
            {
                if (slot.Property.Inherits)
                    target.Add(slot.Property);
            }
        }
    }

    private PropertySlot GetOrCreateSlot(FoundationProperty property)
    {
        if (!_slots.TryGetValue(property.Id, out var slot))
        {
            slot = new(property);
            _slots[property.Id] = slot;
        }

        return slot;
    }

    private void DetachBindingHandle(FoundationProperty property, BindingPriority priority, IDisposable subscription)
    {
        if (!_slots.TryGetValue(property.Id, out var slot))
            return;

        if (!slot.TryRemoveBinding(priority, subscription))
            return;

        SetValueInternal(property, FoundationPropertyValue.UnsetValue, priority, clearExistingBinding: false);
    }

    private sealed class PropertySlot(FoundationProperty property)
    {
        private readonly Dictionary<BindingPriority, object?> _values = [];
        private readonly Dictionary<BindingPriority, IDisposable> _bindings = [];

        public FoundationProperty Property { get; } = property;

        public bool IsEmpty => _values.Count is 0 && _bindings.Count is 0;

        public void SetValue(BindingPriority priority, object? value) => _values[priority] = value;

        public void ClearValue(BindingPriority priority) => _values.Remove(priority);

        public void SetBinding(BindingPriority priority, IDisposable subscription) => _bindings[priority] = subscription;

        public void DetachBinding(BindingPriority priority)
        {
            if (_bindings.Remove(priority, out var existing))
                existing.Dispose();
        }

        public bool TryRemoveBinding(BindingPriority priority, IDisposable subscription)
        {
            if (_bindings.TryGetValue(priority, out var existing) && ReferenceEquals(existing, subscription))
            {
                _bindings.Remove(priority);
                existing.Dispose();
                return true;
            }

            return false;
        }

        public bool TryGetEffectiveValue(out object? value, out BindingPriority priority)
        {
            var bestPriority = BindingPriority.Unset;
            object? bestValue = null;

            foreach (var pair in _values)
            {
                if (pair.Key < bestPriority)
                {
                    bestPriority = pair.Key;
                    bestValue = pair.Value;
                }
            }

            if (bestPriority is not BindingPriority.Unset)
            {
                value = bestValue;
                priority = bestPriority;
                return true;
            }

            value = null;
            priority = BindingPriority.Unset;
            return false;
        }
    }

    private sealed class BindingHandle(
        ShimakazeObject owner,
        FoundationProperty property,
        BindingPriority priority,
        IDisposable subscription) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            owner.DetachBindingHandle(property, priority, subscription);
        }
    }
}