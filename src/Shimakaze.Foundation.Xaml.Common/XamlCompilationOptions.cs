namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 表示 XAML 编译与代码生成管线的配置选项。
/// </summary>
/// <param name="rootNamespace">目标项目的根命名空间。</param>
/// <param name="defaultXmlNamespace">未显式指定 <c>xmlns</c> 时的默认 XAML 命名空间 URI。</param>
/// <param name="emitDebugComments">是否在生成的 C# 代码中附加调试定位注释。</param>
/// <param name="outputDirectory">可选的文件输出根目录；仅在文件输出宿主模式下使用。</param>
public sealed class XamlCompilationOptions(
    string? rootNamespace = null,
    string defaultXmlNamespace = XamlCompilationOptions.DefaultFoundationXmlNamespace,
    bool emitDebugComments = false,
    string? outputDirectory = null)
{
    /// <summary>
    /// <c>Shimakaze.Foundation</c> 的默认 XAML 命名空间 URI。
    /// </summary>
    public const string DefaultFoundationXmlNamespace = "https://github.com/Shimakaze/Shimakaze.Foundation";

    /// <summary>
    /// 获取默认编译选项实例。
    /// </summary>
    public static XamlCompilationOptions Default { get; } = new();

    /// <summary>
    /// 获取目标项目的根命名空间。
    /// </summary>
    public string? RootNamespace { get; } = rootNamespace;

    /// <summary>
    /// 获取默认 XAML 命名空间 URI。
    /// </summary>
    public string DefaultXmlNamespace { get; } = defaultXmlNamespace;

    /// <summary>
    /// 获取一个值，指示是否在生成的 C# 源码中输出调试注释。
    /// </summary>
    public bool EmitDebugComments { get; } = emitDebugComments;

    /// <summary>
    /// 获取可选的文件输出根目录（用于将生成的 <c>.g.cs</c> 写入磁盘）。
    /// </summary>
    public string? OutputDirectory { get; } = outputDirectory;
}