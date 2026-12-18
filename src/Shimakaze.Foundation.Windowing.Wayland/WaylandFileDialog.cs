using System.Collections.Generic;

namespace Shimakaze.Foundation.Windowing.Wayland;

/// <summary>
/// 提供 Wayland 平台的系统原生文件与文件夹选择对话框实现（通过 XDG Desktop Portal）。
/// </summary>
internal sealed class WaylandFileDialog : IFileDialog
{
    /// <inheritdoc />
    public IReadOnlyList<string> OpenFile(Window? owner, OpenFileDialogOptions options)
        => XdgPortalFileDialog.OpenFile(options);

    /// <inheritdoc />
    public string? SaveFile(Window? owner, SaveFileDialogOptions options)
        => XdgPortalFileDialog.SaveFile(options);

    /// <inheritdoc />
    public string? PickFolder(Window? owner, FolderPickerOptions options)
        => XdgPortalFileDialog.PickFolder(options);
}
