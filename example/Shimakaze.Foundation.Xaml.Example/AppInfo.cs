namespace Shimakaze.Foundation.Xaml.Example;

/// <summary>
/// 提供供 XAML <c>{x:Bind}</c> 静态成员与函数绑定调用的示例辅助类。
/// </summary>
public static class AppInfo
{
    /// <summary>
    /// 示例窗口标题。
    /// </summary>
    public const string WindowTitle = "Shimakaze.Foundation - WinUI 3 风格 XAML 示例";

    /// <summary>
    /// 格式化底部状态栏文本，供 XAML 函数绑定直接调用。
    /// </summary>
    public static string FormatStatus(string userName, int clickCount)
        => string.IsNullOrWhiteSpace(userName)
            ? $"当前点击次数：{clickCount}"
            : $"{userName} · 当前点击次数：{clickCount}";
}