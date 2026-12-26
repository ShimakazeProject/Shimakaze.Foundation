using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation;
using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Example;
using Shimakaze.Foundation.Example.Pages;
using Shimakaze.Foundation.Graphics.Windowing;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Themes.Fluent;
using Shimakaze.Foundation.Windowing;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

using Window = Shimakaze.Foundation.Controls.Window;

var preferredBackend = (args is { Length: > 0 } ? args[0].Trim().ToLowerInvariant() : null) switch
{
    "win32" => WindowingBackend.Win32,
    "cocoa" => WindowingBackend.Cocoa,
    "wayland" => WindowingBackend.Wayland,
    "x" or "x11" => WindowingBackend.X11,
    _ => WindowingBackend.Auto,
};

Application.Initialize(preferredBackend);
using UiApplication app = new(WindowGraphicsExtensions.CreateGraphicsSurface);
using var sampleBitmap = CreateProceduralBitmap(256, 160);
using var starGeometry = PathGeometry.Parse("M 50,5 L 63,36 L 97,39 L 71,61 L 79,95 L 50,77 L 21,95 L 29,61 L 3,39 L 37,36 Z");
using var heartGeometry = PathGeometry.Parse("M 50,88 C 50,88 10,62 10,34 C 10,18 22,8 35,8 C 43,8 48,13 50,18 C 52,13 57,8 65,8 C 78,8 90,18 90,34 C 90,62 50,88 50,88 Z");

AccentPreset[] accentPresets =
[
    new("Win11 蓝", Color.FromUInt32(0xFF0078D4)),
    new("极光紫", Color.FromUInt32(0xFF8764B8)),
    new("翡翠绿", Color.FromUInt32(0xFF10893E)),
    new("琥珀橙", Color.FromUInt32(0xFFF7630C)),
    new("玫瑰红", Color.FromUInt32(0xFFE3008C)),
    new("青碧色", Color.FromUInt32(0xFF00B7C3)),
];

List<IDisposable> disposables = [];
List<Action<FluentTokens>> themeUpdaters = [];
try
{
    GalleryViewModel viewModel = new();

    using Window window = new()
    {
        Title = "Shimakaze.Foundation - Win11 Fluent Gallery",
        Width = 1280,
        Height = 820,
        MinWidth = 940,
        MinHeight = 640,
        DataContext = viewModel,
    };

    using var fluentScope = FluentTheme.Apply(window, ThemeVariant.Dark);

    // 1. 构建 NavigationView 导航项（仅使用 Windows 通用安全字符，避免缺字方块）
    (GalleryPage Page, string Glyph, string Title)[] navSpecs =
    [
        (GalleryPage.Home, "●", "总览首页"),
        (GalleryPage.Buttons, "■", "按钮与开关"),
        (GalleryPage.Forms, "◆", "文本与表单"),
        (GalleryPage.Layouts, "□", "布局与面板"),
        (GalleryPage.Navigation, ">", "导航与容器"),
        (GalleryPage.Collections, "=", "列表与集合"),
        (GalleryPage.Status, "!", "状态与反馈"),
        (GalleryPage.Overlays, "○", "浮层与弹窗"),
        (GalleryPage.MediaMotion, "★", "媒体与动效"),
    ];

    (GalleryPage Page, NavigationViewItem Item)[] navEntries =
    [
        .. navSpecs.Select(static spec => (
            spec.Page,
            new NavigationViewItem()
            {
                IconGlyph = spec.Glyph,
                Content = spec.Title,
                Tag = spec.Page,
                IsSelected = spec.Page is GalleryPage.Home,
            })),
    ];

    Dictionary<GalleryPage, NavigationViewItem> pageNavMap = navEntries.ToDictionary(
        static entry => entry.Page,
        static entry => entry.Item);

    NavigationView navView = new NavigationView()
    {
        OpenPaneLength = 228,
        CompactPaneLength = 48,
        IsPaneOpen = true,
        Header = GalleryShellBuilder.BuildNavigationHeader(accentPresets, themeUpdaters),
        FooterMenuItems =
        {
            new NavigationViewItem()
            {
                IconGlyph = "i",
                Content = "关于 Gallery",
            }.Ref(out var navAboutFooterItem),
        },
    }.Apply(nv =>
    {
        Array.ForEach(navEntries, entry => nv.MenuItems.Add(entry.Item));
        nv.SelectionChanged += (_, e) =>
        {
            if (e.NewItem is NavigationViewItem { Tag: GalleryPage page })
                viewModel.SelectPage(page);
        };
    });

    void NavigateTo(GalleryPage targetPage)
    {
        viewModel.SelectPage(targetPage);
        if (pageNavMap.TryGetValue(targetPage, out var item))
            navView.SelectedItem = item;
    }

    navAboutFooterItem.Click += async (_, _) =>
    {
        if (pageNavMap.TryGetValue(viewModel.ActivePage, out var activeNavItem))
            navView.SelectedItem = activeNavItem;

        await ShowAboutDialogAsync(window);
    };

    // 2. 创建 9 个分类展厅页面并绑定可见性
    (GalleryPage Page, UIElement Element)[] galleryPages =
    [
        (GalleryPage.Home, HomePage.Build(NavigateTo, themeUpdaters)),
        (GalleryPage.Buttons, ButtonsPage.Build(viewModel, disposables)),
        (GalleryPage.Forms, FormsPage.Build(disposables)),
        (GalleryPage.Layouts, LayoutsPage.Build(themeUpdaters)),
        (GalleryPage.Navigation, NavigationPage.Build(navView)),
        (GalleryPage.Collections, CollectionsPage.Build(viewModel)),
        (GalleryPage.Status, StatusPage.Build(viewModel)),
        (GalleryPage.Overlays, OverlaysPage.Build(window, viewModel)),
        (GalleryPage.MediaMotion, MediaMotionPage.Build(
            viewModel,
            sampleBitmap,
            starGeometry,
            heartGeometry,
            disposables,
            themeUpdaters)),
    ];

    navView.Content = new Grid().AddChildren(
        galleryPages.Select(static entry => BindPageVisibility(entry.Element, entry.Page)));

    // 3. 组装主窗口壳层（MenuBar + NavigationView + 底部状态栏）
    window.Content = new Grid()
    {
        RowDefinitions =
        {
            new(GridLength.Auto),
            new(GridLength.Star),
            new(GridLength.Auto),
        },
        Children =
        {
            GalleryShellBuilder.BuildMenuBar(window, navView, NavigateTo, accentPresets).Row(0),
            navView.Row(1),
            new Border()
            {
                BorderThickness = 1,
                Padding = new(16, 6),
                Child = CreateCaptionText(string.Empty).BindProperty(
                    TextBlock.TextProperty,
                    Binding.From<GalleryViewModel, string>(
                        static vm => vm.StatusText,
                        nameof(GalleryViewModel.StatusText))),
            }
            .Row(2)
            .Apply(statusBar => themeUpdaters.Add(tokens =>
            {
                statusBar.Background = tokens.SolidBackgroundFillSecondary;
                statusBar.BorderBrush = tokens.DividerStrokeDefault;
            })),
        },
    };

    // 4. 订阅 FluentTheme.ThemeChanged 以同步所有控件配色
    void ApplyThemeToAll(FluentTokens tokens)
    {
        viewModel.UpdateThemeInfo(tokens.Variant);
        foreach (var updater in themeUpdaters)
            updater(tokens);
    }

    void OnFluentThemeChanged(object? _, FluentTokens tokens) => ApplyThemeToAll(tokens);
    FluentTheme.ThemeChanged += OnFluentThemeChanged;
    disposables.Add(new DelegateDisposable(() => FluentTheme.ThemeChanged -= OnFluentThemeChanged));

    ApplyThemeToAll(FluentTheme.CurrentTokens);

    app.Run(window);
}
finally
{
    for (int i = disposables.Count - 1; i >= 0; i--)
        disposables[i].Dispose();
}