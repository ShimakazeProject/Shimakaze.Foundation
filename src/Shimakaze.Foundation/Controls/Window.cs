using System;
using System.Collections.Generic;
using System.Threading;

using Shimakaze.Foundation.Graphics;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;

using SkiaSharp;

using PlatformApplication = Shimakaze.Foundation.Windowing.Application;
using PlatformImeCompositionEventArgs = Shimakaze.Foundation.Windowing.ImeCompositionEventArgs;
using PlatformKeyEventArgs = Shimakaze.Foundation.Windowing.Input.KeyEventArgs;
using PlatformTextInputEventArgs = Shimakaze.Foundation.Windowing.Input.TextInputEventArgs;
using PlatformWindow = Shimakaze.Foundation.Windowing.Window;
using UiImeCompositionEventArgs = Shimakaze.Foundation.Input.ImeCompositionEventArgs;
using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;
using UiTextInputEventArgs = Shimakaze.Foundation.Input.TextInputEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示顶层 UI 窗口，作为视觉树根节点协调批量布局、保留模式录制、独立渲染线程回放与指针输入分发。
/// </summary>
public class Window : Visual, IVisualRoot, IDisposable
{
    private readonly Lock _frameLock = new();
    private readonly ManualResetEventSlim _renderSignal = new(false);
    private readonly List<UIElement> _hoveredChain = [];
    private IGraphicsSurface? _surface;
    private Thread? _renderThread;
    private RenderFrame? _pendingFrame;
    private UIElement? _capturedElement;
    private double _width = 960;
    private double _height = 640;
    private float _scaleFactor = 1.0f;
    private long _frameVersion;
    private bool _renderRunning;
    private bool _layoutDirty = true;
    private bool _renderDirty = true;
    private bool _updateScheduled;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="Window"/> 类的新实例。
    /// </summary>
    public Window()
    {
        AttachRoot(this);
        AddVisualChild(OverlayLayer);
    }

    /// <summary>
    /// 在窗口关闭后发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 获取或设置窗口标题。
    /// </summary>
    public string Title
    {
        get;
        set
        {
            field = value;
            PlatformWindow?.Title = value;
        }
    } = "Shimakaze.Foundation";

    /// <summary>
    /// 获取或设置窗口客户区的逻辑宽度。
    /// </summary>
    public double Width
    {
        get => _width;
        set
        {
            double clamped = Math.Max(1, value);
            if (_width.Equals(clamped))
                return;

            _width = clamped;
            PlatformWindow?.Size = new(_width, _height);

            ScheduleLayout();
        }
    }

    /// <summary>
    /// 获取或设置窗口客户区的逻辑高度。
    /// </summary>
    public double Height
    {
        get => _height;
        set
        {
            double clamped = Math.Max(1, value);
            if (_height.Equals(clamped))
                return;

            _height = clamped;
            PlatformWindow?.Size = new(_width, _height);

            ScheduleLayout();
        }
    }

    /// <summary>
    /// 获取或设置窗口最小逻辑宽度。
    /// </summary>
    public double MinWidth
    {
        get;
        set
        {
            field = Math.Max(0, value);
            PlatformWindow?.MinSize = new(field, MinHeight);
        }
    } = 320;

    /// <summary>
    /// 获取或设置窗口最小逻辑高度。
    /// </summary>
    public double MinHeight
    {
        get;
        set
        {
            field = Math.Max(0, value);
            PlatformWindow?.MinSize = new(MinWidth, field);
        }
    } = 240;

    /// <summary>
    /// 获取或设置窗口背景填充色。
    /// </summary>
    public Color Background
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            ScheduleRender();
        }
    } = Color.FromUInt32(0xFF202020);

    /// <summary>
    /// 获取或设置窗口内容的内边距。
    /// </summary>
    public Thickness Padding
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            ScheduleLayout();
        }
    } = Thickness.Zero;

    /// <summary>
    /// 获取窗口顶层的浮层容器，用于承载弹出层、提示框、上下文菜单与模态对话框。
    /// </summary>
    public OverlayLayer OverlayLayer { get; } = new();

    /// <summary>
    /// 获取或设置窗口承载的根内容元素。
    /// </summary>
    public UIElement? Content
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            if (field is not null)
                RemoveVisualChild(field);

            field = value;
            if (field is not null)
            {
                RemoveVisualChild(OverlayLayer);
                AddVisualChild(field);
                AddVisualChild(OverlayLayer);
            }
        }
    }

    /// <summary>
    /// 获取或设置用于为当前窗口创建图形表面的自定义工厂；未设置时使用 <see cref="UiApplication.Current"/> 注册的默认工厂。
    /// </summary>
    public Func<PlatformWindow, GraphicsSurfaceOptions, IGraphicsSurface>? SurfaceFactory { get; set; }

    /// <summary>
    /// 获取底层平台窗口实例（在调用 <see cref="Show"/> 之前为 <see langword="null"/>）。
    /// </summary>
    public PlatformWindow? PlatformWindow { get; private set; }

    /// <summary>
    /// 获取当前拥有键盘焦点的 UI 元素。
    /// </summary>
    public UIElement? FocusedElement { get; private set; }

    /// <inheritdoc />
    UIElement? IVisualRoot.CapturedElement => _capturedElement;

    /// <inheritdoc />
    UIElement? IVisualRoot.FocusedElement => FocusedElement;

    /// <summary>
    /// 创建底层原生窗口与图形表面、启动渲染线程并显示窗口。
    /// </summary>
    public void Show()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (PlatformWindow is null)
        {
            var platformApp = PlatformApplication.Current;
            var platformWindow = platformApp.CreateWindow();
            platformWindow.Title = Title;
            platformWindow.Size = new(_width, _height);
            platformWindow.MinSize = new(MinWidth, MinHeight);

            platformWindow.SizeChanged += OnPlatformSizeChanged;
            platformWindow.DpiChanged += OnPlatformDpiChanged;
            platformWindow.MouseMove += OnPlatformMouseMove;
            platformWindow.MouseLeave += OnPlatformMouseLeave;
            platformWindow.MouseDown += OnPlatformMouseDown;
            platformWindow.MouseUp += OnPlatformMouseUp;
            platformWindow.MouseWheel += OnPlatformMouseWheel;
            platformWindow.KeyDown += OnPlatformKeyDown;
            platformWindow.KeyUp += OnPlatformKeyUp;
            platformWindow.TextInput += OnPlatformTextInput;
            platformWindow.ImeCompositionStart += OnPlatformImeCompositionStart;
            platformWindow.ImeCompositionUpdate += OnPlatformImeCompositionUpdate;
            platformWindow.ImeCompositionEnd += OnPlatformImeCompositionEnd;
            platformWindow.Closing += OnPlatformClosing;
            platformWindow.Closed += OnPlatformClosed;

            PlatformWindow = platformWindow;
            platformWindow.Show();

            Volatile.Write(ref _scaleFactor, platformWindow.ScaleFactor);
            _width = Math.Max(1, platformWindow.Size.Width);
            _height = Math.Max(1, platformWindow.Size.Height);

            GraphicsSurfaceOptions surfaceOptions = new()
            {
                PresentMode = GraphicsPresentMode.Fifo,
            };
            _surface = SurfaceFactory is not null
                ? SurfaceFactory(platformWindow, surfaceOptions)
                : UiApplication.Current.CreateGraphicsSurface(platformWindow, surfaceOptions);

            StartRenderThread();
            ExecuteLayoutAndCommitFrame();
            return;
        }

        PlatformWindow.Show();
    }

    /// <summary>
    /// 请求关闭当前窗口。
    /// </summary>
    public void Close() => PlatformWindow?.Close();

    /// <inheritdoc />
    public void ScheduleLayout()
    {
        _layoutDirty = true;
        _renderDirty = true;
        EnsureUpdateScheduled();
    }

    /// <inheritdoc />
    public void ScheduleRender()
    {
        _renderDirty = true;
        EnsureUpdateScheduled();
    }

    /// <inheritdoc />
    public void CapturePointer(UIElement element)
    {
        _capturedElement = element;
        PlatformWindow?.CaptureMouse();
    }

    /// <inheritdoc />
    public void ReleasePointerCapture(UIElement element)
    {
        if (!ReferenceEquals(_capturedElement, element))
            return;

        _capturedElement = null;
        PlatformWindow?.ReleaseMouseCapture();
    }

    /// <summary>
    /// 将键盘焦点设置到指定元素；传入 <see langword="null"/> 可清除当前焦点。
    /// </summary>
    public bool SetFocus(UIElement? element)
    {
        if (element is not null
            && (!element.Focusable
                || !element.IsEnabled
                || !element.IsVisible
                || !ReferenceEquals(element.VisualRoot, this)))
        {
            return false;
        }

        if (ReferenceEquals(FocusedElement, element))
            return true;

        var previous = FocusedElement;
        FocusedElement = element;
        previous?.RaiseLostFocus();

        if (element is null
            && PlatformWindow is not null)
        {
            PlatformWindow.IsImeEnabled = false;
        }

        element?.RaiseGotFocus();
        if (element is not null)
            BringElementIntoView(element);

        return true;
    }

    /// <inheritdoc />
    void IVisualRoot.UpdateImePosition(Point windowPosition)
        => PlatformWindow?.SetImePosition(new(windowPosition.X, windowPosition.Y));

    /// <inheritdoc />
    void IVisualRoot.SetImeEnabled(bool enabled)
        => PlatformWindow?.IsImeEnabled = enabled;

    /// <inheritdoc />
    protected override Size MeasureCore(Size availableSize)
    {
        if (Content is not null && Content.IsVisible)
            Content.Measure(availableSize.Deflate(Padding));

        if (OverlayLayer.IsVisible)
            OverlayLayer.Measure(availableSize);

        return availableSize;
    }

    /// <inheritdoc />
    protected override Rect ArrangeCore(Rect finalRect)
    {
        if (Content is not null && Content.IsVisible)
            Content.Arrange(new Rect(finalRect.Size).Deflate(Padding));

        if (OverlayLayer.IsVisible)
            OverlayLayer.Arrange(new(finalRect.Size));

        return finalRect;
    }

    private void EnsureUpdateScheduled()
    {
        if (_disposed || PlatformWindow is null || _updateScheduled)
            return;

        _updateScheduled = true;
        PlatformApplication.Current.Dispatcher.InvokeAsync(
            DispatcherPriority.Normal,
            ExecuteScheduledUpdate);
    }

    private void ExecuteScheduledUpdate()
    {
        _updateScheduled = false;
        if (_disposed || PlatformWindow is null)
            return;

        if (_layoutDirty || _renderDirty)
            ExecuteLayoutAndCommitFrame();
    }

    private void ExecuteLayoutAndCommitFrame()
    {
        if (_disposed || PlatformWindow is null)
            return;

        Size viewportSize = new(_width, _height);
        if (_layoutDirty)
        {
            _layoutDirty = false;
            Measure(viewportSize);
            Arrange(new(viewportSize));
        }

        _renderDirty = false;
        using SKPictureRecorder recorder = new();
        var canvas = recorder.BeginRecording(new(0, 0, (float)viewportSize.Width, (float)viewportSize.Height));
        using (DrawingContext context = new(canvas))
            Render(context);

        var picture = recorder.EndRecording();
        long version = Interlocked.Increment(ref _frameVersion);
        RenderFrame nextFrame = new(picture, Background, version);

        RenderFrame? replaced = null;
        using (_frameLock.EnterScope())
        {
            replaced = _pendingFrame;
            _pendingFrame = nextFrame;
        }

        replaced?.Dispose();
        _renderSignal.Set();
    }

    private void StartRenderThread()
    {
        Volatile.Write(ref _renderRunning, true);
        _renderThread = new(RenderLoop)
        {
            Name = "Shimakaze.UI.RenderThread",
            IsBackground = true,
        };
        _renderThread.Start();
    }

    private void RenderLoop()
    {
        RenderFrame? activeFrame = null;
        try
        {
            while (Volatile.Read(ref _renderRunning))
            {
                _renderSignal.Wait();
                _renderSignal.Reset();

                if (!Volatile.Read(ref _renderRunning))
                    break;

                RenderFrame? nextFrame = null;
                using (_frameLock.EnterScope())
                {
                    nextFrame = _pendingFrame;
                    _pendingFrame = null;
                }

                if (nextFrame is not null)
                {
                    activeFrame?.Dispose();
                    activeFrame = nextFrame;
                }

                if (activeFrame is null || _surface is null)
                    continue;

                using var frame = _surface.BeginFrame();
                if (frame is null)
                    continue;

                float scale = Volatile.Read(ref _scaleFactor);
                var canvas = frame.Canvas;
                canvas.Clear(activeFrame.Background.ToSKColor());
                canvas.Save();
                canvas.Scale(scale);
                canvas.DrawPicture(activeFrame.Picture);
                canvas.Restore();
                frame.Present();
            }
        }
        finally
        {
            activeFrame?.Dispose();
        }
    }

    private void StopRenderThreadAndDisposeSurface()
    {
        Volatile.Write(ref _renderRunning, false);
        _renderSignal.Set();

        if (_renderThread is { IsAlive: true })
            _renderThread.Join();

        _renderThread = null;

        RenderFrame? pending = null;
        using (_frameLock.EnterScope())
        {
            pending = _pendingFrame;
            _pendingFrame = null;
        }

        pending?.Dispose();
        _surface?.Dispose();
        _surface = null;
    }

    private void OnPlatformSizeChanged(object? sender, WindowSizeChangedEventArgs e)
    {
        _width = Math.Max(1, e.Size.Width);
        _height = Math.Max(1, e.Size.Height);
        ScheduleLayout();
    }

    private void OnPlatformDpiChanged(object? sender, DpiChangedEventArgs e)
    {
        Volatile.Write(ref _scaleFactor, e.ScaleFactor);
        _renderSignal.Set();
    }

    private void OnPlatformMouseMove(object? sender, MouseMoveEventArgs e)
    {
        Point windowPos = new(e.Position.X, e.Position.Y);
        var hitElement = HitTestElement(windowPos);
        UpdateHoverChain(hitElement, windowPos, e.Modifiers);

        var target = _capturedElement ?? hitElement;
        if (target is null)
            return;

        PointerEventArgs args = new(windowPos, target.PointFromWindow(windowPos), e.Modifiers);
        DispatchToChain(target, args, static (el, ev) => el.RaisePointerMoved(ev));
    }

    private void OnPlatformMouseLeave(object? sender, EventArgs e)
        => UpdateHoverChain(null, Point.Zero, KeyModifiers.None);

    private void OnPlatformMouseDown(object? sender, MouseButtonEventArgs e)
    {
        ToolTip.HideActive();

        Point windowPos = new(e.Position.X, e.Position.Y);
        var target = _capturedElement ?? HitTestElement(windowPos);
        if (target is null)
        {
            SetFocus(null);
            return;
        }

        var focusTarget = FindFocusableAncestor(target);
        SetFocus(focusTarget);

        PointerButtonEventArgs args = new(e.Button, windowPos, target.PointFromWindow(windowPos), e.Modifiers);
        DispatchToChain(target, args, static (el, ev) => el.RaisePointerPressed(ev));

        if (!args.Handled && e.Button is MouseButton.Right)
            ContextMenu.TryOpenForElement(target, windowPos);
    }

    private void OnPlatformMouseUp(object? sender, MouseButtonEventArgs e)
    {
        Point windowPos = new(e.Position.X, e.Position.Y);
        var target = _capturedElement ?? HitTestElement(windowPos);
        if (target is null)
            return;

        PointerButtonEventArgs args = new(e.Button, windowPos, target.PointFromWindow(windowPos), e.Modifiers);
        DispatchToChain(target, args, static (el, ev) => el.RaisePointerReleased(ev));
    }

    private void OnPlatformMouseWheel(object? sender, MouseWheelEventArgs e)
    {
        Point windowPos = new(e.Position.X, e.Position.Y);
        var target = _capturedElement ?? HitTestElement(windowPos);
        if (target is null)
            return;

        PointerWheelEventArgs args = new(e.DeltaX, e.DeltaY, windowPos, target.PointFromWindow(windowPos), e.Modifiers);
        DispatchToChain(target, args, static (el, ev) => el.RaisePointerWheelChanged(ev));
    }

    private void OnPlatformKeyDown(object? sender, PlatformKeyEventArgs e)
    {
        if (FocusedElement is not null
            && !ReferenceEquals(FocusedElement.VisualRoot, this))
        {
            SetFocus(null);
        }

        UiKeyEventArgs args = new(e.Key, e.Modifiers, e.IsRepeat);
        if (FocusedElement is not null)
            DispatchKeyToChain(FocusedElement, args, static (el, ev) => el.RaiseKeyDown(ev));

        if (!args.Handled)
        {
            if (e.Key is Key.Tab
                && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Super)) is KeyModifiers.None)
            {
                MoveFocus((e.Modifiers & KeyModifiers.Shift) is not 0);
            }
            else if (e.Key is Key.Escape
                && !OverlayLayer.TryDismissTopmostLightDismissOverlay()
                && OverlayLayer.GetTopmostModalDialog() is { } dialog)
            {
                dialog.Close(false);
            }
        }
    }

    private void OnPlatformKeyUp(object? sender, PlatformKeyEventArgs e)
    {
        if (FocusedElement is null)
            return;

        UiKeyEventArgs args = new(e.Key, e.Modifiers, e.IsRepeat);
        DispatchKeyToChain(FocusedElement, args, static (el, ev) => el.RaiseKeyUp(ev));
    }

    private void OnPlatformTextInput(object? sender, PlatformTextInputEventArgs e)
    {
        if (FocusedElement is null)
            return;

        UiTextInputEventArgs args = new(e.Text);
        DispatchTextToChain(FocusedElement, args);
    }

    private void OnPlatformImeCompositionStart(object? sender, EventArgs e)
    {
        if (FocusedElement is null)
            return;

        UiImeCompositionEventArgs args = new(string.Empty, 0, ImeCompositionState.Start);
        DispatchImeToChain(FocusedElement, args);
    }

    private void OnPlatformImeCompositionUpdate(object? sender, PlatformImeCompositionEventArgs e)
    {
        if (FocusedElement is null)
            return;

        UiImeCompositionEventArgs args = new(e.Text, e.CursorPosition, ImeCompositionState.Update);
        DispatchImeToChain(FocusedElement, args);
    }

    private void OnPlatformImeCompositionEnd(object? sender, EventArgs e)
    {
        if (FocusedElement is null)
            return;

        UiImeCompositionEventArgs args = new(string.Empty, 0, ImeCompositionState.End);
        DispatchImeToChain(FocusedElement, args);
    }

    private void OnPlatformClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (e.Cancel)
            return;

        StopRenderThreadAndDisposeSurface();
    }

    private void OnPlatformClosed(object? sender, EventArgs e)
    {
        StopRenderThreadAndDisposeSurface();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private UIElement? HitTestElement(Point windowPosition)
    {
        var hit = HitTest(windowPosition);
        for (var current = hit; current is not null; current = current.VisualParent)
        {
            if (current is UIElement element)
                return element;
        }

        return null;
    }

    private void UpdateHoverChain(UIElement? target, Point windowPosition, KeyModifiers modifiers)
    {
        List<UIElement> newChain = [];
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (current is UIElement element)
                newChain.Add(element);
        }

        foreach (var previous in _hoveredChain)
        {
            if (!newChain.Contains(previous))
            {
                ToolTip.HandlePointerExited(previous);
                PointerEventArgs exitArgs = new(windowPosition, previous.PointFromWindow(windowPosition), modifiers);
                previous.RaisePointerExited(exitArgs);
            }
        }

        foreach (var next in newChain)
        {
            if (!_hoveredChain.Contains(next))
            {
                PointerEventArgs enterArgs = new(windowPosition, next.PointFromWindow(windowPosition), modifiers);
                next.RaisePointerEntered(enterArgs);
                ToolTip.HandlePointerEntered(next);
            }
        }

        _hoveredChain.Clear();
        _hoveredChain.AddRange(newChain);
        UpdatePlatformCursor(newChain);
    }

    private void UpdatePlatformCursor(List<UIElement> chain)
    {
        if (PlatformWindow is null)
            return;

        var resolved = CursorType.Arrow;
        for (int i = 0; i < chain.Count; i++)
        {
            if (chain[i].Cursor is { } cursor)
            {
                resolved = cursor;
                break;
            }
        }

        if (PlatformWindow.Cursor != resolved)
            PlatformWindow.Cursor = resolved;
    }

    private static void DispatchToChain<TArgs>(
        UIElement target,
        TArgs args,
        Action<UIElement, TArgs> invoker)
        where TArgs : PointerEventArgs
    {
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (current is not UIElement element)
                continue;

            invoker(element, args);
            if (args.Handled)
                break;
        }
    }

    private static void DispatchKeyToChain(
        UIElement target,
        UiKeyEventArgs args,
        Action<UIElement, UiKeyEventArgs> invoker)
    {
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (current is not UIElement element)
                continue;

            invoker(element, args);
            if (args.Handled)
                break;
        }
    }

    private static void DispatchTextToChain(UIElement target, UiTextInputEventArgs args)
    {
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (current is not UIElement element)
                continue;

            element.RaiseTextInput(args);
            if (args.Handled)
                break;
        }
    }

    private static void DispatchImeToChain(UIElement target, UiImeCompositionEventArgs args)
    {
        for (var current = (Visual?)target; current is not null; current = current.VisualParent)
        {
            if (current is not UIElement element)
                continue;

            element.RaiseImeComposition(args);
            if (args.Handled)
                break;
        }
    }

    private static UIElement? FindFocusableAncestor(UIElement start)
    {
        for (var current = (Visual?)start; current is not null; current = current.VisualParent)
        {
            if (current is UIElement element
                && element.Focusable
                && element.IsEnabled
                && element.IsVisible)
            {
                return element;
            }
        }

        return null;
    }

    private void MoveFocus(bool reverse)
    {
        List<(UIElement Element, int Order)> focusables = [];
        var scopeRoot = (Visual?)OverlayLayer.GetTopmostModalScope() ?? this;
        CollectFocusableElements(scopeRoot, focusables);
        if (focusables.Count is 0)
            return;

        focusables.Sort(static (left, right) =>
        {
            int tabCompare = left.Element.TabIndex.CompareTo(right.Element.TabIndex);
            return tabCompare is not 0 ? tabCompare : left.Order.CompareTo(right.Order);
        });

        int currentIndex = -1;
        if (FocusedElement is not null)
        {
            for (int i = 0; i < focusables.Count; i++)
            {
                if (ReferenceEquals(focusables[i].Element, FocusedElement))
                {
                    currentIndex = i;
                    break;
                }
            }
        }

        int nextIndex = currentIndex < 0
            ? (reverse ? focusables.Count - 1 : 0)
            : (currentIndex + (reverse ? focusables.Count - 1 : 1)) % focusables.Count;

        SetFocus(focusables[nextIndex].Element);
    }

    private static void BringElementIntoView(UIElement element)
    {
        for (var current = element.VisualParent; current is not null; current = current.VisualParent)
        {
            if (current is ScrollViewer scrollViewer)
                scrollViewer.BringIntoView(element);
        }
    }

    private static void CollectFocusableElements(Visual node, List<(UIElement Element, int Order)> result)
    {
        if (node is UIElement uiElement)
        {
            if (!uiElement.IsVisible
                || !uiElement.IsEnabled)
            {
                return;
            }

            if (uiElement.Focusable)
                result.Add((uiElement, result.Count));

            if (!uiElement.ShouldTraverseChildrenForFocus)
                return;
        }

        foreach (var child in node.VisualChildren)
            CollectFocusableElements(child, result);
    }

    /// <summary>
    /// 释放 <see cref="Window"/> 占用的渲染线程、图形表面与原生平台窗口资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            StopRenderThreadAndDisposeSurface();

            if (PlatformWindow is not null)
            {
                PlatformWindow.SizeChanged -= OnPlatformSizeChanged;
                PlatformWindow.DpiChanged -= OnPlatformDpiChanged;
                PlatformWindow.MouseMove -= OnPlatformMouseMove;
                PlatformWindow.MouseLeave -= OnPlatformMouseLeave;
                PlatformWindow.MouseDown -= OnPlatformMouseDown;
                PlatformWindow.MouseUp -= OnPlatformMouseUp;
                PlatformWindow.MouseWheel -= OnPlatformMouseWheel;
                PlatformWindow.KeyDown -= OnPlatformKeyDown;
                PlatformWindow.KeyUp -= OnPlatformKeyUp;
                PlatformWindow.TextInput -= OnPlatformTextInput;
                PlatformWindow.ImeCompositionStart -= OnPlatformImeCompositionStart;
                PlatformWindow.ImeCompositionUpdate -= OnPlatformImeCompositionUpdate;
                PlatformWindow.ImeCompositionEnd -= OnPlatformImeCompositionEnd;
                PlatformWindow.Closing -= OnPlatformClosing;
                PlatformWindow.Closed -= OnPlatformClosed;
                PlatformWindow.Dispose();
                PlatformWindow = null;
            }

            _renderSignal.Dispose();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}