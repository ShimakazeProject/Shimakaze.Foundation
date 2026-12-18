using System.Runtime.Versioning;

using Shimakaze.Foundation.Windowing.Cocoa.Native;
using Shimakaze.Foundation.Windowing.Threading;

namespace Shimakaze.Foundation.Windowing.Cocoa;

/// <summary>
/// 表示基于 macOS Cocoa (AppKit) 的 <see cref="Application"/> 实现。
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class CocoaApplication : Application
{
    private readonly nint _handle;
    private readonly CocoaClipboard _clipboard = new();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <summary>
    /// 初始化 <see cref="CocoaApplication"/> 类的新实例。
    /// </summary>
    /// <param name="dispatcher">可选的调度器实例。</param>
    public CocoaApplication(Dispatcher? dispatcher = null)
        : base(dispatcher)
    {
        _handle = AppKit.Call("NSApplication", "sharedApplication");
        ObjC.Call(_handle, "setActivationPolicy:", (nuint)0);
    }

    /// <inheritdoc />
    public override void Run()
    {
        ObjC.Call(_handle, "activateIgnoringOtherApps:", true);
        ObjC.Call(_handle, "run");
    }

    /// <inheritdoc />
    public override void Shutdown()
        => ObjC.Call(_handle, "terminate:", _handle);
}
