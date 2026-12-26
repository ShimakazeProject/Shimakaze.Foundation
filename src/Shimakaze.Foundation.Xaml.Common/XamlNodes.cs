using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 表示 XAML 元素上的单个特性节点（如属性赋值、附加属性、事件绑定或指令特性）。
/// </summary>
/// <param name="namespaceUri">特性的 XML 命名空间 URI。</param>
/// <param name="prefix">特性的 XML 命名空间前缀（无前缀时为空字符串）。</param>
/// <param name="localName">特性的本地名称。</param>
/// <param name="value">特性的原始文本值。</param>
/// <param name="span">特性在源文本中的字符范围。</param>
public sealed class XamlAttributeNode(
    string namespaceUri,
    string prefix,
    string localName,
    string value,
    TextSpan span)
{
    /// <summary>
    /// 获取特性的 XML 命名空间 URI。
    /// </summary>
    public string NamespaceUri { get; } = namespaceUri;

    /// <summary>
    /// 获取特性的 XML 命名空间前缀。
    /// </summary>
    public string Prefix { get; } = prefix;

    /// <summary>
    /// 获取特性的本地名称。
    /// </summary>
    public string LocalName { get; } = localName;

    /// <summary>
    /// 获取特性的原始文本值。
    /// </summary>
    public string Value { get; } = value;

    /// <summary>
    /// 获取特性在源文档中的 <see cref="TextSpan"/> 位置范围。
    /// </summary>
    public TextSpan Span { get; } = span;
}

/// <summary>
/// 表示 XAML 语法树中的单个对象元素或属性元素节点。
/// </summary>
/// <param name="namespaceUri">元素的 XML 命名空间 URI。</param>
/// <param name="prefix">元素的 XML 命名空间前缀。</param>
/// <param name="localName">元素的本地名称。</param>
/// <param name="attributes">元素上声明的特性集合。</param>
/// <param name="children">子元素节点集合。</param>
/// <param name="textContent">可选的直接文本内容。</param>
/// <param name="span">元素在源文本中的字符范围。</param>
/// <param name="namespaces">当前元素作用域内有效的 XML 命名空间前缀映射（空键表示默认命名空间）。</param>
public sealed class XamlElementNode(
    string namespaceUri,
    string prefix,
    string localName,
    ImmutableArray<XamlAttributeNode> attributes,
    ImmutableArray<XamlElementNode> children,
    string? textContent,
    TextSpan span,
    ImmutableDictionary<string, string>? namespaces = null)
{
    /// <summary>
    /// 获取元素的 XML 命名空间 URI。
    /// </summary>
    public string NamespaceUri { get; } = namespaceUri;

    /// <summary>
    /// 获取元素的 XML 命名空间前缀。
    /// </summary>
    public string Prefix { get; } = prefix;

    /// <summary>
    /// 获取元素的本地名称。
    /// </summary>
    public string LocalName { get; } = localName;

    /// <summary>
    /// 获取元素上声明的全部特性。
    /// </summary>
    public ImmutableArray<XamlAttributeNode> Attributes { get; } = attributes;

    /// <summary>
    /// 获取当前元素的全部子元素节点。
    /// </summary>
    public ImmutableArray<XamlElementNode> Children { get; } = children;

    /// <summary>
    /// 获取元素包含的直接文本内容；不存在时为 <see langword="null"/>。
    /// </summary>
    public string? TextContent { get; } = textContent;

    /// <summary>
    /// 获取元素在源文档中的 <see cref="TextSpan"/> 位置范围。
    /// </summary>
    public TextSpan Span { get; } = span;

    /// <summary>
    /// 获取当前元素作用域内有效的 XML 命名空间前缀到 URI 的映射。
    /// </summary>
    public ImmutableDictionary<string, string> Namespaces { get; } = namespaces ?? [];
}

/// <summary>
/// 表示已解析的 XAML 文档根节点。
/// </summary>
/// <param name="document">原始 XAML 源文档。</param>
/// <param name="root">文档的根元素节点。</param>
public sealed class XamlDocumentNode(
    XamlDocument document,
    XamlElementNode root)
{
    /// <summary>
    /// 获取关联的原始 XAML 源文档。
    /// </summary>
    public XamlDocument Document { get; } = document;

    /// <summary>
    /// 获取 XAML 文档的根元素节点。
    /// </summary>
    public XamlElementNode Root { get; } = root;
}

/// <summary>
/// 表示 XAML 解析阶段的结果，包含可选的文档语法树与解析诊断集合。
/// </summary>
/// <param name="document">解析成功时返回的文档语法树；失败时为 <see langword="null"/>。</param>
/// <param name="diagnostics">解析过程中产生的 Roslyn 诊断集合。</param>
public sealed class XamlParseResult(
    XamlDocumentNode? document,
    ImmutableArray<Diagnostic> diagnostics)
{
    /// <summary>
    /// 获取解析得到的文档语法树；若存在致命解析错误则为 <see langword="null"/>。
    /// </summary>
    public XamlDocumentNode? Document { get; } = document;

    /// <summary>
    /// 获取解析阶段产生的诊断列表。
    /// </summary>
    public ImmutableArray<Diagnostic> Diagnostics { get; } = diagnostics;

    /// <summary>
    /// 获取一个值，指示解析结果中是否存在错误级别诊断。
    /// </summary>
    public bool HasErrors
    {
        get
        {
            foreach (var diagnostic in Diagnostics)
            {
                if (diagnostic.Severity is DiagnosticSeverity.Error)
                    return true;
            }

            return false;
        }
    }
}