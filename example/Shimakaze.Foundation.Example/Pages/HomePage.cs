using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Themes.Fluent;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class HomePage
{
    private static readonly CategoryInfo[] Categories =
    [
        new(
            GalleryPage.Buttons,
            "■",
            "按钮与开关",
            "Button · ToggleButton · RepeatButton · ToggleSwitch",
            "标准/强调/轻量/禁用按钮、双态切换按钮、长按连发计数器与平滑滑动拨动开关。",
            0xFF0078D4),
        new(
            GalleryPage.Forms,
            "◆",
            "文本与表单",
            "TextBox · PasswordBox · NumberBox · CheckBox · RadioButton · Slider · ComboBox",
            "单行/多行/只读文本编辑、密码明文切换、步进数值框、复选/单选、滑块与下拉框。",
            0xFF8764B8),
        new(
            GalleryPage.Layouts,
            "□",
            "布局与面板",
            "StackPanel · Grid · GridSplitter · WrapPanel · Canvas · Border · ScrollViewer · Separator",
            "水平/垂直堆叠、可拖拽分割面板、响应式流式卡片、绝对坐标画布、投影边框与嵌套滚动。",
            0xFF10893E),
        new(
            GalleryPage.Navigation,
            ">",
            "导航与容器",
            "Expander · TabControl · TabItem · NavigationView · MenuBar",
            "可折叠展开卡片、带索引联动的多页签容器、侧边导航栏状态控制与顶部菜单栏说明。",
            0xFFF7630C),
        new(
            GalleryPage.Collections,
            "=",
            "列表与集合",
            "ItemsControl · ListView · ListViewItem · ObservableCollection · FuncDataTemplate",
            "编译期强类型数据模板标签列表，以及支持增删置顶与滚轮滚动的动态任务列表。",
            0xFFE3008C),
        new(
            GalleryPage.Status,
            "!",
            "状态与反馈",
            "ProgressBar · ProgressRing · InfoBar · ToolTip",
            "缓动与未知值进度条、旋转/确定进度环、带开关动效的四态语义横幅与浮层提示。",
            0xFF00B7C3),
        new(
            GalleryPage.Overlays,
            "○",
            "浮层与弹窗",
            "Popup · ContextMenu · Dialog",
            "四方位可切换的 In-App Acrylic 亚克力弹出层、右键上下文菜单与异步模态确认/自定义对话框。",
            0xFF4F6BED),
        new(
            GalleryPage.MediaMotion,
            "★",
            "媒体与动效",
            "Image · Bitmap · Rectangle · Ellipse · Line · Path · PropertyAnimation · PropertyTransition",
            "程序化位图 4 种缩放模式、SVG 矢量路径与线性/径向渐变，以及缓动动画与属性自动过渡。",
            0xFFD13438),
    ];

    public static UIElement Build(
        Action<GalleryPage> navigateTo,
        List<Action<FluentTokens>> themeUpdaters)
        => WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 欢迎 Hero 卡片 ---
                new Border()
                {
                    Padding = new(24, 20),
                    Child = new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new Border()
                            {
                                Width = 48,
                                Height = 4,
                                CornerRadius = new(2),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            }.Apply(bar => themeUpdaters.Add(tokens => bar.Background = tokens.AccentFillDefault)),
                            new TextBlock()
                            {
                                Text = "Shimakaze.Foundation · Win11 Fluent 2 Controls Gallery",
                                FontSize = 22,
                                TextWrapping = TextWrapping.Wrap,
                            },
                            CreateWrappedText(
                                "零反射 NativeAOT 跨平台保留模式 UI 展厅。涵盖 8 大控件分类、Fluent 2 明暗主题与 6 色强调色、"
                                + "In-App Acrylic 亚克力模糊、Elevation 立体边框与 Google Dawn / SkiaSharp 硬件加速渲染。"),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    CreateStyledButton("浏览按钮与开关", "accent")
                                        .OnClick(() => navigateTo(GalleryPage.Buttons)),
                                    CreateStyledButton("体验布局与分割面板", null)
                                        .OnClick(() => navigateTo(GalleryPage.Layouts)),
                                    CreateStyledButton("打开媒体与动效游乐场", "subtle")
                                        .OnClick(() => navigateTo(GalleryPage.MediaMotion)),
                                },
                            },
                        },
                    },
                }.StyleClass("card"),

                // --- 8 大分类可点击卡片网格 ---
                CreateFluentCard(
                    "全部控件分类（点击任意卡片直接跳转）",
                    new WrapPanel()
                    {
                        HorizontalSpacing = 14,
                        VerticalSpacing = 14,
                    }.AddChildren(Categories.Select(category =>
                        new Button()
                        {
                            Width = 310,
                            Padding = new(16, 14),
                            Content = new StackPanel()
                            {
                                Spacing = 10,
                                HorizontalAlignment = HorizontalAlignment.Stretch,
                                VerticalAlignment = VerticalAlignment.Top,
                                Children =
                                {
                                    new StackPanel()
                                    {
                                        Orientation = Orientation.Horizontal,
                                        Spacing = 12,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Children =
                                        {
                                            new Border()
                                            {
                                                Width = 36,
                                                Height = 36,
                                                CornerRadius = new(8),
                                                Background = Color.FromUInt32(category.AccentArgb),
                                                VerticalAlignment = VerticalAlignment.Center,
                                                Child = new TextBlock()
                                                {
                                                    Text = category.Glyph,
                                                    FontSize = 16,
                                                    Foreground = Color.White,
                                                    HorizontalAlignment = HorizontalAlignment.Center,
                                                    VerticalAlignment = VerticalAlignment.Center,
                                                },
                                            },
                                            new StackPanel()
                                            {
                                                Spacing = 2,
                                                VerticalAlignment = VerticalAlignment.Center,
                                                Children =
                                                {
                                                    CreateBodyStrongText(category.Title),
                                                    CreateCaptionText(category.ControlsSummary),
                                                },
                                            },
                                        },
                                    },
                                    CreateWrappedText(category.Description),
                                },
                            },
                        }.OnClick(() => navigateTo(category.Page))))),
            },
        });
}