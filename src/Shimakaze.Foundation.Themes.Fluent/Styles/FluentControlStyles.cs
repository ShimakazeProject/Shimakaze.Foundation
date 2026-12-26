using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Themes.Fluent.Styles;

/// <summary>
/// 依据指定的 <see cref="FluentTokens"/> 为框架内全部内置控件构建 Fluent 2 样式集合。
/// </summary>
public static class FluentControlStyles
{
    /// <summary>
    /// 基于给定 Fluent 2 视觉令牌构建完整的 <see cref="StyleCollection"/>。
    /// </summary>
    public static StyleCollection CreateStyles(FluentTokens tokens)
    {
        var modalBackdrop = tokens.Variant is ThemeVariant.Dark
            ? Color.FromUInt32(0x66000000)
            : Color.FromUInt32(0x4D000000);

        StyleCollection styles = [];

        styles.Add(new(
            StyleSelector.OfType<UIElement>(),
            Setter.Create(UIElement.FocusBorderBrushProperty, tokens.TextFillPrimary)));

        AddButtonStyles(styles, tokens);
        AddBorderStyles(styles, tokens);
        AddTextBlockStyles(styles, tokens);
        AddTextBoxStyles(styles, tokens);
        AddCheckBoxStyles(styles, tokens);
        AddRadioButtonStyles(styles, tokens);
        AddSliderStyles(styles, tokens);
        AddProgressBarStyles(styles, tokens);
        AddListViewItemStyles(styles, tokens);
        AddComboBoxStyles(styles, tokens);
        AddMenuAndOverlayStyles(styles, tokens, modalBackdrop);
        AddScrollViewerStyles(styles, tokens);
        FluentExtendedControlStyles.AddStyles(styles, tokens);

        return styles;
    }

    private static void AddButtonStyles(
        StyleCollection styles,
        FluentTokens tokens)
    {
        // 标准按钮样式
        styles.Add(new(
            StyleSelector.OfType<Button>(),
            Setter.Create(Button.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(Button.HoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(Button.PressedBackgroundProperty, tokens.ControlFillTertiary),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(Button.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(Button.BorderThicknessProperty, 1.0),
            Setter.Create(Button.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(Button.PaddingProperty, new Thickness(12, 6))));

        // 强调色主操作按钮样式（StyleClass = "accent"）
        styles.Add(new(
            StyleSelector.OfType<Button>("accent"),
            Setter.Create(Button.BackgroundProperty, tokens.AccentFillDefault),
            Setter.Create(Button.HoverBackgroundProperty, tokens.AccentFillSecondary),
            Setter.Create(Button.PressedBackgroundProperty, tokens.AccentFillTertiary),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.AccentFillDisabled),
            Setter.Create(Button.BorderBrushProperty, null),
            Setter.Create(Button.BorderThicknessProperty, 0.0)));

        // 轻量化透明按钮样式（StyleClass = "subtle"）
        styles.Add(new(
            StyleSelector.OfType<Button>("subtle"),
            Setter.Create(Button.BackgroundProperty, tokens.SubtleFillTransparent),
            Setter.Create(Button.HoverBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(Button.PressedBackgroundProperty, tokens.SubtleFillTertiary),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.SubtleFillTransparent),
            Setter.Create(Button.BorderBrushProperty, null),
            Setter.Create(Button.BorderThicknessProperty, 0.0)));
    }

    private static void AddBorderStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<Border>("card"),
            Setter.Create(Border.BackgroundProperty, tokens.CardBackgroundFillDefault),
            Setter.Create(Border.BorderBrushProperty, tokens.CardStrokeDefault),
            Setter.Create(Border.BorderThicknessProperty, 1.0),
            Setter.Create(Border.CornerRadiusProperty, tokens.CardCornerRadius)));

        styles.Add(new(
            StyleSelector.OfType<Border>("surface"),
            Setter.Create(Border.BackgroundProperty, tokens.LayerFillDefault),
            Setter.Create(Border.BorderBrushProperty, tokens.CardStrokeDefault),
            Setter.Create(Border.BorderThicknessProperty, 1.0),
            Setter.Create(Border.CornerRadiusProperty, tokens.CardCornerRadius)));

        styles.Add(new(
            StyleSelector.OfType<Border>("flyout"),
            Setter.Create(Border.BackgroundProperty, tokens.AcrylicTintBackground),
            Setter.Create(Border.BorderBrushProperty, tokens.SurfaceStrokeFlyout),
            Setter.Create(Border.BorderThicknessProperty, 1.0),
            Setter.Create(Border.CornerRadiusProperty, tokens.OverlayCornerRadius),
            Setter.Create(Border.BoxShadowProperty, tokens.FlyoutShadow),
            Setter.Create(Border.BackdropBlurSigmaProperty, tokens.BackdropBlurSigma)));
    }

    private static void AddTextBlockStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<TextBlock>(),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(TextBlock.FontSizeProperty, 14.0)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>("title"),
            Setter.Create(TextBlock.FontSizeProperty, 24.0),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillPrimary)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>("subtitle"),
            Setter.Create(TextBlock.FontSizeProperty, 18.0),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillPrimary)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>("body-strong"),
            Setter.Create(TextBlock.FontSizeProperty, 14.0),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillPrimary)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>("caption"),
            Setter.Create(TextBlock.FontSizeProperty, 12.0),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillSecondary)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>("on-accent"),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextOnAccentPrimary)));

        styles.Add(new(
            StyleSelector.OfType<TextBlock>(trigger: static e => !e.IsEnabled),
            Setter.Create(TextBlock.ForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddTextBoxStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<TextBox>(),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(TextBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(TextBox.FocusedBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(TextBox.BorderThicknessProperty, 1.0),
            Setter.Create(TextBox.AccentLineThicknessProperty, 2.0),
            Setter.Create(TextBox.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(TextBox.PaddingProperty, new Thickness(10, 6)),
            Setter.Create(TextBox.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(TextBox.PlaceholderForegroundProperty, tokens.TextFillSecondary),
            Setter.Create(TextBox.CaretBrushProperty, tokens.TextFillPrimary),
            Setter.Create(TextBox.SelectionBrushProperty, tokens.AccentSelectionFill),
            Setter.Create(TextBox.FontSizeProperty, 14.0)));

        styles.Add(new(
            StyleSelector.OfType<TextBox>(
                trigger: static e => e.IsPointerOver
                    && !e.IsFocused
                    && e.IsEnabled),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillSecondary)));

        styles.Add(new(
            StyleSelector.OfType<TextBox>(trigger: static e => e.IsFocused),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillInputActive)));

        styles.Add(new(
            StyleSelector.OfType<TextBox>(trigger: static e => !e.IsEnabled),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(TextBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(TextBox.ForegroundProperty, tokens.TextFillDisabled),
            Setter.Create(TextBox.PlaceholderForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddCheckBoxStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<CheckBox>(),
            Setter.Create(CheckBox.BoxSizeProperty, 18.0),
            Setter.Create(CheckBox.SpacingProperty, 8.0),
            Setter.Create(CheckBox.CheckBrushProperty, tokens.AccentFillDefault),
            Setter.Create(CheckBox.BoxBackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(CheckBox.BorderBrushProperty, tokens.ControlStrokeSecondary),
            Setter.Create(CheckBox.HoverBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(CheckBox.CheckMarkBrushProperty, tokens.TextOnAccentPrimary),
            Setter.Create(CheckBox.DisabledBrushProperty, tokens.ControlFillDisabled)));

        styles.Add(new(
            StyleSelector.OfType<CheckBox>(trigger: static e => !e.IsEnabled),
            Setter.Create(CheckBox.BoxBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(CheckBox.CheckMarkBrushProperty, tokens.TextFillDisabled),
            Setter.Create(CheckBox.DisabledBrushProperty, tokens.AccentFillDisabled)));
    }

    private static void AddRadioButtonStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<RadioButton>(),
            Setter.Create(RadioButton.CircleSizeProperty, 18.0),
            Setter.Create(RadioButton.SpacingProperty, 8.0),
            Setter.Create(RadioButton.AccentBrushProperty, tokens.AccentFillDefault),
            Setter.Create(RadioButton.CircleBackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(RadioButton.BorderBrushProperty, tokens.ControlStrokeSecondary),
            Setter.Create(RadioButton.HoverBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(RadioButton.DisabledBrushProperty, tokens.AccentFillDisabled)));

        styles.Add(new(
            StyleSelector.OfType<RadioButton>(trigger: static e => !e.IsEnabled),
            Setter.Create(RadioButton.CircleBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(RadioButton.DisabledBrushProperty, tokens.TextFillDisabled)));
    }

    private static void AddSliderStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<Slider>(),
            Setter.Create(Slider.TrackThicknessProperty, 4.0),
            Setter.Create(Slider.ThumbSizeProperty, 18.0),
            Setter.Create(Slider.TrackBrushProperty, tokens.ControlStrokeSecondary),
            Setter.Create(Slider.FillBrushProperty, tokens.AccentFillDefault),
            Setter.Create(Slider.ThumbBrushProperty, tokens.AccentFillDefault),
            Setter.Create(Slider.DisabledBrushProperty, tokens.ControlFillDisabled)));

    private static void AddProgressBarStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<ProgressBar>(),
            Setter.Create(ProgressBar.TrackBrushProperty, tokens.ControlFillDefault),
            Setter.Create(ProgressBar.FillBrushProperty, tokens.AccentFillDefault),
            Setter.Create(ProgressBar.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(ProgressBar.BorderThicknessProperty, 1.0),
            Setter.Create(ProgressBar.CornerRadiusProperty, new CornerRadius(2))));

    private static void AddListViewItemStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<ListViewItem>(),
            Setter.Create(ListViewItem.BackgroundProperty, tokens.SubtleFillTransparent),
            Setter.Create(ListViewItem.HoverBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(ListViewItem.SelectedBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(ListViewItem.SelectedHoverBackgroundProperty, tokens.SubtleFillTertiary),
            Setter.Create(ListViewItem.BorderBrushProperty, null),
            Setter.Create(ListViewItem.SelectedBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(ListViewItem.BorderThicknessProperty, 1.0),
            Setter.Create(ListViewItem.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(ListViewItem.PaddingProperty, new Thickness(12, 8))));

    private static void AddComboBoxStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<ComboBox>(),
            Setter.Create(ComboBox.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(ComboBox.HoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(ComboBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(ComboBox.FocusedBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(ComboBox.ItemHoverBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(ComboBox.ItemSelectedBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(ComboBox.AccentBrushProperty, tokens.AccentFillDefault),
            Setter.Create(ComboBox.BorderThicknessProperty, 1.0),
            Setter.Create(ComboBox.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(ComboBox.PlaceholderForegroundProperty, tokens.TextFillSecondary),
            Setter.Create(ComboBox.FontSizeProperty, 14.0),
            Setter.Create(ComboBox.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(ComboBox.PaddingProperty, new Thickness(10, 6))));

        styles.Add(new(
            StyleSelector.OfType<ComboBox>(trigger: static e => !e.IsEnabled),
            Setter.Create(ComboBox.BackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(ComboBox.HoverBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(ComboBox.ForegroundProperty, tokens.TextFillDisabled),
            Setter.Create(ComboBox.PlaceholderForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddMenuAndOverlayStyles(
        StyleCollection styles,
        FluentTokens tokens,
        Color modalBackdrop)
    {
        styles.Add(new(
            StyleSelector.OfType<MenuItem>(),
            Setter.Create(MenuItem.BackgroundProperty, tokens.SubtleFillTransparent),
            Setter.Create(MenuItem.HoverBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(MenuItem.PressedBackgroundProperty, tokens.SubtleFillTertiary),
            Setter.Create(MenuItem.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(MenuItem.DisabledForegroundProperty, tokens.TextFillDisabled),
            Setter.Create(MenuItem.InputGestureForegroundProperty, tokens.TextFillSecondary),
            Setter.Create(MenuItem.SeparatorBrushProperty, tokens.DividerStrokeDefault),
            Setter.Create(MenuItem.FontSizeProperty, 14.0),
            Setter.Create(MenuItem.PaddingProperty, new Thickness(10, 6)),
            Setter.Create(MenuItem.CornerRadiusProperty, tokens.ControlCornerRadius)));

        styles.Add(new(
            StyleSelector.OfType<ContextMenu>(),
            Setter.Create(ContextMenu.BackgroundProperty, tokens.FlyoutBackground),
            Setter.Create(ContextMenu.BorderBrushProperty, tokens.SurfaceStrokeFlyout),
            Setter.Create(ContextMenu.CornerRadiusProperty, tokens.OverlayCornerRadius),
            Setter.Create(ContextMenu.MinWidthProperty, 160.0)));

        styles.Add(new(
            StyleSelector.OfType<ToolTip>(),
            Setter.Create(Border.BackgroundProperty, tokens.AcrylicTintBackground),
            Setter.Create(Border.BorderBrushProperty, tokens.SurfaceStrokeFlyout),
            Setter.Create(Border.BorderThicknessProperty, 1.0),
            Setter.Create(Border.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(Border.PaddingProperty, new Thickness(8, 5)),
            Setter.Create(Border.BoxShadowProperty, tokens.FlyoutShadow),
            Setter.Create(Border.BackdropBlurSigmaProperty, tokens.BackdropBlurSigma)));

        styles.Add(new(
            StyleSelector.OfType<Dialog>(),
            Setter.Create(Dialog.BackgroundProperty, tokens.FlyoutBackground),
            Setter.Create(Dialog.BorderBrushProperty, tokens.SurfaceStrokeFlyout),
            Setter.Create(Dialog.BorderThicknessProperty, 1.0),
            Setter.Create(Dialog.CornerRadiusProperty, tokens.OverlayCornerRadius),
            Setter.Create(Dialog.PaddingProperty, new Thickness(24))));

        styles.Add(new(
            StyleSelector.OfType<OverlayLayer>(),
            Setter.Create(OverlayLayer.ModalBackdropColorProperty, modalBackdrop)));
    }

    private static void AddScrollViewerStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<ScrollViewer>(),
            Setter.Create(ScrollViewer.BackgroundProperty, null),
            Setter.Create(ScrollViewer.PaddingProperty, Thickness.Zero),
            Setter.Create(ScrollViewer.ScrollBarTrackBrushProperty, tokens.SubtleFillSecondary),
            Setter.Create(ScrollViewer.ScrollBarThumbBrushProperty, tokens.TextFillTertiary),
            Setter.Create(ScrollViewer.ScrollBarThumbHoverBrushProperty, tokens.TextFillSecondary),
            Setter.Create(ScrollViewer.ScrollBarThumbDragBrushProperty, tokens.TextFillPrimary)));
}