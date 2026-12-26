using System;
using System.Threading.Tasks;

using Shimakaze.Foundation.Animation;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示依托窗口 <see cref="OverlayLayer"/> 居中显示的模态对话框控件，
/// 支持标题、自定义内容、主/次操作按钮以及同步/异步结果等待。
/// </summary>
public class Dialog : ContentElement, IDisposable
{
    private const double ClosedScale = 0.92;

    private static readonly TimeSpan OpenAnimationDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan CloseAnimationDuration = TimeSpan.FromMilliseconds(140);

    /// <summary>
    /// 标识 <see cref="Title"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> TitleProperty =
        FoundationProperty.Register<Dialog, string>(
            nameof(Title),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="PrimaryButtonText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string?> PrimaryButtonTextProperty =
        FoundationProperty.Register<Dialog, string?>(
            nameof(PrimaryButtonText),
            "确定",
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SecondaryButtonText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string?> SecondaryButtonTextProperty =
        FoundationProperty.Register<Dialog, string?>(
            nameof(SecondaryButtonText),
            null,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<Dialog, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color?> BorderBrushProperty =
        FoundationProperty.Register<Dialog, Color?>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<Dialog, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<Dialog, CornerRadius>(
            nameof(CornerRadius),
            new(12),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<Dialog, Thickness>(
            nameof(Padding),
            new(24),
            PropertyMetadataOptions.AffectsMeasure);

    /// <summary>
    /// 标识 <see cref="IsLightDismissEnabled"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        FoundationProperty.Register<Dialog, bool>(
            nameof(IsLightDismissEnabled),
            false);

    private readonly StackPanel _rootPanel;
    private readonly TextBlock _titleBlock;
    private readonly Border _contentHost;
    private readonly StackPanel _buttonRow;
    private readonly Button _secondaryButton;
    private readonly TextBlock _secondaryButtonLabel;
    private readonly Button _primaryButton;
    private readonly TextBlock _primaryButtonLabel;
    private OverlayLayer? _activeLayer;
    private UIElement? _previousFocusedElement;
    private TaskCompletionSource<bool>? _resultSource;
    private PropertyAnimation<double>? _opacityAnimation;
    private PropertyAnimation<double>? _scaleXAnimation;
    private PropertyAnimation<double>? _scaleYAnimation;
    private bool _isClosing;
    private bool _pendingCloseResult;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="Dialog"/> 类的新实例。
    /// </summary>
    public Dialog()
    {
        ClipToBounds = true;
        MinWidth = 320;
        MaxWidth = 560;

        _titleBlock = new()
        {
            FontSize = 18,
            IsVisible = false,
        };
        _titleBlock.SetValue(TextBlock.ForegroundProperty, Color.White, BindingPriority.Template);

        _contentHost = new()
        {
            IsVisible = false,
        };

        _secondaryButtonLabel = new()
        {
            Text = string.Empty,
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _secondaryButtonLabel.SetValue(TextBlock.ForegroundProperty, Color.White, BindingPriority.Template);
        _secondaryButton = new()
        {
            Padding = new(16, 8),
            Content = _secondaryButtonLabel,
            IsVisible = false,
        };
        _secondaryButton.SetValue(Button.BackgroundProperty, Color.FromUInt32(0xFF383838), BindingPriority.Template);
        _secondaryButton.SetValue(Button.HoverBackgroundProperty, Color.FromUInt32(0xFF484848), BindingPriority.Template);
        _secondaryButton.SetValue(Button.PressedBackgroundProperty, Color.FromUInt32(0xFF2C2C2C), BindingPriority.Template);
        _secondaryButton.Click += (_, _) => Close(false);

        _primaryButtonLabel = new()
        {
            Text = PrimaryButtonText ?? string.Empty,
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _primaryButtonLabel.SetValue(TextBlock.ForegroundProperty, Color.White, BindingPriority.Template);
        Style.SetStyleClass(_primaryButtonLabel, "on-accent");
        _primaryButton = new()
        {
            Padding = new(16, 8),
            Content = _primaryButtonLabel,
            IsVisible = !string.IsNullOrEmpty(PrimaryButtonText),
        };
        Style.SetStyleClass(_primaryButton, "accent");
        _primaryButton.Click += (_, _) => Close(true);

        _buttonRow = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new(0, 8, 0, 0),
        };
        _buttonRow.Children.Add(_secondaryButton);
        _buttonRow.Children.Add(_primaryButton);

        _rootPanel = new()
        {
            Orientation = Orientation.Vertical,
            Spacing = 14,
        };
        _rootPanel.Children.Add(_titleBlock);
        _rootPanel.Children.Add(_contentHost);
        _rootPanel.Children.Add(_buttonRow);

        AddVisualChild(_rootPanel);
        UpdateButtonVisibility();
    }

    /// <summary>
    /// 在对话框显示到窗口浮层后发生。
    /// </summary>
    public event EventHandler? Opened;

    /// <summary>
    /// 在对话框关闭后发生。
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// 获取或设置对话框标题文本。
    /// </summary>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <inheritdoc />
    protected override void OnContentChanged(UIElement? oldContent, UIElement? newContent)
    {
        _contentHost.Child = newContent;
        _contentHost.IsVisible = newContent is not null;
    }

    /// <summary>
    /// 获取或设置主操作按钮（确认）文本；设为 <see langword="null"/> 或空字符串时隐藏该按钮。
    /// </summary>
    public string? PrimaryButtonText
    {
        get => GetValue(PrimaryButtonTextProperty);
        set => SetValue(PrimaryButtonTextProperty, value);
    }

    /// <summary>
    /// 获取或设置次操作按钮（取消）文本；设为 <see langword="null"/> 或空字符串时隐藏该按钮。
    /// </summary>
    public string? SecondaryButtonText
    {
        get => GetValue(SecondaryButtonTextProperty);
        set => SetValue(SecondaryButtonTextProperty, value);
    }

    /// <summary>
    /// 获取或设置对话框卡片背景颜色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置对话框卡片边框颜色。
    /// </summary>
    public Color? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置对话框卡片边框线宽。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置对话框卡片圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置对话框内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示点击暗化背景遮罩时是否以 <see langword="false"/> 结果关闭对话框，默认为 <see langword="false"/>。
    /// </summary>
    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    /// <summary>
    /// 获取一个值，指示对话框当前是否处于打开状态。
    /// </summary>
    public bool IsOpen => _activeLayer is not null && !_isClosing;

    /// <summary>
    /// 获取最近一次关闭时的操作结果（主按钮为 <see langword="true"/>，次按钮或直接关闭为 <see langword="false"/>）。
    /// </summary>
    public bool? Result { get; private set; }

    private Thickness TotalInset
    {
        get
        {
            var padding = Padding;
            double thickness = BorderThickness;
            return new(
                padding.Left + thickness,
                padding.Top + thickness,
                padding.Right + thickness,
                padding.Bottom + thickness);
        }
    }

    /// <summary>
    /// 在指定宿主窗口中以模态方式显示对话框。
    /// </summary>
    public void Show(Window owner)
    {
        if (_activeLayer is not null)
            FinalizeClose(_isClosing && _pendingCloseResult);

        Result = null;
        _previousFocusedElement = owner.FocusedElement;
        _activeLayer = owner.OverlayLayer;
        _activeLayer.Add(
            this,
            isModal: true,
            isLightDismiss: IsLightDismissEnabled,
            onDismiss: () => Close(false));

        StartOpenAnimation();
        FocusInitialElement();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 在指定宿主窗口中以模态方式显示对话框，并异步等待用户关闭后的布尔结果。
    /// </summary>
    /// <returns>点击主操作按钮返回 <see langword="true"/>，点击次操作按钮或关闭返回 <see langword="false"/>。</returns>
    public Task<bool> ShowAsync(Window owner)
    {
        if (_activeLayer is not null)
            FinalizeClose(_isClosing && _pendingCloseResult);

        TaskCompletionSource<bool> tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _resultSource = tcs;
        Show(owner);
        return tcs.Task;
    }

    /// <summary>
    /// 关闭当前对话框并设置关闭结果。
    /// </summary>
    /// <param name="result">对话框结果，默认为 <see langword="false"/>。</param>
    public void Close(bool result = false)
    {
        if (_activeLayer is null
            || _isClosing)
        {
            return;
        }

        Result = result;
        _pendingCloseResult = result;

        if (VisualRoot is null)
        {
            FinalizeClose(result);
            return;
        }

        StartCloseAnimation(result);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, TitleProperty))
        {
            string title = Title;
            _titleBlock.Text = title;
            _titleBlock.IsVisible = !string.IsNullOrEmpty(title);
        }
        else if (ReferenceEquals(change.Property, PrimaryButtonTextProperty))
        {
            string? text = PrimaryButtonText;
            _primaryButtonLabel.Text = text ?? string.Empty;
            _primaryButton.IsVisible = !string.IsNullOrEmpty(text);
            UpdateButtonVisibility();
        }
        else if (ReferenceEquals(change.Property, SecondaryButtonTextProperty))
        {
            string? text = SecondaryButtonText;
            _secondaryButtonLabel.Text = text ?? string.Empty;
            _secondaryButton.IsVisible = !string.IsNullOrEmpty(text);
            UpdateButtonVisibility();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var inset = TotalInset;
        _rootPanel.Measure(availableSize.Deflate(inset));
        return _rootPanel.DesiredSize.Inflate(inset);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        _rootPanel.Arrange(new Rect(finalSize).Deflate(TotalInset));
        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushChildClip(DrawingContext context)
        => context.PushInsetRoundedClip(Bounds.Size, CornerRadius, BorderThickness);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect rect = new(Bounds.Size);
        context.FillRoundedRectangle(rect, CornerRadius, Background);

        if (BorderBrush is { } borderBrush && BorderThickness > 0)
            context.DrawRoundedRectangle(rect, CornerRadius, borderBrush, BorderThickness);
    }

    private void UpdateButtonVisibility()
        => _buttonRow.IsVisible = _primaryButton.IsVisible || _secondaryButton.IsVisible;

    private void FocusInitialElement()
    {
        if (_primaryButton.IsVisible
            && _primaryButton.IsEnabled
            && _primaryButton.Focus())
        {
            return;
        }

        if (_secondaryButton.IsVisible
            && _secondaryButton.IsEnabled
            && _secondaryButton.Focus())
        {
            return;
        }

        var first = FindFirstFocusable(this);
        _ = first?.Focus();
    }

    private static UIElement? FindFirstFocusable(Visual node)
    {
        if (node is UIElement uiElement)
        {
            if (!uiElement.IsVisible
                || !uiElement.IsEnabled)
            {
                return null;
            }

            if (uiElement.Focusable)
                return uiElement;

            if (!uiElement.ShouldTraverseChildrenForFocus)
                return null;
        }

        foreach (var child in node.VisualChildren)
        {
            var found = FindFirstFocusable(child);
            if (found is not null)
                return found;
        }

        return null;
    }

    private void StartOpenAnimation()
    {
        StopAnimations(clearAnimationValue: true);

        if (VisualRoot is null)
        {
            Opacity = 1.0;
            RenderScaleX = 1.0;
            RenderScaleY = 1.0;
            return;
        }

        _opacityAnimation = new(
            this,
            OpacityProperty,
            0.0,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _scaleXAnimation = new(
            this,
            RenderScaleXProperty,
            ClosedScale,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _scaleYAnimation = new(
            this,
            RenderScaleYProperty,
            ClosedScale,
            1.0,
            OpenAnimationDuration,
            CubicEaseOut.Instance)
        {
            FillBehavior = FillBehavior.Stop,
        };
        _opacityAnimation.Start();
        _scaleXAnimation.Start();
        _scaleYAnimation.Start();
    }

    private void StartCloseAnimation(bool result)
    {
        _isClosing = true;

        double startOpacity = Opacity;
        double startScaleX = RenderScaleX;
        double startScaleY = RenderScaleY;

        StopAnimations(clearAnimationValue: false);

        PropertyAnimation<double> opacityAnimation = new(
            this,
            OpacityProperty,
            startOpacity,
            0.0,
            CloseAnimationDuration,
            CubicEaseIn.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        PropertyAnimation<double> scaleXAnimation = new(
            this,
            RenderScaleXProperty,
            startScaleX,
            ClosedScale,
            CloseAnimationDuration,
            CubicEaseIn.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };
        PropertyAnimation<double> scaleYAnimation = new(
            this,
            RenderScaleYProperty,
            startScaleY,
            ClosedScale,
            CloseAnimationDuration,
            CubicEaseIn.Instance)
        {
            FillBehavior = FillBehavior.HoldEnd,
        };

        opacityAnimation.Completed += (_, _) =>
        {
            if (!_isClosing)
                return;

            FinalizeClose(result);
        };

        _opacityAnimation = opacityAnimation;
        _scaleXAnimation = scaleXAnimation;
        _scaleYAnimation = scaleYAnimation;
        opacityAnimation.Start();
        scaleXAnimation.Start();
        scaleYAnimation.Start();
    }

    private void FinalizeClose(bool result)
    {
        _isClosing = false;

        var layer = _activeLayer;
        _activeLayer = null;

        StopAnimations(clearAnimationValue: true);
        Opacity = 1.0;
        RenderScaleX = 1.0;
        RenderScaleY = 1.0;
        layer?.Remove(this);

        var restoreTarget = _previousFocusedElement;
        _previousFocusedElement = null;
        if (restoreTarget is not null
            && restoreTarget.Focusable
            && restoreTarget.IsVisible
            && restoreTarget.IsEnabled)
        {
            _ = restoreTarget.Focus();
        }

        var tcs = _resultSource;
        _resultSource = null;
        tcs?.TrySetResult(result);

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void StopAnimations(bool clearAnimationValue)
    {
        _opacityAnimation?.Stop(clearAnimationValue);
        _opacityAnimation?.Dispose();
        _opacityAnimation = null;

        _scaleXAnimation?.Stop(clearAnimationValue);
        _scaleXAnimation?.Dispose();
        _scaleXAnimation = null;

        _scaleYAnimation?.Stop(clearAnimationValue);
        _scaleYAnimation?.Dispose();
        _scaleYAnimation = null;
    }

    /// <summary>
    /// 释放 <see cref="Dialog"/> 持有的属性动画资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
            StopAnimations(clearAnimationValue: true);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private sealed class CubicEaseIn : IEasing
    {
        public static CubicEaseIn Instance { get; } = new();

        public double Ease(double progress) => progress * progress * progress;
    }
}