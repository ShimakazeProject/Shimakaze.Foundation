using System.Threading;

using Microsoft.CodeAnalysis;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 定义将 XAML 源码解析为不可变语法树的解析器契约。
/// </summary>
public interface IXamlParser
{
    /// <summary>
    /// 将指定的 <see cref="XamlDocument"/> 解析为 <see cref="XamlParseResult"/>。
    /// </summary>
    XamlParseResult Parse(XamlDocument document, CancellationToken cancellationToken = default);
}

/// <summary>
/// 定义基于 Roslyn <see cref="Compilation"/> 将 XAML 文档编译为 C# 源码的统一编译器契约。
/// </summary>
public interface IXamlCompiler
{
    /// <summary>
    /// 编译指定的 XAML 文档，并通过 <see cref="IXamlOutputSink"/> 输出生成的 C# 源码与诊断信息。
    /// </summary>
    void Compile(
        XamlDocument document,
        Compilation compilation,
        XamlCompilationOptions options,
        IXamlOutputSink output,
        CancellationToken cancellationToken = default);
}