using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class CollectionsPage
{
    private static readonly (string Name, uint Color)[] FeatureTags =
    [
        ("NativeAOT 兼容", 0xFF0078D4),
        ("零反射绑定", 0xFF8764B8),
        ("Fluent 2 令牌", 0xFF10893E),
        ("In-App Acrylic", 0xFFF7630C),
        ("Dawn WebGPU", 0xFFE3008C),
        ("SkiaSharp 矢量", 0xFF00B7C3),
        ("跨平台 WORA", 0xFF4F6BED),
        ("独立渲染线程", 0xFFD13438),
    ];

    public static UIElement Build(GalleryViewModel viewModel)
    {
        int nextId = viewModel.Tasks.Count + 1;
        var selectionInfo = CreateCaptionText("当前选中：未选择任何项（点击列表项可查看同步状态，支持鼠标滚轮滚动）");

        ListView listView = new ListView()
        {
            ItemsSource = viewModel.Tasks,
            ItemTemplate = new FuncDataTemplate<TodoTask>(static task => new StackPanel()
            {
                Orientation = Orientation.Horizontal,
                Spacing = 12,
                Children =
                {
                    new Border()
                    {
                        Background = Color.FromUInt32(task.AccentArgb),
                        CornerRadius = new(4),
                        Padding = new(8, 2),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock()
                        {
                            Text = task.Tag,
                            FontSize = 11,
                            Foreground = Color.White,
                        },
                    },
                    new TextBlock()
                    {
                        Text = task.Title,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                    },
                },
            }),
        }.Apply(lv => lv.SelectionChanged += (_, e) => selectionInfo.Text = e.NewItem is TodoTask selected
            ? $"当前选中：#{e.NewIndex + 1} · [{selected.Tag}] {selected.Title}"
            : "当前选中：未选择任何项");

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：ItemsControl + FuncDataTemplate 标签列表 ---
                CreateFluentCard(
                    "数据模板集合控件 (ItemsControl + FuncDataTemplate + WrapPanel)",
                    new StackPanel()
                    {
                        Spacing = 10,
                        Children =
                        {
                            CreateCaptionText("ItemsControl 将强类型数据集合通过 FuncDataTemplate 映射为自定义可视化元素，无需选择状态开销。"),
                            new ItemsControl()
                            {
                                ItemsPanelFactory = static () => new WrapPanel()
                                {
                                    HorizontalSpacing = 8,
                                    VerticalSpacing = 8,
                                },
                                ItemsSource = FeatureTags,
                                ItemTemplate = new FuncDataTemplate<(string Name, uint Color)>(static tag => new Border()
                                {
                                    Background = Color.FromUInt32(tag.Color),
                                    CornerRadius = new(14),
                                    Padding = new(12, 5),
                                    Child = new TextBlock()
                                    {
                                        Text = tag.Name,
                                        FontSize = 12,
                                        Foreground = Color.White,
                                    },
                                }),
                            },
                        },
                    }),

                // --- 卡片 2：ListView & ListViewItem + ObservableCollection（嵌套于 ScrollViewer） ---
                CreateFluentCard(
                    "动态可选列表 (ListView / ListViewItem + ObservableCollection + ScrollViewer)",
                    new StackPanel()
                    {
                        Spacing = 12,
                        Children =
                        {
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 8,
                                Children =
                                {
                                    CreateStyledButton("+ 添加任务", "accent").OnClick(() =>
                                    {
                                        uint[] colors = [0xFF0078D4, 0xFF8764B8, 0xFF10893E, 0xFFF7630C, 0xFFE3008C];
                                        string[] tags = ["Fluent", "AOT", "渲染", "布局", "交互"];
                                        int idx = (nextId - 1) % tags.Length;
                                        viewModel.Tasks.Add(new($"动态新增任务 #{nextId}", tags[idx], colors[idx]));
                                        nextId++;
                                    }),
                                    CreateStyledButton("删除选中项", null).OnClick(() =>
                                    {
                                        int index = listView.SelectedIndex;
                                        if (index >= 0
                                            && index < viewModel.Tasks.Count)
                                        {
                                            viewModel.Tasks.RemoveAt(index);
                                        }
                                    }),
                                    CreateStyledButton("置顶选中项", null).OnClick(() =>
                                    {
                                        int index = listView.SelectedIndex;
                                        if (index > 0
                                            && index < viewModel.Tasks.Count)
                                        {
                                            viewModel.Tasks.Move(index, 0);
                                        }
                                    }),
                                    CreateStyledButton("清空列表", "subtle")
                                        .OnClick(viewModel.Tasks.Clear),
                                },
                            },
                            selectionInfo,
                            new Border()
                            {
                                Height = 240,
                                Padding = new(6),
                                Child = new ScrollViewer()
                                {
                                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                                    Content = listView,
                                },
                            }.StyleClass("surface"),
                        },
                    }),
            },
        });
    }
}