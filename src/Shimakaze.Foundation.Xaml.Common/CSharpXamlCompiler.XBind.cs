using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Shimakaze.Foundation.Xaml.Common;

public sealed partial class CSharpXamlCompiler
{
    private sealed partial class EmitContext
    {
        private void EmitEventMarkupExtension(
            string targetVar,
            XamlElementNode ownerElement,
            IEventSymbol eventSymbol,
            XamlAttributeNode attribute)
        {
            string inner = attribute.Value.Trim();
            inner = inner.Substring(1, inner.Length - 2).Trim();

            string exprText;
            if (TryStripExtensionPrefix(inner, "x:Bind", out string xBindArgs))
            {
                exprText = xBindArgs;
            }
            else if (TryStripExtensionPrefix(inner, "x:Static", out string xStaticArgs))
            {
                exprText = xStaticArgs;
            }
            else
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.UnsupportedSyntax,
                    CreateLocation(Document, attribute.Span),
                    attribute.Value));
                return;
            }

            if (string.IsNullOrWhiteSpace(exprText))
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    eventSymbol.Name,
                    "事件标记扩展缺少目标方法路径。"));
                return;
            }

            if (!TryResolveMethodPath(
                exprText.Trim(),
                ownerElement,
                out string methodExpression,
                out var methodSymbol)
                || methodSymbol is null)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.UnresolvedSymbol,
                    CreateLocation(Document, attribute.Span),
                    exprText.Trim()));
                return;
            }

            int eventParamCount = eventSymbol.Type is INamedTypeSymbol { DelegateInvokeMethod: { } invokeMethod }
                ? invokeMethod.Parameters.Length
                : 2;

            int methodParamCount = methodSymbol.Parameters.Length;
            if (methodParamCount is 0)
            {
                string lambdaParams = eventParamCount switch
                {
                    0 => "()",
                    1 => "_",
                    _ => "(_, _)",
                };
                BodyBuilder.Append("        ")
                    .Append(targetVar)
                    .Append('.')
                    .Append(eventSymbol.Name)
                    .Append(" += ")
                    .Append(lambdaParams)
                    .Append(" => ")
                    .Append(methodExpression)
                    .AppendLine("();");
                return;
            }

            if (methodParamCount == eventParamCount)
            {
                BodyBuilder.Append("        ")
                    .Append(targetVar)
                    .Append('.')
                    .Append(eventSymbol.Name)
                    .Append(" += ")
                    .Append(methodExpression)
                    .AppendLine(";");
                return;
            }

            if (methodParamCount is 1
                && eventParamCount is 2)
            {
                BodyBuilder.Append("        ")
                    .Append(targetVar)
                    .Append('.')
                    .Append(eventSymbol.Name)
                    .Append(" += (_, __e) => ")
                    .Append(methodExpression)
                    .AppendLine("(__e);");
                return;
            }

            Output.ReportDiagnostic(Diagnostic.Create(
                XamlDiagnostics.InvalidMemberUsage,
                CreateLocation(Document, attribute.Span),
                eventSymbol.Name,
                $"方法“{exprText.Trim()}”的参数列表与事件“{eventSymbol.Name}”签名不兼容。"));
        }

        private void EmitXStaticProperty(
            string targetVar,
            XamlElementNode ownerElement,
            IPropertySymbol targetProperty,
            XamlAttributeNode attribute,
            string memberPath)
        {
            if (!TryResolveStaticMember(
                memberPath.Trim(),
                ownerElement,
                out string memberExpr,
                out var memberType)
                || memberType is null)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.UnresolvedSymbol,
                    CreateLocation(Document, attribute.Span),
                    memberPath.Trim()));
                return;
            }

            string finalExpr = FormatValueConversion(memberExpr, memberType, targetProperty.Type);
            BodyBuilder.Append("        ")
                .Append(targetVar)
                .Append('.')
                .Append(targetProperty.Name)
                .Append(" = ")
                .Append(finalExpr)
                .AppendLine(";");
        }

        private void EmitXBindProperty(
            string targetVar,
            XamlElementNode ownerElement,
            INamedTypeSymbol targetType,
            IPropertySymbol targetProperty,
            XamlAttributeNode attribute,
            string argsText)
        {
            string? pathExpr = null;
            string modeName = "OneTime";

            foreach (string rawPart in SplitTopLevel(argsText, ','))
            {
                string part = rawPart.Trim();
                if (part.Length is 0)
                    continue;

                int eqIndex = FindTopLevelChar(part, '=');
                if (eqIndex < 0)
                {
                    pathExpr ??= part;
                    continue;
                }

                string key = part.Substring(0, eqIndex).Trim();
                string val = part.Substring(eqIndex + 1).Trim();
                if (string.Equals(key, "Path", StringComparison.Ordinal))
                    pathExpr = val;
                else if (string.Equals(key, "Mode", StringComparison.Ordinal))
                    modeName = val;
            }

            if (pathExpr is null
                || string.IsNullOrWhiteSpace(pathExpr))
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    targetProperty.Name,
                    "{x:Bind} 缺少绑定路径或函数表达式。"));
                return;
            }

            string trimmedExpr = pathExpr.Trim();

            // 1. 函数绑定：{x:Bind FormatTitle(ViewModel.UserName, ViewModel.ClickCount), Mode=OneWay}
            int openParen = FindTopLevelChar(trimmedExpr, '(');
            if (openParen > 0
                && trimmedExpr[trimmedExpr.Length - 1] is ')')
            {
                EmitXBindFunction(
                    targetVar,
                    ownerElement,
                    targetProperty,
                    attribute,
                    trimmedExpr,
                    openParen,
                    modeName);
                return;
            }

            // 2. 静态成员绑定：{x:Bind local:AppInfo.Title}
            if (trimmedExpr.IndexOf(':') >= 0)
            {
                EmitXStaticProperty(targetVar, ownerElement, targetProperty, attribute, trimmedExpr);
                return;
            }

            // 3. 多级路径绑定：{x:Bind ViewModel.Greeting, Mode=OneWay} / {x:Bind ViewModel.UserName, Mode=TwoWay}
            if (!TryResolveValuePath(trimmedExpr, out var resolvedPath))
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.UnresolvedSymbol,
                    CreateLocation(Document, attribute.Span),
                    trimmedExpr));
                return;
            }

            if (string.Equals(modeName, "OneTime", StringComparison.Ordinal))
            {
                string assignExpr = FormatValueConversion(resolvedPath.FullExpression, resolvedPath.ValueType, targetProperty.Type);
                BodyBuilder.Append("        ")
                    .Append(targetVar)
                    .Append('.')
                    .Append(targetProperty.Name)
                    .Append(" = ")
                    .Append(assignExpr)
                    .AppendLine(";");
                return;
            }

            var foundationProperty = FindStaticField(targetType, $"{targetProperty.Name}Property");
            if (foundationProperty is null)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    targetProperty.Name,
                    $"类型“{targetType.Name}”上未找到对应的 {targetProperty.Name}Property 依赖属性，仅支持 Mode=OneTime。"));
                return;
            }

            if (!resolvedPath.LeafOwnerType.IsReferenceType)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    targetProperty.Name,
                    $"属性路径“{trimmedExpr}”的宿主类型“{resolvedPath.LeafOwnerType.ToDisplayString()}”不是引用类型，无法订阅属性变更。"));
                return;
            }

            bool needsSetter = string.Equals(modeName, "TwoWay", StringComparison.Ordinal)
                || string.Equals(modeName, "OneWayToSource", StringComparison.Ordinal);
            if (needsSetter
                && !resolvedPath.HasAccessibleSetter)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    trimmedExpr,
                    $"绑定模式 {modeName} 要求目标成员具有可访问的 setter。"));
                return;
            }

            string ownerTypeFull = resolvedPath.LeafOwnerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string valueTypeFull = resolvedPath.ValueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string targetPropTypeFull = targetProperty.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string propOwnerFull = foundationProperty.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string modeExpr = $"global::Shimakaze.Foundation.Data.BindingMode.{modeName}";

            bool sameType = SymbolEqualityComparer.Default.Equals(resolvedPath.ValueType, targetProperty.Type);
            BodyBuilder.Append("        ")
                .Append(targetVar)
                .Append(".Bind(")
                .Append(propOwnerFull)
                .Append('.')
                .Append(foundationProperty.Name)
                .Append(", global::Shimakaze.Foundation.Data.Binding.From<")
                .Append(ownerTypeFull)
                .Append(", ")
                .Append(valueTypeFull);

            if (sameType)
            {
                BodyBuilder.Append(">(static s => s.")
                    .Append(resolvedPath.LeafMemberName)
                    .Append(", nameof(")
                    .Append(ownerTypeFull)
                    .Append('.')
                    .Append(resolvedPath.LeafMemberName)
                    .Append(')');

                if (needsSetter)
                {
                    BodyBuilder.Append(", static (s, v) => s.")
                        .Append(resolvedPath.LeafMemberName)
                        .Append(" = v, ")
                        .Append(modeExpr);
                }
                else
                {
                    BodyBuilder.Append(", mode: ").Append(modeExpr);
                }

                BodyBuilder.Append(", source: ")
                    .Append(resolvedPath.LeafOwnerExpression)
                    .AppendLine("));");
            }
            else if (targetProperty.Type.SpecialType is SpecialType.System_String)
            {
                BodyBuilder.Append(", ")
                    .Append(targetPropTypeFull)
                    .Append(">(static s => s.")
                    .Append(resolvedPath.LeafMemberName)
                    .Append(", static v => v?.ToString() ?? string.Empty, nameof(")
                    .Append(ownerTypeFull)
                    .Append('.')
                    .Append(resolvedPath.LeafMemberName)
                    .Append("), mode: ")
                    .Append(modeExpr)
                    .Append(", source: ")
                    .Append(resolvedPath.LeafOwnerExpression)
                    .AppendLine("));");
            }
            else
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.InvalidMemberUsage,
                    CreateLocation(Document, attribute.Span),
                    targetProperty.Name,
                    $"源属性类型“{resolvedPath.ValueType.ToDisplayString()}”与目标属性类型“{targetProperty.Type.ToDisplayString()}”不匹配。"));
            }
        }

        private void EmitXBindFunction(
            string targetVar,
            XamlElementNode ownerElement,
            IPropertySymbol targetProperty,
            XamlAttributeNode attribute,
            string exprText,
            int openParen,
            string modeName)
        {
            string calleePath = exprText.Substring(0, openParen).Trim();
            string argsInner = exprText.Substring(openParen + 1, exprText.Length - openParen - 2).Trim();
            List<string> rawArgs = argsInner.Length is 0
                ? []
                : SplitTopLevel(argsInner, ',');

            if (!TryResolveMethodPath(
                calleePath,
                ownerElement,
                out string calleeExpr,
                out var methodSymbol,
                expectedParameterCount: rawArgs.Count)
                || methodSymbol is null)
            {
                Output.ReportDiagnostic(Diagnostic.Create(
                    XamlDiagnostics.UnresolvedSymbol,
                    CreateLocation(Document, attribute.Span),
                    calleePath));
                return;
            }

            List<string> argExprs = [];
            Dictionary<string, (INamedTypeSymbol OwnerType, List<string> PropertyNames)> dependencies = [];

            for (int i = 0; i < rawArgs.Count; i++)
            {
                string rawArg = rawArgs[i].Trim();
                var paramType = methodSymbol.Parameters[i].Type;

                if (rawArg.Length >= 2
                    && rawArg[0] is '\''
                    && rawArg[rawArg.Length - 1] is '\'')
                {
                    string unquoted = rawArg.Substring(1, rawArg.Length - 2);
                    argExprs.Add(SymbolDisplay.FormatLiteral(unquoted, quote: true));
                }
                else if (rawArg.IndexOf(':') >= 0
                    && TryResolveStaticMember(rawArg, ownerElement, out string staticExpr, out _))
                {
                    argExprs.Add(staticExpr);
                }
                else if (TryResolveValuePath(rawArg, out var argPath))
                {
                    argExprs.Add(argPath.FullExpression);
                    if (argPath.LeafOwnerType.IsReferenceType)
                    {
                        if (!dependencies.TryGetValue(argPath.LeafOwnerExpression, out var dep))
                        {
                            dep = (argPath.LeafOwnerType, []);
                            dependencies[argPath.LeafOwnerExpression] = dep;
                        }

                        if (!dep.PropertyNames.Contains(argPath.LeafMemberName))
                            dep.PropertyNames.Add(argPath.LeafMemberName);
                    }
                }
                else if (TryConvertLiteral(rawArg, paramType, out string literalExpr))
                {
                    argExprs.Add(literalExpr);
                }
                else
                {
                    Output.ReportDiagnostic(Diagnostic.Create(
                        XamlDiagnostics.UnresolvedSymbol,
                        CreateLocation(Document, attribute.Span),
                        rawArg));
                    return;
                }
            }

            string callExpr = $"{calleeExpr}({string.Join(", ", argExprs)})";
            string finalExpr = FormatValueConversion(callExpr, methodSymbol.ReturnType, targetProperty.Type);

            if (string.Equals(modeName, "OneTime", StringComparison.Ordinal)
                || dependencies.Count is 0)
            {
                BodyBuilder.Append("        ")
                    .Append(targetVar)
                    .Append('.')
                    .Append(targetProperty.Name)
                    .Append(" = ")
                    .Append(finalExpr)
                    .AppendLine(";");
                return;
            }

            string updateFn = NextTempName("update");
            BodyBuilder.Append("        void ")
                .Append(updateFn)
                .Append("() => ")
                .Append(targetVar)
                .Append('.')
                .Append(targetProperty.Name)
                .Append(" = ")
                .Append(finalExpr)
                .AppendLine(";");
            BodyBuilder.Append("        ").Append(updateFn).AppendLine("();");

            foreach (var entry in dependencies)
            {
                string ownerExpr = entry.Key;
                var ownerType = entry.Value.OwnerType;
                var propNames = entry.Value.PropertyNames;
                string npcVar = NextTempName("npc");
                string ownerTypeFull = ownerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                BodyBuilder.Append("        if (")
                    .Append(ownerExpr)
                    .Append(" is global::System.ComponentModel.INotifyPropertyChanged ")
                    .Append(npcVar)
                    .AppendLine(")");
                BodyBuilder.AppendLine("        {");
                BodyBuilder.Append("            ").Append(npcVar).AppendLine(".PropertyChanged += (_, __e) =>");
                BodyBuilder.AppendLine("            {");
                BodyBuilder.Append("                if (string.IsNullOrEmpty(__e.PropertyName)");
                foreach (string propName in propNames)
                {
                    BodyBuilder.AppendLine()
                        .Append("                    || string.Equals(__e.PropertyName, nameof(")
                        .Append(ownerTypeFull)
                        .Append('.')
                        .Append(propName)
                        .Append("), global::System.StringComparison.Ordinal)");
                }

                BodyBuilder.AppendLine(")");
                BodyBuilder.AppendLine("                {");
                BodyBuilder.Append("                    ").Append(updateFn).AppendLine("();");
                BodyBuilder.AppendLine("                }");
                BodyBuilder.AppendLine("            };");
                BodyBuilder.AppendLine("        }");
            }
        }

        private bool TryResolveValuePath(string path, out ResolvedValuePath result)
        {
            string[] segments = path.Split('.');
            if (segments.Length is 0)
            {
                result = default;
                return false;
            }

            INamedTypeSymbol currentType = RootClassType;
            StringBuilder expr = new("this");

            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i].Trim();
                if (segment.Length is 0)
                {
                    result = default;
                    return false;
                }

                if (i is 0
                    && string.Equals(segment, "this", StringComparison.Ordinal))
                {
                    continue;
                }

                bool isLast = i == segments.Length - 1;
                var prop = FindProperty(currentType, segment);
                if (prop is not null)
                {
                    string ownerExpr = expr.ToString();
                    expr.Append('.').Append(prop.Name);
                    if (isLast)
                    {
                        bool hasSetter = prop.SetMethod is not null
                            && prop.SetMethod.DeclaredAccessibility is (Accessibility.Public or Accessibility.Internal);
                        result = new(
                            expr.ToString(),
                            ownerExpr,
                            currentType,
                            prop.Name,
                            prop.Type,
                            hasSetter);
                        return true;
                    }

                    if (prop.Type is not INamedTypeSymbol nextType)
                    {
                        result = default;
                        return false;
                    }

                    currentType = nextType;
                    continue;
                }

                var field = FindInstanceField(currentType, segment);
                if (field is not null)
                {
                    string ownerExpr = expr.ToString();
                    expr.Append('.').Append(field.Name);
                    if (isLast)
                    {
                        result = new(
                            expr.ToString(),
                            ownerExpr,
                            currentType,
                            field.Name,
                            field.Type,
                            !field.IsReadOnly && !field.IsConst);
                        return true;
                    }

                    if (field.Type is not INamedTypeSymbol nextType)
                    {
                        result = default;
                        return false;
                    }

                    currentType = nextType;
                    continue;
                }

                result = default;
                return false;
            }

            result = default;
            return false;
        }

        private bool TryResolveMethodPath(
            string path,
            XamlElementNode ownerElement,
            out string methodExpression,
            out IMethodSymbol? methodSymbol,
            int? expectedParameterCount = null)
        {
            // 1. 静态方法路径：local:AppActions.ToggleTheme
            int colonIndex = path.IndexOf(':');
            if (colonIndex >= 0)
            {
                int dotIndex = path.LastIndexOf('.');
                if (dotIndex > colonIndex)
                {
                    string prefix = path.Substring(0, colonIndex);
                    string typeName = path.Substring(colonIndex + 1, dotIndex - colonIndex - 1);
                    string methodName = path.Substring(dotIndex + 1);
                    if (ownerElement.Namespaces.TryGetValue(prefix, out string? xmlNs)
                        && ResolveTypeName(xmlNs, typeName, Compilation, Options, XmlnsMap) is { } staticType)
                    {
                        var found = FindMethod(staticType, methodName, isStatic: true, expectedParameterCount);
                        if (found is not null)
                        {
                            methodExpression = $"{staticType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{found.Name}";
                            methodSymbol = found;
                            return true;
                        }
                    }
                }

                methodExpression = string.Empty;
                methodSymbol = null;
                return false;
            }

            // 2. 实例方法路径：IncrementCount / ViewModel.IncrementCount
            string[] segments = path.Split('.');
            if (segments.Length is 0)
            {
                methodExpression = string.Empty;
                methodSymbol = null;
                return false;
            }

            INamedTypeSymbol currentType = RootClassType;
            StringBuilder expr = new("this");

            for (int i = 0; i < segments.Length - 1; i++)
            {
                string segment = segments[i].Trim();
                if (i is 0
                    && string.Equals(segment, "this", StringComparison.Ordinal))
                {
                    continue;
                }

                var prop = FindProperty(currentType, segment);
                if (prop is { Type: INamedTypeSymbol nextPropType })
                {
                    expr.Append('.').Append(prop.Name);
                    currentType = nextPropType;
                    continue;
                }

                var field = FindInstanceField(currentType, segment);
                if (field is { Type: INamedTypeSymbol nextFieldType })
                {
                    expr.Append('.').Append(field.Name);
                    currentType = nextFieldType;
                    continue;
                }

                methodExpression = string.Empty;
                methodSymbol = null;
                return false;
            }

            string targetMethodName = segments[segments.Length - 1].Trim();
            var method = FindMethod(currentType, targetMethodName, isStatic: false, expectedParameterCount)
                ?? FindMethod(currentType, targetMethodName, isStatic: true, expectedParameterCount);
            if (method is not null)
            {
                methodExpression = method.IsStatic
                    ? $"{currentType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{method.Name}"
                    : $"{expr}.{method.Name}";
                methodSymbol = method;
                return true;
            }

            methodExpression = string.Empty;
            methodSymbol = null;
            return false;
        }

        private bool TryResolveStaticMember(
            string path,
            XamlElementNode ownerElement,
            out string memberExpression,
            out ITypeSymbol? memberType)
        {
            int dotIndex = path.LastIndexOf('.');
            if (dotIndex <= 0)
            {
                memberExpression = string.Empty;
                memberType = null;
                return false;
            }

            string typePart = path.Substring(0, dotIndex).Trim();
            string memberName = path.Substring(dotIndex + 1).Trim();
            string prefix = string.Empty;
            string typeName = typePart;
            int colonIndex = typePart.IndexOf(':');
            if (colonIndex >= 0)
            {
                prefix = typePart.Substring(0, colonIndex);
                typeName = typePart.Substring(colonIndex + 1);
            }

            if (!ownerElement.Namespaces.TryGetValue(prefix, out string? xmlNs))
                xmlNs = string.Empty;

            var ownerType = ResolveTypeName(xmlNs, typeName, Compilation, Options, XmlnsMap);
            if (ownerType is null)
            {
                memberExpression = string.Empty;
                memberType = null;
                return false;
            }

            string ownerTypeFull = ownerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            foreach (var member in ownerType.GetMembers(memberName))
            {
                if (member is IPropertySymbol { IsStatic: true } prop)
                {
                    memberExpression = $"{ownerTypeFull}.{prop.Name}";
                    memberType = prop.Type;
                    return true;
                }

                if (member is IFieldSymbol { IsStatic: true } field)
                {
                    memberExpression = $"{ownerTypeFull}.{field.Name}";
                    memberType = field.Type;
                    return true;
                }
            }

            memberExpression = string.Empty;
            memberType = null;
            return false;
        }

        private static IFieldSymbol? FindInstanceField(INamedTypeSymbol type, string name)
        {
            for (var current = type; current is not null; current = current.BaseType)
            {
                foreach (var member in current.GetMembers(name))
                {
                    if (member is IFieldSymbol { IsStatic: false } field)
                        return field;
                }
            }

            return null;
        }

        private static IMethodSymbol? FindMethod(
            INamedTypeSymbol type,
            string name,
            bool isStatic,
            int? expectedParameterCount)
        {
            IMethodSymbol? fallback = null;
            for (var current = type; current is not null; current = current.BaseType)
            {
                foreach (var member in current.GetMembers(name))
                {
                    if (member is not IMethodSymbol method
                        || method.MethodKind is not MethodKind.Ordinary
                        || method.IsStatic != isStatic)
                    {
                        continue;
                    }

                    if (expectedParameterCount is { } expected)
                    {
                        if (method.Parameters.Length == expected)
                            return method;
                    }
                    else
                    {
                        if (method.Parameters.Length is 0)
                            return method;

                        fallback ??= method;
                    }
                }
            }

            return fallback;
        }

        private static string FormatValueConversion(string expr, ITypeSymbol sourceType, ITypeSymbol targetType)
        {
            if (SymbolEqualityComparer.Default.Equals(sourceType, targetType))
                return expr;

            if (targetType.SpecialType is SpecialType.System_String)
                return $"({expr})?.ToString() ?? string.Empty";

            return expr;
        }

        private static bool TryStripExtensionPrefix(string inner, string extensionName, out string remainder)
        {
            if (string.Equals(inner, extensionName, StringComparison.Ordinal))
            {
                remainder = string.Empty;
                return true;
            }

            if (inner.StartsWith(extensionName, StringComparison.Ordinal)
                && inner.Length > extensionName.Length
                && char.IsWhiteSpace(inner[extensionName.Length]))
            {
                remainder = inner.Substring(extensionName.Length).Trim();
                return true;
            }

            remainder = string.Empty;
            return false;
        }

        private static List<string> SplitTopLevel(string text, char separator)
        {
            List<string> result = [];
            int depth = 0;
            bool inSingleQuote = false;
            int start = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch is '\'')
                {
                    inSingleQuote = !inSingleQuote;
                    continue;
                }

                if (inSingleQuote)
                    continue;

                if (ch is '(' or '{' or '[')
                    depth++;
                else if (ch is ')' or '}' or ']')
                    depth = Math.Max(0, depth - 1);
                else if (ch == separator && depth is 0)
                {
                    result.Add(text.Substring(start, i - start));
                    start = i + 1;
                }
            }

            if (start <= text.Length)
                result.Add(text.Substring(start));

            return result;
        }

        private static int FindTopLevelChar(string text, char target)
        {
            int depth = 0;
            bool inSingleQuote = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch is '\'')
                {
                    inSingleQuote = !inSingleQuote;
                    continue;
                }

                if (inSingleQuote)
                    continue;

                if (ch == target && depth is 0)
                    return i;

                if (ch is '(' or '{' or '[')
                    depth++;
                else if (ch is ')' or '}' or ']')
                    depth = Math.Max(0, depth - 1);
            }

            return -1;
        }

        private readonly struct ResolvedValuePath(
            string fullExpression,
            string leafOwnerExpression,
            INamedTypeSymbol leafOwnerType,
            string leafMemberName,
            ITypeSymbol valueType,
            bool hasAccessibleSetter)
        {
            public string FullExpression { get; } = fullExpression;

            public string LeafOwnerExpression { get; } = leafOwnerExpression;

            public INamedTypeSymbol LeafOwnerType { get; } = leafOwnerType;

            public string LeafMemberName { get; } = leafMemberName;

            public ITypeSymbol ValueType { get; } = valueType;

            public bool HasAccessibleSetter { get; } = hasAccessibleSetter;
        }
    }
}