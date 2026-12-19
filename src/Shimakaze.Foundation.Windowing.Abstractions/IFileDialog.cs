using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示文件对话框中的文件类型过滤器。
/// </summary>
public sealed class FileDialogFilter(string name, IReadOnlyList<string> extensions)
{
    /// <summary>
    /// 获取过滤器的显示名称（例如“图像文件”）。
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// 获取过滤器的扩展名列表（不含前导点，例如“png”、“jpg”）。
    /// </summary>
    public IReadOnlyList<string> Extensions { get; } = extensions;
}

/// <summary>
/// 表示打开文件对话框的配置选项。
/// </summary>
public sealed class OpenFileDialogOptions
{
    /// <summary>
    /// 获取或设置对话框标题。
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// 获取或设置初始目录路径。
    /// </summary>
    public string? InitialDirectory { get; init; }

    /// <summary>
    /// 获取或设置一个值，指示是否允许选择多个文件。
    /// </summary>
    public bool AllowMultiple { get; init; }

    /// <summary>
    /// 获取或设置文件类型过滤器列表。
    /// </summary>
    public IReadOnlyList<FileDialogFilter> Filters { get; init; } = [];
}

/// <summary>
/// 表示保存文件对话框的配置选项。
/// </summary>
public sealed class SaveFileDialogOptions
{
    /// <summary>
    /// 获取或设置对话框标题。
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// 获取或设置初始目录路径。
    /// </summary>
    public string? InitialDirectory { get; init; }

    /// <summary>
    /// 获取或设置默认文件名。
    /// </summary>
    public string? DefaultFileName { get; init; }

    /// <summary>
    /// 获取或设置文件类型过滤器列表。
    /// </summary>
    public IReadOnlyList<FileDialogFilter> Filters { get; init; } = [];
}

/// <summary>
/// 表示选择文件夹对话框的配置选项。
/// </summary>
public sealed class FolderPickerOptions
{
    /// <summary>
    /// 获取或设置对话框标题。
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// 获取或设置初始目录路径。
    /// </summary>
    public string? InitialDirectory { get; init; }
}

/// <summary>
/// 表示系统原生文件与文件夹选择对话框接口。
/// </summary>
public interface IFileDialog
{
    /// <summary>
    /// 显示打开文件对话框。
    /// </summary>
    /// <param name="owner">
    /// 可选的所有者窗口。
    /// </param>
    /// <param name="options">
    /// 对话框配置选项。
    /// </param>
    /// <param name="cancellationToken">
    /// 取消令牌。
    /// </param>
    /// <returns>
    /// 用户选择的文件路径列表；若取消则返回空列表。
    /// </returns>
    Task<IReadOnlyList<string>> OpenFileAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// 显示保存文件对话框。
    /// </summary>
    /// <param name="owner">
    /// 可选的所有者窗口。
    /// </param>
    /// <param name="options">
    /// 对话框配置选项。
    /// </param>
    /// <param name="cancellationToken">
    /// 取消令牌。
    /// </param>
    /// <returns>
    /// 用户选择的保存文件路径；若取消则返回 <see langword="null"/>。
    /// </returns>
    Task<string?> SaveFileAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// 显示选择文件夹对话框。
    /// </summary>
    /// <param name="owner">
    /// 可选的所有者窗口。
    /// </param>
    /// <param name="options">
    /// 对话框配置选项。
    /// </param>
    /// <param name="cancellationToken">
    /// 取消令牌。
    /// </param>
    /// <returns>
    /// 用户选择的文件夹路径；若取消则返回 <see langword="null"/>。
    /// </returns>
    Task<string?> PickFolderAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken = default);
}