using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (NSAlert) 的 <see cref="IMessageBox"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
internal sealed unsafe class CocoaMessageBox : IMessageBox
{
    private const nint NSAlertFirstButtonReturn = 1000;
    private const nint NSAlertSecondButtonReturn = 1001;
    private const nint NSAlertThirdButtonReturn = 1002;

    private static readonly ObjC.BlockDescriptor* DescriptorPtr = CreateBlockDescriptor();

    /// <inheritdoc />
    public Task<MessageBoxResult> ShowAsync(
        Window? owner,
        string message,
        string title = "",
        MessageBoxButtons buttons = MessageBoxButtons.Ok,
        MessageBoxIcon icon = MessageBoxIcon.None,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(title);

        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<MessageBoxResult>(cancellationToken);

        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.CheckAccess())
            return ShowCoreAsync(owner, message, title, buttons, icon, cancellationToken);

        TaskCompletionSource<MessageBoxResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = dispatcher.InvokeAsync(DispatcherPriority.Normal, () =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                tcs.TrySetCanceled(cancellationToken);
                return;
            }

            _ = ShowCoreAsync(owner, message, title, buttons, icon, cancellationToken)
                .ContinueWith(t =>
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
        }, cancellationToken);

        return tcs.Task;
    }

    private static Task<MessageBoxResult> ShowCoreAsync(
        Window? owner,
        string message,
        string title,
        MessageBoxButtons buttons,
        MessageBoxIcon icon,
        CancellationToken cancellationToken)
    {
        using AutoReleasePool pool = new();
        nint alert = ObjC.Call(AppKit.GetClass("NSAlert"), "new");
        if (alert is 0)
            return Task.FromResult(MessageBoxResult.None);

        string headerText = string.IsNullOrEmpty(title) ? message : title;
        string bodyText = string.IsNullOrEmpty(title) ? string.Empty : message;
        ObjC.Call(alert, "setMessageText:", headerText);
        ObjC.Call(alert, "setInformativeText:", bodyText);
        ObjC.Call(alert, "setAlertStyle:", MapAlertStyle(icon));
        AddButtons(alert, buttons);

        nint ownerWindow = owner is CocoaWindow { IsVisible: true, NativeHandle: CocoaNativeHandle { NsWindow: not 0 } nativeHandle }
            ? nativeHandle.NsWindow
            : 0;
        nint blockIsa = ObjC.ConcreteStackBlockIsa;

        // 若提供了可见的父窗口且 Block 可用，优先采用非阻塞 Sheet 弹出（不阻塞主线程事件循环与定时器）。
        if (ownerWindow is not 0
            && blockIsa is not 0)
        {
            TaskCompletionSource<MessageBoxResult> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            AlertCompletionContext context = new(alert, ownerWindow, buttons, tcs);
            var contextHandle = GCHandle.Alloc(context);

            var blockPtr = (ObjC.StackBlock*)NativeMemory.AllocZeroed((nuint)Unsafe.SizeOf<ObjC.StackBlock>());
            blockPtr->Isa = blockIsa;
            blockPtr->Flags = 1 << 25; // BLOCK_HAS_COPY_DISPOSE
            blockPtr->Invoke = (nint)(delegate* unmanaged[Cdecl]<ObjC.StackBlock*, nint, void>)&OnAlertCompletionBlock;
            blockPtr->Descriptor = DescriptorPtr;
            blockPtr->Context = GCHandle.ToIntPtr(contextHandle);
            context.BlockPtr = blockPtr;

            if (cancellationToken.CanBeCanceled)
            {
                context.Registration = cancellationToken.Register(() => _ = Application.Current.Dispatcher.InvokeAsync(DispatcherPriority.High, () =>
                    {
                        if (!tcs.Task.IsCompleted
                            && context is { Alert: not 0, OwnerWindow: not 0 })
                        {
                            nint alertWindow = ObjC.Call(context.Alert, "window");
                            if (alertWindow is not 0)
                                ObjC.Call(context.OwnerWindow, "endSheet:", alertWindow);
                        }
                    }, CancellationToken.None));
            }

            ObjC.Call(alert, "beginSheetModalForWindow:completionHandler:", ownerWindow, (nint)blockPtr);
            if (context.ReleaseRef() <= 0)
                contextHandle.Free();

            return tcs.Task;
        }

        // 无父窗口时让位到下一帧执行独立模态窗口，确保调用方（例如 Closing 事件处理程序）先返回而不卡死当前事件栈。
        TaskCompletionSource<MessageBoxResult> modalTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Application.Current.Dispatcher.InvokeAsync(DispatcherPriority.Normal, () =>
        {
            using AutoReleasePool modalPool = new();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    modalTcs.TrySetCanceled(cancellationToken);
                    return;
                }

                nint response = ObjC.Call(alert, "runModal");
                modalTcs.TrySetResult(MapResult(buttons, response));
            }
            finally
            {
                ObjC.Call(alert, "release");
            }
        }, CancellationToken.None);

        return modalTcs.Task;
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
        if (handle.Target is AlertCompletionContext ctx)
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
        if (handle.Target is AlertCompletionContext ctx
            && ctx.ReleaseRef() <= 0)
        {
            handle.Free();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnAlertCompletionBlock(ObjC.StackBlock* block, nint response)
    {
        if (block is null
            || block->Context is 0)
        {
            return;
        }

        var handle = GCHandle.FromIntPtr(block->Context);
        if (handle.Target is AlertCompletionContext context)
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

    private static nuint MapAlertStyle(MessageBoxIcon icon) => icon switch
    {
        MessageBoxIcon.Warning => 0,  // NSAlertStyleWarning
        MessageBoxIcon.Error => 2,    // NSAlertStyleCritical
        MessageBoxIcon.None or MessageBoxIcon.Information or MessageBoxIcon.Question or _ => 1, // NSAlertStyleInformational
    };

    private static void AddButtons(nint alert, MessageBoxButtons buttons)
    {
        switch (buttons)
        {
            case MessageBoxButtons.Ok:
                ObjC.Call(alert, "addButtonWithTitle:", "OK");
                break;
            case MessageBoxButtons.OkCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "OK");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.YesNo:
                ObjC.Call(alert, "addButtonWithTitle:", "Yes");
                ObjC.Call(alert, "addButtonWithTitle:", "No");
                break;
            case MessageBoxButtons.YesNoCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "Yes");
                ObjC.Call(alert, "addButtonWithTitle:", "No");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.RetryCancel:
                ObjC.Call(alert, "addButtonWithTitle:", "Retry");
                ObjC.Call(alert, "addButtonWithTitle:", "Cancel");
                break;
            case MessageBoxButtons.AbortRetryIgnore:
                ObjC.Call(alert, "addButtonWithTitle:", "Abort");
                ObjC.Call(alert, "addButtonWithTitle:", "Retry");
                ObjC.Call(alert, "addButtonWithTitle:", "Ignore");
                break;
            default:
                ObjC.Call(alert, "addButtonWithTitle:", "OK");
                break;
        }
    }

    private static MessageBoxResult MapResult(MessageBoxButtons buttons, nint response) => (buttons, response) switch
    {
        (MessageBoxButtons.Ok, NSAlertFirstButtonReturn) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Ok,
        (MessageBoxButtons.OkCancel, NSAlertSecondButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.YesNo, NSAlertFirstButtonReturn) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNo, NSAlertSecondButtonReturn) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Yes,
        (MessageBoxButtons.YesNoCancel, NSAlertSecondButtonReturn) => MessageBoxResult.No,
        (MessageBoxButtons.YesNoCancel, NSAlertThirdButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.RetryCancel, NSAlertFirstButtonReturn) => MessageBoxResult.Retry,
        (MessageBoxButtons.RetryCancel, NSAlertSecondButtonReturn) => MessageBoxResult.Cancel,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertFirstButtonReturn) => MessageBoxResult.Abort,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertSecondButtonReturn) => MessageBoxResult.Retry,
        (MessageBoxButtons.AbortRetryIgnore, NSAlertThirdButtonReturn) => MessageBoxResult.Ignore,
        _ => MessageBoxResult.None,
    };

    private sealed class AlertCompletionContext(
        nint alert,
        nint ownerWindow,
        MessageBoxButtons buttons,
        TaskCompletionSource<MessageBoxResult> tcs)
    {
        private int _refCount = 1;
        public nint Alert { get; private set; } = alert;
        public nint OwnerWindow { get; } = ownerWindow;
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
                tcs.TrySetResult(MapResult(buttons, response));
            }
            finally
            {
                if (Alert is not 0)
                {
                    ObjC.Call(Alert, "release");
                    Alert = 0;
                }
            }
        }
    }
}