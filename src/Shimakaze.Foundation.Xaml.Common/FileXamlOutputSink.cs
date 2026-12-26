using System;
using System.Collections.Generic;
using System.Threading;

using Microsoft.CodeAnalysis;

namespace Shimakaze.Foundation.Xaml.Common;

/// <summary>
/// 表示面向文件系统的 XAML 生成产物输出接收器基类（用于 CLI / MSBuild 任务将生成的 C# 源码写入磁盘）。
/// </summary>
/// <param name="outputDirectory">生成文件的目标根目录。</param>
public class FileXamlOutputSink(string outputDirectory) : IXamlOutputSink
{
    private readonly List<Diagnostic> _diagnostics = [];
    private readonly List<string> _emittedFiles = [];

    /// <summary>
    /// 获取目标文件输出根目录。
    /// </summary>
    public string OutputDirectory { get; } = outputDirectory;

    /// <summary>
    /// 获取本次编译期间收集到的全部 Roslyn 诊断信息。
    /// </summary>
    public IReadOnlyList<Diagnostic> Diagnostics => _diagnostics;

    /// <summary>
    /// 获取本次编译期间计划或已完成输出的文件路径集合。
    /// </summary>
    public IReadOnlyList<string> EmittedFiles => _emittedFiles;

    /// <inheritdoc />
    public virtual void EmitSource(XamlGeneratedSource source, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("文件输出落盘逻辑尚未实现。");

    /// <inheritdoc />
    public virtual void ReportDiagnostic(Diagnostic diagnostic)
        => _diagnostics.Add(diagnostic);

    /// <summary>
    /// 记录已输出的目标文件路径，供派生类在完成落盘后调用。
    /// </summary>
    protected void RecordEmittedFile(string fullPath) => _emittedFiles.Add(fullPath);
}