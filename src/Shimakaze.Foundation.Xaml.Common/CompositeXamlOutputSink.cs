using System.Collections.Generic;
using System.Threading;

using Microsoft.CodeAnalysis;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 将单个编译输出同时扇出到多个 <see cref="IXamlOutputSink"/>（例如同时注入 Roslyn 编译并输出到文件）。
/// </summary>
/// <param name="sinks">目标输出接收器集合。</param>
public sealed class CompositeXamlOutputSink(IReadOnlyList<IXamlOutputSink> sinks) : IXamlOutputSink
{
    /// <summary>
    /// 使用可变参数列表初始化 <see cref="CompositeXamlOutputSink"/> 类的新实例。
    /// </summary>
    public CompositeXamlOutputSink(params IXamlOutputSink[] sinks)
        : this((IReadOnlyList<IXamlOutputSink>)sinks)
    {
    }

    /// <inheritdoc />
    public void EmitSource(XamlGeneratedSource source, CancellationToken cancellationToken = default)
    {
        foreach (var sink in sinks)
            sink.EmitSource(source, cancellationToken);
    }

    /// <inheritdoc />
    public void ReportDiagnostic(Diagnostic diagnostic)
    {
        foreach (var sink in sinks)
            sink.ReportDiagnostic(diagnostic);
    }
}