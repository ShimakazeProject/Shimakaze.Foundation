using Shimakaze.Foundation;
using Shimakaze.Foundation.Graphics.Windowing;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Themes.Fluent;
using Shimakaze.Foundation.Windowing;
using Shimakaze.Foundation.Xaml.Example;

var preferredBackend = (args is { Length: > 0 } ? args[0].Trim().ToLowerInvariant() : null) switch
{
    "win32" => WindowingBackend.Win32,
    "cocoa" => WindowingBackend.Cocoa,
    "wayland" => WindowingBackend.Wayland,
    "x" or "x11" => WindowingBackend.X11,
    _ => WindowingBackend.Auto,
};

Application.Initialize(preferredBackend);
using UiApplication app = new(WindowGraphicsExtensions.CreateGraphicsSurface);
MainViewModel viewModel = new();
using MainWindow window = new(viewModel);
using var fluentScope = FluentTheme.Apply(window, ThemeVariant.Dark);

app.Run(window);