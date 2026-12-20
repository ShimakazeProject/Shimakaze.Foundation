using System;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing;
using Shimakaze.Foundation.Windowing.Cocoa;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;
using Shimakaze.Foundation.Windowing.Wayland;
using Shimakaze.Foundation.Windowing.Win32;
using Shimakaze.Foundation.Windowing.X;

// 通过运行时 if 选择平台后端（不使用 #if 条件编译）
// 若指定了第一个参数（例如 "x"、"wayland"、"win32"、"cocoa"），则优先使用指定后端
// 否则在 Linux 上 Wayland 优于 X11
string? preferred = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : null;

if (preferred is "win32")
{
    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        Win32Application.Initialize();
}
else if (preferred is "cocoa")
{
    if (OperatingSystem.IsMacOS())
        CocoaApplication.Initialize();
}
else if (preferred is "x" or "x11")
{
    if (OperatingSystem.IsLinux())
        XApplication.Initialize();
}
else if (preferred is "wayland")
{
    if (OperatingSystem.IsLinux())
        WaylandApplication.Initialize();
}
else
{
    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
    {
        Win32Application.Initialize();
    }
    else if (OperatingSystem.IsMacOS())
    {
        CocoaApplication.Initialize();
    }
    else if (OperatingSystem.IsLinux())
    {
        WaylandApplication.Initialize();
        XApplication.Initialize();
    }
}

using var app = Application.Create();
Console.WriteLine($"系统主题: {app.SystemTheme}");
app.SystemThemeChanged += (_, e) => Console.WriteLine($"系统主题变更: {e.Theme}");

var monitors = app.GetMonitors();
Console.WriteLine($"显示器数量: {monitors.Count}");
foreach (var monitor in monitors)
    Console.WriteLine($"  [{monitor.Name}] Bounds={monitor.Bounds}, Work={monitor.WorkingArea}, Scale={monitor.ScaleFactor}, Hz={monitor.RefreshRate}, Primary={monitor.IsPrimary}");

bool showMouseMove = false;

using var window = app.CreateWindow();
window.Title = "Shimakaze.Foundation.Windowing 全功能示例";
window.Size = new(960, 640);
window.MinSize = new(400, 300);
window.MaxSize = new(1920, 1080);
window.Opacity = 0.98;
window.IsImeEnabled = true;
window.SetImePosition(new(100, 100));

// 16x16 RGBA32 示例图标与自定义光标
byte[] rgbaIcon = CreateSolidRgba(16, 16, 0x33, 0x99, 0xFF, 0xFF);
window.SetIcon(rgbaIcon, 16, 16);

// 窗口事件
window.LocationChanged += (_, e) => Console.WriteLine($"LocationChanged: {e.Location}");
window.SizeChanged += (_, e) => Console.WriteLine($"SizeChanged: {e.Size}");
window.StateChanged += (_, e) => Console.WriteLine($"StateChanged: {e.State}");
window.DpiChanged += (_, e) => Console.WriteLine($"DpiChanged: {e.ScaleFactor}");
window.GotFocus += (_, _) => Console.WriteLine("GotFocus");
window.LostFocus += (_, _) => Console.WriteLine("LostFocus");
window.MouseEnter += (_, _) => Console.WriteLine("MouseEnter");
window.MouseLeave += (_, _) => Console.WriteLine("MouseLeave");
window.FileDrop += (_, e) => Console.WriteLine($"FileDrop ({e.Location}): {string.Join(", ", e.Files)}");

// 输入与 IME 事件
window.KeyDown += (_, e) =>
{
    Console.WriteLine($"KeyDown: {e.Key}, Modifiers={e.Modifiers}, Repeat={e.IsRepeat}");
    HandleShortcutKey(app, window, e);
};
window.KeyUp += (_, e) => Console.WriteLine($"KeyUp: {e.Key}");
window.MouseDown += (_, e) => Console.WriteLine($"MouseDown: {e.Button} at {e.Position}");
window.MouseUp += (_, e) => Console.WriteLine($"MouseUp: {e.Button} at {e.Position}");
window.MouseMove += (_, e) =>
{
    if (showMouseMove)
        Console.WriteLine($"MouseMove: Position={e.Position}");
};
window.MouseWheel += (_, e) => Console.WriteLine($"MouseWheel: DeltaX={e.DeltaX} DeltaY={e.DeltaY} at {e.Position}");
window.TextInput += (_, e) => Console.WriteLine($"TextInput: {e.Text}");
window.ImeCompositionStart += (_, _) => Console.WriteLine("ImeCompositionStart");
window.ImeCompositionUpdate += (_, e) => Console.WriteLine($"ImeCompositionUpdate: '{e.Text}' (Cursor={e.CursorPosition})");
window.ImeCompositionEnd += (_, _) => Console.WriteLine("ImeCompositionEnd");

// 托盘图标
using var trayIcon = app.CreateTrayIcon();
if (trayIcon is not null)
{
    trayIcon.Tooltip = "Shimakaze.Foundation 示例";
    trayIcon.SetIcon(rgbaIcon, 16, 16);
    trayIcon.IsVisible = true;
    trayIcon.Clicked += (_, _) => Console.WriteLine("TrayIcon Clicked");
    trayIcon.RightClicked += (_, _) => Console.WriteLine("TrayIcon RightClicked");
}

// 全局热键 (Ctrl + Alt + H)
var hotkey = app.RegisterHotkey(Key.H, KeyModifiers.Control | KeyModifiers.Alt);
Console.WriteLine($"全局热键注册: {hotkey is not null}");
app.HotkeyPressed += (_, e) => Console.WriteLine($"HotkeyPressed: Id={e.Hotkey.Id}, Key={e.Hotkey.Key}, Modifiers={e.Hotkey.Modifiers}");

// DispatcherTimer 示例
using DispatcherTimer timer = new(app.Dispatcher, DispatcherPriority.Normal)
{
    Interval = TimeSpan.FromSeconds(5),
};
timer.Tick += (_, _) => Console.WriteLine($"DispatcherTimer Tick: {DateTime.Now:HH:mm:ss}");
timer.Start();

bool allowClose = false;
window.Closing += (_, e) =>
{
    if (allowClose)
        return;

    if (!app.Capabilities.HasFlag(ApplicationCapabilities.MessageBox)
        || app.MessageBox is null)
    {
        Console.WriteLine("当前平台不支持 MessageBox，默认允许关闭（Yes）。");
        return;
    }

    e.Cancel = true;
    _ = PromptCloseAsync(app, window);
};
window.Closed += (_, _) =>
{
    hotkey?.Dispose();
    app.Shutdown();
};

PrintCapabilities("ApplicationCapabilities", app.Capabilities);
PrintCapabilities("WindowCapabilities", window.Capabilities);

window.Show();
app.MainWindow = window;
app.Run();

static void PrintCapabilities<T>(string title, T current) where T : struct, Enum
{
    Console.WriteLine($"=== {title} ===");
    foreach (var value in Enum.GetValues<T>())
    {
        if (value.Equals(default(T)))
            continue;

        bool enabled = current.HasFlag(value);
        string status = enabled ? "\x1b[32mEnable\x1b[0m" : "\x1b[31mDisable\x1b[0m";
        Console.WriteLine($"  {value,-16}: {status}");
    }
}

void HandleShortcutKey(Application app, Window window, KeyEventArgs e)
{
    if (e.Key is Key.F1)
    {
        window.Minimize();
    }
    else if (e.Key is Key.F2)
    {
        window.Maximize();
    }
    else if (e.Key is Key.F3)
    {
        window.Restore();
    }
    else if (e.Key is Key.F4)
    {
        window.IsFullscreen = !window.IsFullscreen;
    }
    else if (e.Key is Key.F5)
    {
        window.IsBorderless = !window.IsBorderless;
    }
    else if (e.Key is Key.F6)
    {
        window.IsTopMost = !window.IsTopMost;
    }
    else if (e.Key is Key.F7)
    {
        window.IsImeEnabled = !window.IsImeEnabled;
    }
    else if (e.Key is Key.F8)
    {
        window.InputMode = window.InputMode is InputMode.Standard ? InputMode.Raw : InputMode.Standard;
    }
    else if (e.Key is Key.F9
        && app.Clipboard is not null)
    {
        if (app.Clipboard.GetImage() is { Length: > 0 } img)
            Console.WriteLine($"[图片] ({img.Length} bytes)");
        if (app.Clipboard.GetHtml() is { Length: > 0 } html)
            Console.WriteLine($"[HTML] {html}");
        if (app.Clipboard.GetText() is { Length: > 0 } text)
            Console.WriteLine($"[文本] {text}");

        if (!e.Modifiers.HasFlag(KeyModifiers.Shift))
            app.Clipboard.SetHtml("<b>Hello HTML</b>", "Hello from Shimakaze.Foundation!");
        else
            app.Clipboard.SetText("Hello from Shimakaze.Foundation!");
    }
    else if (e.Key is Key.F10)
    {
        if (!app.Capabilities.HasFlag(ApplicationCapabilities.FileDialog)
            || app.FileDialog is null)
        {
            Console.WriteLine("当前平台不支持 FileDialog。");
            return;
        }

        _ = OpenFilesAsync(app, window);
    }
    else if (e.Key is Key.F11)
    {
        byte[] cursor = CreateSolidRgba(16, 16, 0xFF, 0x33, 0x33, 0xFF);
        window.SetCustomCursor(cursor, 16, 16, 8, 8);
    }
    else if (e.Key is Key.F12)
    {
        showMouseMove = !showMouseMove;
        Console.WriteLine($"MouseMove logging {(showMouseMove ? "enabled" : "disabled")}");
    }
}

async Task PromptCloseAsync(Application app, Window window)
{
    try
    {
        var result = await app.MessageBox!.ShowAsync(window, "确定要退出示例程序吗？", "退出确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question).ConfigureAwait(false);
        if (result is MessageBoxResult.Yes)
        {
            allowClose = true;
            await app.Dispatcher.InvokeAsync(DispatcherPriority.Normal, () => window.Close()).ConfigureAwait(false);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"关闭确认对话框失败: {ex.Message}");
    }
}

static async Task OpenFilesAsync(Application app, Window window)
{
    try
    {
        var files = await app.FileDialog!.OpenFileAsync(window, new() { Title = "选择文件", AllowMultiple = true }).ConfigureAwait(false);
        Console.WriteLine($"OpenFile: {string.Join(", ", files)}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"打开文件对话框失败: {ex.Message}");
    }
}

byte[] CreateSolidRgba(int width, int height, byte r, byte g, byte b, byte a)
{
    byte[] data = new byte[width * height * 4];
    for (int i = 0; i < data.Length; i += 4)
    {
        data[i] = r;
        data[i + 1] = g;
        data[i + 2] = b;
        data[i + 3] = a;
    }

    return data;
}