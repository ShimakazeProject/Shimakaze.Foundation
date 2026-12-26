using System;
using System.IO;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

using Shimakaze.Foundation.Xaml.Common;

namespace Shimakaze.Foundation.Xaml.SourceGenerator;

/// <summary>
/// Shimakaze.Foundation 的 XAML Roslyn 增量源生成器入口。
/// 负责发现项目中的 <c>.xaml</c> 附加文件、装配编译选项并通过 <see cref="IXamlOutputSink"/> 输出生成的 C# 源码。
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class XamlSourceGenerator : IIncrementalGenerator
{
    private const string XamlExtension = ".xaml";
    private const string RootNamespaceProperty = "build_property.RootNamespace";
    private const string OutputDirectoryProperty = "build_property.ShimakazeXamlOutputDirectory";
    private const string EmitDebugCommentsProperty = "build_property.ShimakazeXamlEmitDebugComments";
    private const string TargetPathMetadata = "build_metadata.AdditionalFiles.TargetPath";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var compilationOptionsProvider = context.AnalyzerConfigOptionsProvider
            .Select(static (optionsProvider, _) => CreateCompilationOptions(optionsProvider.GlobalOptions));

        var xamlDocuments = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(XamlExtension, StringComparison.OrdinalIgnoreCase))
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Select(static (pair, cancellationToken) => CreateDocument(pair.Left, pair.Right, cancellationToken))
            .Where(static document => document is not null);

        var pipeline = xamlDocuments
            .Combine(context.CompilationProvider)
            .Combine(compilationOptionsProvider);

        context.RegisterSourceOutput(pipeline, static (productionContext, item) =>
        {
            var document = item.Left.Left;
            if (document is null)
                return;

            var compilation = item.Left.Right;
            var options = item.Right;
            SourceProductionXamlOutputSink outputSink = new(productionContext);

            CompileDocument(document, compilation, options, outputSink, productionContext.CancellationToken);
        });
    }

    private static XamlCompilationOptions CreateCompilationOptions(AnalyzerConfigOptions globalOptions)
    {
        _ = globalOptions.TryGetValue(RootNamespaceProperty, out string? rootNamespace);
        _ = globalOptions.TryGetValue(OutputDirectoryProperty, out string? outputDirectory);
        bool emitDebugComments = globalOptions.TryGetValue(EmitDebugCommentsProperty, out string? emitDebugValue)
            && bool.TryParse(emitDebugValue, out bool parsedEmitDebug)
            && parsedEmitDebug;

        return new(
            rootNamespace: string.IsNullOrWhiteSpace(rootNamespace) ? null : rootNamespace,
            emitDebugComments: emitDebugComments,
            outputDirectory: string.IsNullOrWhiteSpace(outputDirectory) ? null : outputDirectory);
    }

    private static XamlDocument? CreateDocument(
        AdditionalText additionalText,
        AnalyzerConfigOptionsProvider optionsProvider,
        System.Threading.CancellationToken cancellationToken)
    {
        var sourceText = additionalText.GetText(cancellationToken);
        if (sourceText is null)
            return null;

        var fileOptions = optionsProvider.GetOptions(additionalText);
        _ = fileOptions.TryGetValue(TargetPathMetadata, out string? targetPath);

        string hintNameBase = BuildHintNameBase(additionalText.Path, targetPath);
        return new(
            additionalText.Path,
            sourceText,
            hintNameBase,
            string.IsNullOrWhiteSpace(targetPath) ? null : targetPath);
    }

    private static string BuildHintNameBase(string filePath, string? targetPath)
    {
        string raw = targetPath is not null && !string.IsNullOrWhiteSpace(targetPath)
            ? targetPath
            : Path.GetFileName(filePath);
        return raw.Replace('\\', '.').Replace('/', '.');
    }

    private static void CompileDocument(
        XamlDocument document,
        Compilation compilation,
        XamlCompilationOptions options,
        IXamlOutputSink outputSink,
        System.Threading.CancellationToken cancellationToken)
        => CSharpXamlCompiler.Default.Compile(document, compilation, options, outputSink, cancellationToken);
}