using System;
using System.Collections;
using System.Collections.Generic;

using Shimakaze.Foundation.Input;

namespace Shimakaze.Foundation.Styling;

/// <summary>
/// 定义样式匹配条件，支持按目标类型、样式类名与动态触发条件筛选 UI 元素。
/// </summary>
/// <param name="targetType">目标对象类型（为 <see langword="null"/> 时匹配任意类型）。</param>
/// <param name="styleClass">可选样式类名（匹配附加属性 <see cref="Style.StyleClassProperty"/> 中的空白分隔类名）。</param>
/// <param name="trigger">可选动态触发谓词（例如 <c>e =&gt; e.IsPointerOver</c> 或 <c>e =&gt; !e.IsEnabled</c>）。</param>
public sealed class StyleSelector(
    Type? targetType = null,
    string? styleClass = null,
    Predicate<UIElement>? trigger = null)
{
    /// <summary>
    /// 获取匹配的目标类型；为 <see langword="null"/> 时不限制类型。
    /// </summary>
    public Type? TargetType { get; } = targetType;

    /// <summary>
    /// 获取可选的样式类名。
    /// </summary>
    public string? StyleClass { get; } = styleClass;

    /// <summary>
    /// 获取可选的动态触发条件谓词。
    /// </summary>
    public Predicate<UIElement>? Trigger { get; } = trigger;

    /// <summary>
    /// 获取一个值，指示该选择器是否包含动态触发条件。
    /// </summary>
    public bool IsTriggerSelector => Trigger is not null;

    /// <summary>
    /// 创建按强类型目标筛选的样式选择器。
    /// </summary>
    public static StyleSelector OfType<TTarget>(
        string? styleClass = null,
        Predicate<UIElement>? trigger = null)
        where TTarget : ShimakazeObject
        => new(typeof(TTarget), styleClass, trigger);

    /// <summary>
    /// 创建按样式类名筛选的样式选择器。
    /// </summary>
    public static StyleSelector OfClass(string styleClass, Predicate<UIElement>? trigger = null)
        => new(null, styleClass, trigger);

    /// <summary>
    /// 判断目标对象是否满足基础静态条件（目标类型与样式类名，不评估 <see cref="Trigger"/>）。
    /// </summary>
    public bool MatchesBase(ShimakazeObject target)
    {
        if (TargetType is not null
            && !TargetType.IsInstanceOfType(target))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(StyleClass)
            && !Style.HasStyleClass(target, StyleClass))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 判断目标对象是否完全满足当前选择器（包含类型、类名与触发条件）。
    /// </summary>
    public bool Matches(ShimakazeObject target)
    {
        if (!MatchesBase(target))
            return false;

        if (Trigger is null)
            return true;

        return target is UIElement element
            && Trigger(element);
    }
}

/// <summary>
/// 表示一组与 <see cref="StyleSelector"/> 关联的属性设置器，可按样式或触发器优先级应用到目标对象并支持干净撤销。
/// </summary>
/// <param name="selector">用于决定样式适用对象的选择器。</param>
public sealed class Style(StyleSelector selector)
{
    /// <summary>
    /// 标识可附加到任意 <see cref="ShimakazeObject"/> 上的样式类名属性（支持空格分隔的多个类名）。
    /// </summary>
    public static readonly AttachedProperty<string?> StyleClassProperty =
        FoundationProperty.RegisterAttached<Style, string?>("StyleClass", null);

    /// <summary>
    /// 使用指定选择器与初始设置器集合初始化 <see cref="Style"/> 实例。
    /// </summary>
    public Style(StyleSelector selector, params ReadOnlySpan<Setter> setters)
        : this(selector)
    {
        foreach (var setter in setters)
            Setters.Add(setter);
    }

    /// <summary>
    /// 获取当前样式的选择器。
    /// </summary>
    public StyleSelector Selector { get; } = selector;

    /// <summary>
    /// 获取当前样式包含的属性设置器列表。
    /// </summary>
    public IList<Setter> Setters { get; } = [];

    /// <summary>
    /// 获取当前样式写入属性系统时使用的优先级（含触发器时为 <see cref="BindingPriority.StyleTrigger"/>，否则为 <see cref="BindingPriority.Style"/>）。
    /// </summary>
    public BindingPriority Priority
        => Selector.IsTriggerSelector
            ? BindingPriority.StyleTrigger
            : BindingPriority.Style;

    /// <summary>
    /// 读取目标对象的样式类名字符串。
    /// </summary>
    public static string? GetStyleClass(ShimakazeObject target)
        => target.GetValue(StyleClassProperty);

    /// <summary>
    /// 设置目标对象的样式类名字符串（支持以空格分隔多个类名）。
    /// </summary>
    public static void SetStyleClass(ShimakazeObject target, string? value)
        => target.SetValue(StyleClassProperty, value);

    /// <summary>
    /// 检查目标对象的样式类名列表中是否包含指定类名。
    /// </summary>
    public static bool HasStyleClass(ShimakazeObject target, string styleClass)
    {
        if (string.IsNullOrWhiteSpace(styleClass))
            return false;

        string? classes = target.GetValue(StyleClassProperty);
        if (string.IsNullOrWhiteSpace(classes))
            return false;

        var expected = styleClass.AsSpan().Trim();
        var span = classes.AsSpan();
        int index = 0;

        while (index < span.Length)
        {
            while (index < span.Length
                && char.IsWhiteSpace(span[index]))
            {
                index++;
            }

            if (index >= span.Length)
                break;

            int start = index;
            while (index < span.Length
                && !char.IsWhiteSpace(span[index]))
            {
                index++;
            }

            if (span[start..index].Equals(expected, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 将当前样式中的所有设置器按 <see cref="Priority"/> 应用到目标对象，并返回用于撤销本次应用的 <see cref="IDisposable"/> 句柄。
    /// </summary>
    public IDisposable Apply(ShimakazeObject target)
    {
        var priority = Priority;
        var appliedSetters = new Setter[Setters.Count];

        for (int i = 0; i < Setters.Count; i++)
        {
            var setter = Setters[i];
            appliedSetters[i] = setter;
            setter.Apply(target, priority);
        }

        return new StyleApplication(target, priority, appliedSetters);
    }

    private sealed class StyleApplication(
        ShimakazeObject target,
        BindingPriority priority,
        Setter[] setters) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            foreach (var setter in setters)
                setter.Revert(target, priority);
        }
    }
}

/// <summary>
/// 表示可观察变更的样式集合，用于在增删样式时通知样式引擎重新评估视觉子树。
/// </summary>
public sealed class StyleCollection : IList<Style>, IReadOnlyList<Style>
{
    private readonly List<Style> _items = [];

    /// <summary>
    /// 当集合中的样式被添加、移除、替换或清空时发生。
    /// </summary>
    public event EventHandler? StylesChanged;

    /// <inheritdoc />
    public Style this[int index]
    {
        get => _items[index];
        set
        {
            if (ReferenceEquals(_items[index], value))
                return;

            _items[index] = value;
            StylesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <inheritdoc />
    public void Add(Style item)
    {
        _items.Add(item);
        StylesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Clear()
    {
        if (_items.Count is 0)
            return;

        _items.Clear();
        StylesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool Contains(Style item) => _items.Contains(item);

    /// <inheritdoc />
    public void CopyTo(Style[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public IEnumerator<Style> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc />
    public int IndexOf(Style item) => _items.IndexOf(item);

    /// <inheritdoc />
    public void Insert(int index, Style item)
    {
        _items.Insert(index, item);
        StylesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool Remove(Style item)
    {
        if (!_items.Remove(item))
            return false;

        StylesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <inheritdoc />
    public void RemoveAt(int index)
    {
        _items.RemoveAt(index);
        StylesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// 提供将样式集合应用到视觉子树并在相关属性或交互状态变化时自动重估触发器样式的辅助引擎。
/// </summary>
public static class StyleEngine
{
    /// <summary>
    /// 将指定样式集合附加到视觉子树根部，自动应用匹配样式并监听属性与指针状态变化以重估触发器；释放返回的作用域即可撤销全部样式与订阅。
    /// </summary>
    public static StyleScope Attach(Visual root, StyleCollection styles)
        => new(root, styles, styles);

    /// <summary>
    /// 将只读样式列表应用到视觉子树根部，并监听属性与指针状态变化以重估触发器；释放返回的作用域即可撤销全部样式与订阅。
    /// </summary>
    public static StyleScope Apply(Visual root, IReadOnlyList<Style> styles)
        => new(root, styles, styles as StyleCollection);
}

/// <summary>
/// 表示一次样式引擎附加生命周期的作用域，负责追踪视觉子树节点、重估触发器以及在释放时撤销所有已应用的样式。
/// </summary>
public sealed class StyleScope : IDisposable
{
    private readonly Visual _root;
    private readonly IReadOnlyList<Style> _styles;
    private readonly StyleCollection? _observableStyles;
    private readonly Dictionary<Visual, NodeState> _nodes = [];
    private bool _isRefreshing;
    private bool _disposed;

    internal StyleScope(
        Visual root,
        IReadOnlyList<Style> styles,
        StyleCollection? observableStyles)
    {
        _root = root;
        _styles = styles;
        _observableStyles = observableStyles;

        _observableStyles?.StylesChanged += OnStylesChanged;

        Refresh();
    }

    /// <summary>
    /// 重新扫描视觉子树，为新增节点挂载样式跟踪，清理已脱离树的节点，并重估所有节点上的样式与触发器。
    /// </summary>
    public void Refresh()
    {
        if (_disposed || _isRefreshing)
            return;

        _isRefreshing = true;
        try
        {
            HashSet<Visual> visited = [];
            Traverse(_root, visited);

            List<Visual>? removed = null;
            foreach (var existing in _nodes.Keys)
            {
                if (!visited.Contains(existing))
                {
                    removed ??= [];
                    removed.Add(existing);
                }
            }

            if (removed is not null)
            {
                foreach (var node in removed)
                {
                    if (_nodes.Remove(node, out var state))
                        state.Dispose();
                }
            }
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    /// <summary>
    /// 撤销所有已应用样式并解除全部事件订阅。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _observableStyles?.StylesChanged -= OnStylesChanged;

        foreach (var state in _nodes.Values)
            state.Dispose();

        _nodes.Clear();
    }

    private void Traverse(Visual node, HashSet<Visual> visited)
    {
        if (!visited.Add(node))
            return;

        if (!_nodes.TryGetValue(node, out var state))
        {
            state = new(this, node, _styles);
            _nodes[node] = state;
        }

        state.Evaluate();

        var children = node.VisualChildren;
        for (int i = 0; i < children.Count; i++)
            Traverse(children[i], visited);
    }

    private void OnStylesChanged(object? sender, EventArgs e) => Refresh();

    private sealed class NodeState : IDisposable
    {
        private readonly StyleScope _owner;
        private readonly Visual _target;
        private readonly IReadOnlyList<Style> _styles;
        private readonly List<(Style Style, IDisposable Handle)> _activeStyles = [];
        private bool _isEvaluating;
        private bool _disposed;

        public NodeState(StyleScope owner, Visual target, IReadOnlyList<Style> styles)
        {
            _owner = owner;
            _target = target;
            _styles = styles;

            _target.PropertyChanged += OnTargetPropertyChanged;
            _target.VisualChildrenChanged += OnVisualChildrenChanged;
            if (_target is UIElement element)
            {
                element.PointerEntered += OnPointerStateChanged;
                element.PointerExited += OnPointerStateChanged;
                element.PointerPressed += OnPointerButtonStateChanged;
                element.PointerReleased += OnPointerButtonStateChanged;
                element.GotFocus += OnFocusStateChanged;
                element.LostFocus += OnFocusStateChanged;
            }
        }

        public void Evaluate()
        {
            if (_disposed || _isEvaluating)
                return;

            _isEvaluating = true;
            try
            {
                List<Style> matched = [];
                for (int i = 0; i < _styles.Count; i++)
                {
                    var style = _styles[i];
                    if (style.Selector.Matches(_target))
                        matched.Add(style);
                }

                if (MatchesCurrentActive(matched))
                    return;

                RevertAll();

                // 先应用基础样式，再应用触发器样式，确保同优先级按声明顺序覆盖
                for (int i = 0; i < matched.Count; i++)
                {
                    var style = matched[i];
                    if (!style.Selector.IsTriggerSelector)
                        _activeStyles.Add((style, style.Apply(_target)));
                }

                for (int i = 0; i < matched.Count; i++)
                {
                    var style = matched[i];
                    if (style.Selector.IsTriggerSelector)
                        _activeStyles.Add((style, style.Apply(_target)));
                }
            }
            finally
            {
                _isEvaluating = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _target.PropertyChanged -= OnTargetPropertyChanged;
            _target.VisualChildrenChanged -= OnVisualChildrenChanged;
            if (_target is UIElement element)
            {
                element.PointerEntered -= OnPointerStateChanged;
                element.PointerExited -= OnPointerStateChanged;
                element.PointerPressed -= OnPointerButtonStateChanged;
                element.PointerReleased -= OnPointerButtonStateChanged;
                element.GotFocus -= OnFocusStateChanged;
                element.LostFocus -= OnFocusStateChanged;
            }

            RevertAll();
        }

        private bool MatchesCurrentActive(List<Style> matched)
        {
            if (_activeStyles.Count != matched.Count)
                return false;

            int index = 0;
            for (int i = 0; i < matched.Count; i++)
            {
                if (!matched[i].Selector.IsTriggerSelector)
                {
                    if (!ReferenceEquals(_activeStyles[index].Style, matched[i]))
                        return false;

                    index++;
                }
            }

            for (int i = 0; i < matched.Count; i++)
            {
                if (matched[i].Selector.IsTriggerSelector)
                {
                    if (!ReferenceEquals(_activeStyles[index].Style, matched[i]))
                        return false;

                    index++;
                }
            }

            return true;
        }

        private void RevertAll()
        {
            for (int i = _activeStyles.Count - 1; i >= 0; i--)
                _activeStyles[i].Handle.Dispose();

            _activeStyles.Clear();
        }

        private void OnTargetPropertyChanged(object? sender, FoundationPropertyChangedEventArgs e)
        {
            if (e.Priority is BindingPriority.Style or BindingPriority.StyleTrigger)
                return;

            Evaluate();
        }

        private void OnPointerStateChanged(object? sender, PointerEventArgs e) => Evaluate();

        private void OnPointerButtonStateChanged(object? sender, PointerButtonEventArgs e) => Evaluate();

        private void OnFocusStateChanged(object? sender, EventArgs e) => Evaluate();

        private void OnVisualChildrenChanged(object? sender, EventArgs e) => _owner.Refresh();
    }
}