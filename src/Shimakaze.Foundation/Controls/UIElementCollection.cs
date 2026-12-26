using System;
using System.Collections;
using System.Collections.Generic;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示由布局容器管理的子元素集合，在增删元素时自动同步视觉树父子关系与布局失效通知。
/// </summary>
public sealed class UIElementCollection : IList<UIElement>, IReadOnlyList<UIElement>
{
    private readonly List<UIElement> _items = [];
    private readonly Action<UIElement> _onAdded;
    private readonly Action<UIElement> _onRemoved;
    private readonly Action _onCleared;

    internal UIElementCollection(
        Action<UIElement> onAdded,
        Action<UIElement> onRemoved,
        Action onCleared)
    {
        _onAdded = onAdded;
        _onRemoved = onRemoved;
        _onCleared = onCleared;
    }

    /// <inheritdoc />
    public UIElement this[int index]
    {
        get => _items[index];
        set
        {
            var old = _items[index];
            if (ReferenceEquals(old, value))
                return;

            _items[index] = value;
            _onRemoved(old);
            _onAdded(value);
        }
    }

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <inheritdoc />
    public void Add(UIElement item)
    {
        _items.Add(item);
        _onAdded(item);
    }

    /// <inheritdoc />
    public void Clear()
    {
        if (_items.Count is 0)
            return;

        _items.Clear();
        _onCleared();
    }

    /// <inheritdoc />
    public bool Contains(UIElement item) => _items.Contains(item);

    /// <inheritdoc />
    public void CopyTo(UIElement[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public IEnumerator<UIElement> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc />
    public int IndexOf(UIElement item) => _items.IndexOf(item);

    /// <inheritdoc />
    public void Insert(int index, UIElement item)
    {
        _items.Insert(index, item);
        _onAdded(item);
    }

    /// <inheritdoc />
    public bool Remove(UIElement item)
    {
        if (!_items.Remove(item))
            return false;

        _onRemoved(item);
        return true;
    }

    /// <inheritdoc />
    public void RemoveAt(int index)
    {
        var item = _items[index];
        _items.RemoveAt(index);
        _onRemoved(item);
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}