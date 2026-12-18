using System;
using System.Collections.Generic;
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
    private readonly CocoaFileDialog _fileDialog = new();
    private readonly CocoaMessageBox _messageBox = new();

    /// <inheritdoc />
    public override IClipboard? Clipboard => _clipboard;

    /// <inheritdoc />
    public override IFileDialog? FileDialog => _fileDialog;

    /// <inheritdoc />
    public override IMessageBox? MessageBox => _messageBox;

    /// <inheritdoc />
    public override SystemTheme SystemTheme
    {
        get
        {
            nint appearance = ObjC.Call(_handle, "effectiveAppearance");
            if (appearance is 0)
                return SystemTheme.Light;

            nint nsName = ObjC.Call(appearance, "name");
            string? name = NSStringMarshaller.ConvertToManaged(nsName);
            return name?.Contains("Dark", StringComparison.OrdinalIgnoreCase) is true
                ? SystemTheme.Dark
                : SystemTheme.Light;
        }
    }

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

    /// <inheritdoc />
    public override ITrayIcon? CreateTrayIcon() => new CocoaTrayIcon();

    /// <inheritdoc />
    public override IReadOnlyList<MonitorInfo> GetMonitors()
    {
        nint screens = AppKit.Call("NSScreen", "screens");
        if (screens is 0)
            return [];

        nint count = ObjC.Call(screens, "count");
        if (count <= 0)
            return [];

        List<MonitorInfo> monitors = new((int)count);
        for (int i = 0; i < (int)count; i++)
        {
            nint screen = ObjC.Call(screens, "objectAtIndex:", (nuint)i);
            if (screen is 0)
                continue;

            CGRect frame = ObjC.CallRect(screen, "frame");
            CGRect visibleFrame = ObjC.CallRect(screen, "visibleFrame");
            double scaleFactor = ObjC.CallDouble(screen, "backingScaleFactor");
            nint nsName = ObjC.Call(screen, "localizedName");
            string name = NSStringMarshaller.ConvertToManaged(nsName) ?? string.Empty;

            monitors.Add(new()
            {
                Handle = screen,
                Name = name,
                Bounds = new((int)frame.Origin.X, (int)frame.Origin.Y, (int)frame.Size.Width, (int)frame.Size.Height),
                WorkingArea = new((int)visibleFrame.Origin.X, (int)visibleFrame.Origin.Y, (int)visibleFrame.Size.Width, (int)visibleFrame.Size.Height),
                ScaleFactor = scaleFactor,
                IsPrimary = i is 0
            });
        }

        return monitors;
    }
}
