using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 <c>zenity</c> 的 X11 <see cref="IFileDialog"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class XFileDialog : IFileDialog
{
    /// <inheritdoc />
    public IReadOnlyList<string> OpenFile(Window? owner, OpenFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ProcessStartInfo startInfo = CreateBaseStartInfo();
        startInfo.ArgumentList.Add("--file-selection");

        if (options.AllowMultiple)
        {
            startInfo.ArgumentList.Add("--multiple");
            startInfo.ArgumentList.Add("--separator=\n");
        }

        ApplyCommonOptions(startInfo, options.Title, options.InitialDirectory, null, options.Filters);

        string? output = RunZenity(startInfo);
        if (string.IsNullOrWhiteSpace(output))
            return [];

        return options.AllowMultiple
            ? output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [output.Trim()];
    }

    /// <inheritdoc />
    public string? SaveFile(Window? owner, SaveFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ProcessStartInfo startInfo = CreateBaseStartInfo();
        startInfo.ArgumentList.Add("--file-selection");
        startInfo.ArgumentList.Add("--save");
        startInfo.ArgumentList.Add("--confirm-overwrite");

        ApplyCommonOptions(startInfo, options.Title, options.InitialDirectory, options.DefaultFileName, options.Filters);

        string? output = RunZenity(startInfo);
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    /// <inheritdoc />
    public string? PickFolder(Window? owner, FolderPickerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        ProcessStartInfo startInfo = CreateBaseStartInfo();
        startInfo.ArgumentList.Add("--file-selection");
        startInfo.ArgumentList.Add("--directory");

        ApplyCommonOptions(startInfo, options.Title, options.InitialDirectory, null, []);

        string? output = RunZenity(startInfo);
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    private static ProcessStartInfo CreateBaseStartInfo()
        => new("zenity")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

    private static void ApplyCommonOptions(
        ProcessStartInfo startInfo,
        string? title,
        string? initialDirectory,
        string? defaultFileName,
        IReadOnlyList<FileDialogFilter> filters)
    {
        if (!string.IsNullOrEmpty(title))
            startInfo.ArgumentList.Add($"--title={title}");

        if (!string.IsNullOrEmpty(initialDirectory) || !string.IsNullOrEmpty(defaultFileName))
        {
            string filename = !string.IsNullOrEmpty(initialDirectory) && !string.IsNullOrEmpty(defaultFileName)
                ? Path.Combine(initialDirectory, defaultFileName)
                : !string.IsNullOrEmpty(initialDirectory)
                    ? initialDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar
                    : defaultFileName!;
            startInfo.ArgumentList.Add($"--filename={filename}");
        }

        foreach (var filter in filters)
        {
            if (filter.Extensions.Count is 0)
                continue;

            List<string> patterns = [];
            foreach (string ext in filter.Extensions)
                patterns.Add($"*.{ext.TrimStart('.')}");

            startInfo.ArgumentList.Add($"--file-filter={filter.Name} | {string.Join(' ', patterns)}");
        }
    }

    private static string? RunZenity(ProcessStartInfo startInfo)
    {
        using Process? process = Process.Start(startInfo);
        if (process is null)
            return null;

        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode is 0 ? output : null;
    }
}
