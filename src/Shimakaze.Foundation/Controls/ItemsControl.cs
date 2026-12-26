using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;

using Shimakaze.Foundation.Data;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于根据数据集合动态生成并管理子项容器的列表控件基类。
/// </summary>
public class ItemsControl : UIElement
{
    /// <summary>
    /// 标识 <see cref="ItemsSource"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        FoundationProperty.Register<ItemsControl, IEnumerable?>(
            nameof(ItemsSource),
            null,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="ItemTemplate"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        FoundationProperty.Register<ItemsControl, IDataTemplate?>(
            nameof(ItemTemplate),
            null,
            PropertyMetadataOptions.AffectsMeasure);

    private readonly List<object?> _items = [];
    private readonly List<UIElement> _logicalContainers = [];
    private INotifyCollectionChanged? _collectionChanged;

    /// <summary>
    /// 初始化 <see cref="ItemsControl"/> 类的新实例。
    /// </summary>
    public ItemsControl()
    {
        ItemsPanel = ItemsPanelFactory();
        AddVisualChild(ItemsPanel);
    }

    /// <summary>
    /// 获取或设置用于生成子项容器的数据集合；若实现 <see cref="INotifyCollectionChanged"/> 则自动响应增量变更。
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// 获取或设置用于将每个数据项构建为可视化元素的数据模板。
    /// </summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// 获取或设置用于承载生成子项容器的布局面板工厂，默认创建垂直方向且间距为 4 的 <see cref="StackPanel"/>。
    /// </summary>
    public Func<Panel> ItemsPanelFactory
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            ReplaceItemsPanel(field());
        }
    } = CreateDefaultItemsPanel;

    /// <summary>
    /// 获取当前已物化的数据项数量。
    /// </summary>
    public int ItemCount => _items.Count;

    /// <summary>
    /// 获取当前承载子项容器的布局面板实例。
    /// </summary>
    protected Panel ItemsPanel { get; private set; }

    /// <summary>
    /// 获取当前已物化的数据项只读列表。
    /// </summary>
    protected IReadOnlyList<object?> Items => _items;

    /// <summary>
    /// 获取当前布局面板中的子项容器集合。
    /// </summary>
    protected UIElementCollection Containers => ItemsPanel.Children;

    /// <summary>
    /// 获取与 <see cref="Items"/> 一一对应的逻辑子项容器只读列表（不包含正在执行退场动效的容器）。
    /// </summary>
    protected IReadOnlyList<UIElement> LogicalContainers => _logicalContainers;

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ItemsSourceProperty))
        {
            DetachCollectionChanged();
            if (change.NewValue is INotifyCollectionChanged notifier)
            {
                _collectionChanged = notifier;
                _collectionChanged.CollectionChanged += OnItemsSourceCollectionChanged;
            }

            ResetItems();
        }
        else if (ReferenceEquals(change.Property, ItemTemplateProperty))
        {
            ResetItems();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (!ItemsPanel.IsVisible)
            return Size.Empty;

        ItemsPanel.Measure(availableSize);
        return ItemsPanel.DesiredSize;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (ItemsPanel.IsVisible)
            ItemsPanel.Arrange(new(finalSize));

        return finalSize;
    }

    /// <summary>
    /// 根据当前 <see cref="ItemTemplate"/> 或默认文本呈现方式为指定数据项构建内容元素。
    /// </summary>
    protected UIElement BuildItemContent(object? item)
    {
        if (ItemTemplate is { } template
            && template.Match(item)
            && template.Build(item) is { } built)
        {
            return built;
        }

        if (item is UIElement element)
            return element;

        return new TextBlock()
        {
            Text = item?.ToString() ?? string.Empty,
        };
    }

    /// <summary>
    /// 为指定索引处的数据项创建并准备容器元素，并将容器的 <see cref="Visual.DataContext"/> 绑定为该数据项。
    /// </summary>
    protected virtual UIElement PrepareContainerForItem(object? item, int index)
    {
        var container = BuildItemContent(item);
        container.DataContext = item;
        return container;
    }

    /// <summary>
    /// 在容器从列表移除或替换时清理其与数据项的关联状态。
    /// </summary>
    protected virtual void ClearContainerForItem(UIElement container, object? item)
        => container.ClearValue(DataContextProperty);

    /// <summary>
    /// 当通过增量变更（<see cref="NotifyCollectionChangedAction.Add"/>）向布局面板插入新容器后调用。
    /// </summary>
    protected virtual void OnContainerAdded(UIElement container, object? item, int index)
    {
    }

    /// <summary>
    /// 尝试为即将移除的容器启动异步退场流程（如退场动效）；返回 <see langword="true"/> 表示派生类接管该容器的延迟移除，并负责在完成后调用 <see cref="CompleteRemoveContainer"/>。
    /// </summary>
    protected virtual bool TryBeginRemoveContainer(UIElement container, object? item) => false;

    /// <summary>
    /// 将已完成退场流程的容器从布局面板移除并执行清理。
    /// </summary>
    protected void CompleteRemoveContainer(UIElement container, object? item)
    {
        ItemsPanel.Children.Remove(container);
        ClearContainerForItem(container, item);
    }

    /// <summary>
    /// 返回指定容器在 <see cref="LogicalContainers"/> 中的从零开始索引；未找到时返回 -1。
    /// </summary>
    protected int IndexOfLogicalContainer(UIElement container) => _logicalContainers.IndexOf(container);

    /// <summary>
    /// 在通过 <see cref="NotifyCollectionChangedAction.Move"/> 重排子项容器前调用，供派生类捕获容器移动前的布局位置以驱动重排动画。
    /// </summary>
    protected virtual void OnContainersMoving()
    {
    }

    /// <summary>
    /// 在清空全部子项容器前调用，供派生类停止并清理进行中的容器过渡动效。
    /// </summary>
    protected virtual void OnClearingContainers()
    {
    }

    /// <summary>
    /// 当数据源发生增量变更并同步到容器集合后调用，供派生类维护选区等状态。
    /// </summary>
    protected virtual void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
    }

    /// <summary>
    /// 当所有子项容器被整体重建后调用，供派生类重新同步状态。
    /// </summary>
    protected virtual void OnItemsReset()
    {
    }

    private static Panel CreateDefaultItemsPanel()
        => new StackPanel()
        {
            Orientation = Orientation.Vertical,
            Spacing = 4,
        };

    private void ReplaceItemsPanel(Panel newPanel)
    {
        List<UIElement> existing = [.. ItemsPanel.Children];
        ItemsPanel.Children.Clear();
        RemoveVisualChild(ItemsPanel);

        ItemsPanel = newPanel;
        AddVisualChild(ItemsPanel);

        foreach (var child in existing)
            ItemsPanel.Children.Add(child);
    }

    private void DetachCollectionChanged()
    {
        if (_collectionChanged is null)
            return;

        _collectionChanged.CollectionChanged -= OnItemsSourceCollectionChanged;
        _collectionChanged = null;
    }

    private void ResetItems()
    {
        ClearAllContainers();

        if (ItemsSource is { } source)
        {
            int index = 0;
            foreach (object? item in source)
            {
                _items.Add(item);
                var container = PrepareContainerForItem(item, index);
                _logicalContainers.Add(container);
                ItemsPanel.Children.Add(container);
                index++;
            }
        }

        OnItemsReset();
    }

    private void ClearAllContainers()
    {
        OnClearingContainers();

        List<UIElement> oldContainers = [.. _logicalContainers];
        List<object?> oldItems = [.. _items];

        _logicalContainers.Clear();
        _items.Clear();
        ItemsPanel.Children.Clear();

        for (int i = 0; i < oldContainers.Count; i++)
        {
            object? oldItem = i < oldItems.Count ? oldItems[i] : null;
            ClearContainerForItem(oldContainers[i], oldItem);
        }
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                HandleItemsAdded(e);
                OnItemsChanged(e);
                break;

            case NotifyCollectionChangedAction.Remove:
                HandleItemsRemoved(e);
                OnItemsChanged(e);
                break;

            case NotifyCollectionChangedAction.Replace:
                if (TryHandleItemsReplaced(e))
                    OnItemsChanged(e);
                else
                    ResetItems();
                break;

            case NotifyCollectionChangedAction.Move:
                if (TryHandleItemsMoved(e))
                    OnItemsChanged(e);
                else
                    ResetItems();
                break;

            default:
                if (IsItemsSourceEmpty() && _logicalContainers.Count > 0)
                {
                    while (_logicalContainers.Count > 0)
                        RemoveItemAt(0);

                    OnItemsReset();
                }
                else
                {
                    ResetItems();
                }

                break;
        }
    }

    private bool IsItemsSourceEmpty()
    {
        if (ItemsSource is null)
            return true;

        if (ItemsSource is ICollection collection)
            return collection.Count is 0;

        var enumerator = ItemsSource.GetEnumerator();
        try
        {
            return !enumerator.MoveNext();
        }
        finally
        {
            if (enumerator is IDisposable disposable)
                disposable.Dispose();
        }
    }

    private void HandleItemsAdded(NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is null || e.NewItems.Count is 0)
            return;

        int insertIndex = e.NewStartingIndex >= 0
            ? Math.Min(e.NewStartingIndex, _items.Count)
            : _items.Count;

        foreach (object? item in e.NewItems)
        {
            int panelInsertIndex = GetPanelInsertIndex(insertIndex);
            _items.Insert(insertIndex, item);
            var container = PrepareContainerForItem(item, insertIndex);
            _logicalContainers.Insert(insertIndex, container);
            ItemsPanel.Children.Insert(panelInsertIndex, container);
            OnContainerAdded(container, item, insertIndex);
            insertIndex++;
        }
    }

    private void HandleItemsRemoved(NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is null || e.OldItems.Count is 0)
            return;

        if (e.OldStartingIndex >= 0 && e.OldStartingIndex < _items.Count)
        {
            int removeCount = Math.Min(e.OldItems.Count, _items.Count - e.OldStartingIndex);
            for (int i = 0; i < removeCount; i++)
                RemoveItemAt(e.OldStartingIndex);

            return;
        }

        foreach (object? oldItem in e.OldItems)
        {
            int index = _items.IndexOf(oldItem);
            if (index >= 0)
                RemoveItemAt(index);
        }
    }

    private bool TryHandleItemsReplaced(NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is null || e.NewStartingIndex < 0)
            return false;

        int oldCount = e.OldItems?.Count ?? e.NewItems.Count;
        if (oldCount != e.NewItems.Count
            || e.NewStartingIndex + oldCount > _items.Count)
        {
            return false;
        }

        for (int i = 0; i < e.NewItems.Count; i++)
        {
            int index = e.NewStartingIndex + i;
            object? oldItem = _items[index];
            object? newItem = e.NewItems[i];
            var oldContainer = _logicalContainers[index];
            var newContainer = PrepareContainerForItem(newItem, index);
            int panelIndex = ItemsPanel.Children.IndexOf(oldContainer);

            _items[index] = newItem;
            _logicalContainers[index] = newContainer;
            if (panelIndex >= 0)
                ItemsPanel.Children[panelIndex] = newContainer;
            else
                ItemsPanel.Children.Add(newContainer);

            ClearContainerForItem(oldContainer, oldItem);
        }

        return true;
    }

    private bool TryHandleItemsMoved(NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is null
            || e.OldItems.Count is 0
            || e.OldStartingIndex < 0
            || e.NewStartingIndex < 0
            || e.OldStartingIndex + e.OldItems.Count > _items.Count)
        {
            return false;
        }

        OnContainersMoving();

        int count = e.OldItems.Count;
        List<object?> movedItems = [];
        List<UIElement> movedContainers = [];

        for (int i = 0; i < count; i++)
        {
            var movedContainer = _logicalContainers[e.OldStartingIndex];
            movedItems.Add(_items[e.OldStartingIndex]);
            movedContainers.Add(movedContainer);
            _items.RemoveAt(e.OldStartingIndex);
            _logicalContainers.RemoveAt(e.OldStartingIndex);
            ItemsPanel.Children.Remove(movedContainer);
        }

        int targetIndex = Math.Clamp(e.NewStartingIndex, 0, _items.Count);
        int panelInsertIndex = GetPanelInsertIndex(targetIndex);
        for (int i = 0; i < count; i++)
        {
            _items.Insert(targetIndex + i, movedItems[i]);
            _logicalContainers.Insert(targetIndex + i, movedContainers[i]);
            ItemsPanel.Children.Insert(panelInsertIndex + i, movedContainers[i]);
        }

        return true;
    }

    private int GetPanelInsertIndex(int logicalIndex)
    {
        if (logicalIndex < _logicalContainers.Count)
        {
            int panelIndex = ItemsPanel.Children.IndexOf(_logicalContainers[logicalIndex]);
            if (panelIndex >= 0)
                return panelIndex;
        }

        return ItemsPanel.Children.Count;
    }

    private void RemoveItemAt(int index)
    {
        object? oldItem = _items[index];
        var container = _logicalContainers[index];
        _items.RemoveAt(index);
        _logicalContainers.RemoveAt(index);

        if (TryBeginRemoveContainer(container, oldItem))
            return;

        CompleteRemoveContainer(container, oldItem);
    }
}