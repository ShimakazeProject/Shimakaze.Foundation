using System;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Markup;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class NavigationPage
{
    private static readonly (string Header, bool IsExpanded, string Content)[] ExpanderSpecs =
    [
        (
            "Fluent 2 设计系统与动态令牌",
            true,
            "通过 FluentTokens 定义层级表面（SolidBackground / Layer / Card / Acrylic Flyout）、"
            + "四态交互填充与立体高光描边，并在切换主题或强调色时自动派生对比度前景文本色。"),
        (
            "NativeAOT 零反射与保留模式渲染",
            false,
            "全部控件、样式选择器与强类型数据绑定均在编译期静态解析，零反射依赖，完整兼容 NativeAOT 与零运行时封送。"),
        (
            "跨平台窗口与图形后端",
            false,
            "同一套 UI 树代码可运行于 Win32、Cocoa、Wayland 与 X11 后端，由 Google Dawn / SkiaSharp 提供 GPU 加速合成。"),
    ];

    public static UIElement Build(NavigationView navView)
    {
        Expander[] expanders =
        [
            .. ExpanderSpecs.Select(static spec => new Expander()
            {
                Header = spec.Header,
                IsExpanded = spec.IsExpanded,
                Content = CreateWrappedText(spec.Content),
            }),
        ];

        var tabReadout = CreateCaptionText("当前选中选项卡：SelectedIndex = 0 · 概览");

        static string FormatPaneState(bool isOpen) => isOpen
            ? "当前 NavigationView 侧边栏状态：展开模式 (OpenPaneLength = 228)"
            : "当前 NavigationView 侧边栏状态：紧凑图标模式 (CompactPaneLength = 48)";

        var paneStateText = CreateCaptionText(FormatPaneState(navView.IsPaneOpen));

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：Expander 可折叠卡片 + 全部展开 / 全部折叠 ---
                CreateFluentCard(
                    "可折叠展开容器 (Expander · 支持程序化批量展开/折叠)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            new StackPanel()
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 10,
                                Children =
                                {
                                    CreateStyledButton("全部展开", "accent")
                                        .OnClick(() => Array.ForEach(expanders, static exp => exp.IsExpanded = true)),
                                    CreateStyledButton("全部折叠", null)
                                        .OnClick(() => Array.ForEach(expanders, static exp => exp.IsExpanded = false)),
                                },
                            },
                        },
                    }.AddChildren(expanders)),

                // --- 卡片 2：TabControl & TabItem（带实时 SelectedIndex 读数） ---
                CreateFluentCard(
                    "多页签容器 (TabControl / TabItem)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            tabReadout,
                            new TabControl()
                            {
                                Items =
                                {
                                    new()
                                    {
                                        Header = "概览",
                                        IsSelected = true,
                                        Content = new StackPanel()
                                        {
                                            Spacing = 8,
                                            Children =
                                            {
                                                CreateBodyStrongText("TabControl + TabItem 选项卡切换"),
                                                CreateWrappedText("支持顶部选项卡栏、圆角底部强调色指示条与按需挂载的页面内容，点击不同页签可即时切换。"),
                                            },
                                        },
                                    },
                                    new()
                                    {
                                        Header = "架构亮点",
                                        Content = new StackPanel()
                                        {
                                            Spacing = 8,
                                            Children =
                                            {
                                                CreateBodyStrongText("线程分离与按需重绘"),
                                                CreateWrappedText("UI 线程负责布局、输入与绘制指令录制，独立渲染线程负责回放与呈现；界面静止时 0% CPU 占用。"),
                                            },
                                        },
                                    },
                                    new()
                                    {
                                        Header = "键盘与交互",
                                        Content = new StackPanel()
                                        {
                                            Spacing = 8,
                                            Children =
                                            {
                                                CreateBodyStrongText("完整的桌面级交互体验"),
                                                CreateWrappedText("支持 Tab 焦点遍历、IME 输入法组合、剪贴板多格式读写、滚轮微调与上下文菜单。"),
                                            },
                                        },
                                    },
                                },
                            }.Apply(tc => tc.SelectionChanged += (_, e) =>
                            {
                                string header = e.NewItem is TabItem item ? item.Header : "无";
                                tabReadout.Text = $"当前选中选项卡：SelectedIndex = {e.NewIndex} · {header}";
                            }),
                        },
                    }),

                // --- 卡片 3：NavigationView 侧边导航栏状态与控制 ---
                CreateFluentCard(
                    "侧边导航视图 (NavigationView)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            CreateWrappedText(
                                "本展厅主壳层由 NavigationView 驱动，左侧支持 MenuItems 与 FooterMenuItems，"
                                + "并提供圆角强调色选中指示条与展开/紧凑双模式切换。"),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 12,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    CreateStyledButton("切换侧边导航栏展开 / 紧凑模式", "accent").OnClick(() =>
                                    {
                                        navView.IsPaneOpen = !navView.IsPaneOpen;
                                        paneStateText.Text = FormatPaneState(navView.IsPaneOpen);
                                    }),
                                    paneStateText,
                                },
                            },
                        },
                    }),

                // --- 卡片 4：MenuBar 概览与快捷操作提示 ---
                CreateFluentCard(
                    "顶部菜单栏 (MenuBar / MenuBarItem / MenuItem)",
                    new StackPanel()
                    {
                        Spacing = 8,
                        Children =
                        {
                            CreateWrappedText("窗口顶部挂载了完整的原生风格 MenuBar，支持悬停切换下拉菜单、分隔线与快捷键标注（InputGestureText）："),
                            CreateCaptionText("• 文件：快速返回总览首页，或使用 Alt+F4 关闭窗口"),
                            CreateCaptionText("• 分类：直接跳转至全部 9 个控件分类页面，并与左侧 NavigationView 保持同步"),
                            CreateCaptionText("• 主题：一键切换深色/浅色主题与 6 种 Win11 强调色预设"),
                            CreateCaptionText("• 视图：展开/折叠侧边导航栏，或打开“关于 Win11 Fluent Gallery”模态对话框"),
                        },
                    }),
            },
        });
    }
}