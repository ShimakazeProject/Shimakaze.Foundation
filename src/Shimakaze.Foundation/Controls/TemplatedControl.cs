using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示通过 <see cref="ControlTemplate"/> 定义视觉外观的控件基类，提供通用外观样式属性并在模板变更时自动重建视觉子树。
/// </summary>
public abstract class TemplatedControl : UIElement
{
    /// <summary>
    /// 标识 <see cref="Template"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<ControlTemplate?> TemplateProperty =
        FoundationProperty.Register<TemplatedControl, ControlTemplate?>(
            nameof(Template),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BackgroundProperty =
        FoundationProperty.Register<TemplatedControl, Color?>(
            nameof(Background),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 可继承样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<TemplatedControl, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.Inherits | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<TemplatedControl, Color?>(
            nameof(BorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<TemplatedControl, double>(
            nameof(BorderThickness),
            0,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<TemplatedControl, CornerRadius>(
            nameof(CornerRadius),
            CornerRadius.Zero,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<TemplatedControl, Thickness>(
            nameof(Padding),
            Thickness.Zero,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 初始化 <see cref="TemplatedControl"/> 类的新实例，并以 <see cref="BindingPriority.Template"/> 写入基础主题默认值。
    /// </summary>
    protected TemplatedControl()
    {
        ClipToBounds = true;

        var palette = ThemeManager.CurrentTheme;
        SetTemplateDefault(ForegroundProperty, palette.TextPrimary);
        SetTemplateDefault(BorderBrushProperty, palette.BorderBrush);
    }

    /// <summary>
    /// 获取或设置用于构建当前控件视觉子树的控件模板。
    /// </summary>
    public ControlTemplate? Template
    {
        get => GetValue(TemplateProperty);
        set => SetValue(TemplateProperty, value);
    }

    /// <summary>
    /// 获取或设置控件背景色。
    /// </summary>
    public Color? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置控件文本与内容前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置控件边框描边色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置控件边框线宽（逻辑像素）。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置控件四个角的圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置控件内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取当前由 <see cref="Template"/> 构建并挂载的根视觉元素。
    /// </summary>
    public UIElement? TemplateChild { get; private set; }

    /// <summary>
    /// 根据当前 <see cref="Template"/> 立即构建并挂载视觉子树；若存在旧模板子树则先将其移除。
    /// </summary>
    /// <returns>若成功构建并挂载了新的模板子树则返回 <see langword="true"/>，否则返回 <see langword="false"/>。</returns>
    public bool ApplyTemplate()
    {
        if (TemplateChild is not null)
        {
            RemoveVisualChild(TemplateChild);
            TemplateChild = null;
        }

        var template = Template;
        if (template is null)
            return false;

        var child = template.Build(this);
        TemplateChild = child;
        AddVisualChild(child);
        OnApplyTemplate(child);
        return true;
    }

    /// <summary>
    /// 在模板子树构建并挂载到视觉树后调用，派生类可重写以绑定模板部件或设置模板级默认属性。
    /// </summary>
    protected virtual void OnApplyTemplate(UIElement templateChild)
    {
    }

    /// <summary>
    /// 以 <see cref="BindingPriority.Template"/> 优先级为指定强类型属性设置模板默认值，允许外部样式与本地赋值无缝覆盖。
    /// </summary>
    protected void SetTemplateDefault<TValue>(StyledProperty<TValue> property, TValue value)
        => SetValue(property, value, BindingPriority.Template);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, TemplateProperty))
            ApplyTemplate();
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (TemplateChild is null && Template is not null)
            ApplyTemplate();

        if (TemplateChild is null || !TemplateChild.IsVisible)
            return Size.Empty;

        TemplateChild.Measure(availableSize);
        return TemplateChild.DesiredSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (TemplateChild is not null && TemplateChild.IsVisible)
            TemplateChild.Arrange(new(finalSize));

        return finalSize;
    }
}