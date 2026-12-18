using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Versioning;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 <c>zenity</c> / <c>kdialog</c> 的 Wayland 文件对话框实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class WaylandFileDialog : IFileDialog
{
    /// <inheritdoc />
    public IReadOnlyList<string> OpenFile(Window? owner, OpenFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> args = ["--file-selection"];
        if (options.AllowMultiple)
        {
            args.Add("--multiple");
            args.Add("--separator=\n");
        }

        if (!string.IsNullOrEmpty(options.Title))
            args.Add($"--title={options.Title}");

        if (!string.IsNullOrEmpty(options.InitialDirectory))
            args.Add($"--filename={AppendTrailingSeparator(options.InitialDirectory)}");

        foreach (FileDialogFilter filter in options.Filters)
            args.Add($"--file-filter={BuildZenityFilter(filter)}");

        string? output = RunDialog("zenity", args) ?? RunKdialogOpenFile(options);
        if (string.IsNullOrWhiteSpace(output))
            return [];

        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <inheritdoc />
    public string? SaveFile(Window? owner, SaveFileDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> args = ["--file-selection", "--save", "--confirm-overwrite"];
        if (!string.IsNullOrEmpty(options.Title))
            args.Add($"--title={options.Title}");

        string? initialPath = CombineInitialPath(options.InitialDirectory, options.DefaultFileName);
        if (!string.IsNullOrEmpty(initialPath))
            args.Add($"--filename={initialPath}");

        foreach (FileDialogFilter filter in options.Filters)
            args.Add($"--file-filter={BuildZenityFilter(filter)}");

        string? output = RunDialog("zenity", args) ?? RunKdialogSaveFile(options);
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    /// <inheritdoc />
    public string? PickFolder(Window? owner, FolderPickerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> args = ["--file-selection", "--directory"];
        if (!string.IsNullOrEmpty(options.Title))
            args.Add($"--title={options.Title}");

        if (!string.IsNullOrEmpty(options.InitialDirectory))
            args.Add($"--filename={AppendTrailingSeparator(options.InitialDirectory)}");

        string? output = RunDialog("zenity", args) ?? RunKdialogFolder(options);
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    private static string? RunKdialogOpenFile(OpenFileDialogOptions options)
    {
        List<string> args = [options.AllowMultiple ? "--getopenfilename" : "--getopenfilename"];
        if (options.AllowMultiple)
            args.Add("--multiple");

        if (!string.IsNullOrEmpty(options.Title))
        {
            args.Add("--title");
            args.Add(options.Title);
        }

        if (!string.IsNullOrEmpty(options.InitialDirectory))
            args.Add(options.InitialDirectory);

        return RunDialog("kdialog", args);
    }

    private static string? RunKdialogSaveFile(SaveFileDialogOptions options)
    {
        List<string> args = ["--getsavefilename"];
        if (!string.IsNullOrEmpty(options.Title))
        {
            args.Add("--title");
            args.Add(options.Title);
        }

        string? initialPath = CombineInitialPath(options.InitialDirectory, options.DefaultFileName);
        if (!string.IsNullOrEmpty(initialPath))
            args.Add(initialPath);

        return RunDialog("kdialog", args);
    }

    private static string? RunKdialogFolder(FolderPickerOptions options)
    {
        List<string> args = ["--getexistingdirectory"];
        if (!string.IsNullOrEmpty(options.Title))
        {
            args.Add("--title");
            args.Add(options.Title);
        }

        if (!string.IsNullOrEmpty(options.InitialDirectory))
            args.Add(options.InitialDirectory);

        return RunDialog("kdialog", args);
    }

    private static string? RunDialog(string fileName, IReadOnlyList<string> arguments)
    {
        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (string arg in arguments)
                startInfo.ArgumentList.Add(arg);

            using Process? process = Process.Start(startInfo);
            if (process is null)
                return null;

            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode is 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }

    private static string BuildZenityFilter(FileDialogFilter filter)
    {
        List<string> patterns = new(filter.Extensions.Count);
        foreach (string ext in filter.Extensions)
            patterns.Add($"*.{ext.TrimStart('.')}");

        return $"{filter.Name} | {string.Join(' ', patterns)}";
    }

    private static string AppendTrailingSeparator(string path)
        => path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;

    private static string? CombineInitialPath(string? directory, string? fileName)
    {
        if (!string.IsNullOrEmpty(directory) && !string.IsNullOrEmpty(fileName))
            return Path.Combine(directory, fileName);

        if (!string.IsNullOrEmpty(directory))
            return AppendTrailingSeparator(directory);

        return fileName;
    }
}
