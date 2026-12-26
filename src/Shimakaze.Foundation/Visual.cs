using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation;

/// <summary>
/// 表示视觉树中的基础节点，负责父子关系维护、属性继承、两阶段布局（Measure/Arrange）、保留模式渲染与命中测试。
/// </summary>
public abstract class Visual : ShimakazeObject
{
    /// <summary>
    /// 标识 <see cref="DataContext"/> 可继承依赖属性。
    /// </summary>
    public static readonly StyledProperty<object?> DataContextProperty =
        FoundationProperty.Register<Visual, object?>(
            nameof(DataContext),
            null,
            PropertyMetadataOptions.Inherits);

    /// <summary>
    /// 标识 <see cref="Opacity"/> 样式属性（0.0 到 1.0，用于淡入淡出过渡动效）。
    /// </summary>
    public static readonly StyledProperty<double> OpacityProperty =
        FoundationProperty.Register<Visual, double>(
            nameof(Opacity),
            1.0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Clamp(value, 0.0, 1.0));

    /// <summary>
    /// 标识 <see cref="RenderOffsetX"/> 样式属性（仅影响渲染平移，不触发布局重排，适合滑入动效）。
    /// </summary>
    public static readonly StyledProperty<double> RenderOffsetXProperty =
        FoundationProperty.Register<Visual, double>(
            nameof(RenderOffsetX),
            0.0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="RenderOffsetY"/> 样式属性（仅影响渲染平移，不触发布局重排，适合滑入动效）。
    /// </summary>
    public static readonly StyledProperty<double> RenderOffsetYProperty =
        FoundationProperty.Register<Visual, double>(
            nameof(RenderOffsetY),
            0.0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="RenderScaleX"/> 样式属性（绕元素中心点水平缩放，不触发布局重排，适合弹窗缩放动效）。
    /// </summary>
    public static readonly StyledProperty<double> RenderScaleXProperty =
        FoundationProperty.Register<Visual, double>(
            nameof(RenderScaleX),
            1.0,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="RenderScaleY"/> 样式属性（绕元素中心点垂直缩放，不触发布局重排，适合弹窗缩放动效）。
    /// </summary>
    public static readonly StyledProperty<double> RenderScaleYProperty =
        FoundationProperty.Register<Visual, double>(
            nameof(RenderScaleY),
            1.0,
            PropertyMetadataOptions.AffectsRender);

    private readonly List<Visual> _visualChildren = [];

    /// <summary>
    /// 当直接视觉子节点集合发生变化时在内部触发，供样式引擎动态跟踪新增或移除的子树。
    /// </summary>
    internal event EventHandler? VisualChildrenChanged;

    /// <summary>
    /// 获取或设置当前节点的数据上下文；未显式设置时自动沿视觉树从父节点继承。
    /// </summary>
    public object? DataContext
    {
        get => GetValue(DataContextProperty);
        set => SetValue(DataContextProperty, value);
    }

    /// <summary>
    /// 获取或设置当前节点及其子树的不透明度（0.0 为完全透明，1.0 为完全不透明）。
    /// </summary>
    public double Opacity
    {
        get => GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    /// <summary>
    /// 获取或设置当前节点渲染阶段的水平偏移量（逻辑像素，不触发布局重排）。
    /// </summary>
    public double RenderOffsetX
    {
        get => GetValue(RenderOffsetXProperty);
        set => SetValue(RenderOffsetXProperty, value);
    }

    /// <summary>
    /// 获取或设置当前节点渲染阶段的垂直偏移量（逻辑像素，不触发布局重排）。
    /// </summary>
    public double RenderOffsetY
    {
        get => GetValue(RenderOffsetYProperty);
        set => SetValue(RenderOffsetYProperty, value);
    }

    /// <summary>
    /// 获取或设置当前节点渲染阶段绕中心点的水平缩放比例（默认 1.0）。
    /// </summary>
    public double RenderScaleX
    {
        get => GetValue(RenderScaleXProperty);
        set => SetValue(RenderScaleXProperty, value);
    }

    /// <summary>
    /// 获取或设置当前节点渲染阶段绕中心点的垂直缩放比例（默认 1.0）。
    /// </summary>
    public double RenderScaleY
    {
        get => GetValue(RenderScaleYProperty);
        set => SetValue(RenderScaleYProperty, value);
    }

    /// <summary>
    /// 获取当前节点的直接视觉父节点。
    /// </summary>
    public Visual? VisualParent { get; private set; }

    /// <summary>
    /// 获取当前节点所属的视觉树根宿主。
    /// </summary>
    internal IVisualRoot? VisualRoot { get; private set; }

    /// <summary>
    /// 获取当前节点的只读直接视觉子节点列表。
    /// </summary>
    public IReadOnlyList<Visual> VisualChildren => _visualChildren;

    /// <summary>
    /// 获取最近一次测量阶段计算出的期望尺寸（含外边距）。
    /// </summary>
    public Size DesiredSize { get; protected set; }

    /// <summary>
    /// 获取最近一次排列阶段分配给当前节点的布局矩形（相对于父节点坐标系）。
    /// </summary>
    public Rect Bounds { get; protected set; }

    /// <summary>
    /// 获取一个值，指示当前节点的测量结果是否仍然有效。
    /// </summary>
    public bool IsMeasureValid { get; protected set; }

    /// <summary>
    /// 获取一个值，指示当前节点的排列结果是否仍然有效。
    /// </summary>
    public bool IsArrangeValid { get; protected set; }

    /// <summary>
    /// 获取或设置一个值，指示是否将渲染裁剪到当前节点的 <see cref="Bounds"/> 范围内。
    /// </summary>
    public bool ClipToBounds { get; set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property.AffectsMeasure)
            InvalidateMeasure();
        else if (change.Property.AffectsArrange)
            InvalidateArrange();

        if (change.Property.AffectsRender)
            InvalidateVisual();
    }

    /// <summary>
    /// 将视觉子节点附加到当前节点。
    /// </summary>
    protected void AddVisualChild(Visual child)
    {
        if (child.VisualParent is not null)
            throw new InvalidOperationException("该视觉节点已存在父节点，请先从原父节点移除后再添加。");

        _visualChildren.Add(child);
        child.VisualParent = this;
        child.InheritanceParent = this;
        child.PropagateVisualRoot(VisualRoot);
        VisualChildrenChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
    }

    /// <summary>
    /// 从当前节点移除指定视觉子节点。
    /// </summary>
    protected bool RemoveVisualChild(Visual child)
    {
        if (!_visualChildren.Remove(child))
            return false;

        child.VisualParent = null;
        child.InheritanceParent = null;
        child.PropagateVisualRoot(null);
        VisualChildrenChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
        return true;
    }

    /// <summary>
    /// 移除当前节点下的所有视觉子节点。
    /// </summary>
    protected void ClearVisualChildren()
    {
        if (_visualChildren.Count is 0)
            return;

        foreach (var child in _visualChildren)
        {
            child.VisualParent = null;
            child.InheritanceParent = null;
            child.PropagateVisualRoot(null);
        }

        _visualChildren.Clear();
        VisualChildrenChanged?.Invoke(this, EventArgs.Empty);
        InvalidateMeasure();
    }

    /// <summary>
    /// 绑定当前节点作为视觉树根宿主。
    /// </summary>
    internal void AttachRoot(IVisualRoot? root) => PropagateVisualRoot(root);

    private void PropagateVisualRoot(IVisualRoot? root)
    {
        if (ReferenceEquals(VisualRoot, root))
            return;

        VisualRoot = root;
        foreach (var child in _visualChildren)
            child.PropagateVisualRoot(root);
    }

    /// <summary>
    /// 标记当前节点及祖先链的测量与排列状态失效，并请求宿主调度下一帧布局。
    /// </summary>
    public void InvalidateMeasure()
    {
        for (var current = this; current is not null; current = current.VisualParent)
        {
            current.IsMeasureValid = false;
            current.IsArrangeValid = false;
        }

        VisualRoot?.ScheduleLayout();
    }

    /// <summary>
    /// 标记当前节点及祖先链的排列状态失效，并请求宿主调度下一帧布局。
    /// </summary>
    public void InvalidateArrange()
    {
        for (var current = this; current is not null; current = current.VisualParent)
            current.IsArrangeValid = false;

        VisualRoot?.ScheduleLayout();
    }

    /// <summary>
    /// 请求宿主在下一帧重新录制场景并提交渲染。
    /// </summary>
    public void InvalidateVisual() => VisualRoot?.ScheduleRender();

    /// <summary>
    /// 执行测量阶段，计算当前节点在给定可用空间下的 <see cref="DesiredSize"/>。
    /// </summary>
    public void Measure(Size availableSize)
    {
        DesiredSize = MeasureCore(availableSize);
        IsMeasureValid = true;
    }

    /// <summary>
    /// 执行排列阶段，确定当前节点的最终 <see cref="Bounds"/> 并排列子节点。
    /// </summary>
    public void Arrange(Rect finalRect)
    {
        Bounds = ArrangeCore(finalRect);
        IsArrangeValid = true;
    }

    /// <summary>
    /// 由派生类重写以实现核心测量逻辑。
    /// </summary>
    protected virtual Size MeasureCore(Size availableSize) => Size.Empty;

    /// <summary>
    /// 由派生类重写以实现核心排列逻辑。
    /// </summary>
    protected virtual Rect ArrangeCore(Rect finalRect) => finalRect;

    /// <summary>
    /// 将当前节点及其视觉子树录制到指定的 <see cref="DrawingContext"/> 中。
    /// </summary>
    internal void Render(DrawingContext context)
    {
        if (!ShouldRender())
            return;

        double opacity = Opacity;
        if (opacity <= 0)
            return;

        using var translateScope = context.PushTranslate(Bounds.X + RenderOffsetX, Bounds.Y + RenderOffsetY);
        double scaleX = RenderScaleX;
        double scaleY = RenderScaleY;
        using var scaleScope = !scaleX.Equals(1.0) || !scaleY.Equals(1.0)
            ? context.PushScale(scaleX, scaleY, Bounds.Width * 0.5, Bounds.Height * 0.5)
            : default;
        using var opacityScope = opacity < 1.0
            ? context.PushOpacity(opacity)
            : default;
        using var renderClipScope = ClipToBounds
            ? PushRenderClip(context)
            : default;

        OnRender(context);

        if (_visualChildren.Count > 0)
        {
            using var childClipScope = ClipToBounds
                ? PushChildClip(context)
                : default;
            foreach (var child in _visualChildren)
                child.Render(context);
        }

        OnRenderOverlay(context);
    }

    /// <summary>
    /// 在启用 <see cref="ClipToBounds"/> 时，为当前节点及其子树推入渲染裁剪区域；
    /// 默认裁剪为 <see cref="Bounds"/> 对应的矩形区域，派生类可重写以提供圆角等自定义裁剪形状。
    /// </summary>
    protected virtual DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => context.PushClip(new(Bounds.Size));

    /// <summary>
    /// 在启用 <see cref="ClipToBounds"/> 且存在视觉子节点时，为子节点渲染推入额外的内层裁剪区域
    /// （例如扣除边框线宽后的圆角内容区）；默认不追加额外裁剪。
    /// </summary>
    protected virtual DrawingContext.StateScope PushChildClip(DrawingContext context)
        => default;

    /// <summary>
    /// 指示当前节点是否参与渲染。
    /// </summary>
    protected virtual bool ShouldRender() => true;

    /// <summary>
    /// 由派生类重写以向 <see cref="DrawingContext"/> 提交自身的绘制指令（坐标原点位于当前节点左上角）。
    /// </summary>
    protected virtual void OnRender(DrawingContext context)
    {
    }

    /// <summary>
    /// 由派生类重写以在所有视觉子节点绘制完成之后叠加绘制覆盖层（例如滚动条、装饰器）。
    /// </summary>
    protected virtual void OnRenderOverlay(DrawingContext context)
    {
    }

    /// <summary>
    /// 将窗口客户区坐标转换为当前节点局部坐标。
    /// </summary>
    public Point PointFromWindow(Point windowPoint)
    {
        double x = windowPoint.X;
        double y = windowPoint.Y;
        for (var current = this; current is not null; current = current.VisualParent)
        {
            x -= current.Bounds.X;
            y -= current.Bounds.Y;
        }

        return new(x, y);
    }

    /// <summary>
    /// 在当前节点及其子树中执行点命中测试（输入坐标相对于当前节点的父坐标系）。
    /// </summary>
    internal Visual? HitTest(Point pointInParent)
    {
        if (!ShouldHitTest())
            return null;

        if (!Bounds.Contains(pointInParent))
            return null;

        Point localPoint = new(pointInParent.X - Bounds.X, pointInParent.Y - Bounds.Y);

        if (InterceptHitTest(localPoint))
            return this;

        // 按逆绘制顺序遍历子节点，保证后绘制（视觉上层）的元素优先命中
        for (int i = _visualChildren.Count - 1; i >= 0; i--)
        {
            var hit = _visualChildren[i].HitTest(localPoint);
            if (hit is not null)
                return hit;
        }

        return HitTestCore(localPoint) ? this : null;
    }

    /// <summary>
    /// 指示当前节点是否应在子节点之前拦截指定局部坐标的命中测试（例如覆盖在内容之上的滚动条）。
    /// </summary>
    protected virtual bool InterceptHitTest(Point localPoint) => false;

    /// <summary>
    /// 指示当前节点及其子树是否参与命中测试。
    /// </summary>
    protected virtual bool ShouldHitTest() => true;

    /// <summary>
    /// 指示局部坐标点是否命中当前节点自身（不包含子节点）。
    /// </summary>
    protected virtual bool HitTestCore(Point localPoint) => new Rect(Bounds.Size).Contains(localPoint);
}