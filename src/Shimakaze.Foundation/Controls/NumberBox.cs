using System;
using System.Globalization;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;

using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示支持键盘输入、上下方向键、鼠标滚轮与步进微调按钮的数值输入框控件。
/// </summary>
public class NumberBox : UIElement, IDisposable
{
    private const double DefaultWidth = 180;
    private const double StepButtonWidth = 28;
    private const double BorderThicknessValue = 1;

    /// <summary>
    /// 标识 <see cref="Value"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(Value),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (owner, value) => ((NumberBox)owner).CoerceValue(value));

    /// <summary>
    /// 标识 <see cref="Minimum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MinimumProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(Minimum),
            double.NegativeInfinity,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Maximum"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> MaximumProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(Maximum),
            double.PositiveInfinity,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SmallChange"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> SmallChangeProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(SmallChange),
            1,
            PropertyMetadataOptions.None,
            static (_, value) => double.IsNaN(value) ? 1 : Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="LargeChange"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> LargeChangeProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(LargeChange),
            10,
            PropertyMetadataOptions.None,
            static (_, value) => double.IsNaN(value) ? 10 : Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="FormatString"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> FormatStringProperty =
        FoundationProperty.Register<NumberBox, string>(
            nameof(FormatString),
            "G",
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => string.IsNullOrEmpty(value) ? "G" : value);

    /// <summary>
    /// 标识 <see cref="PlaceholderText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> PlaceholderTextProperty =
        FoundationProperty.Register<NumberBox, string>(
            nameof(PlaceholderText),
            string.Empty,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<NumberBox, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BorderBrushProperty =
        FoundationProperty.Register<NumberBox, Color>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FocusedBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> FocusedBorderBrushProperty =
        FoundationProperty.Register<NumberBox, Color>(
            nameof(FocusedBorderBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<NumberBox, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<NumberBox, CornerRadius>(
            nameof(CornerRadius),
            new(6),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="AccentLineThickness"/> 样式属性（大于 0 时在聚焦状态于底部绘制强调色底线）。
    /// </summary>
    public static readonly StyledProperty<double> AccentLineThicknessProperty =
        FoundationProperty.Register<NumberBox, double>(
            nameof(AccentLineThickness),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    private readonly TextBox _textBox;
    private readonly RepeatButton _incrementButton;
    private readonly RepeatButton _decrementButton;
    private readonly TextBlock _incrementGlyph;
    private readonly TextBlock _decrementGlyph;
    private bool _isSyncingText;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="NumberBox"/> 类的新实例。
    /// </summary>
    public NumberBox()
    {
        ClipToBounds = true;

        _textBox = new()
        {
            Background = Color.Transparent,
            BorderThickness = 0,
            CornerRadius = CornerRadius.Zero,
            Foreground = Foreground,
            PlaceholderText = PlaceholderText,
            Padding = new(10, 8),
        };
        _textBox.GotFocus += OnInnerTextBoxFocusChanged;
        _textBox.LostFocus += OnInnerTextBoxLostFocus;
        _textBox.KeyDown += OnInnerTextBoxKeyDown;
        _textBox.PointerWheelChanged += OnInnerPointerWheelChanged;
        AddVisualChild(_textBox);

        _incrementGlyph = new()
        {
            Text = "+",
            FontSize = 11,
            Foreground = Foreground,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _incrementButton = CreateStepButton(_incrementGlyph, OnIncrementClick);
        AddVisualChild(_incrementButton);

        _decrementGlyph = new()
        {
            Text = "-",
            FontSize = 11,
            Foreground = Foreground,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _decrementButton = CreateStepButton(_decrementGlyph, OnDecrementClick);
        AddVisualChild(_decrementButton);

        SyncTextFromValue();
    }

    /// <summary>
    /// 当 <see cref="Value"/> 发生变更时发生。
    /// </summary>
    public event EventHandler<double>? ValueChanged;

    /// <summary>
    /// 获取或设置当前数值。
    /// </summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// 获取或设置允许的最小值。
    /// </summary>
    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// 获取或设置允许的最大值。
    /// </summary>
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// 获取或设置微调按钮、上下键与滚轮的默认步进增量。
    /// </summary>
    public double SmallChange
    {
        get => GetValue(SmallChangeProperty);
        set => SetValue(SmallChangeProperty, value);
    }

    /// <summary>
    /// 获取或设置按住 Shift 滚轮或 PageUp/PageDown 时使用的大步进增量。
    /// </summary>
    public double LargeChange
    {
        get => GetValue(LargeChangeProperty);
        set => SetValue(LargeChangeProperty, value);
    }

    /// <summary>
    /// 获取或设置数值格式化为显示文本时使用的格式字符串，默认 <c>"G"</c>。
    /// </summary>
    public string FormatString
    {
        get => GetValue(FormatStringProperty);
        set => SetValue(FormatStringProperty, value);
    }

    /// <summary>
    /// 获取或设置输入框为空时显示的占位提示文本。
    /// </summary>
    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>
    /// 获取或设置背景颜色。
    /// </summary>
    public Color Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>
    /// 获取或设置未聚焦时的边框颜色。
    /// </summary>
    public Color BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置聚焦时的边框颜色。
    /// </summary>
    public Color FocusedBorderBrush
    {
        get => GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置文本与步进按钮符号的前景色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置聚焦时绘制在底部的强调色底线厚度（0 表示不绘制）。
    /// </summary>
    public double AccentLineThickness
    {
        get => GetValue(AccentLineThicknessProperty);
        set => SetValue(AccentLineThicknessProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, ValueProperty))
        {
            SyncTextFromValue();
            ValueChanged?.Invoke(this, Value);
        }
        else if (ReferenceEquals(change.Property, MinimumProperty)
            || ReferenceEquals(change.Property, MaximumProperty))
        {
            double clamped = CoerceValue(Value);
            if (!clamped.Equals(Value))
                SetBindingValue(ValueProperty, clamped, BindingPriority.LocalValue);
        }
        else if (ReferenceEquals(change.Property, FormatStringProperty))
        {
            SyncTextFromValue();
        }
        else if (ReferenceEquals(change.Property, PlaceholderTextProperty))
        {
            _textBox.PlaceholderText = PlaceholderText;
        }
        else if (ReferenceEquals(change.Property, ForegroundProperty))
        {
            var foreground = Foreground;
            _textBox.Foreground = foreground;
            _incrementGlyph.Foreground = foreground;
            _decrementGlyph.Foreground = foreground;
        }
        else if (ReferenceEquals(change.Property, IsEnabledProperty))
        {
            bool enabled = IsEnabled;
            _textBox.IsEnabled = enabled;
            _incrementButton.IsEnabled = enabled;
            _decrementButton.IsEnabled = enabled;
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double innerWidth = double.IsInfinity(availableSize.Width)
            ? DefaultWidth - (BorderThicknessValue * 2) - StepButtonWidth
            : Math.Max(0, availableSize.Width - (BorderThicknessValue * 2) - StepButtonWidth);
        double innerHeight = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - (BorderThicknessValue * 2));

        _textBox.Measure(new(innerWidth, innerHeight));
        double halfHeight = _textBox.DesiredSize.Height * 0.5;
        _incrementButton.Measure(new(StepButtonWidth, halfHeight));
        _decrementButton.Measure(new(StepButtonWidth, halfHeight));

        double desiredWidth = double.IsInfinity(availableSize.Width)
            ? DefaultWidth
            : Math.Min(DefaultWidth, availableSize.Width);
        double desiredHeight = Math.Max(32, _textBox.DesiredSize.Height + (BorderThicknessValue * 2));
        return new(desiredWidth, desiredHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var innerRect = new Rect(finalSize).Deflate(new(BorderThicknessValue));
        double buttonWidth = Math.Min(StepButtonWidth, innerRect.Width);
        double textWidth = Math.Max(0, innerRect.Width - buttonWidth);

        _textBox.Arrange(new(innerRect.X, innerRect.Y, textWidth, innerRect.Height));

        double buttonX = innerRect.X + textWidth;
        double topHeight = Math.Floor(innerRect.Height * 0.5);
        double bottomHeight = Math.Max(0, innerRect.Height - topHeight);
        _incrementButton.Arrange(new(buttonX, innerRect.Y, buttonWidth, topHeight));
        _decrementButton.Arrange(new(buttonX, innerRect.Y + topHeight, buttonWidth, bottomHeight));
        return finalSize;
    }

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushRenderClip(DrawingContext context)
        => CornerRadius.HasRadius
            ? context.PushRoundedClip(new(Bounds.Size), CornerRadius)
            : base.PushRenderClip(context);

    /// <inheritdoc />
    protected override DrawingContext.StateScope PushChildClip(DrawingContext context)
        => context.PushInsetRoundedClip(Bounds.Size, CornerRadius, BorderThicknessValue);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect outerRect = new(Bounds.Size);
        bool isFocused = IsFocused || _textBox.IsFocused;
        var background = Background;
        var border = IsEnabled && isFocused
            ? FocusedBorderBrush
            : BorderBrush;

        context.FillRoundedRectangle(outerRect, CornerRadius, background);
        context.DrawRoundedRectangle(outerRect, CornerRadius, border, BorderThicknessValue);
    }

    /// <inheritdoc />
    protected override void OnRenderOverlay(DrawingContext context)
    {
        double dividerX = Bounds.Width - BorderThicknessValue - StepButtonWidth;
        if (dividerX > BorderThicknessValue)
        {
            SolidColorBrush dividerBrush = new(BorderBrush);
            context.DrawLine(
                new(dividerX, BorderThicknessValue),
                new(dividerX, Math.Max(BorderThicknessValue, Bounds.Height - BorderThicknessValue)),
                dividerBrush,
                1);
            double midY = Math.Floor(Bounds.Height * 0.5);
            context.DrawLine(
                new(dividerX, midY),
                new(Math.Max(dividerX, Bounds.Width - BorderThicknessValue), midY),
                dividerBrush,
                1);
        }

        double accentLine = AccentLineThickness;
        if ((IsFocused || _textBox.IsFocused)
            && IsEnabled
            && accentLine > 0)
        {
            double lineY = Math.Max(0, Bounds.Height - accentLine);
            context.FillRectangle(new(0, lineY, Bounds.Width, accentLine), FocusedBorderBrush);
        }
    }

    /// <inheritdoc />
    protected override void OnGotFocus()
    {
        base.OnGotFocus();
        _ = _textBox.Focus();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);
        HandleStepKey(e);
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        HandleWheel(e);
    }

    /// <summary>
    /// 释放 <see cref="NumberBox"/> 内部组合的文本框与重复按钮资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            _textBox.GotFocus -= OnInnerTextBoxFocusChanged;
            _textBox.LostFocus -= OnInnerTextBoxLostFocus;
            _textBox.KeyDown -= OnInnerTextBoxKeyDown;
            _textBox.PointerWheelChanged -= OnInnerPointerWheelChanged;
            _incrementButton.Click -= OnIncrementClick;
            _decrementButton.Click -= OnDecrementClick;
            _textBox.Dispose();
            _incrementButton.Dispose();
            _decrementButton.Dispose();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private static RepeatButton CreateStepButton(TextBlock glyph, EventHandler onClick)
    {
        RepeatButton button = new()
        {
            Focusable = false,
            Background = Color.Transparent,
            HoverBackground = Color.FromUInt32(0x33FFFFFF),
            PressedBackground = Color.FromUInt32(0x55FFFFFF),
            DisabledBackground = Color.Transparent,
            BorderBrush = null,
            BorderThickness = 0,
            CornerRadius = CornerRadius.Zero,
            Padding = Thickness.Zero,
            Content = glyph,
        };
        button.Click += onClick;
        return button;
    }

    private void OnInnerTextBoxFocusChanged(object? sender, EventArgs e) => InvalidateVisual();

    private void OnInnerTextBoxLostFocus(object? sender, EventArgs e)
    {
        CommitTextInput();
        InvalidateVisual();
    }

    private void OnInnerTextBoxKeyDown(object? sender, UiKeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.KeypadEnter)
        {
            CommitTextInput();
            e.Handled = true;
            return;
        }

        HandleStepKey(e);
    }

    private void OnInnerPointerWheelChanged(object? sender, PointerWheelEventArgs e) => HandleWheel(e);

    private void OnIncrementClick(object? sender, EventArgs e) => StepValue(SmallChange);

    private void OnDecrementClick(object? sender, EventArgs e) => StepValue(-SmallChange);

    private void HandleStepKey(UiKeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up:
                StepValue(SmallChange);
                e.Handled = true;
                break;

            case Key.Down:
                StepValue(-SmallChange);
                e.Handled = true;
                break;

            case Key.PageUp:
                StepValue(LargeChange);
                e.Handled = true;
                break;

            case Key.PageDown:
                StepValue(-LargeChange);
                e.Handled = true;
                break;
        }
    }

    private void HandleWheel(PointerWheelEventArgs e)
    {
        if (e.DeltaY is 0)
            return;

        bool isLarge = (e.Modifiers & KeyModifiers.Shift) is not 0;
        double delta = isLarge ? LargeChange : SmallChange;
        StepValue(e.DeltaY > 0 ? delta : -delta);
        e.Handled = true;
    }

    private void StepValue(double delta)
    {
        if (!IsEnabled)
            return;

        if (TryParseText(_textBox.Text, out double parsed))
            SetUserValue(parsed + delta);
        else
            SetUserValue(Value + delta);
    }

    private void CommitTextInput()
    {
        if (_isSyncingText)
            return;

        if (TryParseText(_textBox.Text, out double parsed))
            SetUserValue(parsed);

        SyncTextFromValue();
    }

    private void SetUserValue(double candidate)
    {
        double coerced = CoerceValue(candidate);
        SetBindingValue(ValueProperty, coerced, BindingPriority.LocalValue);
        SyncTextFromValue();
    }

    private void SyncTextFromValue()
    {
        _isSyncingText = true;
        try
        {
            _textBox.Text = FormatValue(Value);
        }
        finally
        {
            _isSyncingText = false;
        }
    }

    private string FormatValue(double value)
    {
        try
        {
            return value.ToString(FormatString, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString("G", CultureInfo.CurrentCulture);
        }
    }

    private double CoerceValue(double value)
    {
        if (double.IsNaN(value))
            return Math.Clamp(0, Minimum, Math.Max(Minimum, Maximum));

        double min = Minimum;
        double max = Math.Max(min, Maximum);
        return Math.Clamp(value, min, max);
    }

    private static bool TryParseText(string text, out double value)
    {
        const NumberStyles styles = NumberStyles.Float | NumberStyles.AllowThousands;
        if (double.TryParse(text, styles, CultureInfo.CurrentCulture, out double parsed)
            && double.IsFinite(parsed))
        {
            value = parsed;
            return true;
        }

        if (double.TryParse(text, styles, CultureInfo.InvariantCulture, out parsed)
            && double.IsFinite(parsed))
        {
            value = parsed;
            return true;
        }

        value = 0;
        return false;
    }
}