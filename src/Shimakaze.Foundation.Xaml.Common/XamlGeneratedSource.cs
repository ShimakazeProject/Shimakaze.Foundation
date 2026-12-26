using Microsoft.CodeAnalysis.Text;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 表示 XAML 编译器产出的单个 C# 源码单元，同时适配 Roslyn 内存注入与磁盘文件落盘。
/// </summary>
/// <param name="hintName">Roslyn 源生成器使用的唯一提示名（例如 <c>MainWindow.xaml.g.cs</c>）。</param>
/// <param name="sourceText">生成的 C# 源码文本。</param>
/// <param name="relativeFilePath">输出到文件系统时相对于输出根目录的路径；未指定时回退为 <paramref name="hintName"/>。</param>
public sealed class XamlGeneratedSource(
    string hintName,
    SourceText sourceText,
    string? relativeFilePath = null)
{
    /// <summary>
    /// 获取 Roslyn <c>AddSource</c> 使用的提示名。
    /// </summary>
    public string HintName { get; } = hintName;

    /// <summary>
    /// 获取生成的 C# 源码文本。
    /// </summary>
    public SourceText SourceText { get; } = sourceText;

    /// <summary>
    /// 获取写入文件系统时使用的相对文件路径。
    /// </summary>
    public string RelativeFilePath { get; } = relativeFilePath is not null
        && !string.IsNullOrWhiteSpace(relativeFilePath)
            ? relativeFilePath
            : hintName;
}