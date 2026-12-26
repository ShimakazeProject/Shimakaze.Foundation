using Shimakaze.Foundation.Controls;

namespace Shimakaze.Foundation.Xaml.Example;

/// <summary>
/// XAML 示例程序的主窗口代码隐藏类。
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>
    /// 获取当前窗口绑定的视图模型（供 XAML <c>{x:Bind ViewModel.*}</c> 直接访问）。
    /// </summary>
    public MainViewModel ViewModel { get; }

    /// <summary>
    /// 初始化 <see cref="MainWindow"/> 类的新实例。
    /// </summary>
    public MainWindow(MainViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
    }
}