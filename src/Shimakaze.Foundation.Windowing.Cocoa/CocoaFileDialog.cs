using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSOpenPanel / NSSavePanel) 的 <see cref="IFileDialog"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed unsafe class CocoaFileDialog : IFileDialog
{
    private const nint NSModalResponseOK = 1;
    private const nint NSModalResponseCancel = 0;

    private static readonly ObjC.BlockDescriptor* DescriptorPtr = CreateBlockDescriptor();

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> OpenFileAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<IReadOnlyList<string>>(cancellationToken);

        return RunOnUiThreadAsync(
            () => ShowOpenPanelAsync(owner, options, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<string?> SaveFileAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<string?>(cancellationToken);

        return RunOnUiThreadAsync(
            () => ShowSavePanelAsync(owner, options, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<string?> PickFolderAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<string?>(cancellationToken);

        return RunOnUiThreadAsync(
            () => ShowFolderPanelAsync(owner, options, cancellationToken),
            cancellationToken);
    }

    private static Task<T> RunOnUiThreadAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.CheckAccess())
            return action();

        TaskCompletionSource<T> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = dispatcher.InvokeAsync(DispatcherPriority.Normal, () =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                tcs.TrySetCanceled(cancellationToken);
                return;
            }

            try
            {
                _ = action().ContinueWith(t =>
                {
                    if (t.IsCanceled)
                    {
                        tcs.TrySetCanceled();
                    }
                    else if (t is { IsFaulted: true, Exception: not null })
                    {
                        tcs.TrySetException(t.Exception.InnerExceptions);
                    }
                    else
                    {
                        tcs.TrySetResult(t.Result);
                    }
                }, TaskScheduler.Default);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        }, cancellationToken);

        return tcs.Task;
    }

    private static Task<IReadOnlyList<string>> ShowOpenPanelAsync(Window? owner, OpenFileDialogOptions options, CancellationToken cancellationToken)
    {
        using AutoReleasePool pool = new();
        nint panel = AppKit.Call("NSOpenPanel", "openPanel");
        if (panel is 0)
            return Task.FromResult<IReadOnlyList<string>>([]);

        ConfigurePanel(panel, options.Title, options.InitialDirectory, options.Filters);
        ObjC.Call(panel, "setCanChooseFiles:", true);
        ObjC.Call(panel, "setCanChooseDirectories:", false);
        ObjC.Call(panel, "setAllowsMultipleSelection:", options.AllowMultiple);

        return RunPanelAsync(
            panel,
            owner,
            static p =>
            {
                nint urls = ObjC.Call(p, "URLs");
                if (urls is 0)
                    return (IReadOnlyList<string>)[];

                nint count = ObjC.Call(urls, "count");
                List<string> results = [with((int)count)];
                for (int i = 0; i < (int)count; i++)
                {
                    nint url = ObjC.Call(urls, "objectAtIndex:", (nuint)i);
                    nint nsPath = ObjC.Call(url, "path");
                    string? path = NSStringMarshaller.ConvertToManaged(nsPath);
                    if (!string.IsNullOrEmpty(path))
                        results.Add(path);
                }

                return results;
            },
            [],
            cancellationToken);
    }

    private static Task<string?> ShowSavePanelAsync(Window? owner, SaveFileDialogOptions options, CancellationToken cancellationToken)
    {
        using AutoReleasePool pool = new();
        nint panel = AppKit.Call("NSSavePanel", "savePanel");
        if (panel is 0)
            return Task.FromResult<string?>(null);

        ConfigurePanel(panel, options.Title, options.InitialDirectory, options.Filters);
        if (!string.IsNullOrEmpty(options.DefaultFileName))
            ObjC.Call(panel, "setNameFieldStringValue:", options.DefaultFileName);

        return RunPanelAsync(
            panel,
            owner,
            static p =>
            {
                nint url = ObjC.Call(p, "URL");
                if (url is 0)
                    return null;

                nint nsPath = ObjC.Call(url, "path");
                return NSStringMarshaller.ConvertToManaged(nsPath);
            },
            null,
            cancellationToken);
    }

    private static Task<string?> ShowFolderPanelAsync(Window? owner, FolderPickerOptions options, CancellationToken cancellationToken)
    {
        using AutoReleasePool pool = new();
        nint panel = AppKit.Call("NSOpenPanel", "openPanel");
        if (panel is 0)
            return Task.FromResult<string?>(null);

        ConfigurePanel(panel, options.Title, options.InitialDirectory, []);
        ObjC.Call(panel, "setCanChooseFiles:", false);
        ObjC.Call(panel, "setCanChooseDirectories:", true);
        ObjC.Call(panel, "setAllowsMultipleSelection:", false);

        return RunPanelAsync(
            panel,
            owner,
            static p =>
            {
                nint url = ObjC.Call(p, "URL");
                if (url is 0)
                    return null;

                nint nsPath = ObjC.Call(url, "path");
                return NSStringMarshaller.ConvertToManaged(nsPath);
            },
            null,
            cancellationToken);
    }

    private static Task<T> RunPanelAsync<T>(
        nint panel,
        Window? owner,
        Func<nint, T> extractResult,
        T cancelledResult,
        CancellationToken cancellationToken)
    {
        nint blockIsa = ObjC.ConcreteStackBlockIsa;
        if (blockIsa is 0)
        {
            // 若无法加载 Block 符号则安全回退到模态执行
            nint modalResp = ObjC.Call(panel, "runModal");
            return Task.FromResult(modalResp == NSModalResponseOK ? extractResult(panel) : cancelledResult);
        }

        TaskCompletionSource<T> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ObjC.Call(panel, "retain");

        PanelCompletionContext<T> context = new(panel, extractResult, cancelledResult, tcs);
        var contextHandle = GCHandle.Alloc(context);

        var blockPtr = (ObjC.StackBlock*)NativeMemory.AllocZeroed((nuint)Unsafe.SizeOf<ObjC.StackBlock>());
        blockPtr->Isa = blockIsa;
        blockPtr->Flags = 1 << 25; // BLOCK_HAS_COPY_DISPOSE
        blockPtr->Invoke = (nint)(delegate* unmanaged[Cdecl]<ObjC.StackBlock*, nint, void>)&OnPanelCompletionBlock;
        blockPtr->Descriptor = DescriptorPtr;
        blockPtr->Context = GCHandle.ToIntPtr(contextHandle);
        context.BlockPtr = blockPtr;

        if (cancellationToken.CanBeCanceled)
        {
            context.Registration = cancellationToken.Register(() => _ = Application.Current.Dispatcher.InvokeAsync(DispatcherPriority.High, () =>
                {
                    if (!tcs.Task.IsCompleted
                        && context.Panel is not 0)
                    {
                        ObjC.Call(context.Panel, "cancel:", 0);
                    }
                }, CancellationToken.None));
        }

        nint ownerWindow = owner is CocoaWindow { IsVisible: true, NativeHandle: CocoaNativeHandle { NsWindow: not 0 } nativeHandle }
            ? nativeHandle.NsWindow
            : 0;

        if (ownerWindow is not 0)
            ObjC.Call(panel, "beginSheetModalForWindow:completionHandler:", ownerWindow, (nint)blockPtr);
        else
            ObjC.Call(panel, "beginWithCompletionHandler:", (nint)blockPtr);

        // AppKit 已通过 _Block_copy 将栈块拷贝至堆上（触发 OnBlockCopyHelper 增加引用计数），此处释放初始栈块引用。
        if (context.ReleaseRef() <= 0)
            contextHandle.Free();

        return tcs.Task;
    }

    private static void ConfigurePanel(nint panel, string? title, string? initialDirectory, IReadOnlyList<FileDialogFilter> filters)
    {
        if (!string.IsNullOrEmpty(title))
        {
            ObjC.Call(panel, "setTitle:", title);
            ObjC.Call(panel, "setMessage:", title);
        }

        if (!string.IsNullOrEmpty(initialDirectory))
        {
            nint nsDir = NSStringMarshaller.ConvertToUnmanaged(initialDirectory);
            nint url = ObjC.Call(ObjC.GetClass("NSURL"), "fileURLWithPath:", nsDir);
            if (url is not 0)
                ObjC.Call(panel, "setDirectoryURL:", url);
        }

        if (filters is { Count: > 0 })
        {
            nint extArray = ObjC.Call(ObjC.GetClass("NSMutableArray"), "array");
            if (extArray is not 0)
            {
                int added = 0;
                foreach (var filter in filters)
                {
                    foreach (string rawExt in filter.Extensions)
                    {
                        string ext = rawExt.Trim().TrimStart('*', '.');
                        if (string.IsNullOrEmpty(ext)
                            || ext is "*")
                        {
                            continue;
                        }

                        nint nsExt = NSStringMarshaller.ConvertToUnmanaged(ext);
                        if (nsExt is not 0)
                        {
                            ObjC.Call(extArray, "addObject:", nsExt);
                            added++;
                        }
                    }
                }

                if (added > 0)
                    ObjC.Call(panel, "setAllowedFileTypes:", extArray);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnBlockCopyHelper(ObjC.StackBlock* dst, ObjC.StackBlock* src)
    {
        if (src is null
            || src->Context is 0)
        {
            return;
        }

        var handle = GCHandle.FromIntPtr(src->Context);
        if (handle.Target is IPanelCompletionContext ctx)
            ctx.AddRef();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnBlockDisposeHelper(ObjC.StackBlock* src)
    {
        if (src is null
            || src->Context is 0)
        {
            return;
        }

        var handle = GCHandle.FromIntPtr(src->Context);
        if (handle.Target is IPanelCompletionContext ctx
            && ctx.ReleaseRef() <= 0)
        {
            handle.Free();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPanelCompletionBlock(ObjC.StackBlock* block, nint response)
    {
        if (block is null
            || block->Context is 0)
        {
            return;
        }

        var handle = GCHandle.FromIntPtr(block->Context);
        if (handle.Target is IPanelCompletionContext context)
            context.Complete(response);
    }

    private static ObjC.BlockDescriptor* CreateBlockDescriptor()
    {
        var ptr = (ObjC.BlockDescriptor*)NativeMemory.AllocZeroed((nuint)Unsafe.SizeOf<ObjC.BlockDescriptor>());
        ptr->Reserved = 0;
        ptr->Size = (nuint)Unsafe.SizeOf<ObjC.StackBlock>();
        ptr->CopyHelper = (nint)(delegate* unmanaged[Cdecl]<ObjC.StackBlock*, ObjC.StackBlock*, void>)&OnBlockCopyHelper;
        ptr->DisposeHelper = (nint)(delegate* unmanaged[Cdecl]<ObjC.StackBlock*, void>)&OnBlockDisposeHelper;
        return ptr;
    }

    private interface IPanelCompletionContext
    {
        void AddRef();
        int ReleaseRef();
        void Complete(nint response);
    }

    private sealed class PanelCompletionContext<T>(
        nint panel,
        Func<nint, T> extractResult,
        T cancelledResult,
        TaskCompletionSource<T> tcs) : IPanelCompletionContext
    {
        private int _refCount = 1;
        public nint Panel { get; private set; } = panel;
        public ObjC.StackBlock* BlockPtr { get; set; }
        public CancellationTokenRegistration Registration { get; set; }

        public void AddRef() => Interlocked.Increment(ref _refCount);

        public int ReleaseRef()
        {
            int count = Interlocked.Decrement(ref _refCount);
            if (count <= 0
                && BlockPtr is not null)
            {
                NativeMemory.Free(BlockPtr);
                BlockPtr = null;
            }

            return count;
        }

        public void Complete(nint response)
        {
            using AutoReleasePool pool = new();
            Registration.Dispose();

            try
            {
                var result = response == NSModalResponseOK
                    ? extractResult(Panel)
                    : cancelledResult;
                tcs.TrySetResult(result);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
            finally
            {
                if (Panel is not 0)
                {
                    ObjC.Call(Panel, "release");
                    Panel = 0;
                }
            }
        }
    }
}