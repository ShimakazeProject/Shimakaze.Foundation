using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class FormsPage
{
    private static readonly (string Label, bool IsDefault)[] PowerModes =
    [
        ("性能优先", false),
        ("平衡模式", true),
        ("节能模式", false),
    ];

    private static readonly string[] BackendOptions =
    [
        "Direct3D 12 (Dawn)",
        "Vulkan (Dawn)",
        "Metal (Dawn)",
        "OpenGL ES",
    ];

    public static UIElement Build(List<IDisposable> disposables)
    {
        var intReadout = CreateCaptionText("整数值：120（范围 0 ~ 1,000，步进 5 / Shift+滚轮 25）");
        var decimalReadout = CreateCaptionText("小数值：2.50（范围 -10.00 ~ 10.00，格式 F2）");
        var radioStatus = CreateCaptionText("当前渲染策略：平衡模式");
        var comboReadout = CreateCaptionText("下拉框选择：Direct3D 12 (Dawn)");

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                CreateFluentCard(
                    "键盘焦点与输入操作",
                    new StackPanel()
                    {
                        Spacing = 8,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = "本页用于验证所有表单控件的键盘焦点。按 Tab 或 Shift+Tab 在控件之间移动，按 Enter 或 Space 激活按钮、复选框和开关，方向键调整滑块、数字框和单选项。",
                                TextWrapping = TextWrapping.Wrap,
                            },
                            new TextBlock
                            {
                                Text = "输入控件包括单行文本框、多行文本框、只读文本框、禁用文本框、密码框和数值框。当前焦点会显示高亮边框。",
                                TextWrapping = TextWrapping.Wrap,
                                Foreground = Color.FromUInt32(0xFFB8B8B8),
                            },
                        },
                    }),

                new Grid()
                {
                    ColumnSpacing = 16,
                    ColumnDefinitions =
                    {
                        new(GridLength.FromStar(1)),
                        new(GridLength.FromStar(1)),
                    },
                    Children =
                    {
                        // --- 卡片 1：TextBox（单行双向绑定 / 多行 / 只读 / 禁用） ---
                        CreateFluentCard(
                            "文本输入框 (TextBox · Single-Line / Multi-Line / ReadOnly / Disabled)",
                            new StackPanel()
                            {
                                Spacing = 10,
                                Children =
                                {
                                    new TextBox()
                                    {
                                        PlaceholderText = "输入用户名（TwoWay 绑定，支持 IME、选区与 Ctrl+C/V/X）",
                                        TabIndex = 1,
                                    }
                                    .BindProperty(
                                        TextBox.TextProperty,
                                        Binding.From<GalleryViewModel, string>(
                                            static vm => vm.UserName,
                                            nameof(GalleryViewModel.UserName),
                                            static (vm, value) => vm.UserName = value,
                                            BindingMode.TwoWay))
                                    .Apply(disposables.Add),
                                    CreateCaptionText(string.Empty).BindProperty(
                                        TextBlock.TextProperty,
                                        Binding.From<GalleryViewModel, string, string>(
                                            static vm => vm.UserName,
                                            static name => string.IsNullOrWhiteSpace(name)
                                                ? "实时预览：尚未输入用户名"
                                                : $"实时预览：欢迎使用 Win11 Fluent Gallery，{name}！",
                                            nameof(GalleryViewModel.UserName))),
                                    new TextBox()
                                    {
                                        PlaceholderText = "多行文本框（AcceptsReturn = true，按 Enter 换行）",
                                        AcceptsReturn = true,
                                        Height = 84,
                                        TabIndex = 2,
                                    }.Apply(disposables.Add),
                                     new TextBox()
                                     {
                                         Text = "只读文本框 (IsReadOnly = true)：可选中复制但禁止编辑",
                                         IsReadOnly = true,
                                         TabIndex = 4,
                                     }.Apply(disposables.Add),
                                     new TextBox()
                                     {
                                         Text = "禁用文本框 (IsEnabled = false)",
                                         IsEnabled = false,
                                         TabIndex = 5,
                                     }.Apply(disposables.Add),
                                },
                            }).Column(0),

                        // --- 卡片 2：PasswordBox + NumberBox ---
                        CreateFluentCard(
                            "密码框与数值框 (PasswordBox / NumberBox)",
                            new StackPanel()
                            {
                                Spacing = 10,
                                Children =
                                {
                                    new PasswordBox()
                                    {
                                        PlaceholderText = "输入访问口令（默认掩码，禁止复制明文）",
                                        Text = "Fluent2026!",
                                        TabIndex = 3,
                                    }
                                    .Ref(out var passwordInput)
                                    .Apply(disposables.Add),
                                    new CheckBox()
                                    {
                                         Content = new TextBlock() { Text = "显示密码明文 (RevealPassword)" },
                                         TabIndex = 6,
                                     }.OnChanged(isChecked => passwordInput.RevealPassword = isChecked),
                                    new Separator(),
                                    new StackPanel()
                                    {
                                        Orientation = Orientation.Horizontal,
                                        Spacing = 12,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Children =
                                        {
                                            new NumberBox()
                                            {
                                                Minimum = 0,
                                                Maximum = 1000,
                                                SmallChange = 5,
                                                LargeChange = 25,
                                                Value = 120,
                                                 FormatString = "N0",
                                                 PlaceholderText = "整数步进",
                                                 TabIndex = 7,
                                            }.Apply(nb =>
                                            {
                                                nb.ValueChanged += (_, val) => intReadout.Text = $"整数值：{val:N0}（范围 0 ~ 1,000，自动钳制边界）";
                                                disposables.Add(nb);
                                            }),
                                            intReadout,
                                        },
                                    },
                                    new StackPanel()
                                    {
                                        Orientation = Orientation.Horizontal,
                                        Spacing = 12,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Children =
                                        {
                                            new NumberBox()
                                            {
                                                Minimum = -10.0,
                                                Maximum = 10.0,
                                                SmallChange = 0.25,
                                                LargeChange = 1.0,
                                                Value = 2.50,
                                                 FormatString = "F2",
                                                 PlaceholderText = "小数步进",
                                                 TabIndex = 8,
                                            }.Apply(nb =>
                                            {
                                                nb.ValueChanged += (_, val) => decimalReadout.Text = $"小数值：{val:F2}（范围 -10.00 ~ 10.00，步进 0.25）";
                                                disposables.Add(nb);
                                            }),
                                            decimalReadout,
                                        },
                                    },
                                },
                            }).Column(1),
                    },
                },

                // --- 卡片 3：CheckBox / RadioButton / Slider / ComboBox ---
                CreateFluentCard(
                    "选择与范围输入 (CheckBox / RadioButton / Slider / ComboBox)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new WrapPanel()
                            {
                                HorizontalSpacing = 20,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    new CheckBox()
                                    {
                                     Content = new TextBlock() { Text = "启用系统通知推送（TwoWay 绑定）" },
                                         TabIndex = 9,
                                    }.BindProperty(
                                        CheckBox.IsCheckedProperty,
                                        Binding.From<GalleryViewModel, bool>(
                                            static vm => vm.EnableNotifications,
                                            nameof(GalleryViewModel.EnableNotifications),
                                            static (vm, value) => vm.EnableNotifications = value,
                                            BindingMode.TwoWay)),
                                    new CheckBox()
                                    {
                                        IsChecked = true,
                                        IsEnabled = false,
                                         Content = new TextBlock() { Text = "禁用已勾选复选框 (Disabled)" },
                                         TabIndex = 10,
                                    },
                                },
                            },
                            new WrapPanel()
                            {
                                HorizontalSpacing = 16,
                                VerticalSpacing = 8,
                            }.AddChildren(PowerModes.Select(mode =>
                                new RadioButton()
                                {
                                     GroupName = "PowerMode",
                                     IsChecked = mode.IsDefault,
                                     Content = new TextBlock() { Text = mode.Label },
                                     TabIndex = 11,
                                }.OnChecked(() => radioStatus.Text = $"当前渲染策略：{mode.Label}"))),
                            radioStatus,
                            new Separator(),
                            CreateCaptionText(string.Empty).BindProperty(
                                TextBlock.TextProperty,
                                Binding.From<GalleryViewModel, double, string>(
                                    static vm => vm.ProgressValue,
                                    static v => $"步进滑块数值：{v:0}%（StepFrequency = 5，与状态栏与进度条双向同步）",
                                    nameof(GalleryViewModel.ProgressValue))),
                            new Slider()
                            {
                                Minimum = 0,
                                 Maximum = 100,
                                 StepFrequency = 5,
                                 TabIndex = 14,
                            }.BindProperty(
                                Slider.ValueProperty,
                                Binding.From<GalleryViewModel, double>(
                                    static vm => vm.ProgressValue,
                                    nameof(GalleryViewModel.ProgressValue),
                                    static (vm, value) => vm.ProgressValue = value,
                                    BindingMode.TwoWay)),
                            new Separator(),
                            new WrapPanel()
                            {
                                HorizontalSpacing = 14,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    new ComboBox()
                                    {
                                        PlaceholderText = "选择图形渲染后端...",
                                        ItemsSource = BackendOptions,
                                         SelectedIndex = 0,
                                         Width = 240,
                                         TabIndex = 15,
                                    }.Apply(cb => cb.SelectionChanged += (_, e) => comboReadout.Text = $"下拉框选择：#{e.NewIndex + 1} · {e.NewItem}"),
                                    comboReadout,
                                },
                            },
                        },
                    }),
            },
        });
    }
}