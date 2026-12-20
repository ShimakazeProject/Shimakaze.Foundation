using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing;
using Shimakaze.Foundation.Windowing.Cocoa;
using Shimakaze.Foundation.Windowing.Example;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;
using Shimakaze.Foundation.Windowing.Wayland;
using Shimakaze.Foundation.Windowing.Win32;
using Shimakaze.Foundation.Windowing.X;

// 通过运行时 if 选择平台后端（不使用平台条件编译）
// 可通过第一个参数指定后端："win32"、"cocoa"、"wayland"、"x" / "x11"
string? preferred = args is { Length: > 0 } ? args[0].Trim().ToLowerInvariant() : null;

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
using var window = app.CreateWindow();
window.Title = "Shimakaze.Foundation.Windowing CheckList 向导";
window.Size = new(960, 640);
window.MinSize = new(400, 300);
window.MaxSize = new(1920, 1080);
window.Opacity = 0.98;
window.IsImeEnabled = true;
window.SetImePosition(new(100, 100));

byte[] rgbaIcon = CreateSolidRgba(16, 16, 0x33, 0x99, 0xFF, 0xFF);
window.SetIcon(rgbaIcon, 16, 16);

CheckListBoard board = new(app, window);

// 系统信息自动检测
if (app.SystemTheme is not SystemTheme.Unknown)
    board.Pass("theme", $"当前: {app.SystemTheme}");
else if (!app.Capabilities.HasFlag(ApplicationCapabilities.SystemTheme))
    board.Skip("theme", "平台不支持");

var monitors = app.GetMonitors();
if (monitors.Count > 0)
    board.Pass("monitors", $"检测到 {monitors.Count} 台显示器");
else if (!app.Capabilities.HasFlag(ApplicationCapabilities.Monitors))
    board.Skip("monitors", "平台不支持");

if (!app.Capabilities.HasFlag(ApplicationCapabilities.SystemTheme))
    board.Skip("theme_change", "平台不支持");

app.SystemThemeChanged += (_, e) => board.Pass("theme_change", $"变更为 {e.Theme}");

// 窗口事件
window.LocationChanged += (_, e) => board.Pass("loc", $"{e.Location}");
window.SizeChanged += (_, e) => board.Pass("size", $"{e.Size}");
window.StateChanged += (_, e) => board.Pass("state", $"{e.State}");
window.DpiChanged += (_, e) => board.Pass("dpi", $"Scale={e.ScaleFactor}");
window.GotFocus += (_, _) => board.Pass("focus_in");
window.LostFocus += (_, _) => board.Pass("focus_out");
window.MouseEnter += (_, _) => board.Pass("mouse_enter");
window.MouseLeave += (_, _) => board.Pass("mouse_leave");
window.FileDrop += (_, e) => board.Pass("file_drop", $"{e.Files.Count} 个文件");

if (!window.Capabilities.HasFlag(WindowCapabilities.Location))
    board.Skip("loc", "平台不支持");
if (!window.Capabilities.HasFlag(WindowCapabilities.TopMost))
    board.Skip("f6", "平台不支持");
if (!window.Capabilities.HasFlag(WindowCapabilities.Borderless))
    board.Skip("f5", "平台不支持");
if (!window.Capabilities.HasFlag(WindowCapabilities.CustomCursor))
    board.Skip("f11", "平台不支持");
if (!window.Capabilities.HasFlag(WindowCapabilities.FileDrop))
    board.Skip("file_drop", "平台不支持");
if (!window.Capabilities.HasFlag(WindowCapabilities.Ime))
{
    board.Skip("ime", "平台不支持");
    board.Skip("f7", "平台不支持");
}

// 输入与 IME 事件
bool imeStarted = false;
bool imeUpdated = false;
bool imeEnded = false;
bool keyDownSeen = false;
bool keyUpSeen = false;
bool mouseDownSeen = false;
bool mouseUpSeen = false;

bool clipboardWriteHtmlNext = false;

window.KeyDown += (_, e) =>
{
    keyDownSeen = true;
    if (keyUpSeen)
        board.Pass("key", $"{e.Key}");
    if (e.IsRepeat)
        board.Pass("key_repeat", $"{e.Key}");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"KeyDown({e.Key})");

    HandleShortcutKey(app, window, board, e, ref clipboardWriteHtmlNext);
};
window.KeyUp += (_, e) =>
{
    keyUpSeen = true;
    if (keyDownSeen)
        board.Pass("key", $"{e.Key}");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"KeyUp({e.Key})");
};
window.MouseDown += (_, e) =>
{
    mouseDownSeen = true;
    if (mouseUpSeen)
        board.Pass("mouse_click", $"{e.Button}");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"MouseDown({e.Button})");
};
window.MouseUp += (_, e) =>
{
    mouseUpSeen = true;
    if (mouseDownSeen)
        board.Pass("mouse_click", $"{e.Button}");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"MouseUp({e.Button})");
};
window.MouseMove += (_, e) =>
{
    board.Pass("mouse_move", $"{e.Position}");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"MouseMove({e.DeltaX}, {e.DeltaY})");
};
window.MouseWheel += (_, e) =>
{
    board.Pass("mouse_wheel", $"Delta=({e.DeltaX:0.##}, {e.DeltaY:0.##})");
    if (e.Source is InputMode.Raw)
        board.Pass("f8", $"MouseWheel({e.DeltaY:0.##})");
};
window.TextInput += (_, e) => board.Pass("text_input", $"\"{e.Text}\"");
window.ImeCompositionStart += (_, _) =>
{
    imeStarted = true;
    UpdateImeCheck();
};
window.ImeCompositionUpdate += (_, e) =>
{
    imeUpdated = true;
    board.SetStatus($"IME 组合: {e.Text} (Cursor={e.CursorPosition})");
    UpdateImeCheck();
};
window.ImeCompositionEnd += (_, _) =>
{
    imeEnded = true;
    UpdateImeCheck();
};

void UpdateImeCheck()
{
    if (imeStarted
        && imeUpdated
        && imeEnded)
    {
        board.Pass("ime", "Start/Update/End 均触发");
    }
}

// 托盘图标
using var trayIcon = app.CreateTrayIcon();
if (trayIcon is not null)
{
    trayIcon.Tooltip = "Shimakaze.Foundation 示例";
    trayIcon.SetIcon(rgbaIcon, 16, 16);
    trayIcon.IsVisible = true;
    trayIcon.Clicked += (_, _) => board.Pass("tray_click", "左键点击");
    trayIcon.RightClicked += (_, _) => board.Pass("tray_rclick", "右键点击");
}
else
{
    board.Skip("tray_click", "平台不支持");
    board.Skip("tray_rclick", "平台不支持");
}

// 全局热键 (Ctrl + Alt + H)
var hotkey = app.RegisterHotkey(Key.H, KeyModifiers.Control | KeyModifiers.Alt);
if (hotkey is not null)
{
    board.Pass("hotkey_reg", "Ctrl+Alt+H");
    app.HotkeyPressed += (_, e) => board.Pass("hotkey_press", $"Id={e.Hotkey.Id}");
}
else if (!app.Capabilities.HasFlag(ApplicationCapabilities.GlobalHotkey))
{
    board.Skip("hotkey_reg", "平台不支持");
    board.Skip("hotkey_press", "平台不支持");
}
else
{
    board.Fail("hotkey_reg", "注册返回 null");
}

// DispatcherTimer
using DispatcherTimer timer = new(app.Dispatcher, DispatcherPriority.Normal)
{
    Interval = TimeSpan.FromSeconds(5),
};
int tickCount = 0;
timer.Tick += (_, _) =>
{
    tickCount++;
    board.Pass("timer", $"Tick #{tickCount} ({DateTime.Now:HH:mm:ss})");
};
timer.Start();

if (!app.Capabilities.HasFlag(ApplicationCapabilities.FileDialog))
    board.Skip("f10", "平台不支持");
if (!app.Capabilities.HasFlag(ApplicationCapabilities.MessageBox))
    board.Skip("mbox", "平台不支持");

window.Closed += (_, _) =>
{
    hotkey?.Dispose();
    app.Shutdown();
};

// 独立后台线程负责控制台 CheckList 输入与刷新
using CancellationTokenSource consoleCts = new();
Thread consoleThread = new(() => RunConsoleLoop(app, window, board, consoleCts.Token))
{
    Name = "Example.ConsoleWizard",
    IsBackground = true,
};
consoleThread.Start();

window.Show();
app.MainWindow = window;
app.Run();

consoleCts.Cancel();
board.ExitAltBufferAndPrintSummary();

static void HandleShortcutKey(
    Application app,
    Window window,
    CheckListBoard board,
    KeyEventArgs e,
    ref bool clipboardWriteHtmlNext)
{
    if (e.Key is Key.F1)
    {
        window.Minimize();
        board.Pass("f1");
    }
    else if (e.Key is Key.F2)
    {
        window.Maximize();
        board.Pass("f2");
    }
    else if (e.Key is Key.F3)
    {
        window.Restore();
        board.Pass("f3");
    }
    else if (e.Key is Key.F4)
    {
        window.IsFullscreen = !window.IsFullscreen;
        board.Pass("f4", $"Fullscreen={window.IsFullscreen}");
    }
    else if (e.Key is Key.F5)
    {
        window.IsBorderless = !window.IsBorderless;
        board.Pass("f5", $"Borderless={window.IsBorderless}");
    }
    else if (e.Key is Key.F6)
    {
        window.IsTopMost = !window.IsTopMost;
        board.Pass("f6", $"TopMost={window.IsTopMost}");
    }
    else if (e.Key is Key.F7)
    {
        window.IsImeEnabled = !window.IsImeEnabled;
        board.Pass("f7", $"ImeEnabled={window.IsImeEnabled}");
    }
    else if (e.Key is Key.F8)
    {
        window.InputMode = window.InputMode is InputMode.Standard ? InputMode.Raw : InputMode.Standard;
        board.SetStatus($"已切换 InputMode={window.InputMode}，收到 Raw 事件后将自动勾选");
    }
    else if (e.Key is Key.F9
        && app.Clipboard is not null)
    {
        const string expectedHtml = "<b>Hello HTML</b>";
        const string expectedText = "Hello from Shimakaze.Foundation!";

        if (e.Modifiers.HasFlag(KeyModifiers.Shift))
        {
            if (!clipboardWriteHtmlNext)
            {
                app.Clipboard.SetText(expectedText);
                board.SetStatus("已写入纯文本到剪贴板（再次 Shift+F9 写入 HTML+Text，F9 读取）");
            }
            else
            {
                app.Clipboard.SetHtml(expectedHtml, expectedText);
                board.SetStatus("已写入 HTML+Text 到剪贴板（再次 Shift+F9 写入纯文本，F9 读取）");
            }

            clipboardWriteHtmlNext = !clipboardWriteHtmlNext;
        }
        else
        {
            List<string> formats = [];
            foreach (var payload in app.Clipboard.GetPayloads())
            {
                formats.Add($"{payload.MediaType}({payload.Data.Length}B)");
                if (payload.MediaType.Equals("text/plain", StringComparison.OrdinalIgnoreCase)
                    && payload.Data.Length > 0)
                {
                    board.Pass("clip_text", $"{payload.Data.Length}B");
                }
                else if (payload.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase)
                    && payload.Data.Length > 0)
                {
                    board.Pass("clip_html", $"{payload.Data.Length}B");
                }
                else if (payload.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                    && payload.Data.Length > 0)
                {
                    board.Pass("clip_image", $"{payload.MediaType}, {payload.Data.Length}B");
                }
            }

            string summary = formats is { Count: > 0 } ? string.Join(", ", formats) : "空";
            board.SetStatus($"剪贴板当前格式: {summary}（Shift+F9 依次写入纯文本 / HTML+Text，F9 读取）");
        }
    }
    else if (e.Key is Key.F10)
    {
        if (!app.Capabilities.HasFlag(ApplicationCapabilities.FileDialog)
            || app.FileDialog is null)
        {
            board.Skip("f10", "平台不支持");
            return;
        }

        _ = OpenFilesAsync(app, window, board);
    }
    else if (e.Key is Key.F11)
    {
        byte[] cursor = CreateSolidRgba(16, 16, 0xFF, 0x33, 0x33, 0xFF);
        window.SetCustomCursor(cursor, 16, 16, 8, 8);
        board.Pass("f11", "已设置 16x16 红色光标");
    }
    else if (e.Key is Key.F12)
    {
        _ = TestMessageBoxAsync(app, window, board);
    }
}

static async Task TestMessageBoxAsync(Application app, Window window, CheckListBoard board)
{
    if (!app.Capabilities.HasFlag(ApplicationCapabilities.MessageBox)
        || app.MessageBox is null)
    {
        board.Skip("mbox", "平台不支持");
        return;
    }

    try
    {
        Debug.Assert(app.MessageBox is not null);
        var result = await app.MessageBox.ShowAsync(
            window,
            "这是一次异步 MessageBox 测试（选择任意按钮均不会退出程序）。",
            "MessageBox 测试",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question).ConfigureAwait(false);

        board.Pass("mbox", $"返回 {result}");
    }
    catch (Exception ex)
    {
        board.Fail("mbox", ex.Message);
    }
}

static async Task OpenFilesAsync(Application app, Window window, CheckListBoard board)
{
    try
    {
        Debug.Assert(app.FileDialog is not null);
        var files = await app.FileDialog.OpenFileAsync(
            window,
            new() { Title = "选择文件", AllowMultiple = true }).ConfigureAwait(false);

        board.Pass("f10", files.Count > 0 ? $"已选 {files.Count} 个文件" : "已取消弹窗");
    }
    catch (Exception ex)
    {
        board.Fail("f10", ex.Message);
    }
}

static void RunConsoleLoop(Application app, Window window, CheckListBoard board, CancellationToken token)
{
    board.EnterAltBuffer();
    board.RenderNow();

    while (!token.IsCancellationRequested)
    {
        string? line;
        try
        {
            line = Console.ReadLine();
        }
        catch (OperationCanceledException)
        {
            break;
        }

        if (line is null)
            break;

        string trimmed = line.Trim();
        if (trimmed is "" or "r")
        {
            board.RenderNow();
            continue;
        }

        if (trimmed is "h" or "help" or "?")
        {
            board.ToggleHelp();
            board.RenderNow();
            continue;
        }

        if (trimmed is "m")
        {
            _ = app.Dispatcher.InvokeAsync(DispatcherPriority.Normal, () => _ = TestMessageBoxAsync(app, window, board), token);
            continue;
        }

        if (trimmed is "q" or "quit" or "exit")
        {
            _ = app.Dispatcher.InvokeAsync(DispatcherPriority.Normal, window.Close, token);
            break;
        }

        string[] parts = trimmed.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts is { Length: 2 }
            && int.TryParse(parts[1], out int index))
        {
            string cmd = parts[0].ToLowerInvariant();
            if (cmd is "p")
                board.SetByIndex(index, CheckStatus.Passed, "手动确认");
            else if (cmd is "f")
                board.SetByIndex(index, CheckStatus.Failed, "手动标记失败");
            else if (cmd is "s")
                board.SetByIndex(index, CheckStatus.Skipped, "手动跳过");
            else
                board.SetStatus($"未知命令: {trimmed}（输入 h 查看帮助）");
        }
        else
        {
            board.SetStatus($"未知命令: {trimmed}（输入 h 查看帮助）");
        }

        board.RenderNow();
    }
}

static byte[] CreateSolidRgba(int width, int height, byte r, byte g, byte b, byte a)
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