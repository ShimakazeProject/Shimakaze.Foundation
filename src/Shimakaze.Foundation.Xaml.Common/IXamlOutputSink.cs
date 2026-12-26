using System.Threading;

using Microsoft.CodeAnalysis;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 定义 XAML 代码生成产物的统一输出接收器契约，用于屏蔽 Roslyn 内存源生成与磁盘文件落盘之间的差异。
/// </summary>
public interface IXamlOutputSink
{
    /// <summary>
    /// 输出一个生成的 C# 源码单元。
    /// </summary>
    void EmitSource(XamlGeneratedSource source, CancellationToken cancellationToken = default);

    /// <summary>
    /// 报告一条编译期 Roslyn 诊断信息。
    /// </summary>
    void ReportDiagnostic(Diagnostic diagnostic);
}