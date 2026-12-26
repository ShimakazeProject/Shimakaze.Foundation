using System;
using System.Threading.Tasks;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Markup;
using Shimakaze.Foundation.Media;

using Window = Shimakaze.Foundation.Controls.Window;

namespace Shimakaze.Foundation.Example;

internal static class GalleryUiHelpers
{
    private const double PageEntranceOffsetY = 16;

    private static readonly TimeSpan PageEntranceDuration = TimeSpan.FromMilliseconds(180);

    public static T BindPageVisibility<T>(T pageElement, GalleryPage page)
        where T : UIElement
    {
        PropertyAnimation<double>? opacityAnimation = null;
        PropertyAnimation<double>? offsetAnimation = null;

        pageElement.PropertyChanged += (_, args) =>
        {
            if (!ReferenceEquals(args.Property, UIElement.IsVisibleProperty))
                return;

            opacityAnimation?.Stop(clearAnimationValue: true);
            opacityAnimation?.Dispose();
            opacityAnimation = null;

            offsetAnimation?.Stop(clearAnimationValue: true);
            offsetAnimation?.Dispose();
            offsetAnimation = null;

            if (args.OldValue is false
                && args.NewValue is true)
            {
                opacityAnimation = new(
                    pageElement,
                    Visual.OpacityProperty,
                    0.0,
                    1.0,
                    PageEntranceDuration,
                    CubicEaseOut.Instance)
                {
                    FillBehavior = FillBehavior.Stop,
                };
                offsetAnimation = new(
                    pageElement,
                    Visual.RenderOffsetYProperty,
                    PageEntranceOffsetY,
                    0.0,
                    PageEntranceDuration,
                    CubicEaseOut.Instance)
                {
                    FillBehavior = FillBehavior.Stop,
                };
                opacityAnimation.Start();
                offsetAnimation.Start();
            }
        };

        return pageElement.BindProperty(
            UIElement.IsVisibleProperty,
            Binding.From<GalleryViewModel, GalleryPage, bool>(
                static vm => vm.ActivePage,
                active => active == page,
                nameof(GalleryViewModel.ActivePage)));
    }

    public static ScrollViewer WrapPageInScrollViewer(UIElement content)
        => new()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new(20, 4, 24, 24),
            Content = content,
        };

    public static Border CreateFluentCard(string title, UIElement body)
        => new Border()
        {
            Padding = new(18),
            Child = new StackPanel()
            {
                Spacing = 12,
                Children =
                {
                    CreateBodyStrongText(title),
                    body,
                },
            },
        }.StyleClass("card");

    public static Button CreateStyledButton(string text, string? styleClass)
        => new Button()
        {
            Content = new TextBlock() { Text = text }
                .StyleClass(styleClass is "accent" ? "on-accent" : null),
        }.StyleClass(styleClass);

    public static TextBlock CreateOnAccentText(string text)
        => new TextBlock() { Text = text }.StyleClass("on-accent");

    public static TextBlock CreateBodyStrongText(string text)
        => new TextBlock()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
        }.StyleClass("body-strong");

    public static TextBlock CreateCaptionText(string text)
        => new TextBlock()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
        }.StyleClass("caption");

    public static TextBlock CreateCenteredCaption(string text)
        => CreateCaptionText(text).Apply(static block => block.HorizontalAlignment = HorizontalAlignment.Center);

    public static TextBlock CreateWrappedText(string text)
        => new()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
        };

    public static Bitmap CreateProceduralBitmap(int width, int height)
    {
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            double ny = (double)y / height;
            for (int x = 0; x < width; x++)
            {
                double nx = (double)x / width;
                bool checker = (((x / 16) + (y / 16)) & 1) is 0;
                double wave = 0.5 + (0.5 * Math.Sin((nx * Math.PI * 4) + (ny * Math.PI * 2)));

                byte r = (byte)Math.Clamp((nx * 180) + (wave * 60) + (checker ? 16 : 0), 0, 255);
                byte g = (byte)Math.Clamp((ny * 160) + ((1 - wave) * 70) + (checker ? 16 : 0), 0, 255);
                byte b = (byte)Math.Clamp(160 + (wave * 85), 0, 255);

                int index = ((y * width) + x) * 4;
                pixels[index] = r;
                pixels[index + 1] = g;
                pixels[index + 2] = b;
                pixels[index + 3] = 255;
            }
        }

        return Bitmap.FromRgbaPixels(pixels, width, height);
    }

    public static async Task ShowAboutDialogAsync(Window window)
    {
        Dialog aboutDialog = new()
        {
            Title = "关于 Win11 Fluent Gallery",
            PrimaryButtonText = "知道了",
            Content = CreateWrappedText(
                "Shimakaze.Foundation 跨平台 UI 展厅应用。\n"
                + "基于 Fluent 2 设计语言构建，演示 MenuBar、NavigationView、TabControl、Expander、"
                + "GridSplitter、InfoBar、ToggleSwitch、PasswordBox、NumberBox、Acrylic Popup 与属性动画等全套能力。"),
        };
        _ = await aboutDialog.ShowAsync(window);
    }
}