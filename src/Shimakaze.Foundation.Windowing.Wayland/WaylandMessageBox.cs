using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.Versioning;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 表示基于 <c>zenity</c> / <c>kdialog</c> 的 Wayland 消息框实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class WaylandMessageBox : IMessageBox
{
    /// <inheritdoc />
    public MessageBoxResult Show(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(title);

        int? zenityExit = RunZenity(message, title, buttons, icon);
        if (zenityExit is not null)
            return MapZenityResult(buttons, zenityExit.Value);

        int? kdialogExit = RunKdialog(message, title, buttons, icon);
        if (kdialogExit is not null)
            return MapKdialogResult(buttons, kdialogExit.Value);

        return MessageBoxResult.None;
    }

    private static int? RunZenity(string message, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        List<string> args = [];
        switch (buttons)
        {
            case MessageBoxButtons.Ok:
                args.Add(icon switch
                {
                    MessageBoxIcon.Warning => "--warning",
                    MessageBoxIcon.Error => "--error",
                    MessageBoxIcon.None or MessageBoxIcon.Information or MessageBoxIcon.Question or _ => "--info"
                });
                break;
            case MessageBoxButtons.OkCancel:
                args.Add("--question");
                args.Add("--ok-label=确定");
                args.Add("--cancel-label=取消");
                break;
            case MessageBoxButtons.YesNo:
                args.Add("--question");
                args.Add("--ok-label=是");
                args.Add("--cancel-label=否");
                break;
            case MessageBoxButtons.YesNoCancel:
                args.Add("--question");
                args.Add("--ok-label=是");
                args.Add("--cancel-label=否");
                args.Add("--extra-button=取消");
                break;
            case MessageBoxButtons.RetryCancel:
                args.Add("--question");
                args.Add("--ok-label=重试");
                args.Add("--cancel-label=取消");
                break;
            case MessageBoxButtons.AbortRetryIgnore:
                args.Add("--question");
                args.Add("--ok-label=重试");
                args.Add("--cancel-label=中止");
                args.Add("--extra-button=忽略");
                break;
            default:
                break;
        }

        args.Add($"--text={message}");
        if (!string.IsNullOrEmpty(title))
            args.Add($"--title={title}");

        return RunProcess("zenity", args);
    }

    private static int? RunKdialog(string message, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        List<string> args = [];
        switch (buttons)
        {
            case MessageBoxButtons.Ok:
                args.Add(icon switch
                {
                    MessageBoxIcon.Warning => "--sorry",
                    MessageBoxIcon.Error => "--error",
                    MessageBoxIcon.None or MessageBoxIcon.Information or MessageBoxIcon.Question or _ => "--msgbox"
                });
                break;
            case MessageBoxButtons.OkCancel:
            case MessageBoxButtons.RetryCancel:
                args.Add("--yesno");
                break;
            case MessageBoxButtons.YesNo:
                args.Add("--yesno");
                break;
            case MessageBoxButtons.YesNoCancel:
            case MessageBoxButtons.AbortRetryIgnore:
                args.Add("--yesnocancel");
                break;
            default:
                break;
        }

        args.Add(message);
        if (!string.IsNullOrEmpty(title))
        {
            args.Add("--title");
            args.Add(title);
        }

        return RunProcess("kdialog", args);
    }

    private static MessageBoxResult MapZenityResult(MessageBoxButtons buttons, int exitCode) => (buttons, exitCode) switch
    {
        (MessageBoxButtons.Ok, 0) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, 0) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, 1) => MessageBoxResult.Cancel,
        (MessageBoxButtons.YesNo, 0) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNo, 1) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, 0) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNoCancel, 1) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, _) => MessageBoxResult.Cancel,
        (MessageBoxButtons.RetryCancel, 0) => MessageBoxResult.Retry,
        (MessageBoxButtons.RetryCancel, 1) => MessageBoxResult.Cancel,
        (MessageBoxButtons.AbortRetryIgnore, 0) => MessageBoxResult.Retry,
        (MessageBoxButtons.AbortRetryIgnore, 1) => MessageBoxResult.Abort,
        (MessageBoxButtons.AbortRetryIgnore, _) => MessageBoxResult.Ignore,
        _ => MessageBoxResult.None
    };

    private static MessageBoxResult MapKdialogResult(MessageBoxButtons buttons, int exitCode) => (buttons, exitCode) switch
    {
        (MessageBoxButtons.Ok, 0) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, 0) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, 1) => MessageBoxResult.Cancel,
        (MessageBoxButtons.YesNo, 0) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNo, 1) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, 0) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNoCancel, 1) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, 2) => MessageBoxResult.Cancel,
        (MessageBoxButtons.RetryCancel, 0) => MessageBoxResult.Retry,
        (MessageBoxButtons.RetryCancel, 1) => MessageBoxResult.Cancel,
        (MessageBoxButtons.AbortRetryIgnore, 0) => MessageBoxResult.Retry,
        (MessageBoxButtons.AbortRetryIgnore, 1) => MessageBoxResult.Abort,
        (MessageBoxButtons.AbortRetryIgnore, 2) => MessageBoxResult.Ignore,
        _ => MessageBoxResult.None
    };

    private static int? RunProcess(string fileName, IReadOnlyList<string> arguments)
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

            using var process = Process.Start(startInfo);
            if (process is null)
                return null;

            process.WaitForExit();
            return process.ExitCode;
        }
        catch
        {
            return null;
        }
    }
}