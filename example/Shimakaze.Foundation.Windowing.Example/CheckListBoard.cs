using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Shimakaze.Foundation.Windowing.Example;

internal sealed class CheckListBoard(Application app, Window window)
{
    private readonly Lock _lock = new();
    private readonly ApplicationCapabilities _appCaps = app.Capabilities;
    private readonly WindowCapabilities _windowCaps = window.Capabilities;
    private bool _inAltBuffer;
    private string _statusMessage = "输入命令后按回车（h 帮助 / m 测弹窗 / r 刷新 / p|f|s <序号> / q 退出）";
    private bool _showHelp;
    private long _lastRenderTicks;

    private readonly List<CheckItem> _items =
    [
        new("theme", "系统", "启动时系统主题非 Unknown"),
        new("monitors", "系统", "获取显示器列表"),
        new("theme_change", "系统", "切换系统浅色/深色主题"),
        new("tray_click", "系统", "托盘图标左键点击"),
        new("tray_rclick", "系统", "托盘图标右键点击"),
        new("timer", "系统", "DispatcherTimer 每 5 秒 Tick"),
        new("hotkey_reg", "系统", "全局热键 Ctrl+Alt+H 注册"),
        new("hotkey_press", "系统", "全局热键 Ctrl+Alt+H 触发"),

        new("loc", "窗口", "LocationChanged 逻辑坐标"),
        new("size", "窗口", "SizeChanged 逻辑坐标"),
        new("state", "窗口", "StateChanged 状态变更"),
        new("dpi", "窗口", "DpiChanged 跨屏 DPI 变更"),
        new("focus_in", "窗口", "GotFocus 获得焦点"),
        new("focus_out", "窗口", "LostFocus 失去焦点"),
        new("mouse_enter", "窗口", "MouseEnter 鼠标进入"),
        new("mouse_leave", "窗口", "MouseLeave 鼠标离开"),
        new("f1", "窗口", "F1 最小化"),
        new("f2", "窗口", "F2 最大化"),
        new("f3", "窗口", "F3 还原"),
        new("f4", "窗口", "F4 切换全屏"),
        new("f5", "窗口", "F5 切换无边框"),
        new("f6", "窗口", "F6 切换置顶"),

        new("key", "输入", "KeyDown / KeyUp 按键事件"),
        new("key_repeat", "输入", "长按触发 IsRepeat"),
        new("mouse_click", "输入", "MouseDown / MouseUp 点击"),
        new("mouse_wheel", "输入", "MouseWheel 滚轮"),
        new("mouse_move", "输入", "MouseMove 鼠标移动"),
        new("ime", "输入", "中文 IME 组合 Start/Update/End"),
        new("text_input", "输入", "TextInput 文本提交"),
        new("f7", "输入", "F7 开关输入法"),
        new("f8", "输入", "F8 切换 Raw 输入模式并触发事件"),
        new("file_drop", "输入", "拖入文件触发 FileDrop"),

        new("clip_text", "功能", "F9 剪贴板读取纯文本 (text/plain)"),
        new("clip_html", "功能", "F9 剪贴板读取富文本 (text/html)"),
        new("clip_image", "功能", "F9 剪贴板读取图片 (image/*)"),
        new("f10", "功能", "F10 异步打开文件对话框"),
        new("f11", "功能", "F11 设置 16x16 红色自定义光标"),
        new("mbox", "功能", "按 F12 或输入 m 弹出异步 MessageBox"),
    ];

    public void Pass(string id, string note = "") => UpdateItem(id, CheckStatus.Passed, note);

    public void Skip(string id, string note = "") => UpdateItem(id, CheckStatus.Skipped, note);

    public void Fail(string id, string note = "") => UpdateItem(id, CheckStatus.Failed, note);

    public void SetStatus(string message)
    {
        using (_lock.EnterScope())
            _statusMessage = message;

        RenderThrottled();
    }

    public void ToggleHelp()
    {
        using (_lock.EnterScope())
            _showHelp = !_showHelp;
    }

    public void SetByIndex(int oneBasedIndex, CheckStatus status, string note)
    {
        using (_lock.EnterScope())
        {
            if (oneBasedIndex < 1
                || oneBasedIndex > _items.Count)
            {
                _statusMessage = $"序号超出范围: 1..{_items.Count}";
                return;
            }

            var item = _items[oneBasedIndex - 1];
            item.Status = status;
            item.Note = note;
            _statusMessage = $"已更新 #{oneBasedIndex} [{item.Title}] -> {status}";
        }
    }

    private void UpdateItem(string id, CheckStatus status, string note)
    {
        bool changed = false;
        using (_lock.EnterScope())
        {
            foreach (var item in _items)
            {
                if (item.Id != id)
                    continue;

                if (item.Status != status
                    || item.Note != note)
                {
                    item.Status = status;
                    item.Note = note;
                    changed = true;
                }

                break;
            }
        }

        if (changed)
            RenderThrottled();
    }

    private void RenderThrottled()
    {
        long now = Environment.TickCount64;
        long prev = Interlocked.Read(ref _lastRenderTicks);
        if (now - prev < 150)
            return;

        RenderNow();
    }

    public void EnterAltBuffer()
    {
        using (_lock.EnterScope())
        {
            if (Console.IsOutputRedirected
                || _inAltBuffer)
            {
                return;
            }

            Console.Write("\e[?1049h\e[2J\e[H");
            _inAltBuffer = true;
        }
    }

    public void ExitAltBufferAndPrintSummary()
    {
        using (_lock.EnterScope())
        {
            if (_inAltBuffer)
            {
                Console.Write("\e[?1049l");
                _inAltBuffer = false;
            }

            RenderCore(useAltBufferCursor: false);
        }
    }

    public void RenderNow()
    {
        using (_lock.EnterScope())
            RenderCore(useAltBufferCursor: _inAltBuffer);
    }

    private void RenderCore(bool useAltBufferCursor)
    {
        Interlocked.Exchange(ref _lastRenderTicks, Environment.TickCount64);

        StringBuilder sb = new();
        if (useAltBufferCursor)
            sb.Append("\e[?2026h\e[2J\e[H");

        int passed = 0;
        int skipped = 0;
        int failed = 0;
        foreach (var item in _items)
        {
            if (item.Status is CheckStatus.Passed)
                passed++;
            else if (item.Status is CheckStatus.Skipped)
                skipped++;
            else if (item.Status is CheckStatus.Failed)
                failed++;
        }

        sb.AppendLine(CultureInfo.InvariantCulture, $"Shimakaze.Foundation CheckList 向导  |  通过 {passed}/{_items.Count}  跳过 {skipped}  失败 {failed}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"AppCaps: {_appCaps}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"WinCaps: {_windowCaps}");
        sb.AppendLine(new string('-', 76));

        string lastCategory = string.Empty;
        for (int i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            if (item.Category != lastCategory)
            {
                lastCategory = item.Category;
                sb.AppendLine(CultureInfo.InvariantCulture, $"[{lastCategory}]");
            }

            string badge = item.Status switch
            {
                CheckStatus.Passed => "\e[32m[✓]\e[0m",
                CheckStatus.Skipped => "\e[33m[-]\e[0m",
                CheckStatus.Failed => "\e[31m[✗]\e[0m",
                _ => "[ ]"
            };

            string note = item.Note is { Length: > 0 } ? $"  ({item.Note})" : string.Empty;
            sb.AppendLine(CultureInfo.InvariantCulture, $"  {i + 1,2}. {badge} {item.Title}{note}");
        }

        if (_showHelp)
        {
            sb.AppendLine(new string('-', 76));
            sb.AppendLine("命令: p <序号>=通过 | f <序号>=失败 | s <序号>=跳过 | m=弹窗测试 | r=刷新 | h=隐藏帮助 | q=退出");
            sb.AppendLine("参数: win32 | cocoa | wayland | x11（不传则自动探测，Linux 上 Wayland 优先）");
        }

        sb.AppendLine(new string('-', 76));
        sb.AppendLine(_statusMessage);
        if (useAltBufferCursor)
            sb.Append("> \e[?2026l");

        Console.Write(sb.ToString());
    }
}