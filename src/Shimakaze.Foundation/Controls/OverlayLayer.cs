using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示窗口顶层的浮层容器，位于主内容之上并优先参与命中测试，
/// 用于统一承载弹出层、轻量关闭背景遮罩与模态对话框暗化遮罩。
/// </summary>
public sealed class OverlayLayer : UIElement
{
    /// <summary>
    /// 标识 <see cref="ModalBackdropColor"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ModalBackdropColorProperty =
        FoundationProperty.Register<OverlayLayer, Color>(
            nameof(ModalBackdropColor),
            Color.FromArgb(144, 15, 23, 42),
            PropertyMetadataOptions.AffectsRender);

    private readonly List<OverlayEntry> _entries = [];

    /// <summary>
    /// 获取或设置模态浮层背后的默认暗化遮罩颜色。
    /// </summary>
    public Color ModalBackdropColor
    {
        get => GetValue(ModalBackdropColorProperty);
        set => SetValue(ModalBackdropColorProperty, value);
    }

    /// <summary>
    /// 获取当前承载的浮层条目数量。
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    /// 获取一个值，指示当前是否存在至少一个模态浮层。
    /// </summary>
    public bool HasModalOverlay
    {
        get
        {
            foreach (var entry in _entries)
            {
                if (entry.IsModal)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// 沿视觉树向上查找指定视觉元素所属窗口的 <see cref="OverlayLayer"/>。
    /// </summary>
    /// <returns>若元素已挂载到窗口视觉树则返回对应 <see cref="OverlayLayer"/>，否则返回 <see langword="null"/>。</returns>
    public static OverlayLayer? GetOverlayLayer(Visual visual)
    {
        for (var current = visual; current is not null; current = current.VisualParent)
        {
            if (current is OverlayLayer layer)
                return layer;

            if (current is Window window)
                return window.OverlayLayer;
        }

        return null;
    }

    /// <summary>
    /// 计算指定视觉元素在所属窗口客户区坐标系中的边界矩形。
    /// </summary>
    public static Rect GetBoundsInWindow(Visual visual)
    {
        double x = 0;
        double y = 0;
        for (var current = visual; current is not null; current = current.VisualParent)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return new(x, y, visual.Bounds.Width, visual.Bounds.Height);
    }

    /// <summary>
    /// 向顶层浮层容器添加一个浮层元素。
    /// </summary>
    /// <param name="element">要显示的浮层内容元素。</param>
    /// <param name="isModal">是否以模态方式显示（绘制暗化遮罩并拦截下层交互）。</param>
    /// <param name="isLightDismiss">是否在点击浮层外部区域时自动关闭。</param>
    /// <param name="arrangeCallback">可选定位回调，根据视口尺寸与元素期望尺寸返回最终布局矩形；为 <see langword="null"/> 时默认居中显示。</param>
    /// <param name="onDismiss">当触发轻量关闭时执行的回调。</param>
    /// <param name="backdropColor">可选自定义遮罩颜色；模态浮层未指定时回落到 <see cref="ModalBackdropColor"/>。</param>
    public void Add(
        UIElement element,
        bool isModal = false,
        bool isLightDismiss = false,
        Func<Size, Size, Rect>? arrangeCallback = null,
        Action? onDismiss = null,
        Color? backdropColor = null)
    {
        Remove(element);

        OverlayHost host = new(this, element, isModal, isLightDismiss, arrangeCallback, onDismiss, backdropColor);
        _entries.Add(new(element, host, isModal, isLightDismiss, onDismiss));
        AddVisualChild(host);
    }

    /// <summary>
    /// 从浮层容器中移除指定浮层元素。
    /// </summary>
    public bool Remove(UIElement element)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (!ReferenceEquals(_entries[i].Element, element))
                continue;

            var entry = _entries[i];
            _entries.RemoveAt(i);
            entry.Host.DetachChild();
            RemoveVisualChild(entry.Host);
            return true;
        }

        return false;
    }

    /// <summary>
    /// 检查指定元素当前是否已挂载在浮层容器中。
    /// </summary>
    public bool Contains(UIElement element)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Element, element))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 清空浮层容器中的所有浮层元素。
    /// </summary>
    public void Clear()
    {
        if (_entries.Count is 0)
            return;

        foreach (var entry in _entries)
            entry.Host.DetachChild();

        _entries.Clear();
        ClearVisualChildren();
    }

    /// <summary>
    /// 关闭所有支持轻量关闭的非模态浮层。
    /// </summary>
    public void DismissLightDismissOverlays()
    {
        List<OverlayEntry> toDismiss = [];
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (entry.IsLightDismiss && !entry.IsModal)
                toDismiss.Add(entry);
        }

        foreach (var entry in toDismiss)
        {
            if (entry.OnDismiss is not null)
                entry.OnDismiss();
            else
                Remove(entry.Element);
        }
    }

    internal UIElement? GetTopmostModalScope()
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            if (_entries[i].IsModal)
                return _entries[i].Host;
        }

        return null;
    }

    internal Dialog? GetTopmostModalDialog()
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            if (_entries[i].IsModal)
                return _entries[i].Element as Dialog;
        }

        return null;
    }

    internal bool TryDismissTopmostLightDismissOverlay()
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (!entry.IsLightDismiss
                || entry.IsModal)
            {
                continue;
            }

            if (entry.OnDismiss is not null)
                entry.OnDismiss();
            else
                Remove(entry.Element);

            return true;
        }

        return false;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var entry in _entries)
        {
            if (entry.Host.IsVisible)
                entry.Host.Measure(availableSize);
        }

        return availableSize;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        Rect fullRect = new(finalSize);
        foreach (var entry in _entries)
        {
            if (entry.Host.IsVisible)
                entry.Host.Arrange(fullRect);
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint) => false;

    private readonly record struct OverlayEntry(
        UIElement Element,
        OverlayHost Host,
        bool IsModal,
        bool IsLightDismiss,
        Action? OnDismiss);

    private sealed class OverlayHost : UIElement
    {
        private readonly OverlayLayer _owner;
        private readonly bool _isModal;
        private readonly bool _isLightDismiss;
        private readonly Func<Size, Size, Rect>? _arrangeCallback;
        private readonly Action? _onDismiss;
        private readonly Color? _backdropColor;
        private UIElement? _child;

        public OverlayHost(
            OverlayLayer owner,
            UIElement child,
            bool isModal,
            bool isLightDismiss,
            Func<Size, Size, Rect>? arrangeCallback,
            Action? onDismiss,
            Color? backdropColor)
        {
            _owner = owner;
            _child = child;
            _isModal = isModal;
            _isLightDismiss = isLightDismiss;
            _arrangeCallback = arrangeCallback;
            _onDismiss = onDismiss;
            _backdropColor = backdropColor;
            AddVisualChild(child);
        }

        public void DetachChild()
        {
            if (_child is null)
                return;

            var child = _child;
            _child = null;
            RemoveVisualChild(child);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            if (_child is not null
                && _child.IsVisible)
            {
                _child.Measure(availableSize);
            }

            return availableSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_child is not null
                && _child.IsVisible)
            {
                Rect targetRect;
                if (_arrangeCallback is not null)
                {
                    targetRect = _arrangeCallback(finalSize, _child.DesiredSize);
                }
                else
                {
                    double width = Math.Min(_child.DesiredSize.Width, finalSize.Width);
                    double height = Math.Min(_child.DesiredSize.Height, finalSize.Height);
                    double x = Math.Max(0, (finalSize.Width - width) * 0.5);
                    double y = Math.Max(0, (finalSize.Height - height) * 0.5);
                    targetRect = new(x, y, width, height);
                }

                _child.Arrange(targetRect);
            }

            return finalSize;
        }

        protected override void OnRender(DrawingContext context)
        {
            if (_backdropColor is { } explicitBackdrop)
                context.FillRectangle(new(Bounds.Size), explicitBackdrop);
            else if (_isModal)
                context.FillRectangle(new(Bounds.Size), _owner.ModalBackdropColor);
        }

        protected override bool HitTestCore(Point localPoint)
            => (_isModal || _isLightDismiss)
                && base.HitTestCore(localPoint);

        protected override void OnPointerPressed(PointerButtonEventArgs e)
        {
            base.OnPointerPressed(e);

            if (_child is not null
                && _child.Bounds.Contains(e.LocalPosition))
            {
                return;
            }

            if (_isLightDismiss)
            {
                if (_onDismiss is not null)
                    _onDismiss();
                else if (_child is not null)
                    _owner.Remove(_child);

                e.Handled = true;
                return;
            }

            if (_isModal)
                e.Handled = true;
        }
    }
}