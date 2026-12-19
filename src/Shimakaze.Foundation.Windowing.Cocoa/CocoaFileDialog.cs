using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Cocoa.Native;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSOpenPanel / NSSavePanel) 的 <see cref="IFileDialog"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed class CocoaFileDialog : IFileDialog
{
    private const nint NSModalResponseOK = 1;

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> OpenFileAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<string>>(cancellationToken);

        nint panel = AppKit.Call("NSOpenPanel", "openPanel");
        if (panel is 0)
            return Task.FromResult<IReadOnlyList<string>>([]);

        ConfigurePanel(panel, options.Title, options.InitialDirectory);
        ObjC.Call(panel, "setCanChooseFiles:", true);
        ObjC.Call(panel, "setCanChooseDirectories:", false);
        ObjC.Call(panel, "setAllowsMultipleSelection:", options.AllowMultiple);

        if (ObjC.Call(panel, "runModal") != NSModalResponseOK)
            return Task.FromResult<IReadOnlyList<string>>([]);

        nint urls = ObjC.Call(panel, "URLs");
        if (urls is 0)
            return Task.FromResult<IReadOnlyList<string>>([]);

        nint count = ObjC.Call(urls, "count");
        List<string> results = [with((int)count)];
        for (int i = 0; i < (int)count; i++)
        {
            nint url = ObjC.Call(urls, "objectAtIndex:", (nuint)i);
            nint nsPath = ObjC.Call(url, "path");
            string? path = NSStringMarshaller.ConvertToManaged(nsPath);
            if (path is not null)
                results.Add(path);
        }

        return Task.FromResult<IReadOnlyList<string>>(results);
    }

    /// <inheritdoc />
    public Task<string?> SaveFileAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<string?>(cancellationToken);

        nint panel = AppKit.Call("NSSavePanel", "savePanel");
        if (panel is 0)
            return Task.FromResult<string?>(null);

        ConfigurePanel(panel, options.Title, options.InitialDirectory);
        if (options.DefaultFileName is not null)
            ObjC.Call(panel, "setNameFieldStringValue:", options.DefaultFileName);

        if (ObjC.Call(panel, "runModal") != NSModalResponseOK)
            return Task.FromResult<string?>(null);

        nint url = ObjC.Call(panel, "URL");
        if (url is 0)
            return Task.FromResult<string?>(null);

        nint nsPath = ObjC.Call(url, "path");
        return Task.FromResult(NSStringMarshaller.ConvertToManaged(nsPath));
    }

    /// <inheritdoc />
    public Task<string?> PickFolderAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<string?>(cancellationToken);

        nint panel = AppKit.Call("NSOpenPanel", "openPanel");
        if (panel is 0)
            return Task.FromResult<string?>(null);

        ConfigurePanel(panel, options.Title, options.InitialDirectory);
        ObjC.Call(panel, "setCanChooseFiles:", false);
        ObjC.Call(panel, "setCanChooseDirectories:", true);

        if (ObjC.Call(panel, "runModal") != NSModalResponseOK)
            return Task.FromResult<string?>(null);

        nint url = ObjC.Call(panel, "URL");
        if (url is 0)
            return Task.FromResult<string?>(null);

        nint nsPath = ObjC.Call(url, "path");
        return Task.FromResult(NSStringMarshaller.ConvertToManaged(nsPath));
    }

    private static void ConfigurePanel(nint panel, string? title, string? initialDirectory)
    {
        if (title is not null)
            ObjC.Call(panel, "setTitle:", title);

        if (initialDirectory is not null)
        {
            nint nsDir = NSStringMarshaller.ConvertToUnmanaged(initialDirectory);
            nint url = ObjC.Call(ObjC.GetClass("NSURL"), "fileURLWithPath:", nsDir);
            ObjC.Call(panel, "setDirectoryURL:", url);
        }
    }
}