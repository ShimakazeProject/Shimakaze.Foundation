using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Themes.Fluent;

using Window = Shimakaze.Foundation.Controls.Window;

namespace Shimakaze.Foundation.Example;

internal static class GalleryShellBuilder
{
    private static readonly (GalleryPage Page, string Title)[] CategoryMenuEntries =
    [
        (GalleryPage.Home, "总览首页"),
        (GalleryPage.Buttons, "按钮与开关"),
        (GalleryPage.Forms, "文本与表单"),
        (GalleryPage.Layouts, "布局与面板"),
        (GalleryPage.Navigation, "导航与容器"),
        (GalleryPage.Collections, "列表与集合"),
        (GalleryPage.Status, "状态与反馈"),
        (GalleryPage.Overlays, "浮层与弹窗"),
        (GalleryPage.MediaMotion, "媒体与动效"),
    ];

    public static MenuBar BuildMenuBar(
        Window window,
        NavigationView navView,
        Action<GalleryPage> navigateTo,
        AccentPreset[] accentPresets)
        => new()
        {
            Items =
            {
                new MenuBarItem() { Header = "文件" }.AddItems(
                    new MenuItem() { Header = "返回总览首页" }
                        .OnMenuClick(() => navigateTo(GalleryPage.Home)),
                    MenuItem.Separator(),
                    new MenuItem() { Header = "关闭窗口", InputGestureText = "Alt+F4" }
                        .OnMenuClick(window.Close)),
                new MenuBarItem() { Header = "分类" }.AddItems(
                    CategoryMenuEntries.Select(entry =>
                        new MenuItem() { Header = $"前往 · {entry.Title}" }
                            .OnMenuClick(() => navigateTo(entry.Page)))),
                new MenuBarItem() { Header = "主题" }
                    .AddItems(
                        new MenuItem() { Header = "深色主题 (Dark)" }
                            .OnMenuClick(static () => FluentTheme.SetTheme(ThemeVariant.Dark)),
                        new MenuItem() { Header = "浅色主题 (Light)" }
                            .OnMenuClick(static () => FluentTheme.SetTheme(ThemeVariant.Light)),
                        MenuItem.Separator())
                    .AddItems(accentPresets.Select(static preset =>
                        new MenuItem() { Header = $"强调色 · {preset.Name}" }
                            .OnMenuClick(() => FluentTheme.SetAccentColor(preset.Color)))),
                new MenuBarItem() { Header = "视图" }.AddItems(
                    new MenuItem() { Header = "展开 / 折叠侧边导航栏" }
                        .OnMenuClick(() => navView.IsPaneOpen = !navView.IsPaneOpen),
                    MenuItem.Separator(),
                    new MenuItem() { Header = "关于 Win11 Fluent Gallery" }
                        .Apply(item => item.Click += async (_, _) => await GalleryUiHelpers.ShowAboutDialogAsync(window))),
            },
        };

    public static UIElement BuildNavigationHeader(
        AccentPreset[] accentPresets,
        List<Action<FluentTokens>> themeUpdaters)
    {
        Grid headerGrid = new()
        {
            ColumnSpacing = 16,
            ColumnDefinitions =
            {
                new(GridLength.Star),
                new(GridLength.Auto),
            },
            Children =
            {
                new StackPanel()
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock() { TextWrapping = TextWrapping.Wrap }
                            .StyleClass("title")
                            .BindProperty(
                                TextBlock.TextProperty,
                                Binding.From<GalleryViewModel, string>(
                                    static vm => vm.PageTitle,
                                    nameof(GalleryViewModel.PageTitle))),
                        GalleryUiHelpers.CreateCaptionText(string.Empty)
                            .BindProperty(
                                TextBlock.TextProperty,
                                Binding.From<GalleryViewModel, string>(
                                    static vm => vm.PageSubtitle,
                                    nameof(GalleryViewModel.PageSubtitle))),
                    },
                }.Column(0),
                new Border()
                {
                    Padding = new(10, 6),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new StackPanel()
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new Button()
                            {
                                Padding = new(10, 5),
                                Content = new TextBlock() { Text = "深色" }.Ref(out var darkLabel),
                            }
                            .OnClick(static () => FluentTheme.SetTheme(ThemeVariant.Dark))
                            .Ref(out var darkBtn),
                            new Button()
                            {
                                Padding = new(10, 5),
                                Content = new TextBlock() { Text = "浅色" }.Ref(out var lightLabel),
                            }
                            .OnClick(static () => FluentTheme.SetTheme(ThemeVariant.Light))
                            .Ref(out var lightBtn),
                            new Separator()
                            {
                                Height = 20,
                                VerticalAlignment = VerticalAlignment.Center,
                            },
                            new StackPanel()
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 6,
                                VerticalAlignment = VerticalAlignment.Center,
                            }.AddChildren(accentPresets.Select(preset =>
                                new Button()
                                {
                                    Width = 24,
                                    Height = 24,
                                    Padding = Thickness.Zero,
                                    CornerRadius = new(12),
                                    Background = preset.Color,
                                    HoverBackground = preset.Color,
                                    PressedBackground = preset.Color,
                                    BorderThickness = 2,
                                }
                                .ToolTip($"强调色：{preset.Name}", 150)
                                .OnClick(() => FluentTheme.SetAccentColor(preset.Color))
                                .Apply(swatchBtn => themeUpdaters.Add(tokens =>
                                    swatchBtn.BorderBrush = tokens.AccentFillDefault == preset.Color
                                        ? tokens.TextFillPrimary
                                        : Color.Transparent)))),
                        },
                    },
                }
                .StyleClass("card")
                .Column(1),
            },
        };

        themeUpdaters.Add(tokens =>
        {
            bool isDark = tokens.Variant is ThemeVariant.Dark;
            darkBtn.StyleClass(isDark ? "accent" : "subtle");
            darkLabel.StyleClass(isDark ? "on-accent" : null);
            lightBtn.StyleClass(isDark ? "subtle" : "accent");
            lightLabel.StyleClass(isDark ? null : "on-accent");
        });

        return headerGrid;
    }
}