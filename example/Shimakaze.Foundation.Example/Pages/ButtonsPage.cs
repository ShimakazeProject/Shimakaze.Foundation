using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class ButtonsPage
{
    public static UIElement Build(
        GalleryViewModel viewModel,
        List<IDisposable> disposables)
    {
        var buttonStatus = CreateCaptionText("点击任意按钮观察 Fluent 四态交互反馈与日志更新");

        var toggleStatus = CreateCaptionText("当前状态：已选中按钮 = 开 · 未选中按钮 = 关");
        ToggleButton checkedToggleBtn = new()
        {
            IsChecked = true,
            Content = CreateOnAccentText("已选中 (Checked)").Ref(out var checkedToggleLabel),
        };
        ToggleButton uncheckedToggleBtn = new()
        {
            IsChecked = false,
            Content = new TextBlock() { Text = "未选中 (Unchecked)" }.Ref(out var uncheckedToggleLabel),
        };

        void UpdateToggleStatus()
        {
            string a = checkedToggleBtn.IsChecked ? "开" : "关";
            string b = uncheckedToggleBtn.IsChecked ? "开" : "关";
            toggleStatus.Text = $"当前状态：按钮 A = {a} · 按钮 B = {b}";
        }

        void SyncToggleVisual(TextBlock label, bool isChecked)
        {
            label.Text = isChecked ? "已选中 (Checked)" : "未选中 (Unchecked)";
            label.StyleClass(isChecked ? "on-accent" : null);
            UpdateToggleStatus();
        }

        var switchStatus = CreateCaptionText("实时状态：Fluent 动效 = 已开启 · 硬件垂直同步 = 已关闭");
        ToggleSwitch onSwitch = new()
        {
            Header = "启用 Fluent 动效与高刷新渲染",
            OnContent = "已开启",
            OffContent = "已关闭",
            IsOn = true,
        };
        ToggleSwitch offSwitch = new()
        {
            Header = "启用硬件垂直同步 (VSync)",
            OnContent = "已开启",
            OffContent = "已关闭",
            IsOn = false,
        };

        void UpdateSwitchStatus()
        {
            string s1 = onSwitch.IsOn ? "已开启" : "已关闭";
            string s2 = offSwitch.IsOn ? "已开启" : "已关闭";
            switchStatus.Text = $"实时状态：Fluent 动效 = {s1} · 硬件垂直同步 = {s2}";
        }

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：Button（Standard / Accent / Subtle / Disabled） ---
                CreateFluentCard(
                    "按钮 (Button · Standard / Accent / Subtle / Disabled)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 10,
                                Children =
                                {
                                    CreateStyledButton("标准按钮 (Standard)", null)
                                        .OnClick(() => buttonStatus.Text = "已触发：标准按钮 (Button)"),
                                    CreateStyledButton("强调主按钮 (Accent)", "accent")
                                        .OnClick(() => buttonStatus.Text = "已触发：强调主按钮 (StyleClass = \"accent\")"),
                                    CreateStyledButton("轻量化按钮 (Subtle)", "subtle")
                                        .OnClick(() => buttonStatus.Text = "已触发：轻量化按钮 (StyleClass = \"subtle\")"),
                                    CreateStyledButton("禁用按钮 (Disabled)", null)
                                        .Apply(static btn => btn.IsEnabled = false),
                                    CreateStyledButton("禁用强调按钮", "accent")
                                        .Apply(static btn => btn.IsEnabled = false),
                                },
                            },
                            buttonStatus,
                        },
                    }),

                // --- 卡片 2：ToggleButton（Checked / Unchecked / Disabled） ---
                CreateFluentCard(
                    "切换按钮 (ToggleButton · Checked / Unchecked / Disabled)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 10,
                                Children =
                                {
                                    checkedToggleBtn.OnCheckedChanged(isChecked => SyncToggleVisual(checkedToggleLabel, isChecked)),
                                    uncheckedToggleBtn.OnCheckedChanged(isChecked => SyncToggleVisual(uncheckedToggleLabel, isChecked)),
                                    new ToggleButton()
                                    {
                                        IsChecked = true,
                                        IsEnabled = false,
                                        Content = new TextBlock() { Text = "禁用切换按钮 (Disabled)" },
                                    },
                                },
                            },
                            toggleStatus,
                        },
                    }),

                // --- 卡片 3：RepeatButton（长按连发计数器） ---
                CreateFluentCard(
                    "长按连发按钮 (RepeatButton · Delay = 320ms / Interval = 65ms)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new StackPanel()
                            {
                                Orientation = Orientation.Horizontal,
                                Spacing = 14,
                                VerticalAlignment = VerticalAlignment.Center,
                                Children =
                                {
                                    new RepeatButton()
                                    {
                                        Delay = TimeSpan.FromMilliseconds(320),
                                        Interval = TimeSpan.FromMilliseconds(65),
                                        Content = new TextBlock() { Text = "－ 长按递减" },
                                    }
                                    .OnRepeatClick(viewModel.DecrementRepeat)
                                    .Apply(disposables.Add),
                                    new TextBlock()
                                    {
                                        VerticalAlignment = VerticalAlignment.Center,
                                        FontSize = 18,
                                    }
                                    .StyleClass("body-strong")
                                    .BindProperty(
                                        TextBlock.TextProperty,
                                        Binding.From<GalleryViewModel, int, string>(
                                            static vm => vm.RepeatCount,
                                            static count => $"当前计数：{count}",
                                            nameof(GalleryViewModel.RepeatCount))),
                                    new RepeatButton()
                                    {
                                        Delay = TimeSpan.FromMilliseconds(320),
                                        Interval = TimeSpan.FromMilliseconds(65),
                                        Content = CreateOnAccentText("＋ 长按递增"),
                                    }
                                    .StyleClass("accent")
                                    .OnRepeatClick(viewModel.IncrementRepeat)
                                    .Apply(disposables.Add),
                                },
                            },
                            CreateCaptionText("按住鼠标左键或空格键不放，经过 320ms 初始延迟后将以 65ms 间隔连续触发 Click 事件。"),
                        },
                    }),

                // --- 卡片 4：ToggleSwitch（On / Off / Disabled） ---
                CreateFluentCard(
                    "拨动开关 (ToggleSwitch · On / Off / Disabled)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new WrapPanel()
                            {
                                HorizontalSpacing = 28,
                                VerticalSpacing = 14,
                                Children =
                                {
                                    onSwitch
                                        .OnToggled(_ => UpdateSwitchStatus())
                                        .Apply(disposables.Add),
                                    offSwitch
                                        .OnToggled(_ => UpdateSwitchStatus())
                                        .Apply(disposables.Add),
                                    new ToggleSwitch()
                                    {
                                        Header = "只读策略开关 (Disabled)",
                                        OnContent = "强制开启",
                                        OffContent = "已关闭",
                                        IsOn = true,
                                        IsEnabled = false,
                                    }.Apply(disposables.Add),
                                },
                            },
                            switchStatus,
                        },
                    }),
            },
        });
    }
}