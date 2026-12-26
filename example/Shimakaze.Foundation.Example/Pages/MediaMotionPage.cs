using System;
using System.Collections.Generic;
using System.Linq;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Controls.Shapes;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Themes.Fluent;

using static Shimakaze.Foundation.Example.GalleryUiHelpers;

namespace Shimakaze.Foundation.Example.Pages;

internal static class MediaMotionPage
{
    private static readonly Stretch[] StretchModes =
    [
        Stretch.None,
        Stretch.Fill,
        Stretch.Uniform,
        Stretch.UniformToFill,
    ];

    private static readonly (string Label, uint ColorArgb, double Radius)[] TransitionPresets =
    [
        ("Win11 蓝 · 圆角 10", 0xFF0078D4, 10),
        ("翡翠绿 · 圆角 26", 0xFF10893E, 26),
        ("玫瑰红 · 圆角 4", 0xFFE3008C, 4),
    ];

    public static UIElement Build(
        GalleryViewModel viewModel,
        Bitmap sampleBitmap,
        PathGeometry starGeometry,
        PathGeometry heartGeometry,
        List<IDisposable> disposables,
        List<Action<FluentTokens>> themeUpdaters)
    {
        (Stretch Mode, Button Btn, TextBlock Label)[] stretchButtonRefs = [];
        stretchButtonRefs =
        [
            .. StretchModes.Select(mode =>
            {
                bool initiallyActive = mode == viewModel.ImageStretch;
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
                    viewModel.SelectStretch(mode);
                    foreach (var (m, b, l) in stretchButtonRefs)
                    {
                        bool active = m == mode;
                        b.StyleClass(active ? "accent" : null);
                        l.StyleClass(active ? "on-accent" : null);
                    }
                });
                return (mode, btn, label);
            }),
        ];

        LinearGradientBrush rectBrush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, 1),
            GradientStops =
            {
                new(Color.FromUInt32(0xFF0078D4), 0),
                new(Color.FromUInt32(0xFF8764B8), 0.5),
                new(Color.FromUInt32(0xFFE3008C), 1),
            },
        };

        RadialGradientBrush orbBrush = new()
        {
            Center = new(0.35, 0.35),
            Radius = 0.65,
            GradientStops =
            {
                new(Color.FromUInt32(0xFFFFFFFF), 0),
                new(Color.FromUInt32(0xFF60CDFF), 0.45),
                new(Color.FromUInt32(0xFF005FB8), 1),
            },
        };

        LinearGradientBrush starBrush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(0, 1),
            GradientStops =
            {
                new(Color.FromUInt32(0xFFFDE047), 0),
                new(Color.FromUInt32(0xFFF97316), 1),
            },
        };

        LinearGradientBrush heartBrush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, 1),
            GradientStops =
            {
                new(Color.FromUInt32(0xFFF43F5E), 0),
                new(Color.FromUInt32(0xFFDB2777), 1),
            },
        };

        Border animatedBar = new Border()
        {
            Width = 170,
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Left,
            CornerRadius = new(8),
            Padding = new(14, 8),
            Child = CreateOnAccentText("PropertyAnimation 动效条").Apply(static label =>
            {
                label.VerticalAlignment = VerticalAlignment.Center;
                label.TextWrapping = TextWrapping.NoWrap;
                label.TextTrimming = TextTrimming.CharacterEllipsis;
            }),
        }.Apply(bar => themeUpdaters.Add(tokens => bar.Background = tokens.AccentFillDefault));

        bool isBarExpanded = false;

        Border transitionCard = new Border()
        {
            Height = 84,
            Background = Color.FromUInt32(0xFF0078D4),
            CornerRadius = new(10),
            Padding = new(16),
            Child = new TextBlock()
            {
                Text = "PropertyTransition 自动过渡卡片：点击下方色板预设，背景色与圆角半径将自动平滑插值（空闲时 0% CPU）",
                Foreground = Color.White,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
            },
        }.Apply(card =>
        {
            disposables.Add(card.AddTransition(
                Border.BackgroundProperty,
                TimeSpan.FromMilliseconds(360),
                QuadraticEaseInOut.Instance));
            disposables.Add(card.AddTransition(
                Border.CornerRadiusProperty,
                TimeSpan.FromMilliseconds(360),
                CubicEaseOut.Instance));
        });

        return WrapPageInScrollViewer(new StackPanel()
        {
            Spacing = 16,
            Children =
            {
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
                        // --- 卡片 1：Bitmap + Image（4 种 Stretch 缩放模式） ---
                        CreateFluentCard(
                            "程序化位图与缩放模式 (Bitmap + Image · 4 种 Stretch)",
                            new StackPanel()
                            {
                                Spacing = 12,
                                Children =
                                {
                                    new Border()
                                    {
                                        Height = 196,
                                        ClipToBounds = true,
                                        Child = new Image()
                                        {
                                            Source = sampleBitmap,
                                            HorizontalAlignment = HorizontalAlignment.Stretch,
                                            VerticalAlignment = VerticalAlignment.Stretch,
                                        }.BindProperty(
                                            Image.StretchProperty,
                                            Binding.From<GalleryViewModel, Stretch>(
                                                static vm => vm.ImageStretch,
                                                nameof(GalleryViewModel.ImageStretch))),
                                    }.StyleClass("surface"),
                                    new WrapPanel()
                                    {
                                        HorizontalSpacing = 8,
                                        VerticalSpacing = 8,
                                    }.AddChildren(stretchButtonRefs.Select(static entry => entry.Btn)),
                                },
                            }).Column(0),

                        // --- 卡片 2：矢量图形 Shapes + 线性/径向渐变画刷 ---
                        CreateFluentCard(
                            "矢量路径与渐变画刷 (Rectangle / Ellipse / Line / Path)",
                            new StackPanel()
                            {
                                Spacing = 12,
                                Children =
                                {
                                    new WrapPanel()
                                    {
                                        HorizontalSpacing = 18,
                                        VerticalSpacing = 14,
                                        Children =
                                        {
                                            new StackPanel()
                                            {
                                                Spacing = 6,
                                                Children =
                                                {
                                                    new Rectangle()
                                                    {
                                                        Width = 104,
                                                        Height = 72,
                                                        Radius = 12,
                                                        Fill = rectBrush,
                                                        Stroke = Color.FromUInt32(0x66FFFFFF),
                                                        StrokeThickness = 1.5,
                                                    },
                                                    CreateCenteredCaption("Rectangle · 线性渐变"),
                                                },
                                            },
                                            new StackPanel()
                                            {
                                                Spacing = 6,
                                                Children =
                                                {
                                                    new Ellipse()
                                                    {
                                                        Width = 76,
                                                        Height = 76,
                                                        Fill = orbBrush,
                                                        Stroke = Color.FromUInt32(0x9960CDFF),
                                                        StrokeThickness = 1.5,
                                                        HorizontalAlignment = HorizontalAlignment.Center,
                                                    },
                                                    CreateCenteredCaption("Ellipse · 径向渐变"),
                                                },
                                            },
                                            new StackPanel()
                                            {
                                                Spacing = 6,
                                                Children =
                                                {
                                                    new Path()
                                                    {
                                                        Width = 76,
                                                        Height = 76,
                                                        Data = starGeometry,
                                                        Fill = starBrush,
                                                        Stroke = Color.FromUInt32(0xFFFEF08A),
                                                        StrokeThickness = 2,
                                                        HorizontalAlignment = HorizontalAlignment.Center,
                                                    },
                                                    CreateCenteredCaption("Path · SVG 五角星"),
                                                },
                                            },
                                            new StackPanel()
                                            {
                                                Spacing = 6,
                                                Children =
                                                {
                                                    new Path()
                                                    {
                                                        Width = 76,
                                                        Height = 76,
                                                        Data = heartGeometry,
                                                        Fill = heartBrush,
                                                        Stroke = Color.FromUInt32(0xFFFDA4AF),
                                                        StrokeThickness = 2,
                                                        HorizontalAlignment = HorizontalAlignment.Center,
                                                    },
                                                    CreateCenteredCaption("Path · SVG 爱心"),
                                                },
                                            },
                                        },
                                    },
                                    new Line()
                                    {
                                        StartPoint = new(0, 4),
                                        EndPoint = new(240, 4),
                                        Stroke = rectBrush,
                                        StrokeThickness = 3,
                                    },
                                    CreateCaptionText("支持线性/径向渐变画刷与 SVG PathGeometry，高 DPI 下保持锐利矢量边缘。"),
                                },
                            }).Column(1),
                    },
                },

                // --- 卡片 3：PropertyAnimation & PropertyTransition 交互游乐场 ---
                CreateFluentCard(
                    "属性动画与自动过渡游乐场 (PropertyAnimation / PropertyTransition)",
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
                                    CreateStyledButton("CubicEaseOut 展开 / 收起", "accent").OnClick(() =>
                                    {
                                        isBarExpanded = !isBarExpanded;
                                        animatedBar.Animate(
                                            UIElement.WidthProperty,
                                            isBarExpanded ? 440.0 : 170.0,
                                            TimeSpan.FromMilliseconds(400),
                                            CubicEaseOut.Instance);
                                    }),
                                    CreateStyledButton("BackEaseOut 弹性脉冲", null).OnClick(() =>
                                    {
                                        PropertyAnimation<double> pulse = new(
                                            animatedBar,
                                            UIElement.WidthProperty,
                                            170.0,
                                            360.0,
                                            TimeSpan.FromMilliseconds(480),
                                            BackEaseOut.Instance)
                                        {
                                            AutoReverse = true,
                                            RepeatCount = 1,
                                            FillBehavior = FillBehavior.Stop,
                                        };
                                        pulse.Start();
                                    }),
                                },
                            },
                            animatedBar,
                            transitionCard,
                            new WrapPanel()
                            {
                                HorizontalSpacing = 10,
                                VerticalSpacing = 8,
                            }.AddChildren(TransitionPresets.Select(preset =>
                                CreateStyledButton(preset.Label, null).OnClick(() =>
                                {
                                    transitionCard.Background = Color.FromUInt32(preset.ColorArgb);
                                    transitionCard.CornerRadius = new(preset.Radius);
                                }))),
                        },
                    }),
            },
        });
    }
}