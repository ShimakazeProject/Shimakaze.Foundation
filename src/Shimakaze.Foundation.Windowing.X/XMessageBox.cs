using System;
using System.Diagnostics;
using System.Runtime.Versioning;

namespace Shimakaze.Foundation.Windowing.X;

/// <summary>
/// 表示基于 <c>zenity</c> 的 X11 <see cref="IMessageBox"/> 实现。
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class XMessageBox : IMessageBox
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

        ProcessStartInfo startInfo = new("zenity")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        string dialogType = buttons switch
        {
            MessageBoxButtons.Ok => icon switch
            {
                MessageBoxIcon.Error => "--error",
                MessageBoxIcon.Warning => "--warning",
                MessageBoxIcon.Question => "--question",
                MessageBoxIcon.None or MessageBoxIcon.Information or _ => "--info"
            },
            MessageBoxButtons.OkCancel or MessageBoxButtons.YesNo or MessageBoxButtons.YesNoCancel or MessageBoxButtons.RetryCancel or MessageBoxButtons.AbortRetryIgnore or _ => "--question"
        };

        startInfo.ArgumentList.Add(dialogType);
        startInfo.ArgumentList.Add($"--text={message}");

        if (!string.IsNullOrEmpty(title))
            startInfo.ArgumentList.Add($"--title={title}");

        switch (buttons)
        {
            case MessageBoxButtons.OkCancel:
                startInfo.ArgumentList.Add("--ok-label=OK");
                startInfo.ArgumentList.Add("--cancel-label=Cancel");
                break;

            case MessageBoxButtons.YesNo:
                startInfo.ArgumentList.Add("--ok-label=Yes");
                startInfo.ArgumentList.Add("--cancel-label=No");
                break;

            case MessageBoxButtons.YesNoCancel:
                startInfo.ArgumentList.Add("--ok-label=Yes");
                startInfo.ArgumentList.Add("--cancel-label=No");
                startInfo.ArgumentList.Add("--extra-button=Cancel");
                break;

            case MessageBoxButtons.RetryCancel:
                startInfo.ArgumentList.Add("--ok-label=Retry");
                startInfo.ArgumentList.Add("--cancel-label=Cancel");
                break;

            case MessageBoxButtons.AbortRetryIgnore:
                startInfo.ArgumentList.Add("--ok-label=Retry");
                startInfo.ArgumentList.Add("--cancel-label=Abort");
                startInfo.ArgumentList.Add("--extra-button=Ignore");
                break;
            case MessageBoxButtons.Ok:
                break;
            default:
                break;
        }

        using var process = Process.Start(startInfo);
        if (process is null)
            return MessageBoxResult.None;

        string output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        int exitCode = process.ExitCode;

        return buttons switch
        {
            MessageBoxButtons.Ok => exitCode is 0 ? MessageBoxResult.Ok : MessageBoxResult.None,
            MessageBoxButtons.OkCancel => exitCode is 0 ? MessageBoxResult.Ok : MessageBoxResult.Cancel,
            MessageBoxButtons.YesNo => exitCode is 0 ? MessageBoxResult.Yes : MessageBoxResult.No,
            MessageBoxButtons.YesNoCancel => output is "Cancel"
                ? MessageBoxResult.Cancel
                : exitCode is 0 ? MessageBoxResult.Yes : MessageBoxResult.No,
            MessageBoxButtons.RetryCancel => exitCode is 0 ? MessageBoxResult.Retry : MessageBoxResult.Cancel,
            MessageBoxButtons.AbortRetryIgnore => output is "Ignore"
                ? MessageBoxResult.Ignore
                : exitCode is 0 ? MessageBoxResult.Retry : MessageBoxResult.Abort,
            _ => MessageBoxResult.None
        };
    }
}