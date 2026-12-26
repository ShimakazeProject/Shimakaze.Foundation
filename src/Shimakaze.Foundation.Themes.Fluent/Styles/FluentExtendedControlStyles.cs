using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Themes.Fluent.Styles;

/// <summary>
/// 为扩展表单、导航、通知与容器控件构建 Fluent 2 样式与状态触发器集合。
/// </summary>
internal static class FluentExtendedControlStyles
{
    internal static void AddStyles(
        StyleCollection styles,
        FluentTokens tokens)
    {
        AddToggleButtonStyles(styles, tokens);
        AddToggleSwitchStyles(styles, tokens);
        AddRepeatButtonStyles(styles, tokens);
        AddPasswordBoxStyles(styles, tokens);
        AddNumberBoxStyles(styles, tokens);
        AddSeparatorStyles(styles, tokens);
        AddExpanderStyles(styles, tokens);
        AddTabStyles(styles, tokens);
        AddGridSplitterStyles(styles, tokens);
        AddNavigationViewStyles(styles, tokens);
        AddInfoBarStyles(styles, tokens);
        AddMenuBarStyles(styles, tokens);
        AddProgressRingStyles(styles, tokens);
    }

    private static void AddToggleButtonStyles(
        StyleCollection styles,
        FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<ToggleButton>(),
            Setter.Create(Button.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(Button.HoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(Button.PressedBackgroundProperty, tokens.ControlFillTertiary),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(Button.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(Button.BorderThicknessProperty, 1.0),
            Setter.Create(Button.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(Button.PaddingProperty, new Thickness(12, 6)),
            Setter.Create(ToggleButton.CheckedBackgroundProperty, tokens.AccentFillDefault),
            Setter.Create(ToggleButton.CheckedHoverBackgroundProperty, tokens.AccentFillSecondary),
            Setter.Create(ToggleButton.CheckedPressedBackgroundProperty, tokens.AccentFillTertiary)));

        styles.Add(new(
            StyleSelector.OfType<ToggleButton>(
                trigger: static e => e is ToggleButton { IsChecked: true }),
            Setter.Create(Button.BorderBrushProperty, null),
            Setter.Create(Button.BorderThicknessProperty, 0.0),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.AccentFillDisabled)));
    }

    private static void AddToggleSwitchStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<ToggleSwitch>(),
            Setter.Create(ToggleSwitch.TrackOnBrushProperty, tokens.AccentFillDefault),
            Setter.Create(ToggleSwitch.TrackOffBrushProperty, Color.Transparent),
            Setter.Create(ToggleSwitch.TrackBorderBrushProperty, tokens.ControlStrokeSecondary),
            Setter.Create(ToggleSwitch.KnobBrushProperty, tokens.TextFillSecondary),
            Setter.Create(ToggleSwitch.ForegroundProperty, tokens.TextFillPrimary)));

        styles.Add(new(
            StyleSelector.OfType<ToggleSwitch>(
                trigger: static e => e is ToggleSwitch { IsOn: true }),
            Setter.Create(ToggleSwitch.KnobBrushProperty, tokens.TextOnAccentPrimary)));

        styles.Add(new(
            StyleSelector.OfType<ToggleSwitch>(
                trigger: static e => e is ToggleSwitch { IsOn: false, IsEnabled: true, IsPointerOver: true }),
            Setter.Create(ToggleSwitch.TrackOffBrushProperty, tokens.SubtleFillSecondary),
            Setter.Create(ToggleSwitch.KnobBrushProperty, tokens.TextFillPrimary)));

        styles.Add(new(
            StyleSelector.OfType<ToggleSwitch>(
                trigger: static e => e is ToggleSwitch { IsOn: true, IsEnabled: true, IsPointerOver: true }),
            Setter.Create(ToggleSwitch.TrackOnBrushProperty, tokens.AccentFillSecondary)));

        styles.Add(new(
            StyleSelector.OfType<ToggleSwitch>(trigger: static e => !e.IsEnabled),
            Setter.Create(ToggleSwitch.TrackOnBrushProperty, tokens.AccentFillDisabled),
            Setter.Create(ToggleSwitch.TrackOffBrushProperty, Color.Transparent),
            Setter.Create(ToggleSwitch.TrackBorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(ToggleSwitch.KnobBrushProperty, tokens.TextFillDisabled),
            Setter.Create(ToggleSwitch.ForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddRepeatButtonStyles(
        StyleCollection styles,
        FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<RepeatButton>(),
            Setter.Create(Button.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(Button.HoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(Button.PressedBackgroundProperty, tokens.ControlFillTertiary),
            Setter.Create(Button.DisabledBackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(Button.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(Button.BorderThicknessProperty, 1.0),
            Setter.Create(Button.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(Button.PaddingProperty, new Thickness(12, 6))));

    private static void AddPasswordBoxStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<PasswordBox>(),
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
            StyleSelector.OfType<PasswordBox>(
                trigger: static e => e.IsPointerOver
                    && !e.IsFocused
                    && e.IsEnabled),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillSecondary)));

        styles.Add(new(
            StyleSelector.OfType<PasswordBox>(trigger: static e => e.IsFocused),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillInputActive)));

        styles.Add(new(
            StyleSelector.OfType<PasswordBox>(trigger: static e => !e.IsEnabled),
            Setter.Create(TextBox.BackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(TextBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(TextBox.ForegroundProperty, tokens.TextFillDisabled),
            Setter.Create(TextBox.PlaceholderForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddNumberBoxStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<NumberBox>(),
            Setter.Create(NumberBox.BackgroundProperty, tokens.ControlFillDefault),
            Setter.Create(NumberBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(NumberBox.FocusedBorderBrushProperty, tokens.AccentFillDefault),
            Setter.Create(NumberBox.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(NumberBox.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(NumberBox.AccentLineThicknessProperty, 2.0)));

        styles.Add(new(
            StyleSelector.OfType<NumberBox>(
                trigger: static e => e.IsPointerOver
                    && !e.IsFocused
                    && e.IsEnabled),
            Setter.Create(NumberBox.BackgroundProperty, tokens.ControlFillSecondary)));

        styles.Add(new(
            StyleSelector.OfType<NumberBox>(
                trigger: static e => e.IsFocused
                    && e.IsEnabled),
            Setter.Create(NumberBox.BackgroundProperty, tokens.ControlFillInputActive)));

        styles.Add(new(
            StyleSelector.OfType<NumberBox>(trigger: static e => !e.IsEnabled),
            Setter.Create(NumberBox.BackgroundProperty, tokens.ControlFillDisabled),
            Setter.Create(NumberBox.BorderBrushProperty, tokens.ControlStrokeDefault),
            Setter.Create(NumberBox.ForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddSeparatorStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<Separator>(),
            Setter.Create(Separator.StrokeProperty, tokens.DividerStrokeDefault),
            Setter.Create(Separator.ThicknessProperty, 1.0)));

    private static void AddExpanderStyles(
        StyleCollection styles,
        FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<Expander>(),
            Setter.Create(Expander.HeaderBackgroundProperty, tokens.CardBackgroundFillDefault),
            Setter.Create(Expander.HeaderHoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(Expander.ContentBackgroundProperty, tokens.CardBackgroundFillSecondary),
            Setter.Create(Expander.BorderBrushProperty, tokens.CardStrokeDefault),
            Setter.Create(Expander.BorderThicknessProperty, 1.0),
            Setter.Create(Expander.CornerRadiusProperty, tokens.CardCornerRadius),
            Setter.Create(Expander.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(Expander.PaddingProperty, new Thickness(14, 12)),
            Setter.Create(Expander.FontSizeProperty, 14.0)));

        styles.Add(new(
            StyleSelector.OfType<Expander>(trigger: static e => !e.IsEnabled),
            Setter.Create(Expander.ForegroundProperty, tokens.TextFillDisabled)));
    }

    private static void AddTabStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<TabControl>(),
            Setter.Create(TabControl.TabStripBackgroundProperty, tokens.SolidBackgroundFillSecondary),
            Setter.Create(TabControl.SelectedTabBackgroundProperty, tokens.LayerFillDefault),
            Setter.Create(TabControl.AccentBrushProperty, tokens.AccentFillDefault),
            Setter.Create(TabControl.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(TabControl.BorderBrushProperty, tokens.CardStrokeDefault),
            Setter.Create(TabControl.CornerRadiusProperty, tokens.CardCornerRadius),
            Setter.Create(TabControl.PaddingProperty, new Thickness(12))));

        styles.Add(new(
            StyleSelector.OfType<TabItem>(),
            Setter.Create(TabItem.FontSizeProperty, 14.0),
            Setter.Create(TabItem.PaddingProperty, new Thickness(14, 8))));
    }

    private static void AddGridSplitterStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<GridSplitter>(),
            Setter.Create(GridSplitter.BackgroundProperty, tokens.DividerStrokeDefault),
            Setter.Create(GridSplitter.HoverBackgroundProperty, tokens.ControlFillSecondary),
            Setter.Create(GridSplitter.DragBackgroundProperty, tokens.AccentFillDefault),
            Setter.Create(GridSplitter.GripBrushProperty, tokens.TextFillTertiary),
            Setter.Create(GridSplitter.DragGripBrushProperty, tokens.TextOnAccentPrimary)));

    private static void AddNavigationViewStyles(StyleCollection styles, FluentTokens tokens)
    {
        styles.Add(new(
            StyleSelector.OfType<NavigationView>(),
            Setter.Create(NavigationView.PaneBackgroundProperty, tokens.SolidBackgroundFillSecondary),
            Setter.Create(NavigationView.ContentBackgroundProperty, tokens.LayerFillDefault),
            Setter.Create(NavigationView.SelectedItemBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(NavigationView.HoverItemBackgroundProperty, tokens.SubtleFillTertiary),
            Setter.Create(NavigationView.ActiveIndicatorBrushProperty, tokens.AccentFillDefault),
            Setter.Create(NavigationView.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(NavigationView.BorderBrushProperty, tokens.DividerStrokeDefault)));

        styles.Add(new(
            StyleSelector.OfType<NavigationViewItem>(),
            Setter.Create(NavigationViewItem.FontSizeProperty, 14.0)));
    }

    private static void AddInfoBarStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<InfoBar>(),
            Setter.Create(InfoBar.CornerRadiusProperty, tokens.ControlCornerRadius),
            Setter.Create(InfoBar.PaddingProperty, new Thickness(14, 12)),
            Setter.Create(InfoBar.ForegroundProperty, tokens.TextFillPrimary)));

    private static void AddMenuBarStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<MenuBar>(),
            Setter.Create(MenuBar.BackgroundProperty, tokens.SolidBackgroundFillSecondary),
            Setter.Create(MenuBar.HoverBackgroundProperty, tokens.SubtleFillSecondary),
            Setter.Create(MenuBar.ForegroundProperty, tokens.TextFillPrimary),
            Setter.Create(MenuBar.BorderBrushProperty, tokens.DividerStrokeDefault)));

    private static void AddProgressRingStyles(StyleCollection styles, FluentTokens tokens)
        => styles.Add(new(
            StyleSelector.OfType<ProgressRing>(),
            Setter.Create(ProgressRing.ForegroundProperty, tokens.AccentFillDefault),
            Setter.Create(ProgressRing.TrackBrushProperty, tokens.ControlFillDefault)));
}