using System;
using System.Threading;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Windowing.Threading;

using PlatformApplication = Shimakaze.Foundation.Windowing.Application;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 提供工具提示附加属性与默认浮层提示框控件，在指针悬停于目标元素时延迟显示于 <see cref="OverlayLayer"/>。
/// </summary>
public class ToolTip : Border
{
    private const double VerticalGap = 6;

    /// <summary>
    /// 标识附加到目标元素上的提示内容（支持字符串或 <see cref="UIElement"/>）。
    /// </summary>
    public static readonly AttachedProperty<object?> TipProperty =
        FoundationProperty.RegisterAttached<ToolTip, object?>(
            "Tip",
            null);

    /// <summary>
    /// 标识指针悬停后显示工具提示前的延迟毫秒数，默认为 400 毫秒。
    /// </summary>
    public static readonly AttachedProperty<int> ShowDelayMsProperty =
        FoundationProperty.RegisterAttached<ToolTip, int>(
            "ShowDelayMs",
            400,
            coerce: static (_, value) => Math.Max(0, value));

    private static readonly Lock TimerLock = new();
    private static Timer? s_delayTimer;
    private static long s_requestVersion;
    private static UIElement? s_pendingOwner;
    private static UIElement? s_activeOwner;
    private static ToolTip? s_activeToolTip;
    private static OverlayLayer? s_activeLayer;

    /// <summary>
    /// 初始化 <see cref="ToolTip"/> 类的新实例，并应用默认暗色浮层样式。
    /// </summary>
    public ToolTip()
    {
        SetValue(BackgroundProperty, Color.FromUInt32(0xF22C2C2C), BindingPriority.Template);
        SetValue(BorderBrushProperty, Color.FromUInt32(0xFF484848), BindingPriority.Template);
        SetValue(BorderThicknessProperty, 1.0, BindingPriority.Template);
        SetValue(CornerRadiusProperty, new CornerRadius(6), BindingPriority.Template);
        SetValue(PaddingProperty, new Thickness(10, 6), BindingPriority.Template);
        IsHitTestVisible = false;
    }

    /// <summary>
    /// 读取指定元素的 <see cref="TipProperty"/> 附加属性值。
    /// </summary>
    public static object? GetTip(ShimakazeObject element) => element.GetValue(TipProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="TipProperty"/> 附加属性值。
    /// </summary>
    public static void SetTip(ShimakazeObject element, object? value) => element.SetValue(TipProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="ShowDelayMsProperty"/> 附加属性值。
    /// </summary>
    public static int GetShowDelayMs(ShimakazeObject element) => element.GetValue(ShowDelayMsProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="ShowDelayMsProperty"/> 附加属性值。
    /// </summary>
    public static void SetShowDelayMs(ShimakazeObject element, int value) => element.SetValue(ShowDelayMsProperty, value);

    /// <summary>
    /// 立即隐藏当前正在显示的全局工具提示并取消待触发的延迟计时器。
    /// </summary>
    public static void HideActive()
    {
        CancelPendingTimer();
        HideActiveCore();
    }

    internal static void HandlePointerEntered(UIElement element)
    {
        object? tip = GetTip(element);
        if (!HasTipContent(tip))
            return;

        long version = CancelPendingTimer();
        HideActiveCore();
        s_pendingOwner = element;

        int delayMs = GetShowDelayMs(element);
        if (delayMs <= 0)
        {
            ShowToolTip(element, tip);
            return;
        }

        using (TimerLock.EnterScope())
        {
            s_delayTimer = new(
                static state =>
                {
                    if (state is DelayRequest request)
                        OnDelayTimerElapsed(request);
                },
                new DelayRequest(element, version),
                delayMs,
                Timeout.Infinite);
        }
    }

    internal static void HandlePointerExited(UIElement element)
    {
        if (ReferenceEquals(s_pendingOwner, element))
            CancelPendingTimer();

        if (ReferenceEquals(s_activeOwner, element))
            HideActiveCore();
    }

    private static bool HasTipContent(object? tip)
        => tip is UIElement
            || (tip is not null && !string.IsNullOrEmpty(tip.ToString()));

    private static long CancelPendingTimer()
    {
        s_pendingOwner = null;
        long version = Interlocked.Increment(ref s_requestVersion);
        Timer? previousTimer;
        using (TimerLock.EnterScope())
        {
            previousTimer = s_delayTimer;
            s_delayTimer = null;
        }

        previousTimer?.Dispose();
        return version;
    }

    private static void OnDelayTimerElapsed(DelayRequest request)
    {
        if (Volatile.Read(ref s_requestVersion) != request.Version)
            return;

        PlatformApplication.Current.Dispatcher.InvokeAsync(
            DispatcherPriority.Normal,
            () =>
            {
                if (Volatile.Read(ref s_requestVersion) != request.Version
                    || !request.Owner.IsPointerOver)
                {
                    return;
                }

                object? tip = GetTip(request.Owner);
                if (!HasTipContent(tip))
                    return;

                ShowToolTip(request.Owner, tip);
            });
    }

    private static void ShowToolTip(UIElement owner, object? tip)
    {
        HideActiveCore();

        var layer = OverlayLayer.GetOverlayLayer(owner);
        if (layer is null)
            return;

        var tooltip = tip as ToolTip ?? CreateToolTip(tip);
        s_pendingOwner = null;
        s_activeOwner = owner;
        s_activeToolTip = tooltip;
        s_activeLayer = layer;

        layer.Add(
            tooltip,
            isModal: false,
            isLightDismiss: false,
            arrangeCallback: (viewportSize, desiredSize) => ComputeToolTipRect(owner, viewportSize, desiredSize));
    }

    private static ToolTip CreateToolTip(object? tip)
    {
        UIElement child;
        if (tip is UIElement element)
        {
            child = element;
        }
        else
        {
            TextBlock tipText = new()
            {
                Text = tip?.ToString() ?? string.Empty,
                FontSize = 12,
            };
            tipText.SetValue(TextBlock.ForegroundProperty, Color.White, BindingPriority.Template);
            child = tipText;
        }

        return new()
        {
            Child = child,
        };
    }

    private static Rect ComputeToolTipRect(UIElement owner, Size viewportSize, Size desiredSize)
    {
        var targetRect = OverlayLayer.GetBoundsInWindow(owner);
        double width = Math.Min(desiredSize.Width, viewportSize.Width);
        double height = Math.Min(desiredSize.Height, viewportSize.Height);

        double x = targetRect.X + ((targetRect.Width - width) * 0.5);
        double y = targetRect.Bottom + VerticalGap;
        if (y + height > viewportSize.Height
            && targetRect.Y - VerticalGap - height >= 0)
        {
            y = targetRect.Y - VerticalGap - height;
        }

        double maxX = Math.Max(0, viewportSize.Width - width);
        double maxY = Math.Max(0, viewportSize.Height - height);
        return new(
            Math.Clamp(x, 0, maxX),
            Math.Clamp(y, 0, maxY),
            width,
            height);
    }

    private static void HideActiveCore()
    {
        if (s_activeLayer is not null
            && s_activeToolTip is not null)
        {
            s_activeLayer.Remove(s_activeToolTip);
            s_activeToolTip.Child = null;
        }

        s_activeOwner = null;
        s_activeToolTip = null;
        s_activeLayer = null;
    }

    private sealed record DelayRequest(UIElement Owner, long Version);
}