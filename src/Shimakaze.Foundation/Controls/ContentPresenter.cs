using System;

using Shimakaze.Foundation.Media;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 在控件模板中承载并呈现任意内容（直接挂载 <see cref="UIElement"/>，或通过 <see cref="TextBlock"/> 呈现字符串与其他对象）。
/// </summary>
public class ContentPresenter : UIElement
{
    /// <summary>
    /// 标识 <see cref="Content"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<object?> ContentProperty =
        FoundationProperty.Register<ContentPresenter, object?>(
            nameof(Content),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性（用于呈现文本内容时的前景色）。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<ContentPresenter, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性（用于呈现文本内容时的逻辑字号）。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<ContentPresenter, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    private TextBlock? _generatedTextBlock;

    /// <summary>
    /// 初始化 <see cref="ContentPresenter"/> 类的新实例，默认启用边界裁剪。
    /// </summary>
    public ContentPresenter() => ClipToBounds = true;

    /// <summary>
    /// 获取或设置要呈现的内容对象。
    /// </summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// 获取或设置当内容为文本时使用的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置当内容为文本时使用的逻辑字号。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取当前由内容呈现器实际挂载到视觉树的子元素。
    /// </summary>
    public UIElement? Child { get; private set; }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ContentProperty))
        {
            UpdateContentChild(change.NewValue);
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty)
            && _generatedTextBlock is not null)
        {
            _generatedTextBlock.SetValue(TextBlock.ForegroundProperty, Foreground, BindingPriority.Template);
        }
        else if (ReferenceEquals(change.Property, FontSizeProperty)
            && _generatedTextBlock is not null)
        {
            _generatedTextBlock.SetValue(TextBlock.FontSizeProperty, FontSize, BindingPriority.Template);
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is null || !Child.IsVisible)
            return Size.Empty;

        Child.Measure(availableSize);
        return Child.DesiredSize;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not null && Child.IsVisible)
            Child.Arrange(new(finalSize));

        return finalSize;
    }

    private void UpdateContentChild(object? content)
    {
        if (content is UIElement element)
        {
            if (ReferenceEquals(Child, element))
                return;

            DetachCurrentChild();
            _generatedTextBlock = null;
            Child = element;
            AddVisualChild(element);
            return;
        }

        if (content is null)
        {
            DetachCurrentChild();
            _generatedTextBlock = null;
            return;
        }

        string text = content as string ?? content.ToString() ?? string.Empty;
        if (_generatedTextBlock is not null
            && ReferenceEquals(Child, _generatedTextBlock))
        {
            _generatedTextBlock.Text = text;
            return;
        }

        DetachCurrentChild();
        TextBlock textBlock = new();
        textBlock.SetValue(TextBlock.ForegroundProperty, Foreground, BindingPriority.Template);
        textBlock.SetValue(TextBlock.FontSizeProperty, FontSize, BindingPriority.Template);
        textBlock.Text = text;

        _generatedTextBlock = textBlock;
        Child = textBlock;
        AddVisualChild(textBlock);
    }

    private void DetachCurrentChild()
    {
        if (Child is null)
            return;

        RemoveVisualChild(Child);
        Child = null;
    }
}