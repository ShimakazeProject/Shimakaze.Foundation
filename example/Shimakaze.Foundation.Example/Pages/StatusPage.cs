using System;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class StatusPage
{
    private static readonly double[] ProgressPresets = [0.0, 35.0, 70.0, 100.0];

    public static UIElement Build(GalleryViewModel viewModel)
    {
        InfoBar[] infoBars =
        [
            new()
            {
                Severity = InfoBarSeverity.Informational,
                Title = "信息提示 (Informational)",
                Message = "Fluent 2 视觉令牌已加载，可在右上角随时切换深色/浅色主题与 6 种强调色。",
            },
            new()
            {
                Severity = InfoBarSeverity.Success,
                Title = "操作成功 (Success)",
                Message = "Dawn WebGPU 图形表面与 SkiaSharp 保留模式渲染管线初始化完成。",
            },
            new()
            {
                Severity = InfoBarSeverity.Warning,
                Title = "注意事项 (Warning)",
                Message = "部分提示横幅可点击右侧关闭按钮隐藏，点击上方按钮可一键恢复显示。",
            },
            new()
            {
                Severity = InfoBarSeverity.Error,
                Title = "错误示例 (Error)",
                Message = "模拟非阻塞错误通知：不会打断当前输入焦点，并支持多行自动换行。",
            },
        ];

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：ProgressBar（滑块联动 + 0% / 35% / 70% / 100% 预设按钮） ---
                CreateFluentCard(
                    "进度指示器 (ProgressBar 缓动/未知值 + ProgressRing)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            CreateCaptionText(string.Empty).BindProperty(
                                TextBlock.TextProperty,
                                Binding.From<GalleryViewModel, double, string>(
                                    static vm => vm.ProgressValue,
                                    static v => $"当前进度：{v:0}%（拖动滑块或点击下方预设按钮实时更新）",
                                    nameof(GalleryViewModel.ProgressValue))),
                            new ProgressBar()
                            {
                                Minimum = 0,
                                Maximum = 100,
                                Height = 10,
                            }
                            .BindProperty(
                                ProgressBar.ValueProperty,
                                Binding.From<GalleryViewModel, double>(
                                    static vm => vm.ProgressValue,
                                    nameof(GalleryViewModel.ProgressValue)))
                            .Ref(out var progressBar),
                            new CheckBox()
                            {
                                Content = new TextBlock() { Text = "未知值模式 (IsIndeterminate)" },
                            }.OnChanged(isChecked => progressBar.IsIndeterminate = isChecked),
                            new Slider()
                            {
                                Minimum = 0,
                                Maximum = 100,
                                StepFrequency = 1,
                            }.BindProperty(
                                Slider.ValueProperty,
                                Binding.From<GalleryViewModel, double>(
                                    static vm => vm.ProgressValue,
                                    nameof(GalleryViewModel.ProgressValue),
                                    static (vm, value) => vm.ProgressValue = value,
                                    BindingMode.TwoWay)),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 8,
                            }.AddChildren(ProgressPresets.Select(target =>
                                CreateStyledButton($"{target:0}%", target is 100.0 ? "accent" : null)
                                    .OnClick(() => viewModel.ProgressValue = target))),
                            new Separator(),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 24,
                                VerticalSpacing = 12,
                                Children =
                                {
                                    new StackPanel()
                                    {
                                        Orientation = Orientation.Horizontal,
                                        Spacing = 10,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Children =
                                        {
                                            new ProgressRing()
                                            {
                                                IsIndeterminate = true,
                                                IsActive = true,
                                                RingSize = 36,
                                            }.Ref(out var indeterminateRing),
                                            CreateCaptionText("ProgressRing（未知值旋转）"),
                                        },
                                    },
                                    new StackPanel()
                                    {
                                        Orientation = Orientation.Horizontal,
                                        Spacing = 10,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Children =
                                        {
                                            new ProgressRing()
                                            {
                                                IsIndeterminate = false,
                                                Minimum = 0,
                                                Maximum = 100,
                                                RingSize = 36,
                                            }.BindProperty(
                                                ProgressRing.ValueProperty,
                                                Binding.From<GalleryViewModel, double>(
                                                    static vm => vm.ProgressValue,
                                                    nameof(GalleryViewModel.ProgressValue))),
                                            CreateCaptionText("ProgressRing（确定进度联动）"),
                                        },
                                    },
                                    new CheckBox()
                                    {
                                        IsChecked = true,
                                        Content = new TextBlock() { Text = "激活未知值圆环 (IsActive)" },
                                    }.OnChanged(isChecked => indeterminateRing.IsActive = isChecked),
                                },
                            },
                        },
                    }),

                // --- 卡片 2：InfoBar（4 种严重级别 + 重新打开全部按钮） ---
                CreateFluentCard(
                    "应用内语义横幅 (InfoBar · 4 种严重级别)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            CreateStyledButton("重新打开全部 InfoBar", "accent")
                                .OnClick(() => Array.ForEach(infoBars, static bar => bar.IsOpen = true)),
                        },
                    }.AddChildren(infoBars)),

                // --- 卡片 3：ToolTip（自定义延迟 + 富 UIElement 提示） ---
                CreateFluentCard(
                    "工具提示 (ToolTip · 自定义延迟与富 UIElement 内容)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            CreateCaptionText("将鼠标指针悬停在下方按钮上，体验不同延迟与自定义内容浮层。"),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 12,
                                VerticalSpacing = 10,
                                Children =
                                {
                                    CreateStyledButton("悬停：快速文本提示 (100ms)", null)
                                        .ToolTip("这是一个 100ms 延迟触发的 Fluent 文本工具提示", 100),
                                    CreateStyledButton("悬停：较慢文本提示 (600ms)", null)
                                        .ToolTip("ShowDelayMs = 600ms，适合避免快速划过时频繁弹出提示", 600),
                                    CreateStyledButton("悬停：富 UIElement 提示", "accent")
                                        .ToolTip(
                                            new StackPanel()
                                            {
                                                Spacing = 6,
                                                Children =
                                                {
                                                    new StackPanel()
                                                    {
                                                        Orientation = Orientation.Horizontal,
                                                        Spacing = 8,
                                                        VerticalAlignment = VerticalAlignment.Center,
                                                        Children =
                                                        {
                                                            new Border()
                                                            {
                                                                Width = 10,
                                                                Height = 10,
                                                                CornerRadius = new(5),
                                                                Background = Color.FromUInt32(0xFF10893E),
                                                                VerticalAlignment = VerticalAlignment.Center,
                                                            },
                                                            CreateBodyStrongText("自定义 UIElement 富内容 ToolTip"),
                                                        },
                                                    },
                                                    CreateCaptionText("ToolTip.Tip 支持任意 UIElement 子树，可组合图标徽章、标题与多行说明。"),
                                                },
                                            },
                                            150),
                                },
                            },
                        },
                    }),
            },
        });
    }
}