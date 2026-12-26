using System;
using System.Collections.ObjectModel;

using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Example;

internal enum GalleryPage : byte
{
    Home,
    Buttons,
    Forms,
    Layouts,
    Navigation,
    Collections,
    Status,
    Overlays,
    MediaMotion,
}

internal sealed record AccentPreset(string Name, Color Color);

internal sealed record TodoTask(string Title, string Tag, uint AccentArgb);

internal sealed record CategoryInfo(
    GalleryPage Page,
    string Glyph,
    string Title,
    string ControlsSummary,
    string Description,
    uint AccentArgb);

internal sealed class DelegateDisposable(Action onDispose) : IDisposable
{
    private bool _disposed;

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        onDispose();
    }
}

internal sealed class GalleryViewModel : ObservableObject
{
    public GalleryViewModel()
    {
        Tasks.Add(new("体验 Fluent 2 深色 / 浅色实时主题与 6 色强调色切换", "Fluent", 0xFF0078D4));
        Tasks.Add(new("验证 NavigationView 侧边导航栏展开与紧凑模式", "Shell", 0xFF8764B8));
        Tasks.Add(new("测试 In-App Acrylic 亚克力 Popup 与模态 Dialog", "Overlay", 0xFF10893E));
        Tasks.Add(new("交互式拖拽 GridSplitter 调整左右面板列宽", "Layout", 0xFFF7630C));
        Tasks.Add(new("尝试 PropertyAnimation 与 PropertyTransition 平滑插值", "Motion", 0xFFE3008C));
    }

    public ObservableCollection<TodoTask> Tasks { get; } = [];

    public GalleryPage ActivePage
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(PageSubtitle));
                OnPropertyChanged(nameof(StatusText));
            }
        }
    } = GalleryPage.Home;

    public ThemeVariant ThemeVariant
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = ThemeVariant.Dark;

    public string UserName
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = "岛风酱";

    public bool EnableNotifications
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = true;

    public double ProgressValue
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = 68;

    public int RepeatCount
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = 10;

    public Stretch ImageStretch
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    } = Stretch.Uniform;

    public string PageTitle => ActivePage switch
    {
        GalleryPage.Home => "总览首页",
        GalleryPage.Buttons => "按钮与开关",
        GalleryPage.Forms => "文本与表单",
        GalleryPage.Layouts => "布局与面板",
        GalleryPage.Navigation => "导航与容器",
        GalleryPage.Collections => "列表与集合",
        GalleryPage.Status => "状态与反馈",
        GalleryPage.Overlays => "浮层与弹窗",
        GalleryPage.MediaMotion => "媒体与动效",
        _ => "Win11 Fluent Gallery",
    };

    public string PageSubtitle => ActivePage switch
    {
        GalleryPage.Home => "WinUI 3 风格分类控件展厅 · 快速浏览 Shimakaze.Foundation 全套 Fluent 2 控件与能力",
        GalleryPage.Buttons => "Buttons & Toggles · Button、ToggleButton、RepeatButton 与 ToggleSwitch 交互状态",
        GalleryPage.Forms => "Text & Forms · TextBox、PasswordBox、NumberBox、CheckBox、RadioButton、Slider 与 ComboBox",
        GalleryPage.Layouts => "Layouts & Panels · StackPanel、Grid + GridSplitter、WrapPanel、Canvas、Border、ScrollViewer 与 Separator",
        GalleryPage.Navigation => "Navigation & Containers · Expander、TabControl / TabItem、NavigationView 与 MenuBar",
        GalleryPage.Collections => "Lists & Collections · ItemsControl 数据模板列表与 ListView + ObservableCollection 集合增删动效",
        GalleryPage.Status => "Status & Feedback · ProgressBar 缓动/未知值、ProgressRing 进度环、InfoBar 开关动效与 ToolTip",
        GalleryPage.Overlays => "Overlays & Dialogs · In-App Acrylic Popup 方位切换、ContextMenu 右键菜单与异步模态 Dialog",
        GalleryPage.MediaMotion => "Media & Motion · Bitmap + Image 缩放、SVG Path / Shapes 渐变画刷与属性动画游乐场",
        _ => string.Empty,
    };

    public string StatusText => $"当前页面：{PageTitle}  ·  主题：{ThemeVariant}  ·  用户：{UserName}  ·  进度：{ProgressValue:0}%  ·  连发计数：{RepeatCount}";

    public void SelectPage(GalleryPage page) => ActivePage = page;

    public void UpdateThemeInfo(ThemeVariant variant) => ThemeVariant = variant;

    public void SelectStretch(Stretch stretch) => ImageStretch = stretch;

    public void IncrementRepeat() => RepeatCount++;

    public void DecrementRepeat() => RepeatCount--;
}