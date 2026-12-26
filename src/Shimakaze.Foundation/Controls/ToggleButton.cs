using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示可在选中与未选中状态之间切换的按钮控件，支持双向数据绑定与独立的选中态背景颜色。
/// </summary>
public class ToggleButton : Button
{
    /// <summary>
    /// 标识 <see cref="IsChecked"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<bool> IsCheckedProperty =
        FoundationProperty.Register<ToggleButton, bool>(
            nameof(IsChecked),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CheckedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CheckedBackgroundProperty =
        FoundationProperty.Register<ToggleButton, Color>(
            nameof(CheckedBackground),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CheckedHoverBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CheckedHoverBackgroundProperty =
        FoundationProperty.Register<ToggleButton, Color>(
            nameof(CheckedHoverBackground),
            Color.FromUInt32(0xFF1A86D9),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CheckedPressedBackground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CheckedPressedBackgroundProperty =
        FoundationProperty.Register<ToggleButton, Color>(
            nameof(CheckedPressedBackground),
            Color.FromUInt32(0xFF005A9E),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 初始化 <see cref="ToggleButton"/> 类的新实例。
    /// </summary>
    public ToggleButton()
    {
        SetValue(BackgroundProperty, Color.FromUInt32(0xFF2C2C2C), BindingPriority.Template);
        SetValue(HoverBackgroundProperty, Color.FromUInt32(0xFF383838), BindingPriority.Template);
        SetValue(PressedBackgroundProperty, Color.FromUInt32(0xFF202020), BindingPriority.Template);
        Click += OnToggleButtonClick;
    }

    /// <summary>
    /// 当切换按钮变为选中状态时发生。
    /// </summary>
    public event EventHandler? Checked;

    /// <summary>
    /// 当切换按钮变为未选中状态时发生。
    /// </summary>
    public event EventHandler? Unchecked;

    /// <summary>
    /// 获取或设置一个值，指示切换按钮当前是否处于选中状态。
    /// </summary>
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// 获取或设置选中状态下的默认背景颜色。
    /// </summary>
    public Color CheckedBackground
    {
        get => GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中且指针悬停时的背景颜色。
    /// </summary>
    public Color CheckedHoverBackground
    {
        get => GetValue(CheckedHoverBackgroundProperty);
        set => SetValue(CheckedHoverBackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置选中且按下时的背景颜色。
    /// </summary>
    public Color CheckedPressedBackground
    {
        get => GetValue(CheckedPressedBackgroundProperty);
        set => SetValue(CheckedPressedBackgroundProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsCheckedProperty))
        {
            if (IsChecked)
                Checked?.Invoke(this, EventArgs.Empty);
            else
                Unchecked?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        bool isChecked = IsChecked;
        var currentBackground = !IsEnabled
            ? DisabledBackground
            : isChecked
                ? IsPressed
                    ? CheckedPressedBackground
                    : IsPointerOver
                        ? CheckedHoverBackground
                        : CheckedBackground
                : IsPressed
                    ? PressedBackground
                    : IsPointerOver
                        ? HoverBackground
                        : Background;

        context.FillRoundedRectangle(rect, CornerRadius, currentBackground);

        if (BorderThickness > 0)
        {
            if (ElevationBorderBrush is { } elevationBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, elevationBrush, BorderThickness);
            else if (BorderBrush is { } borderBrush)
                context.DrawRoundedRectangle(rect, CornerRadius, borderBrush, BorderThickness);
        }
    }

    private void OnToggleButtonClick(object? sender, EventArgs e)
        => SetBindingValue(IsCheckedProperty, !IsChecked, BindingPriority.LocalValue);
}