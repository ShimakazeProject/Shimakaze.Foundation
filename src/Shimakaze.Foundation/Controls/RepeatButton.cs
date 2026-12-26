using System;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示在鼠标按住期间持续周期性触发 <see cref="Click"/> 事件的重复按钮控件。
/// </summary>
public class RepeatButton : Button, IDisposable
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMilliseconds(1);

    /// <summary>
    /// 标识 <see cref="Delay"/> 样式属性（按下后到开始首次重复触发的等待时长，默认 400 毫秒）。
    /// </summary>
    public static readonly StyledProperty<TimeSpan> DelayProperty =
        FoundationProperty.Register<RepeatButton, TimeSpan>(
            nameof(Delay),
            TimeSpan.FromMilliseconds(400),
            PropertyMetadataOptions.None,
            static (_, value) => value < TimeSpan.Zero ? TimeSpan.Zero : value);

    /// <summary>
    /// 标识 <see cref="Interval"/> 样式属性（连续重复触发的时间间隔，默认 80 毫秒）。
    /// </summary>
    public static readonly StyledProperty<TimeSpan> IntervalProperty =
        FoundationProperty.Register<RepeatButton, TimeSpan>(
            nameof(Interval),
            TimeSpan.FromMilliseconds(80),
            PropertyMetadataOptions.None,
            static (_, value) => value < MinimumInterval ? MinimumInterval : value);

    private DispatcherTimer? _repeatTimer;
    private bool _isInInitialDelay;
    private bool _isPointerInside;
    private bool _disposed;

    /// <summary>
    /// 在按钮被按下或按住期间达到重复触发间隔时发生。
    /// </summary>
    public new event EventHandler? Click;

    /// <summary>
    /// 获取或设置按下后开始连续重复触发前的初始延迟时长。
    /// </summary>
    public TimeSpan Delay
    {
        get => GetValue(DelayProperty);
        set => SetValue(DelayProperty, value);
    }

    /// <summary>
    /// 获取或设置连续重复触发 <see cref="Click"/> 的时间间隔。
    /// </summary>
    public TimeSpan Interval
    {
        get => GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    /// <summary>
    /// 触发 <see cref="Click"/> 事件，派生类可重写以扩展点击行为。
    /// </summary>
    protected virtual void OnClick() => Click?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, IsEnabledProperty)
            && !IsEnabled)
        {
            StopRepeatTimer();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left
            || !IsEnabled)
        {
            return;
        }

        _isPointerInside = true;
        OnClick();
        StartRepeatTimer();
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (IsPressed)
            _isPointerInside = new Rect(Bounds.Size).Contains(e.LocalPosition);
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        if (e.Button is MouseButton.Left)
            StopRepeatTimer();

        base.OnPointerReleased(e);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        if (!IsEnabled)
            return;

        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
        {
            OnClick();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyUp(UiKeyEventArgs e)
    {
        if (e.Key is Key.Space or Key.Enter or Key.KeypadEnter)
            e.Handled = true;
    }

    /// <summary>
    /// 释放 <see cref="RepeatButton"/> 占用的重复定时器资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
            StopRepeatTimer();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void StartRepeatTimer()
    {
        if (_disposed)
            return;

        StopRepeatTimer();
        var delay = Delay;
        bool hasDelay = delay > TimeSpan.Zero;
        _isInInitialDelay = hasDelay;

        _repeatTimer = new()
        {
            Interval = hasDelay ? delay : Interval,
        };
        _repeatTimer.Tick += OnRepeatTimerTick;
        _repeatTimer.Start();
    }

    private void StopRepeatTimer()
    {
        if (_repeatTimer is null)
            return;

        _repeatTimer.Tick -= OnRepeatTimerTick;
        _repeatTimer.Dispose();
        _repeatTimer = null;
        _isInInitialDelay = false;
    }

    private void OnRepeatTimerTick(object? sender, EventArgs e)
    {
        if (!IsPressed
            || !IsEnabled)
        {
            StopRepeatTimer();
            return;
        }

        if (_isInInitialDelay)
        {
            _isInInitialDelay = false;
            _repeatTimer?.Interval = Interval;
        }

        if (_isPointerInside)
            OnClick();
    }
}