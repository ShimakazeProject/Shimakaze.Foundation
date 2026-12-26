using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 在单个子元素周围绘制背景、边框与圆角的装饰器控件。
/// </summary>
public class Border : UIElement
{
    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BackgroundProperty =
        FoundationProperty.Register<Border, Color?>(
            nameof(Background),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<Border, Color?>(
            nameof(BorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<Border, double>(
            nameof(BorderThickness),
            0,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<Border, CornerRadius>(
            nameof(CornerRadius),
            CornerRadius.Zero,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<Border, Thickness>(
            nameof(Padding),
            Thickness.Zero,
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="ElevationBorderBrush"/> 样式属性（设置后优先于纯色 <see cref="BorderBrush"/> 绘制立体/渐变描边）。
    /// </summary>
    public static readonly StyledProperty<Brush?> ElevationBorderBrushProperty =
        FoundationProperty.Register<Border, Brush?>(
            nameof(ElevationBorderBrush),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BoxShadow"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<BoxShadow?> BoxShadowProperty =
        FoundationProperty.Register<Border, BoxShadow?>(
            nameof(BoxShadow),
            null,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BackdropBlurSigma"/> 样式属性（大于 0 时启用应用内背景高斯模糊 In-App Acrylic）。
    /// </summary>
    public static readonly StyledProperty<double> BackdropBlurSigmaProperty =
        FoundationProperty.Register<Border, double>(
            nameof(BackdropBlurSigma),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 初始化 <see cref="Border"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public Border() => ClipToBounds = true;

    /// <summary>
    /// 获取或设置边框内部包裹的单个子元素。
    /// </summary>
    public UIElement? Child
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            if (field is not null)
                RemoveVisualChild(field);

            field = value;
            if (field is not null)
                AddVisualChild(field);
        }
    }

    /// <summary>
    /// 获取或设置边框区域的背景填充色。
    /// </summary>
    public Color? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置边框描边颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置边框线宽（逻辑像素）。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置四个角的圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置边框内侧与子元素之间的内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置用于绘制立体微高光或渐变边框的画刷；为 <see langword="null"/> 时回退到 <see cref="BorderBrush"/>。
    /// </summary>
    public Brush? ElevationBorderBrush
    {
        get => GetValue(ElevationBorderBrushProperty);
        set => SetValue(ElevationBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置边框外侧的投影效果。
    /// </summary>
    public BoxShadow? BoxShadow
    {
        get => GetValue(BoxShadowProperty);
        set => SetValue(BoxShadowProperty, value);
    }

    /// <summary>
    /// 获取或设置背景高斯模糊标准差（逻辑像素）；大于 0 时绘制应用内亚克力毛玻璃背景。
    /// </summary>
    public double BackdropBlurSigma
    {
        get => GetValue(BackdropBlurSigmaProperty);
        set => SetValue(BackdropBlurSigmaProperty, value);
    }

    private Thickness TotalInset
    {
        get
        {
            var padding = Padding;
            double thickness = BorderThickness;
            return new(
                padding.Left + thickness,
                padding.Top + thickness,
                padding.Right + thickness,
                padding.Bottom + thickness);
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var inset = TotalInset;
        if (Child is null || !Child.IsVisible)
            return new(inset.Horizontal, inset.Vertical);

        Child.Measure(availableSize.Deflate(inset));
        return Child.DesiredSize.Inflate(inset);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not null && Child.IsVisible)
            Child.Arrange(new Rect(finalSize).Deflate(TotalInset));

        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
    {
        // 存在外部投影时不在外层裁剪自身，由 PushChildClip 负责裁剪子元素
        if (BoxShadow is { IsVisible: true })
            return default;

        return CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushChildClip(DrawingContext context)
        => BorderThickness > 0
            ? context.PushInsetRoundedClip(Bounds.Size, CornerRadius, BorderThickness)
            : CornerRadius.HasRadius
                ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
                : context.PushClip(new(Bounds.Size));

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        if (BoxShadow is { IsVisible: true } shadow)
            context.DrawShadow(rect, CornerRadius, shadow);

        double blurSigma = BackdropBlurSigma;
        if (blurSigma > 0)
        {
            using var blurScope = context.PushBackdropBlur(rect, CornerRadius, blurSigma);
            if (Background is { } acrylicTint)
                context.FillRoundedRectangle(rect, CornerRadius, acrylicTint);
        }
        else if (Background is { } background)
        {
            context.FillRoundedRectangle(rect, CornerRadius, background);
        }

        if (BorderThickness > 0)
        {
            if (ElevationBorderBrush is { } elevationBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, elevationBrush, BorderThickness);
            else if (BorderBrush is { } borderBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, borderBrush, BorderThickness);
        }
    }

    /// <inheritdoc />
    protected override bool HitTestCore(Point localPoint)
        => (Background is not null
                || (BorderThickness > 0 && (ElevationBorderBrush is not null || BorderBrush is not null)))
            && base.HitTestCore(localPoint);
}