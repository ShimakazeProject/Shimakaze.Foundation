using System.Threading;

using Microsoft.CodeAnalysis;

using Shimakaze.Foundation.Xaml.Common;

namespace Shimakaze.Foundation.Xaml.SourceGenerator;

/// <summary>
/// 将 Roslyn <see cref="SourceProductionContext"/> 适配为 <see cref="IXamlOutputSink"/>，
/// 用于在编译期将生成的 C# 源码直接注入编译上下文并上报诊断。
/// </summary>
/// <param name="context">Roslyn 增量源生成输出上下文。</param>
internal sealed class SourceProductionXamlOutputSink(SourceProductionContext context) : IXamlOutputSink
{
    /// <inheritdoc />
    public void EmitSource(XamlGeneratedSource source, CancellationToken cancellationToken = default)
        => context.AddSource(source.HintName, source.SourceText);

    /// <inheritdoc />
    public void ReportDiagnostic(Diagnostic diagnostic)
        => context.ReportDiagnostic(diagnostic);
}