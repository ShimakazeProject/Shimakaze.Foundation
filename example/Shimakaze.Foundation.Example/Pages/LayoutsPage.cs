using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Themes.Fluent;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class LayoutsPage
{
    private static readonly (string Title, string Desc, uint Accent)[] WrapItems =
    [
        ("Mica / Surface", "多层表面背景清晰区分导航、内容区与卡片层级。", 0xFF0078D4),
        ("In-App Acrylic", "浮层与提示支持背景高斯模糊与柔和投影。", 0xFF8764B8),
        ("Elevation Border", "1px 立体高光渐变边框，还原 Win11 精细质感。", 0xFF10893E),
        ("Adaptive Contrast", "根据强调色相对亮度自动切换黑/白前景文字。", 0xFFF7630C),
        ("Zero-Reflection", "强类型属性与样式引擎，100% NativeAOT 友好。", 0xFFE3008C),
        ("Retained Mode", "SkiaSharp + Dawn 独立渲染线程按需回放帧。", 0xFF00B7C3),
    ];

    public static UIElement Build(List<Action<FluentTokens>> themeUpdaters)
    {
        static Border CreateChip(string text, uint argb) => new()
        {
            Background = Color.FromUInt32(argb),
            CornerRadius = new(6),
            Padding = new(12, 6),
            Child = new TextBlock()
            {
                Text = text,
                Foreground = Color.White,
            },
        };

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
                // --- 卡片 1：StackPanel（Horizontal & Vertical 间距演示） ---
                CreateFluentCard(
                    "堆叠布局面板 (StackPanel · Horizontal & Vertical)",
                    new Grid()
                    {
                        ColumnSpacing = 14,
                        ColumnDefinitions =
                        {
                            new(GridLength.FromStar(1)),
                            new(GridLength.FromStar(1)),
                        },
                        Children =
                        {
                            new Border()
                            {
                                Padding = new(12),
                                Child = new StackPanel()
                                {
                                    Spacing = 8,
                                    Children =
                                    {
                                        CreateBodyStrongText("Horizontal StackPanel (Spacing = 10)"),
                                        new StackPanel()
                                        {
                                            Orientation = Orientation.Horizontal,
                                            Spacing = 10,
                                            Children =
                                            {
                                                CreateChip("Item 1", 0xFF0078D4),
                                                CreateChip("Item 2", 0xFF8764B8),
                                                CreateChip("Item 3", 0xFF10893E),
                                            },
                                        },
                                    },
                                },
                            }
                            .StyleClass("surface")
                            .Column(0),
                            new Border()
                            {
                                Padding = new(12),
                                Child = new StackPanel()
                                {
                                    Spacing = 8,
                                    Children =
                                    {
                                        CreateBodyStrongText("Vertical StackPanel (Spacing = 6)"),
                                        new StackPanel()
                                        {
                                            Orientation = Orientation.Vertical,
                                            Spacing = 6,
                                            Children =
                                            {
                                                CreateChip("Row A", 0xFFF7630C),
                                                CreateChip("Row B", 0xFFE3008C),
                                                CreateChip("Row C", 0xFF00B7C3),
                                            },
                                        },
                                    },
                                },
                            }
                            .StyleClass("surface")
                            .Column(1),
                        },
                    }),

                // --- 卡片 2：Grid + 交互式可拖拽 GridSplitter ---
                CreateFluentCard(
                    "网格与可拖拽分割面板 (Grid + GridSplitter)",
                    new Grid()
                    {
                        Height = 148,
                        ColumnDefinitions =
                        {
                            new(GridLength.FromStar(1)) { MinWidth = 140 },
                            new(GridLength.Auto),
                            new(GridLength.FromStar(1.4)) { MinWidth = 140 },
                        },
                        Children =
                        {
                            new Border()
                            {
                                Padding = new(16),
                                Child = new StackPanel()
                                {
                                    Spacing = 6,
                                    Children =
                                    {
                                        CreateBodyStrongText("左侧面板 (MinWidth = 140)"),
                                        CreateWrappedText("按住中间的竖直分割条左右拖动，可实时调整左右两列的比例宽度。"),
                                    },
                                },
                            }
                            .StyleClass("surface")
                            .Column(0),
                            new GridSplitter()
                            {
                                Orientation = Orientation.Vertical,
                                Width = 8,
                            }.Column(1),
                            new Border()
                            {
                                Padding = new(16),
                                Child = new StackPanel()
                                {
                                    Spacing = 6,
                                    Children =
                                    {
                                        CreateBodyStrongText("右侧面板 (MinWidth = 140)"),
                                        CreateWrappedText("GridSplitter 会自动约束最小/最大列宽，并在悬停时切换为水平双向调整光标。"),
                                    },
                                },
                            }
                            .StyleClass("surface")
                            .Column(2),
                        },
                    }),

                // --- 卡片 3：WrapPanel 响应式流式卡片 ---
                CreateFluentCard(
                    "响应式流式卡片布局 (WrapPanel)",
                    new WrapPanel()
                    {
                        HorizontalSpacing = 12,
                        VerticalSpacing = 12,
                    }.AddChildren(WrapItems.Select(static item =>
                        new Border()
                        {
                            Width = 220,
                            Padding = new(14, 12),
                            Child = new StackPanel()
                            {
                                Spacing = 6,
                                Children =
                                {
                                    new Border()
                                    {
                                        Width = 32,
                                        Height = 4,
                                        CornerRadius = new(2),
                                        HorizontalAlignment = HorizontalAlignment.Left,
                                        Background = Color.FromUInt32(item.Accent),
                                    },
                                    CreateBodyStrongText(item.Title),
                                    CreateCaptionText(item.Desc),
                                },
                            },
                        }.StyleClass("surface")))),

                // --- 卡片 4：Canvas 绝对坐标定位 ---
                CreateFluentCard(
                    "绝对坐标画布 (Canvas · Left / Top / Right / Bottom)",
                    new Border()
                    {
                        Padding = Thickness.Zero,
                        Child = new Canvas()
                        {
                            Height = 140,
                            Children =
                            {
                                CreateChip("Left=16, Top=16", 0xFF0078D4).CanvasPosition(16, 16),
                                CreateChip("Left=190, Top=54", 0xFF8764B8).CanvasPosition(190, 54),
                                CreateChip("Right=16, Bottom=16", 0xFF10893E).Apply(static node =>
                                {
                                    Canvas.SetRight(node, 16);
                                    Canvas.SetBottom(node, 16);
                                }),
                            },
                        },
                    }.StyleClass("surface")),

                // --- 卡片 5：Border（Card / Surface / Elevation / BoxShadow 展示） ---
                CreateFluentCard(
                    "边框与材质展示 (Border · Card / Surface / Elevation / BoxShadow)",
                    new WrapPanel()
                    {
                        HorizontalSpacing = 14,
                        VerticalSpacing = 14,
                        Children =
                        {
                            new Border()
                            {
                                Width = 190,
                                Padding = new(14, 12),
                                Child = new StackPanel()
                                {
                                    Spacing = 4,
                                    Children =
                                    {
                                        CreateBodyStrongText("Card 卡片层"),
                                        CreateCaptionText("StyleClass = \"card\""),
                                    },
                                },
                            }.StyleClass("card"),
                            new Border()
                            {
                                Width = 190,
                                Padding = new(14, 12),
                                Child = new StackPanel()
                                {
                                    Spacing = 4,
                                    Children =
                                    {
                                        CreateBodyStrongText("Surface 嵌套层"),
                                        CreateCaptionText("StyleClass = \"surface\""),
                                    },
                                },
                            }.StyleClass("surface"),
                            new Border()
                            {
                                Width = 210,
                                Padding = new(14, 12),
                                BorderThickness = 1,
                                CornerRadius = new(10),
                                BoxShadow = new BoxShadow(0, 8, 18, Color.FromUInt32(0x66000000)),
                                Child = new StackPanel()
                                {
                                    Spacing = 4,
                                    Children =
                                    {
                                        CreateBodyStrongText("BoxShadow 柔和投影"),
                                        CreateCaptionText("OffsetY=8, BlurRadius=18"),
                                    },
                                },
                            }.Apply(shadowSample => themeUpdaters.Add(tokens =>
                            {
                                shadowSample.Background = tokens.CardBackgroundFillDefault;
                                shadowSample.BorderBrush = tokens.CardStrokeDefault;
                            })),
                        },
                    }),

                // --- 卡片 6：ScrollViewer 嵌套滚动 + Separator（水平与垂直） ---
                CreateFluentCard(
                    "嵌套滚动容器与分割线 (ScrollViewer / Separator)",
                    new Grid()
                    {
                        ColumnSpacing = 14,
                        ColumnDefinitions =
                        {
                            new(GridLength.FromStar(1)),
                            new(GridLength.FromStar(1)),
                        },
                        Children =
                        {
                            new Border()
                            {
                                Height = 140,
                                Padding = new(6),
                                Child = new ScrollViewer()
                                {
                                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                                    Content = new StackPanel() { Spacing = 8 }.AddChildren(
                                        Enumerable.Range(1, 12).Select(static i => new Border()
                                        {
                                            Padding = new(12, 8),
                                            CornerRadius = new(6),
                                            BorderThickness = 1,
                                            Child = CreateWrappedText($"嵌套滚动条目 #{i:D2} · 滚轮可在局部 ScrollViewer 内独立滚动"),
                                        })),
                                },
                            }
                            .StyleClass("surface")
                            .Column(0),
                            new Border()
                            {
                                Padding = new(14),
                                Child = new StackPanel()
                                {
                                    Spacing = 10,
                                    Children =
                                    {
                                        CreateBodyStrongText("水平分割线 (Orientation.Horizontal)"),
                                        new Separator() { Orientation = Orientation.Horizontal },
                                        CreateBodyStrongText("垂直分割线 (Orientation.Vertical)"),
                                        new StackPanel()
                                        {
                                            Orientation = Orientation.Horizontal,
                                            Spacing = 12,
                                            Height = 28,
                                            VerticalAlignment = VerticalAlignment.Center,
                                            Children =
                                            {
                                                new TextBlock() { Text = "左侧区域", VerticalAlignment = VerticalAlignment.Center },
                                                new Separator() { Orientation = Orientation.Vertical, Height = 20 },
                                                new TextBlock() { Text = "中间区域", VerticalAlignment = VerticalAlignment.Center },
                                                new Separator() { Orientation = Orientation.Vertical, Height = 20 },
                                                new TextBlock() { Text = "右侧区域", VerticalAlignment = VerticalAlignment.Center },
                                            },
                                        },
                                    },
                                },
                            }
                            .StyleClass("surface")
                            .Column(1),
                        },
                    }),
            },
        });
    }
}