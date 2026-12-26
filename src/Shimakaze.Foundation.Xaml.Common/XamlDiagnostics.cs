using Microsoft.CodeAnalysis;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 定义 XAML 解析与编译管线使用的 Roslyn 诊断描述符。
/// </summary>
public static class XamlDiagnostics
{
    private const string Category = "Shimakaze.Foundation.Xaml";

    /// <summary>
    /// XAML 语法或 XML 格式解析失败。
    /// </summary>
    public static readonly DiagnosticDescriptor ParseError = new(
        id: "SFXM0001",
        title: "XAML 语法解析错误",
        messageFormat: "无法解析 XAML 文档“{0}”：{1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    /// 无法在当前 Roslyn <see cref="Compilation"/> 中解析指定的类型或成员符号。
    /// </summary>
    public static readonly DiagnosticDescriptor UnresolvedSymbol = new(
        id: "SFXM0002",
        title: "无法解析 XAML 类型或成员",
        messageFormat: "无法在当前编译上下文中解析“{0}”",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    /// XAML 属性值、绑定表达式或事件签名无效。
    /// </summary>
    public static readonly DiagnosticDescriptor InvalidMemberUsage = new(
        id: "SFXM0003",
        title: "无效的 XAML 成员用法",
        messageFormat: "成员“{0}”的用法无效：{1}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <summary>
    /// 遇到尚未支持的 XAML 语法特性。
    /// </summary>
    public static readonly DiagnosticDescriptor UnsupportedSyntax = new(
        id: "SFXM0004",
        title: "不支持的 XAML 语法",
        messageFormat: "当前版本暂不支持该 XAML 语法：{0}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}