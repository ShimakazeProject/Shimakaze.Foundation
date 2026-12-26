using System;
using System.Collections.Generic;
using System.Collections.Specialized;

using Shimakaze.Foundation.Animation;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 为 <see cref="ListView.SelectionChanged"/> 事件提供选区变更前后的数据。
/// </summary>
/// <param name="oldIndex">变更前的选中索引；未选中时为 -1。</param>
/// <param name="newIndex">变更后的选中索引；未选中时为 -1。</param>
/// <param name="oldItem">变更前的选中数据项。</param>
/// <param name="newItem">变更后的选中数据项。</param>
public sealed class SelectionChangedEventArgs(
    int oldIndex,
    int newIndex,
    object? oldItem,
    object? newItem) : EventArgs
{
    /// <summary>
    /// 获取变更前的选中索引（未选中时为 -1）。
    /// </summary>
    public int OldIndex { get; } = oldIndex;

    /// <summary>
    /// 获取变更后的选中索引（未选中时为 -1）。
    /// </summary>
    public int NewIndex { get; } = newIndex;

    /// <summary>
    /// 获取变更前的选中数据项。
    /// </summary>
    public object? OldItem { get; } = oldItem;

    /// <summary>
    /// 获取变更后的选中数据项。
    /// </summary>
    public object? NewItem { get; } = newItem;
}

/// <summary>
/// 表示支持单项选择、双向绑定同步与项增删过渡动效的数据驱动列表视图控件。
/// </summary>
public class ListView : ItemsControl, IDisposable
{
    private static readonly TimeSpan AddAnimationDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan RemoveAnimationDuration = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan MoveAnimationDuration = TimeSpan.FromMilliseconds(200);
    private const double AddStartOffsetX = 40.0;
    private const double RemoveEndOffsetX = -40.0;
    private const double RemoveEndScaleY = 0.5;

    /// <summary>
    /// 标识 <see cref="SelectedIndex"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<int> SelectedIndexProperty =
        FoundationProperty.Register<ListView, int>(
            nameof(SelectedIndex),
            -1,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => value < -1 ? -1 : value);

    /// <summary>
    /// 标识 <see cref="SelectedItem"/> 样式属性（支持双向数据绑定）。
    /// </summary>
    public static readonly StyledProperty<object?> SelectedItemProperty =
        FoundationProperty.Register<ListView, object?>(
            nameof(SelectedItem),
            null,
            PropertyMetadataOptions.AffectsRender);

    private readonly Dictionary<UIElement, EnterAnimationEntry> _enterAnimations = [];
    private readonly Dictionary<UIElement, MoveAnimationEntry> _moveAnimations = [];
    private readonly Dictionary<UIElement, Point> _pendingMovePositions = [];
    private readonly List<ExitingContainerEntry> _exitingContainers = [];
    private int _currentSelectedIndex = -1;
    private object? _currentSelectedItem;
    private bool _isSyncingSelection;
    private bool _disposed;

    /// <summary>
    /// 当当前选中索引或选中数据项发生变化时发生。
    /// </summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

    /// <summary>
    /// 获取或设置当前选中项的从零开始的索引；未选中任何项时为 -1。
    /// </summary>
    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>
    /// 获取或设置当前选中的数据项；未选中任何项时为 <see langword="null"/>。
    /// </summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放 <see cref="ListView"/> 持有的项进退场动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        if (disposing)
            CancelAllAnimations();

        _disposed = true;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (_isSyncingSelection)
            return;

        if (ReferenceEquals(change.Property, SelectedIndexProperty))
        {
            int requestedIndex = SelectedIndex;
            if (ItemsSource is null)
            {
                _currentSelectedIndex = requestedIndex;
                return;
            }

            if (requestedIndex >= 0
                && requestedIndex < Items.Count)
            {
                ApplySelection(requestedIndex, Items[requestedIndex], raiseEvent: true);
            }
            else
            {
                ApplySelection(-1, null, raiseEvent: true);
            }
        }
        else if (ReferenceEquals(change.Property, SelectedItemProperty))
        {
            object? requestedItem = SelectedItem;
            if (ItemsSource is null)
            {
                _currentSelectedItem = requestedItem;
                return;
            }

            if (requestedItem is null)
            {
                ApplySelection(-1, null, raiseEvent: true);
                return;
            }

            int index = FindItemIndex(requestedItem);
            if (index >= 0)
                ApplySelection(index, Items[index], raiseEvent: true);
            else
                ApplySelection(-1, null, raiseEvent: true);
        }
    }

    /// <inheritdoc />
    protected override UIElement PrepareContainerForItem(object? item, int index)
    {
        var container = item is ListViewItem existingItem
            ? existingItem
            : new()
            {
                Content = BuildItemContent(item),
            };

        container.DataContext = item;
        container.OwnerListView = this;
        return container;
    }

    /// <inheritdoc />
    protected override void ClearContainerForItem(UIElement container, object? item)
    {
        StopEnterAnimation(container);
        StopMoveAnimation(container);
        _pendingMovePositions.Remove(container);

        if (container is ListViewItem listViewItem)
        {
            listViewItem.OwnerListView = null;
            if (!ReferenceEquals(listViewItem, item))
                listViewItem.Content = null;
        }

        base.ClearContainerForItem(container, item);
    }

    /// <inheritdoc />
    protected override void OnContainerAdded(UIElement container, object? item, int index)
    {
        base.OnContainerAdded(container, item, index);

        if (_disposed
            || VisualRoot is null)
        {
            return;
        }

        StartEnterAnimation(container);
    }

    /// <inheritdoc />
    protected override bool TryBeginRemoveContainer(UIElement container, object? item)
    {
        if (_disposed
            || VisualRoot is null)
        {
            return false;
        }

        StopEnterAnimation(container);
        StopMoveAnimation(container);
        _pendingMovePositions.Remove(container);

        container.IsHitTestVisible = false;
        container.IsEnabled = false;
        if (container is ListViewItem listViewItem)
            listViewItem.OwnerListView = null;

        PropertyAnimation<double> opacityAnimation = new(
            container,
            OpacityProperty,
            1.0,
            0.0,
            RemoveAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        PropertyAnimation<double> offsetXAnimation = new(
            container,
            RenderOffsetXProperty,
            0.0,
            RemoveEndOffsetX,
            RemoveAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        PropertyAnimation<double> scaleYAnimation = new(
            container,
            RenderScaleYProperty,
            1.0,
            RemoveEndScaleY,
            RemoveAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };

        ExitingContainerEntry entry = new(
            container,
            item,
            opacityAnimation,
            offsetXAnimation,
            scaleYAnimation);
        _exitingContainers.Add(entry);

        opacityAnimation.Completed += (_, _) => FinishExitingContainer(entry);

        opacityAnimation.Start();
        offsetXAnimation.Start();
        scaleYAnimation.Start();
        return true;
    }

    /// <inheritdoc />
    protected override void OnContainersMoving()
    {
        base.OnContainersMoving();

        if (_disposed || VisualRoot is null)
            return;

        _pendingMovePositions.Clear();
        for (int i = 0; i < LogicalContainers.Count; i++)
        {
            var container = LogicalContainers[i];
            _pendingMovePositions[container] = new(container.Bounds.X, container.Bounds.Y);
        }
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var result = base.ArrangeOverride(finalSize);

        if (_pendingMovePositions.Count > 0)
        {
            if (!_disposed && VisualRoot is not null)
            {
                for (int i = 0; i < LogicalContainers.Count; i++)
                {
                    var container = LogicalContainers[i];
                    if (!_pendingMovePositions.TryGetValue(container, out var oldPos))
                        continue;

                    double dx = oldPos.X - container.Bounds.X;
                    double dy = oldPos.Y - container.Bounds.Y;
                    if (Math.Abs(dx) > 0.5 || Math.Abs(dy) > 0.5)
                        StartMoveAnimation(container, dx, dy);
                }
            }

            _pendingMovePositions.Clear();
        }

        return result;
    }

    /// <inheritdoc />
    protected override void OnClearingContainers()
    {
        base.OnClearingContainers();
        CancelAllAnimations();
    }

    /// <inheritdoc />
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);

        if (_currentSelectedIndex < 0)
            return;

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (e.NewItems is not null
                    && e.NewStartingIndex >= 0
                    && e.NewStartingIndex <= _currentSelectedIndex)
                {
                    int shiftedIndex = _currentSelectedIndex + e.NewItems.Count;
                    if (shiftedIndex < Items.Count)
                        ApplySelection(shiftedIndex, Items[shiftedIndex], raiseEvent: true);
                    else
                        ApplySelection(-1, null, raiseEvent: true);
                }

                break;

            case NotifyCollectionChangedAction.Remove:
                if (e.OldItems is not null
                    && e.OldStartingIndex >= 0)
                {
                    int removeStart = e.OldStartingIndex;
                    int removeEnd = removeStart + e.OldItems.Count;
                    if (_currentSelectedIndex >= removeStart
                        && _currentSelectedIndex < removeEnd)
                    {
                        ApplySelection(-1, null, raiseEvent: true);
                    }
                    else if (_currentSelectedIndex >= removeEnd)
                    {
                        int shiftedIndex = _currentSelectedIndex - e.OldItems.Count;
                        if (shiftedIndex >= 0
                            && shiftedIndex < Items.Count)
                        {
                            ApplySelection(shiftedIndex, Items[shiftedIndex], raiseEvent: true);
                        }
                        else
                        {
                            ApplySelection(-1, null, raiseEvent: true);
                        }
                    }
                }
                else
                {
                    ResyncSelectionByItem();
                }

                break;

            case NotifyCollectionChangedAction.Replace:
                if (e.NewItems is not null
                    && e.NewStartingIndex >= 0
                    && _currentSelectedIndex >= e.NewStartingIndex
                    && _currentSelectedIndex < e.NewStartingIndex + e.NewItems.Count)
                {
                    ApplySelection(_currentSelectedIndex, Items[_currentSelectedIndex], raiseEvent: true);
                }

                break;

            case NotifyCollectionChangedAction.Move:
                ResyncSelectionByItem();
                break;

            default:
                ResyncSelectionByItem();
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnItemsReset()
    {
        base.OnItemsReset();

        if (_currentSelectedItem is not null)
        {
            ResyncSelectionByItem();
        }
        else if (_currentSelectedIndex >= 0)
        {
            if (_currentSelectedIndex < Items.Count)
                ApplySelection(_currentSelectedIndex, Items[_currentSelectedIndex], raiseEvent: true);
            else
                ApplySelection(-1, null, raiseEvent: true);
        }
    }

    /// <summary>
    /// 由 <see cref="ListViewItem"/> 在指针按下时调用，将该项设为当前选中项。
    /// </summary>
    internal void NotifyItemPressed(ListViewItem item)
    {
        int index = IndexOfLogicalContainer(item);
        if (index >= 0
            && index < Items.Count)
        {
            ApplySelection(index, Items[index], raiseEvent: true);
        }
    }

    internal void MoveFocusFromItem(ListViewItem current, int delta, bool jumpToEdge = false)
    {
        int count = LogicalContainers.Count;
        if (count is 0)
            return;

        int startIndex = IndexOfLogicalContainer(current);
        int targetIndex = jumpToEdge
            ? (delta < 0 ? 0 : count - 1)
            : startIndex < 0
                ? 0
                : Math.Clamp(startIndex + delta, 0, count - 1);

        int step = delta >= 0 ? 1 : -1;
        for (int i = targetIndex; i >= 0 && i < count; i += step)
        {
            if (LogicalContainers[i] is ListViewItem candidate
                && candidate.IsVisible
                && candidate.IsEnabled
                && candidate.Focusable)
            {
                if (i < Items.Count)
                    ApplySelection(i, Items[i], raiseEvent: true);

                _ = candidate.Focus();
                return;
            }
        }
    }

    /// <summary>
    /// 由 <see cref="ListViewItem"/> 在 <see cref="ListViewItem.IsSelected"/> 属性变更时调用，以保持列表选区同步。
    /// </summary>
    internal void NotifyItemIsSelectedChanged(ListViewItem item)
    {
        if (_isSyncingSelection)
            return;

        int index = IndexOfLogicalContainer(item);
        if (index < 0
            || index >= Items.Count)
        {
            return;
        }

        if (item.IsSelected)
            ApplySelection(index, Items[index], raiseEvent: true);
        else if (_currentSelectedIndex == index)
            ApplySelection(-1, null, raiseEvent: true);
    }

    private void StartEnterAnimation(UIElement container)
    {
        StopEnterAnimation(container);

        PropertyAnimation<double> opacityAnimation = new(
            container,
            OpacityProperty,
            0.0,
            1.0,
            AddAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        PropertyAnimation<double> offsetXAnimation = new(
            container,
            RenderOffsetXProperty,
            AddStartOffsetX,
            0.0,
            AddAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };

        EnterAnimationEntry entry = new(opacityAnimation, offsetXAnimation);
        _enterAnimations[container] = entry;

        opacityAnimation.Completed += (_, _) =>
        {
            if (_enterAnimations.TryGetValue(container, out var current)
                && ReferenceEquals(current, entry))
            {
                _enterAnimations.Remove(container);
                entry.Dispose();
            }
        };

        opacityAnimation.Start();
        offsetXAnimation.Start();
    }

    private void StopEnterAnimation(UIElement container)
    {
        if (_enterAnimations.Remove(container, out var entry))
            entry.StopAndDispose();
    }

    private void StartMoveAnimation(UIElement container, double deltaX, double deltaY)
    {
        double startX = container.RenderOffsetX + deltaX;
        double startY = container.RenderOffsetY + deltaY;
        StopMoveAnimation(container);

        PropertyAnimation<double>? offsetXAnim = null;
        PropertyAnimation<double>? offsetYAnim = null;

        if (Math.Abs(startX) > 0.1)
        {
            offsetXAnim = new(
                container,
                RenderOffsetXProperty,
                startX,
                0.0,
                MoveAnimationDuration,
                CubicEaseOut.Instance)
            {
                FillBehavior = FillBehavior.Stop,
            };
        }

        if (Math.Abs(startY) > 0.1)
        {
            offsetYAnim = new(
                container,
                RenderOffsetYProperty,
                startY,
                0.0,
                MoveAnimationDuration,
                CubicEaseOut.Instance)
            {
                FillBehavior = FillBehavior.Stop,
            };
        }

        if (offsetXAnim is null && offsetYAnim is null)
            return;

        MoveAnimationEntry entry = new(offsetXAnim, offsetYAnim);
        _moveAnimations[container] = entry;

        var primary = offsetYAnim ?? offsetXAnim;
        primary?.Completed += (_, _) =>
        {
            if (_moveAnimations.TryGetValue(container, out var current)
                && ReferenceEquals(current, entry))
            {
                _moveAnimations.Remove(container);
                entry.Dispose();
            }
        };

        offsetXAnim?.Start();
        offsetYAnim?.Start();
    }

    private void StopMoveAnimation(UIElement container)
    {
        if (_moveAnimations.Remove(container, out var entry))
            entry.StopAndDispose();
    }

    private void FinishExitingContainer(ExitingContainerEntry entry)
    {
        if (!_exitingContainers.Remove(entry))
            return;

        entry.StopAndDispose();
        CompleteRemoveContainer(entry.Container, entry.Item);
    }

    private void CancelAllAnimations()
    {
        _pendingMovePositions.Clear();

        if (_enterAnimations.Count > 0)
        {
            List<EnterAnimationEntry> entries = [.. _enterAnimations.Values];
            _enterAnimations.Clear();
            foreach (var entry in entries)
                entry.StopAndDispose();
        }

        if (_moveAnimations.Count > 0)
        {
            List<MoveAnimationEntry> entries = [.. _moveAnimations.Values];
            _moveAnimations.Clear();
            foreach (var entry in entries)
                entry.StopAndDispose();
        }

        if (_exitingContainers.Count > 0)
        {
            List<ExitingContainerEntry> exiting = [.. _exitingContainers];
            _exitingContainers.Clear();
            foreach (var entry in exiting)
            {
                entry.StopAndDispose();
                CompleteRemoveContainer(entry.Container, entry.Item);
            }
        }
    }

    private void ResyncSelectionByItem()
    {
        int index = _currentSelectedItem is not null ? FindItemIndex(_currentSelectedItem) : -1;
        if (index >= 0)
            ApplySelection(index, Items[index], raiseEvent: true);
        else
            ApplySelection(-1, null, raiseEvent: true);
    }

    private int FindItemIndex(object? item)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (EqualityComparer<object?>.Default.Equals(Items[i], item))
                return i;
        }

        return -1;
    }

    private void ApplySelection(int targetIndex, object? targetItem, bool raiseEvent)
    {
        int oldIndex = _currentSelectedIndex;
        object? oldItem = _currentSelectedItem;

        _isSyncingSelection = true;
        try
        {
            _currentSelectedIndex = targetIndex;
            _currentSelectedItem = targetItem;

            // 使用 SetBindingValue 更新本地值以保留可能处于活跃状态的 TwoWay 绑定
            SetBindingValue(SelectedIndexProperty, targetIndex, BindingPriority.LocalValue);
            SetBindingValue(SelectedItemProperty, targetItem, BindingPriority.LocalValue);

            for (int i = 0; i < LogicalContainers.Count; i++)
            {
                if (LogicalContainers[i] is ListViewItem container)
                    container.IsSelected = i == targetIndex;
            }
        }
        finally
        {
            _isSyncingSelection = false;
        }

        if (raiseEvent
            && (oldIndex != targetIndex
                || !EqualityComparer<object?>.Default.Equals(oldItem, targetItem)))
        {
            SelectionChanged?.Invoke(this, new(oldIndex, targetIndex, oldItem, targetItem));
        }
    }

    private sealed class EnterAnimationEntry(
        PropertyAnimation<double> opacityAnimation,
        PropertyAnimation<double> offsetXAnimation) : IDisposable
    {
        public void StopAndDispose()
        {
            opacityAnimation.Stop(clearAnimationValue: true);
            offsetXAnimation.Stop(clearAnimationValue: true);
            Dispose();
        }

        public void Dispose()
        {
            opacityAnimation.Dispose();
            offsetXAnimation.Dispose();
        }
    }

    private sealed class MoveAnimationEntry(
        PropertyAnimation<double>? offsetXAnimation,
        PropertyAnimation<double>? offsetYAnimation) : IDisposable
    {
        public void StopAndDispose()
        {
            offsetXAnimation?.Stop(clearAnimationValue: true);
            offsetYAnimation?.Stop(clearAnimationValue: true);
            Dispose();
        }

        public void Dispose()
        {
            offsetXAnimation?.Dispose();
            offsetYAnimation?.Dispose();
        }
    }

    private sealed class ExitingContainerEntry(
        UIElement container,
        object? item,
        PropertyAnimation<double> opacityAnimation,
        PropertyAnimation<double> offsetXAnimation,
        PropertyAnimation<double> scaleYAnimation)
    {
        public UIElement Container { get; } = container;

        public object? Item { get; } = item;

        public void StopAndDispose()
        {
            opacityAnimation.Stop(clearAnimationValue: true);
            offsetXAnimation.Stop(clearAnimationValue: true);
            scaleYAnimation.Stop(clearAnimationValue: true);
            opacityAnimation.Dispose();
            offsetXAnimation.Dispose();
            scaleYAnimation.Dispose();
        }
    }
}