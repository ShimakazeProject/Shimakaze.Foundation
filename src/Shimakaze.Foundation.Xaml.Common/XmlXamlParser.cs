using System;
using System.Collections.Immutable;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 基于 <see cref="XDocument"/> 的默认 XAML 语法解析器实现，保留行列位置信息以支持精准的 Roslyn 诊断定位。
/// </summary>
public sealed class XmlXamlParser : IXamlParser
{
    /// <summary>
    /// 获取共享的默认解析器实例。
    /// </summary>
    public static XmlXamlParser Instance { get; } = new();

    /// <inheritdoc />
    public XamlParseResult Parse(XamlDocument document, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string text = document.SourceText.ToString();
        XDocument xmlDocument;
        try
        {
            xmlDocument = XDocument.Parse(text, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            var location = CreateLocation(document, ex.LineNumber, ex.LinePosition);
            var diagnostic = Diagnostic.Create(
                XamlDiagnostics.ParseError,
                location,
                document.FilePath,
                ex.Message);
            return new(null, [diagnostic]);
        }

        if (xmlDocument.Root is null)
        {
            var diagnostic = Diagnostic.Create(
                XamlDiagnostics.ParseError,
                Location.Create(document.FilePath, default, default),
                document.FilePath,
                "XAML 文档缺少根元素。");
            return new(null, [diagnostic]);
        }

        var rootNode = ConvertElement(
            xmlDocument.Root,
            document.SourceText,
            [],
            cancellationToken);
        return new(new(document, rootNode), []);
    }

    private static XamlElementNode ConvertElement(
        XElement element,
        SourceText sourceText,
        ImmutableDictionary<string, string> inheritedNamespaces,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var namespacesBuilder = inheritedNamespaces.ToBuilder();
        var attributesBuilder = ImmutableArray.CreateBuilder<XamlAttributeNode>();
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                string declaredPrefix = attribute.Name.NamespaceName.Length is 0
                    ? string.Empty
                    : attribute.Name.LocalName;
                namespacesBuilder[declaredPrefix] = attribute.Value;
                continue;
            }

            string attrNs = attribute.Name.NamespaceName;
            string attrPrefix = string.IsNullOrEmpty(attrNs)
                ? string.Empty
                : element.GetPrefixOfNamespace(attribute.Name.Namespace) ?? string.Empty;
            var attrSpan = GetSpan(attribute, sourceText);

            attributesBuilder.Add(new(
                attrNs,
                attrPrefix,
                attribute.Name.LocalName,
                attribute.Value,
                attrSpan));
        }

        var currentNamespaces = namespacesBuilder.ToImmutable();
        var childrenBuilder = ImmutableArray.CreateBuilder<XamlElementNode>();
        foreach (var child in element.Elements())
            childrenBuilder.Add(ConvertElement(child, sourceText, currentNamespaces, cancellationToken));

        string? textContent = null;
        if (childrenBuilder.Count is 0)
        {
            string rawText = element.Value;
            if (!string.IsNullOrWhiteSpace(rawText))
                textContent = rawText.Trim();
        }

        string elementNs = element.Name.NamespaceName;
        string elementPrefix = string.IsNullOrEmpty(elementNs)
            ? string.Empty
            : element.GetPrefixOfNamespace(element.Name.Namespace) ?? string.Empty;
        var elementSpan = GetSpan(element, sourceText);

        return new(
            elementNs,
            elementPrefix,
            element.Name.LocalName,
            attributesBuilder.ToImmutable(),
            childrenBuilder.ToImmutable(),
            textContent,
            elementSpan,
            currentNamespaces);
    }

    private static TextSpan GetSpan(IXmlLineInfo lineInfo, SourceText sourceText)
    {
        if (!lineInfo.HasLineInfo())
            return default;

        int lineIndex = Math.Max(0, Math.Min(lineInfo.LineNumber - 1, sourceText.Lines.Count - 1));
        var line = sourceText.Lines[lineIndex];
        int columnOffset = Math.Max(0, Math.Min(lineInfo.LinePosition - 1, line.End - line.Start));
        int position = line.Start + columnOffset;
        int length = Math.Min(1, Math.Max(0, sourceText.Length - position));
        return new(position, length);
    }

    private static Location CreateLocation(XamlDocument document, int lineNumber, int linePosition)
    {
        var sourceText = document.SourceText;
        if (sourceText.Lines.Count is 0)
            return Location.Create(document.FilePath, default, default);

        int lineIndex = Math.Max(0, Math.Min(lineNumber - 1, sourceText.Lines.Count - 1));
        var line = sourceText.Lines[lineIndex];
        int columnOffset = Math.Max(0, Math.Min(linePosition - 1, line.End - line.Start));
        int position = line.Start + columnOffset;
        int length = Math.Min(1, Math.Max(0, sourceText.Length - position));
        TextSpan span = new(position, length);
        LinePosition linePos = new(lineIndex, columnOffset);
        return Location.Create(document.FilePath, span, new(linePos, linePos));
    }
}