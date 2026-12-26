using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Themes.Fluent;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

using Window = Shimakaze.Foundation.Controls.Window;

namespace Shimakaze.Foundation.Example.Pages;

internal static class OverlaysPage
{
    private static readonly PlacementMode[] PopupPlacements =
    [
        PlacementMode.Bottom,
        PlacementMode.Top,
        PlacementMode.Left,
        PlacementMode.Right,
    ];

    public static UIElement Build(Window window, GalleryViewModel viewModel)
    {
        var popupStatus = CreateCaptionText("当前弹出方位：Bottom（点击下方按钮切换 Popup 显示）");
        var contextReadout = CreateCaptionText("右键菜单日志：尚未触发任何菜单项");
        var dialogReadout = CreateCaptionText("对话框结果：等待触发模态对话框");

        Popup popup = new Popup()
        {
            PlacementMode = PlacementMode.Bottom,
            VerticalOffset = 6,
            HorizontalOffset = 0,
            IsLightDismissEnabled = true,
            ShowArrow = true,
            Child = new Border()
            {
                Padding = new(16),
                Width = 280,
                BoxShadow = new BoxShadow(0, 10, 24, Color.FromUInt32(0x66000000)),
                Child = new StackPanel()
                {
                    Spacing = 8,
                    Children =
                    {
                        CreateBodyStrongText("Fluent 亚克力弹出层 (flyout)"),
                        CreateWrappedText("通过 StyleClass = \"flyout\" 与 BoxShadow 获得 In-App Acrylic 高斯模糊与柔和投影；点击外部区域自动轻量关闭。"),
                    },
                },
            }.StyleClass("flyout"),
        }.Apply(p => p.Closed += (_, _) => popupStatus.Text = $"Popup 已关闭（当前方位：{p.PlacementMode}）");

        (PlacementMode Mode, Button Btn, TextBlock Label)[] modeButtons = [];
        modeButtons =
        [
            .. PopupPlacements.Select(mode =>
            {
                bool initiallyActive = mode is PlacementMode.Bottom;
                var label = new TextBlock() { Text = mode.ToString() }
                    .StyleClass(initiallyActive ? "on-accent" : null);
                var btn = new Button()
                {
                    Padding = new(10, 5),
                    Content = label,
                }
                .StyleClass(initiallyActive ? "accent" : null)
                .OnClick(() =>
                {
                    popup.IsOpen = false;
                    popup.PlacementMode = mode;
                    popup.HorizontalOffset = mode switch
                    {
                        PlacementMode.Left => -6,
                        PlacementMode.Right => 6,
                        _ => 0,
                    };
                    popup.VerticalOffset = mode switch
                    {
                        PlacementMode.Top => -6,
                        PlacementMode.Bottom => 6,
                        _ => 0,
                    };

                    foreach (var (m, b, l) in modeButtons)
                    {
                        bool active = m == mode;
                        b.StyleClass(active ? "accent" : null);
                        l.StyleClass(active ? "on-accent" : null);
                    }

                    popupStatus.Text = $"已切换弹出方位：{mode}（点击按钮打开 Popup 查看效果）";
                });
                return (mode, btn, label);
            }),
        ];

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：Popup（Fluent "flyout" In-App Acrylic + BoxShadow + 方位选择器） ---
                CreateFluentCard(
                    "亚克力弹出层 (Popup · StyleClass = \"flyout\" + PlacementMode)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            popupStatus,
                            new WrapPanel()
                            {
                                HorizontalSpacing = 12,
                                VerticalSpacing = 10,
                                Children =
                                {
                                    new WrapPanel()
                                    {
                                        HorizontalSpacing = 8,
                                        VerticalSpacing = 8,
                                    }.AddChildren(modeButtons.Select(static entry => entry.Btn)),
                                    new CheckBox()
                                    {
                                        IsChecked = true,
                                        Content = new TextBlock() { Text = "显示指向尖角 (ShowArrow)" },
                                    }.OnChanged(isChecked => popup.ShowArrow = isChecked),
                                    CreateStyledButton("打开 / 关闭 Acrylic Popup", "accent")
                                        .Apply(btn => popup.PlacementTarget = btn)
                                        .OnClick(() =>
                                        {
                                            popup.IsOpen = !popup.IsOpen;
                                            popupStatus.Text = popup.IsOpen
                                                ? $"Popup 已打开（方位：{popup.PlacementMode}）"
                                                : $"Popup 已关闭（当前方位：{popup.PlacementMode}）";
                                        }),
                                },
                            },
                        },
                    }),

                // --- 卡片 2：ContextMenu（右键目标区域 + 分隔线 + 点击回显） ---
                CreateFluentCard(
                    "右键上下文菜单 (ContextMenu / MenuItem)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            contextReadout,
                            new Border()
                            {
                                Padding = new(24, 20),
                                Child = CreateWrappedText("在此区域内点击鼠标右键，弹出 Fluent 风格 ContextMenu 上下文菜单（含快捷键提示与分隔线）。"),
                            }
                            .StyleClass("surface")
                            .WithContextMenu(new ContextMenu()
                            {
                                Items =
                                {
                                    new MenuItem() { Header = "复制选中内容", InputGestureText = "Ctrl+C" }
                                        .OnMenuClick(() => contextReadout.Text = "右键菜单日志：已点击「复制选中内容」(Ctrl+C)"),
                                    new MenuItem() { Header = "粘贴到此处", InputGestureText = "Ctrl+V" }
                                        .OnMenuClick(() => contextReadout.Text = "右键菜单日志：已点击「粘贴到此处」(Ctrl+V)"),
                                    new MenuItem() { Header = "刷新视图", InputGestureText = "F5" }
                                        .OnMenuClick(() => contextReadout.Text = "右键菜单日志：已点击「刷新视图」(F5)"),
                                    MenuItem.Separator(),
                                    new MenuItem() { Header = "清空日志" }
                                        .OnMenuClick(() => contextReadout.Text = "右键菜单日志：已清空"),
                                },
                            }),
                        },
                    }),

                // --- 卡片 3：Dialog（异步确认对话框 + 自定义内容对话框） ---
                CreateFluentCard(
                    "异步模态对话框 (Dialog · ShowAsync)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            dialogReadout,
                            new WrapPanel()
                            {
                                HorizontalSpacing = 12,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    CreateStyledButton("打开异步确认对话框", "accent").Apply(btn => btn.Click += async (_, _) =>
                                    {
                                        Dialog dialog = new()
                                        {
                                            Title = "确认执行操作",
                                            PrimaryButtonText = "确认",
                                            SecondaryButtonText = "取消",
                                            Content = CreateWrappedText(
                                                $"当前活动页面：{viewModel.PageTitle}\n"
                                                + $"当前主题：{FluentTheme.CurrentVariant}\n"
                                                + "点击按钮后，ShowAsync(window) 将异步返回用户的确认结果。"),
                                        };

                                        bool accepted = await dialog.ShowAsync(window);
                                        dialogReadout.Text = accepted
                                            ? "确认对话框结果：返回 true（用户点击了“确认”）"
                                            : "确认对话框结果：返回 false（用户取消了操作）";
                                    }),
                                    CreateStyledButton("打开自定义内容对话框", null).Apply(btn => btn.Click += async (_, _) =>
                                    {
                                        Dialog customDialog = new()
                                        {
                                            Title = "自定义内容模态对话框",
                                            PrimaryButtonText = "应用配置",
                                            SecondaryButtonText = "关闭",
                                            Content = new StackPanel()
                                            {
                                                Spacing = 10,
                                                Children =
                                                {
                                                    CreateWrappedText("Dialog.Content 可承载任意复合 UIElement 子树，包括表单控件、状态提示与列表。"),
                                                    new InfoBar()
                                                    {
                                                        Severity = InfoBarSeverity.Informational,
                                                        Title = "提示",
                                                        Message = "对话框显示期间会通过 OverlayLayer 遮罩阻断底层交互。",
                                                    },
                                                    new CheckBox()
                                                    {
                                                        IsChecked = true,
                                                        Content = new TextBlock() { Text = "记住本次首选项设置" },
                                                    }.Ref(out var rememberCheck),
                                                },
                                            },
                                        };

                                        bool applied = await customDialog.ShowAsync(window);
                                        string rememberText = rememberCheck.IsChecked ? "已勾选记住设置" : "未勾选记住设置";
                                        dialogReadout.Text = applied
                                            ? $"自定义对话框结果：已应用配置（{rememberText}）"
                                            : "自定义对话框结果：用户关闭了对话框";
                                    }),
                                },
                            },
                        },
                    }),
            },
        });
    }
}