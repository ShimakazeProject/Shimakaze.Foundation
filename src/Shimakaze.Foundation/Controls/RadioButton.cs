using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示在同一视觉父容器与相同 <see cref="GroupName"/> 内互斥选中的单选按钮控件。
/// </summary>
public class RadioButton : ContentElement
{
    private const double FocusPadding = 3.0;

    /// <summary>
    /// 标识 <see cref="GroupName"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> GroupNameProperty =
        FoundationProperty.Register<RadioButton, string>(
            nameof(GroupName),
            string.Empty,
            PropertyMetadataOptions.None,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="IsChecked"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsCheckedProperty =
        FoundationProperty.Register<RadioButton, bool>(
            nameof(IsChecked),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CircleSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> CircleSizeProperty =
        FoundationProperty.Register<RadioButton, double>(
            nameof(CircleSize),
            18,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(8, value));

    /// <summary>
    /// 标识 <see cref="Spacing"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        FoundationProperty.Register<RadioButton, double>(
            nameof(Spacing),
            8,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="AccentBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> AccentBrushProperty =
        FoundationProperty.Register<RadioButton, Color>(
            nameof(AccentBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CircleBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CircleBackgroundProperty =
        FoundationProperty.Register<RadioButton, Color>(
            nameof(CircleBackground),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BorderBrushProperty =
        FoundationProperty.Register<RadioButton, Color>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF767676),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="HoverBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> HoverBorderBrushProperty =
        FoundationProperty.Register<RadioButton, Color>(
            nameof(HoverBorderBrush),
            Color.FromUInt32(0xFF4CC2FF),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="DisabledBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> DisabledBrushProperty =
        FoundationProperty.Register<RadioButton, Color>(
            nameof(DisabledBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    private bool _isPressed;

    /// <summary>
    /// 初始化 <see cref="RadioButton"/> 类的新实例。
    /// </summary>
    public RadioButton()
    {
        Focusable = true;
        SetValue(CursorProperty, CursorType.Hand, BindingPriority.Template);
    }

    /// <summary>
    /// 当单选按钮变为选中状态时发生。
    /// </summary>
    public event EventHandler? Checked;

    /// <summary>
    /// 当单选按钮变为未选中状态时发生。
    /// </summary>
    public event EventHandler? Unchecked;

    /// <summary>
    /// 当单选按钮的选中状态发生变更时发生。
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 获取或设置互斥分组名称（同一视觉父容器下拥有相同分组名的单选按钮互斥）。
    /// </summary>
    public string GroupName
    {
        get => GetValue(GroupNameProperty);
        set => SetValue(GroupNameProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示该单选按钮当前是否处于选中状态。
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// 获取或设置外圈圆环的逻辑直径。
    /// </summary>
    public double CircleSize
    {
        get => GetValue(CircleSizeProperty);
        set => SetValue(CircleSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置圆环与内容元素之间的水平间距。
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// 获取或设置选中状态下的高亮颜色。
    /// </summary>
    public Color AccentBrush
    {
        get => GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置圆环内部背景颜色。
    /// </summary>
    public Color CircleBackground
    {
        get => GetValue(CircleBackgroundProperty);
        set => SetValue(CircleBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置默认外圈边框颜色。
    /// </summary>
    public Color BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置悬停或聚焦时的外圈边框颜色。
    /// </summary>
    public Color HoverBorderBrush
    {
        get => GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置禁用状态下的颜色。
    /// </summary>
    public Color DisabledBrush
    {
        get => GetValue(DisabledBrushProperty);
        set => SetValue(DisabledBrushProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsCheckedProperty))
        {
            if (IsChecked)
            {
                UncheckSiblings();
                Checked?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Unchecked?.Invoke(this, EventArgs.Empty);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled
            && _isPressed)
        {
            _isPressed = false;
            ReleasePointerCapture();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double circleSize = CircleSize;
        double padding = FocusPadding * 2;
        if (Content is null
            || !Content.IsVisible)
        {
            return new(circleSize + padding, circleSize + padding);
        }

        double spacing = Spacing;
        double remainingWidth = double.IsInfinity(availableSize.Width)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Width - circleSize - spacing - padding);
        double remainingHeight = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - padding);
        Content.Measure(new(remainingWidth, remainingHeight));
        return new(
            circleSize + spacing + Content.DesiredSize.Width + padding,
            Math.Max(circleSize, Content.DesiredSize.Height) + padding);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Content is not null
            && Content.IsVisible)
        {
            double offsetX = FocusPadding + CircleSize + Spacing;
            double contentWidth = Math.Max(0, finalSize.Width - offsetX - FocusPadding);
            double innerHeight = Math.Max(0, finalSize.Height - (FocusPadding * 2));
            double contentHeight = Math.Min(Content.DesiredSize.Height, innerHeight);
            double offsetY = FocusPadding + Math.Max(0, (innerHeight - contentHeight) * 0.5);
            Content.Arrange(new(offsetX, offsetY, contentWidth, contentHeight));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        double circleSize = CircleSize;
        double circleX = FocusPadding;
        double innerHeight = Math.Max(circleSize, Bounds.Height - (FocusPadding * 2));
        double circleY = FocusPadding + Math.Max(0, (innerHeight - circleSize) * 0.5);
        Rect circleRect = new(circleX, circleY, circleSize, circleSize);

        bool enabled = IsEnabled;
        bool isChecked = IsChecked;

        if (IsFocused
            && enabled)
        {
            Rect focusRect = new(circleX - 2, circleY - 2, circleSize + 4, circleSize + 4);
            context.DrawEllipse(focusRect, new SolidColorBrush(HoverBorderBrush), 1.5);
        }

        var fill = CircleBackground;
        var border = !enabled
            ? DisabledBrush
            : isChecked
                ? AccentBrush
                : IsPointerOver
                    ? HoverBorderBrush
                    : BorderBrush;

        context.FillEllipse(circleRect, new SolidColorBrush(fill));
        context.DrawEllipse(circleRect, new SolidColorBrush(border), 1.5);

        if (isChecked)
        {
            double dotSize = circleSize * 0.48;
            double inset = (circleSize - dotSize) * 0.5;
            Rect dotRect = new(circleRect.X + inset, circleRect.Y + inset, dotSize, dotSize);
            var dotColor = enabled ? AccentBrush : DisabledBrush;
            context.FillEllipse(dotRect, new SolidColorBrush(dotColor));
        }
    }

    /// <inheritdoc />
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        _isPressed = true;
        CapturePointer();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left
            || !_isPressed)
        {
            return;
        }

        _isPressed = false;
        ReleasePointerCapture();

        if (new Rect(Bounds.Size).Contains(e.LocalPosition)
            && IsEnabled)
        {
            Select();
        }

        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
        {
            Select();
            e.Handled = true;
        }
        else if (e.Key is Key.Up or Key.Left)
        {
            MoveGroupFocus(-1);
            e.Handled = true;
        }
        else if (e.Key is Key.Down or Key.Right)
        {
            MoveGroupFocus(1);
            e.Handled = true;
        }
    }

    private void MoveGroupFocus(int delta)
    {
        var parent = VisualParent;
        if (parent is null)
            return;

        string groupName = GroupName;
        System.Collections.Generic.List<RadioButton> group = [];
        foreach (var child in parent.VisualChildren)
        {
            if (child is RadioButton other
                && other.IsVisible
                && other.IsEnabled
                && other.Focusable
                && string.Equals(other.GroupName, groupName, StringComparison.Ordinal))
            {
                group.Add(other);
            }
        }

        if (group.Count <= 1)
            return;

        int index = group.IndexOf(this);
        if (index < 0)
            return;

        int nextIndex = (index + delta + group.Count) % group.Count;
        var next = group[nextIndex];
        next.Select();
        _ = next.Focus();
    }

    private void Select()
    {
        if (!IsChecked)
            SetBindingValue(IsCheckedProperty, true, BindingPriority.LocalValue);
    }

    private void UncheckSiblings()
    {
        var parent = VisualParent;
        if (parent is null)
            return;

        string groupName = GroupName;
        foreach (var child in parent.VisualChildren)
        {
            if (child is RadioButton other
                && !ReferenceEquals(other, this)
                && other.IsChecked
                && string.Equals(other.GroupName, groupName, StringComparison.Ordinal))
            {
                other.SetBindingValue(IsCheckedProperty, false, BindingPriority.LocalValue);
            }
        }
    }
}