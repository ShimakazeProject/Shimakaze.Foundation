using System;
using System.Collections;
using System.Collections.Generic;

namespace Shimakaze.Foundation.Styling;

/// <summary>
/// 为 <see cref="ResourceDictionary.ResourceChanged"/> 事件提供资源变更数据。
/// </summary>
/// <param name="key">发生变更的资源键；为 <see langword="null"/> 表示字典被清空或合并字典结构发生批量变化。</param>
/// <param name="oldValue">变更前的资源值。</param>
/// <param name="newValue">变更后的资源值。</param>
public sealed class ResourceChangedEventArgs(
    object? key,
    object? oldValue,
    object? newValue) : EventArgs
{
    /// <summary>
    /// 获取发生变更的资源键；批量变更时为 <see langword="null"/>。
    /// </summary>
    public object? Key { get; } = key;

    /// <summary>
    /// 获取变更前的资源值。
    /// </summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>
    /// 获取变更后的资源值。
    /// </summary>
    public object? NewValue { get; } = newValue;
}

/// <summary>
/// 表示按键索引的资源字典，支持通过 <see cref="MergedDictionaries"/> 层级合并并在资源变更时发出通知。
/// </summary>
public sealed class ResourceDictionary : IDictionary<object, object?>
{
    private readonly Dictionary<object, object?> _resources = [];
    private readonly MergedDictionaryCollection _mergedDictionaries;

    /// <summary>
    /// 初始化 <see cref="ResourceDictionary"/> 类的新实例。
    /// </summary>
    public ResourceDictionary() => _mergedDictionaries = new(this);

    /// <summary>
    /// 当本字典或任意已合并子字典中的资源发生增删改时发生。
    /// </summary>
    public event EventHandler<ResourceChangedEventArgs>? ResourceChanged;

    /// <summary>
    /// 获取合并子字典集合；查找资源时本地条目优先级最高，其次按后加入者优先的顺序检索合并字典。
    /// </summary>
    public IList<ResourceDictionary> MergedDictionaries => _mergedDictionaries;

    /// <summary>
    /// 获取当前字典本地存储的资源数量（不包含合并字典中的条目）。
    /// </summary>
    public int Count => _resources.Count;

    /// <summary>
    /// 获取当前字典本地存储的所有资源键。
    /// </summary>
    public ICollection<object> Keys => _resources.Keys;

    /// <summary>
    /// 获取当前字典本地存储的所有资源值。
    /// </summary>
    public ICollection<object?> Values => _resources.Values;

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <summary>
    /// 获取或设置指定键对应的资源值；读取时会自动回退到 <see cref="MergedDictionaries"/>。
    /// </summary>
    public object? this[object key]
    {
        get => TryGetResource(key, out object? value)
            ? value
            : throw new KeyNotFoundException($"资源字典中未找到键“{key}”。");
        set
        {
            bool hadOld = _resources.TryGetValue(key, out object? oldValue);
            if (hadOld && Equals(oldValue, value))
                return;

            _resources[key] = value;
            RaiseResourceChanged(key, hadOld ? oldValue : null, value);
        }
    }

    /// <summary>
    /// 向当前字典添加新的资源键值对。
    /// </summary>
    public void Add(object key, object? value)
    {
        _resources.Add(key, value);
        RaiseResourceChanged(key, null, value);
    }

    /// <summary>
    /// 从当前字典本地条目中移除指定键对应的资源。
    /// </summary>
    public bool Remove(object key)
    {
        if (!_resources.Remove(key, out object? oldValue))
            return false;

        TryGetResource(key, out object? fallbackValue);
        RaiseResourceChanged(key, oldValue, fallbackValue);
        return true;
    }

    /// <summary>
    /// 清空当前字典的本地资源条目。
    /// </summary>
    public void Clear()
    {
        if (_resources.Count is 0)
            return;

        _resources.Clear();
        RaiseResourceChanged(null, null, null);
    }

    /// <summary>
    /// 检查当前字典或合并子字典中是否包含指定资源键。
    /// </summary>
    public bool ContainsKey(object key) => TryGetResource(key, out _);

    /// <inheritdoc />
    public bool TryGetValue(object key, out object? value) => TryGetResource(key, out value);

    /// <inheritdoc />
    public void Add(KeyValuePair<object, object?> item) => Add(item.Key, item.Value);

    /// <inheritdoc />
    public bool Contains(KeyValuePair<object, object?> item)
        => TryGetResource(item.Key, out object? value)
            && Equals(value, item.Value);

    /// <inheritdoc />
    public void CopyTo(KeyValuePair<object, object?>[] array, int arrayIndex)
        => ((ICollection<KeyValuePair<object, object?>>)_resources).CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public bool Remove(KeyValuePair<object, object?> item)
    {
        if (!_resources.TryGetValue(item.Key, out object? existing)
            || !Equals(existing, item.Value))
        {
            return false;
        }

        return Remove(item.Key);
    }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<object, object?>> GetEnumerator() => _resources.GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// 尝试按指定键查找资源（先查本地，再逆序查 <see cref="MergedDictionaries"/>）。
    /// </summary>
    public bool TryGetResource(object key, out object? value)
    {
        if (_resources.TryGetValue(key, out value))
            return true;

        if (_mergedDictionaries.Count is 0)
        {
            value = null;
            return false;
        }

        HashSet<ResourceDictionary> visited = [this];
        return TryGetFromMerged(key, visited, out value);
    }

    /// <summary>
    /// 尝试按指定键查找并转换为强类型资源值。
    /// </summary>
    public bool TryGetResource<TValue>(object key, out TValue value)
    {
        if (TryGetResource(key, out object? raw)
            && raw is TValue typed)
        {
            value = typed;
            return true;
        }

        value = default!;
        return false;
    }

    /// <summary>
    /// 按指定键获取强类型资源值；不存在或类型不匹配时抛出 <see cref="KeyNotFoundException"/>。
    /// </summary>
    public TValue GetResource<TValue>(object key)
        => TryGetResource<TValue>(key, out var value)
            ? value
            : throw new KeyNotFoundException($"资源字典中未找到类型为 {typeof(TValue).Name} 的键“{key}”。");

    private bool TryGetFromMerged(
        object key,
        HashSet<ResourceDictionary> visited,
        out object? value)
    {
        for (int i = _mergedDictionaries.Count - 1; i >= 0; i--)
        {
            var merged = _mergedDictionaries[i];
            if (!visited.Add(merged))
                continue;

            if (merged._resources.TryGetValue(key, out value))
                return true;

            if (merged._mergedDictionaries.Count > 0
                && merged.TryGetFromMerged(key, visited, out value))
            {
                return true;
            }
        }

        value = null;
        return false;
    }

    private void OnMergedResourceChanged(object? sender, ResourceChangedEventArgs e)
    {
        // 如果本字典已覆盖该键，则合并字典中的变更不会影响当前字典的有效值
        if (e.Key is not null
            && _resources.ContainsKey(e.Key))
        {
            return;
        }

        RaiseResourceChanged(e.Key, e.OldValue, e.NewValue);
    }

    private void RaiseResourceChanged(object? key, object? oldValue, object? newValue)
        => ResourceChanged?.Invoke(this, new(key, oldValue, newValue));

    private sealed class MergedDictionaryCollection(ResourceDictionary owner)
        : IList<ResourceDictionary>, IReadOnlyList<ResourceDictionary>
    {
        private readonly List<ResourceDictionary> _items = [];

        public ResourceDictionary this[int index]
        {
            get => _items[index];
            set
            {
                ValidateNotSelf(value);
                var old = _items[index];
                if (ReferenceEquals(old, value))
                    return;

                old.ResourceChanged -= owner.OnMergedResourceChanged;
                _items[index] = value;
                value.ResourceChanged += owner.OnMergedResourceChanged;
                owner.RaiseResourceChanged(null, null, null);
            }
        }

        public int Count => _items.Count;

        public bool IsReadOnly => false;

        public void Add(ResourceDictionary item)
        {
            ValidateNotSelf(item);
            _items.Add(item);
            item.ResourceChanged += owner.OnMergedResourceChanged;
            owner.RaiseResourceChanged(null, null, null);
        }

        public void Clear()
        {
            if (_items.Count is 0)
                return;

            foreach (var item in _items)
                item.ResourceChanged -= owner.OnMergedResourceChanged;

            _items.Clear();
            owner.RaiseResourceChanged(null, null, null);
        }

        public bool Contains(ResourceDictionary item) => _items.Contains(item);

        public void CopyTo(ResourceDictionary[] array, int arrayIndex)
            => _items.CopyTo(array, arrayIndex);

        public IEnumerator<ResourceDictionary> GetEnumerator() => _items.GetEnumerator();

        public int IndexOf(ResourceDictionary item) => _items.IndexOf(item);

        public void Insert(int index, ResourceDictionary item)
        {
            ValidateNotSelf(item);
            _items.Insert(index, item);
            item.ResourceChanged += owner.OnMergedResourceChanged;
            owner.RaiseResourceChanged(null, null, null);
        }

        public bool Remove(ResourceDictionary item)
        {
            if (!_items.Remove(item))
                return false;

            item.ResourceChanged -= owner.OnMergedResourceChanged;
            owner.RaiseResourceChanged(null, null, null);
            return true;
        }

        public void RemoveAt(int index)
        {
            var item = _items[index];
            _items.RemoveAt(index);
            item.ResourceChanged -= owner.OnMergedResourceChanged;
            owner.RaiseResourceChanged(null, null, null);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void ValidateNotSelf(ResourceDictionary candidate)
        {
            if (ReferenceEquals(candidate, owner))
                throw new InvalidOperationException("不能将资源字典自身添加到其 MergedDictionaries 中。");
        }
    }
}