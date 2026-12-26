using System;

using Shimakaze.Foundation.Markup;

[assembly: XmlnsPrefix("https://github.com/Shimakaze/Shimakaze.Foundation", "sf")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation.Controls")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation.Controls.Shapes")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation.Media")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation.Styling")]
[assembly: XmlnsDefinition("https://github.com/Shimakaze/Shimakaze.Foundation", "Shimakaze.Foundation.Data")]

namespace Shimakaze.Foundation.Markup;

/// <summary>
/// 在程序集级别将 XML 命名空间 URI 映射到 CLR 命名空间，供 XAML 源生成器解析本库及第三方控件库的类型。
/// </summary>
/// <param name="xmlNamespace">XAML 中使用的 XML 命名空间 URI。</param>
/// <param name="clrNamespace">对应的 CLR 命名空间全名。</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace) : Attribute
{
    /// <summary>
    /// 获取 XAML 中声明的 XML 命名空间 URI。
    /// </summary>
    public string XmlNamespace { get; } = xmlNamespace;

    /// <summary>
    /// 获取映射到的 CLR 命名空间全名。
    /// </summary>
    public string ClrNamespace { get; } = clrNamespace;
}

/// <summary>
/// 为指定的 XML 命名空间 URI 推荐默认前缀，供工具链与代码生成参考。
/// </summary>
/// <param name="xmlNamespace">XML 命名空间 URI。</param>
/// <param name="prefix">推荐的 XML 前缀。</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class XmlnsPrefixAttribute(string xmlNamespace, string prefix) : Attribute
{
    /// <summary>
    /// 获取 XML 命名空间 URI。
    /// </summary>
    public string XmlNamespace { get; } = xmlNamespace;

    /// <summary>
    /// 获取推荐的 XML 命名空间前缀。
    /// </summary>
    public string Prefix { get; } = prefix;
}