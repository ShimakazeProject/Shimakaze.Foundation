using System;
using System.ComponentModel;

using Shimakaze.Foundation.Windowing.Input;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示平台无关的窗口抽象基类。
/// </summary>
public abstract class Window : IDisposable
{
    /// <summary>
    /// 获取底层平台相关的原生窗口句柄。
    /// </summary>
    public abstract IWindowNativeHandle NativeHandle { get; }

    /// <summary>
    /// 为当前窗口创建基于原生窗口接口的软件像素呈现器，用于 CPU 光栅渲染输出。
    /// </summary>
    /// <returns>绑定到当前窗口的 <see cref="ISoftwareWindowPresenter"/> 实例。</returns>
    public virtual ISoftwareWindowPresenter CreateSoftwarePresenter()
        => throw new PlatformNotSupportedException($"当前窗口后端 {NativeHandle.BackendKind} 不支持软件像素呈现。");

    /// <summary>
    /// 获取或设置窗口标题。
    /// </summary>
    public abstract string Title { get; set; }

    /// <summary>
    /// 获取当前平台窗口支持的功能集合。
    /// </summary>
    public virtual WindowCapabilities Capabilities => WindowCapabilities.None;

    /// <summary>
    /// 获取或设置窗口左上角的逻辑位置。
    /// </summary>
    public abstract LogicalPoint Location { get; set; }

    /// <summary>
    /// 获取或设置窗口的逻辑尺寸。
    /// </summary>
    public abstract LogicalSize Size { get; set; }

    /// <summary>
    /// 获取窗口客户区的物理像素尺寸。
    /// </summary>
    public virtual PixelSize ClientPixelSize => new(
        (int)Math.Round(Size.Width * ScaleFactor),
        (int)Math.Round(Size.Height * ScaleFactor));

    /// <summary>
    /// 获取一个值，该值指示窗口当前是否可见。
    /// </summary>
    public abstract bool IsVisible { get; }

    /// <summary>
    /// 获取一个值，该值指示窗口当前是否拥有输入焦点。
    /// </summary>
    public virtual bool IsFocused => false;

    /// <summary>
    /// 获取当前窗口的 DPI 缩放比例（1.0 表示 100%）。
    /// </summary>
    public virtual float ScaleFactor => 1.0f;

    /// <summary>
    /// 获取或设置窗口的鼠标光标样式。
    /// </summary>
    public virtual CursorType Cursor { get; set; } = CursorType.Arrow;

    /// <summary>
    /// 获取或设置窗口的当前显示状态（常规、最小化或最大化）。
    /// </summary>
    public abstract WindowState WindowState { get; set; }

    /// <summary>
    /// 获取或设置窗口的输入采集模式（标准模式或原始输入模式）。
    /// </summary>
    public virtual InputMode InputMode { get; set; } = InputMode.Standard;

    /// <summary>
    /// 在窗口位置发生更改时发生。
    /// </summary>
    public event EventHandler<WindowLocationChangedEventArgs>? LocationChanged;

    /// <summary>
    /// 在窗口尺寸发生更改时发生。
    /// </summary>
    public event EventHandler<WindowSizeChangedEventArgs>? SizeChanged;

    /// <summary>
    /// 在窗口状态（常规、最小化、最大化）发生更改时发生。
    /// </summary>
    public event EventHandler<WindowStateChangedEventArgs>? StateChanged;

    /// <summary>
    /// 在窗口 DPI 缩放比例发生更改时发生。
    /// </summary>
    public event EventHandler<DpiChangedEventArgs>? DpiChanged;

    /// <summary>
    /// 在窗口获得输入焦点时发生。
    /// </summary>
    public event EventHandler? GotFocus;

    /// <summary>
    /// 在窗口失去输入焦点时发生。
    /// </summary>
    public event EventHandler? LostFocus;

    /// <summary>
    /// 在鼠标指针进入窗口客户区时发生。
    /// </summary>
    public event EventHandler? MouseEnter;

    /// <summary>
    /// 在鼠标指针离开窗口客户区时发生。
    /// </summary>
    public event EventHandler? MouseLeave;

    /// <summary>
    /// 在窗口接收到文本字符或 IME 输入法提交的文本时发生。
    /// </summary>
    public event EventHandler<TextInputEventArgs>? TextInput;

    /// <summary>
    /// 在窗口即将关闭时发生。可通过设置 <see cref="CancelEventArgs.Cancel"/> 取消关闭操作。
    /// </summary>
    public event CancelEventHandler? Closing;

    /// <summary>
    /// 在窗口关闭后发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 在窗口拥有焦点时按下键盘按键时发生。
    /// </summary>
    public event EventHandler<KeyEventArgs>? KeyDown;

    /// <summary>
    /// 在窗口拥有焦点时释放键盘按键时发生。
    /// </summary>
    public event EventHandler<KeyEventArgs>? KeyUp;

    /// <summary>
    /// 在窗口客户区内按下鼠标按键时发生。
    /// </summary>
    public event EventHandler<MouseButtonEventArgs>? MouseDown;

    /// <summary>
    /// 在窗口客户区内释放鼠标按键时发生。
    /// </summary>
    public event EventHandler<MouseButtonEventArgs>? MouseUp;

    /// <summary>
    /// 在窗口客户区内移动鼠标时发生。
    /// </summary>
    public event EventHandler<MouseMoveEventArgs>? MouseMove;

    /// <summary>
    /// 在窗口客户区内滚动鼠标滚轮时发生。
    /// </summary>
    public event EventHandler<MouseWheelEventArgs>? MouseWheel;

    /// <summary>
    /// 当文件拖放到窗口中时发生。
    /// </summary>
    public event EventHandler<FileDropEventArgs>? FileDrop;

    /// <summary>
    /// 当输入法（IME）组合输入开始时发生。
    /// </summary>
    public event EventHandler? ImeCompositionStart;

    /// <summary>
    /// 当输入法（IME）组合输入内容或光标位置更新时发生。
    /// </summary>
    public event EventHandler<ImeCompositionEventArgs>? ImeCompositionUpdate;

    /// <summary>
    /// 当输入法（IME）组合输入结束时发生。
    /// </summary>
    public event EventHandler? ImeCompositionEnd;

    /// <summary>
    /// 引发 <see cref="ImeCompositionStart"/> 事件。
    /// </summary>
    protected virtual void OnImeCompositionStart() => ImeCompositionStart?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// 引发 <see cref="ImeCompositionUpdate"/> 事件。
    /// </summary>
    /// <param name="e">
    /// 包含事件数据的 <see cref="ImeCompositionEventArgs"/>。
    /// </param>
    protected virtual void OnImeCompositionUpdate(ImeCompositionEventArgs e) => ImeCompositionUpdate?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="ImeCompositionEnd"/> 事件。
    /// </summary>
    protected virtual void OnImeCompositionEnd() => ImeCompositionEnd?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// 获取或设置一个值，指示窗口是否为无边框模式。
    /// </summary>
    public virtual bool IsBorderless { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示窗口是否始终置于其他窗口之上。
    /// </summary>
    public virtual bool IsTopMost { get; set; }

    /// <summary>
    /// 获取或设置窗口的不透明度（0.0 到 1.0）。
    /// </summary>
    public virtual double Opacity { get; set; } = 1.0;

    /// <summary>
    /// 获取或设置窗口的最小逻辑尺寸（0 表示不限制）。
    /// </summary>
    public virtual LogicalSize MinSize { get; set; }

    /// <summary>
    /// 获取或设置窗口的最大逻辑尺寸（0 表示不限制）。
    /// </summary>
    public virtual LogicalSize MaxSize { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示窗口是否处于全屏模式。
    /// </summary>
    public virtual bool IsFullscreen { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示当前窗口是否启用输入法（IME）。
    /// </summary>
    public virtual bool IsImeEnabled { get; set; }

    /// <summary>
    /// 设置窗口的图标（RGBA32 像素数据）。
    /// </summary>
    /// <param name="rgbaData">
    /// RGBA32 格式的像素字节数据（长度应为 <c>width * height * 4</c>）。
    /// </param>
    /// <param name="width">
    /// 图标宽度（像素）。
    /// </param>
    /// <param name="height">
    /// 图标高度（像素）。
    /// </param>
    public virtual void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height)
    {
    }

    /// <summary>
    /// 为窗口设置自定义鼠标光标（RGBA32 像素数据）。
    /// </summary>
    /// <param name="rgbaData">
    /// RGBA32 格式的像素字节数据（长度应为 <c>width * height * 4</c>）。
    /// </param>
    /// <param name="width">
    /// 光标宽度（像素）。
    /// </param>
    /// <param name="height">
    /// 光标高度（像素）。
    /// </param>
    /// <param name="hotX">
    /// 光标热点的 X 坐标。
    /// </param>
    /// <param name="hotY">
    /// 光标热点的 Y 坐标。
    /// </param>
    public virtual void SetCustomCursor(ReadOnlySpan<byte> rgbaData, int width, int height, int hotX = 0, int hotY = 0)
    {
    }

    /// <summary>
    /// 引发 <see cref="FileDrop"/> 事件。
    /// </summary>
    /// <param name="e">
    /// 包含事件数据的 <see cref="FileDropEventArgs"/>。
    /// </param>
    protected virtual void OnFileDrop(FileDropEventArgs e) => FileDrop?.Invoke(this, e);

    /// <summary>
    /// 显示窗口。
    /// </summary>
    public abstract void Show();

    /// <summary>
    /// 隐藏窗口。
    /// </summary>
    public abstract void Hide();

    /// <summary>
    /// 最小化窗口。
    /// </summary>
    public abstract void Minimize();

    /// <summary>
    /// 最大化窗口。
    /// </summary>
    public abstract void Maximize();

    /// <summary>
    /// 将窗口还原为常规大小和位置。
    /// </summary>
    public abstract void Restore();

    /// <summary>
    /// 关闭窗口。
    /// </summary>
    public abstract void Close();

    /// <summary>
    /// 捕获鼠标输入，使鼠标移出窗口客户区时仍能接收鼠标事件。
    /// </summary>
    public virtual void CaptureMouse()
    {
    }

    /// <summary>
    /// 释放鼠标输入捕获。
    /// </summary>
    public virtual void ReleaseMouseCapture()
    {
    }

    /// <summary>
    /// 设置输入法（IME）候选框的参考位置（相对于窗口客户区的逻辑坐标）。
    /// </summary>
    /// <param name="position">参考逻辑位置。</param>
    public virtual void SetImePosition(LogicalPoint position)
    {
    }

    /// <summary>
    /// 验证当前调用线程是否为 UI 线程。
    /// </summary>
    protected static void VerifyAccess() => Application.Current.Dispatcher.VerifyAccess();

    /// <summary>
    /// 引发 <see cref="LocationChanged"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="WindowLocationChangedEventArgs"/>。</param>
    protected virtual void OnLocationChanged(WindowLocationChangedEventArgs e) => LocationChanged?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="SizeChanged"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="WindowSizeChangedEventArgs"/>。</param>
    protected virtual void OnSizeChanged(WindowSizeChangedEventArgs e) => SizeChanged?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="StateChanged"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="WindowStateChangedEventArgs"/>。</param>
    protected virtual void OnStateChanged(WindowStateChangedEventArgs e) => StateChanged?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="Closing"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="CancelEventArgs"/>。</param>
    protected virtual void OnClosing(CancelEventArgs e) => Closing?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="Closed"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="EventArgs"/>。</param>
    protected virtual void OnClosed(EventArgs e) => Closed?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="KeyDown"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="KeyEventArgs"/>。</param>
    protected virtual void OnKeyDown(KeyEventArgs e) => KeyDown?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="KeyUp"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="KeyEventArgs"/>。</param>
    protected virtual void OnKeyUp(KeyEventArgs e) => KeyUp?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseDown"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="MouseButtonEventArgs"/>。</param>
    protected virtual void OnMouseDown(MouseButtonEventArgs e) => MouseDown?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseUp"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="MouseButtonEventArgs"/>。</param>
    protected virtual void OnMouseUp(MouseButtonEventArgs e) => MouseUp?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseMove"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="MouseMoveEventArgs"/>。</param>
    protected virtual void OnMouseMove(MouseMoveEventArgs e) => MouseMove?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseWheel"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="MouseWheelEventArgs"/>。</param>
    protected virtual void OnMouseWheel(MouseWheelEventArgs e) => MouseWheel?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="DpiChanged"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="DpiChangedEventArgs"/>。</param>
    protected virtual void OnDpiChanged(DpiChangedEventArgs e) => DpiChanged?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="GotFocus"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="EventArgs"/>。</param>
    protected virtual void OnGotFocus(EventArgs e) => GotFocus?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="LostFocus"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="EventArgs"/>。</param>
    protected virtual void OnLostFocus(EventArgs e) => LostFocus?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseEnter"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="EventArgs"/>。</param>
    protected virtual void OnMouseEnter(EventArgs e) => MouseEnter?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="MouseLeave"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="EventArgs"/>。</param>
    protected virtual void OnMouseLeave(EventArgs e) => MouseLeave?.Invoke(this, e);

    /// <summary>
    /// 引发 <see cref="TextInput"/> 事件。
    /// </summary>
    /// <param name="e">包含事件数据的 <see cref="TextInputEventArgs"/>。</param>
    protected virtual void OnTextInput(TextInputEventArgs e) => TextInput?.Invoke(this, e);

    /// <summary>
    /// 释放窗口占用的资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源与非托管资源；若为 <see langword="false"/>，则仅释放非托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}