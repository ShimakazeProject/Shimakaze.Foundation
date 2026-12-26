using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Themes.Fluent;

namespace Shimakaze.Foundation.Xaml.Example;

/// <summary>
/// XAML 示例程序的主视图模型，演示双向绑定与状态通知。
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    /// <summary>
    /// 获取或设置用户名称。
    /// </summary>
    public string UserName
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(Greeting));
        }
    } = "Shimakaze";

    /// <summary>
    /// 获取当前按钮点击次数。
    /// </summary>
    public int ClickCount
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(StatusText));
        }
    }

    /// <summary>
    /// 获取或设置一个值，指示当前是否启用深色主题。
    /// </summary>
    public bool IsDarkTheme
    {
        get;
        set => SetProperty(ref field, value);
    } = true;

    /// <summary>
    /// 获取欢迎文案。
    /// </summary>
    public string Greeting => string.IsNullOrWhiteSpace(UserName)
        ? "你好，欢迎使用 Shimakaze.Foundation XAML！"
        : $"你好，{UserName}！";

    /// <summary>
    /// 获取底部状态栏显示文本。
    /// </summary>
    public string StatusText => $"当前点击次数：{ClickCount}";

    /// <summary>
    /// 将点击计数加一。
    /// </summary>
    public void IncrementCount() => ClickCount++;

    /// <summary>
    /// 重置用户名称与点击计数。
    /// </summary>
    public void Reset()
    {
        UserName = "Shimakaze";
        ClickCount = 0;
    }

    /// <summary>
    /// 根据 <see cref="IsDarkTheme"/> 切换应用的 Fluent 深浅主题。
    /// </summary>
    public void OnThemeToggled()
        => FluentTheme.SetTheme(IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light);
}