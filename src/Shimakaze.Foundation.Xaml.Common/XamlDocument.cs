using Microsoft.CodeAnalysis.Text;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 表示待编译的单个 XAML 源文档及其逻辑元数据。
/// </summary>
/// <param name="filePath">XAML 源文件的绝对路径或项目内路径。</param>
/// <param name="sourceText">由 Roslyn <see cref="SourceText"/> 承载的 XAML 源码文本。</param>
/// <param name="hintNameBase">生成 C# 源码时使用的基础提示名（不含 <c>.g.cs</c> 后缀）。</param>
/// <param name="targetPath">可选的项目内相对目标路径，用于推导默认命名空间或文件输出子目录。</param>
public sealed class XamlDocument(
    string filePath,
    SourceText sourceText,
    string hintNameBase,
    string? targetPath = null)
{
    /// <summary>
    /// 获取 XAML 源文件的路径。
    /// </summary>
    public string FilePath { get; } = filePath;

    /// <summary>
    /// 获取 XAML 源码的 Roslyn <see cref="SourceText"/> 表示。
    /// </summary>
    public SourceText SourceText { get; } = sourceText;

    /// <summary>
    /// 获取生成 C# 源码时使用的基础提示名（不含扩展名）。
    /// </summary>
    public string HintNameBase { get; } = hintNameBase;

    /// <summary>
    /// 获取可选的项目内相对路径。
    /// </summary>
    public string? TargetPath { get; } = targetPath;
}