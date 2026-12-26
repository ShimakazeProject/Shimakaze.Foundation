using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Windowing.Input;
using Shimakaze.Foundation.Windowing.Threading;

using PlatformApplication = Shimakaze.Foundation.Windowing.Application;
using UiImeCompositionEventArgs = Shimakaze.Foundation.Input.ImeCompositionEventArgs;
using UiKeyEventArgs = Shimakaze.Foundation.Input.KeyEventArgs;
using UiTextInputEventArgs = Shimakaze.Foundation.Input.TextInputEventArgs;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示支持单行与多行文本编辑、选区、剪贴板操作与输入法（IME）组合预览的文本输入框控件。
/// </summary>
public class TextBox : UIElement, IDisposable
{
    private const double DefaultSingleLineWidth = 220;
    private const double DefaultMultiLineHeight = 96;
    private const double CaretWidth = 1.5;

    /// <summary>
    /// 标识 <see cref="Text"/> 样式属性（支持双向绑定）。
    /// </summary>
    public static readonly StyledProperty<string> TextProperty =
        FoundationProperty.Register<TextBox, string>(
            nameof(Text),
            string.Empty,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => NormalizeLineEndings(value ?? string.Empty));

    /// <summary>
    /// 标识 <see cref="PlaceholderText"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<string> PlaceholderTextProperty =
        FoundationProperty.Register<TextBox, string>(
            nameof(PlaceholderText),
            string.Empty,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => value ?? string.Empty);

    /// <summary>
    /// 标识 <see cref="FontSize"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        FoundationProperty.Register<TextBox, double>(
            nameof(FontSize),
            14,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(1.0, value));

    /// <summary>
    /// 标识 <see cref="Foreground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> ForegroundProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(Foreground),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="PlaceholderForeground"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> PlaceholderForegroundProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(PlaceholderForeground),
            Color.FromUInt32(0xFFA0A0A0),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Background"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BackgroundProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(Background),
            Color.FromUInt32(0xFF2C2C2C),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> BorderBrushProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(BorderBrush),
            Color.FromUInt32(0xFF484848),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="FocusedBorderBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> FocusedBorderBrushProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(FocusedBorderBrush),
            Color.FromUInt32(0xFF0078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="SelectionBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> SelectionBrushProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(SelectionBrush),
            Color.FromUInt32(0x880078D4),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="CaretBrush"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Color> CaretBrushProperty =
        FoundationProperty.Register<TextBox, Color>(
            nameof(CaretBrush),
            Color.White,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="BorderThickness"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<double> BorderThicknessProperty =
        FoundationProperty.Register<TextBox, double>(
            nameof(BorderThickness),
            1,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="CornerRadius"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        FoundationProperty.Register<TextBox, CornerRadius>(
            nameof(CornerRadius),
            new(6),
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="Padding"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        FoundationProperty.Register<TextBox, Thickness>(
            nameof(Padding),
            new(10, 8),
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="AcceptsReturn"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> AcceptsReturnProperty =
        FoundationProperty.Register<TextBox, bool>(
            nameof(AcceptsReturn),
            false,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="IsReadOnly"/> 样式属性。
    /// </summary>
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        FoundationProperty.Register<TextBox, bool>(
            nameof(IsReadOnly),
            false,
            PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 标识 <see cref="MaxLength"/> 样式属性（0 表示不限制长度）。
    /// </summary>
    public static readonly StyledProperty<int> MaxLengthProperty =
        FoundationProperty.Register<TextBox, int>(
            nameof(MaxLength),
            0,
            PropertyMetadataOptions.None,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识 <see cref="AccentLineThickness"/> 样式属性（大于 0 时在获取焦点后于底部绘制强调色底线）。
    /// </summary>
    public static readonly StyledProperty<double> AccentLineThicknessProperty =
        FoundationProperty.Register<TextBox, double>(
            nameof(AccentLineThickness),
            0,
            PropertyMetadataOptions.AffectsRender,
            static (_, value) => Math.Max(0, value));

    private DispatcherTimer? _caretTimer;
    private ShapedTextLayout? _cachedDisplayLayout;
    private string? _cachedDisplayText;
    private double _cachedDisplayFontSize;
    private ShapedTextLayout? _cachedPlaceholderLayout;
    private string? _cachedPlaceholderText;
    private double _cachedPlaceholderFontSize;
    private string _imeCompositionText = string.Empty;
    private int _imeCursorPosition;
    private int _caretIndex;
    private int _selectionAnchor;
    private double _scrollOffsetX;
    private double _scrollOffsetY;
    private bool _caretVisible;
    private bool _isPointerSelecting;
    private bool _disposed;

    /// <summary>
    /// 初始化 <see cref="TextBox"/> 类的新实例。
    /// </summary>
    public TextBox()
    {
        Focusable = true;
        ClipToBounds = true;
        SetValue(CursorProperty, CursorType.IBeam, BindingPriority.Template);
    }

    /// <summary>
    /// 当 <see cref="Text"/> 内容发生变更时发生。
    /// </summary>
    public event EventHandler? TextChanged;

    /// <summary>
    /// 获取或设置输入框中的文本内容。
    /// </summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// 获取或设置文本为空时显示的占位提示文本。
    /// </summary>
    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>
    /// 获取或设置逻辑字号（单位为 DIP），默认 14。
    /// </summary>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>
    /// 获取或设置正文文本颜色。
    /// </summary>
    public Color Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// 获取或设置占位提示文本颜色。
    /// </summary>
    public Color PlaceholderForeground
    {
        get => GetValue(PlaceholderForegroundProperty);
        set => SetValue(PlaceholderForegroundProperty, value);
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
    /// 获取或设置文本选区高亮背景颜色。
    /// </summary>
    public Color SelectionBrush
    {
        get => GetValue(SelectionBrushProperty);
        set => SetValue(SelectionBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置插入符（光标）颜色。
    /// </summary>
    public Color CaretBrush
    {
        get => GetValue(CaretBrushProperty);
        set => SetValue(CaretBrushProperty, value);
    }

    /// <summary>
    /// 获取或设置边框线宽。
    /// </summary>
    public double BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>
    /// 获取或设置边框圆角半径。
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>
    /// 获取或设置文本区域内边距。
    /// </summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否允许通过回车键输入多行文本。
    /// </summary>
    public bool AcceptsReturn
    {
        get => GetValue(AcceptsReturnProperty);
        set => SetValue(AcceptsReturnProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示文本内容是否为只读。
    /// </summary>
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>
    /// 获取或设置允许输入的最大字符数（0 表示不限制）。
    /// </summary>
    public int MaxLength
    {
        get => GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
    }

    /// <summary>
    /// 获取或设置聚焦时绘制在输入框底部的强调色底线厚度（逻辑像素，0 表示不绘制）。
    /// </summary>
    public double AccentLineThickness
    {
        get => GetValue(AccentLineThicknessProperty);
        set => SetValue(AccentLineThicknessProperty, value);
    }

    /// <summary>
    /// 获取一个值，指示当前输入框是否允许复制或剪切明文到系统剪贴板（密码框等派生类可覆写为 <see langword="false"/>）。
    /// </summary>
    protected virtual bool CanCopyText => true;

    /// <summary>
    /// 将原始文本转换为用于显示与测量光标位置的文本（例如密码框可覆写为掩码字符）。
    /// </summary>
    protected virtual string TransformDisplayText(string rawText) => rawText;

    /// <summary>
    /// 获取或设置当前插入符在 <see cref="Text"/> 中的字符索引。
    /// </summary>
    public int CaretIndex
    {
        get => _caretIndex;
        set
        {
            int clamped = Math.Clamp(value, 0, Text.Length);
            if (_caretIndex == clamped
                && _selectionAnchor == clamped)
            {
                return;
            }

            _caretIndex = clamped;
            _selectionAnchor = clamped;
            EnsureCaretVisible();
            ResetCaretBlink();
            SyncImePosition();
            InvalidateVisual();
        }
    }

    /// <summary>
    /// 获取当前文本选区的起始字符索引。
    /// </summary>
    public int SelectionStart => Math.Min(_caretIndex, _selectionAnchor);

    /// <summary>
    /// 获取当前文本选区的字符长度。
    /// </summary>
    public int SelectionLength => Math.Abs(_caretIndex - _selectionAnchor);

    /// <summary>
    /// 获取当前选中的文本片段。
    /// </summary>
    public string SelectedText
    {
        get
        {
            int length = SelectionLength;
            return length > 0 ? Text.Substring(SelectionStart, length) : string.Empty;
        }
    }

    private Thickness TotalInset
    {
        get
        {
            var padding = Padding;
            double border = BorderThickness;
            return new(
                padding.Left + border,
                padding.Top + border,
                padding.Right + border,
                padding.Bottom + border);
        }
    }

    /// <summary>
    /// 全选当前输入框中的所有文本。
    /// </summary>
    public void SelectAll()
    {
        _selectionAnchor = 0;
        _caretIndex = Text.Length;
        EnsureCaretVisible();
        ResetCaretBlink();
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(FoundationPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (ReferenceEquals(change.Property, TextProperty))
        {
            int maxIndex = Text.Length;
            _caretIndex = Math.Clamp(_caretIndex, 0, maxIndex);
            _selectionAnchor = Math.Clamp(_selectionAnchor, 0, maxIndex);
            EnsureCaretVisible();
            SyncImePosition();
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (ReferenceEquals(change.Property, IsReadOnlyProperty)
            && IsFocused)
        {
            SetImeEnabled(!IsReadOnly);
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var (_, lineHeight) = TextShaperService.GetLineMetrics(FontSize);
        var inset = TotalInset;
        double desiredWidth = double.IsInfinity(availableSize.Width)
            ? DefaultSingleLineWidth
            : Math.Min(DefaultSingleLineWidth, availableSize.Width);
        double desiredHeight = AcceptsReturn
            ? DefaultMultiLineHeight
            : lineHeight + inset.Vertical;
        return new(desiredWidth, desiredHeight);
    }

    /// <inheritdoc />
    protected override void OnGotFocus()
    {
        base.OnGotFocus();
        _caretVisible = true;
        StartCaretTimer();
        SetImeEnabled(!IsReadOnly);
        EnsureCaretVisible();
        SyncImePosition();
    }

    /// <inheritdoc />
    protected override void OnLostFocus()
    {
        base.OnLostFocus();
        StopCaretTimer();
        _caretVisible = false;
        _imeCompositionText = string.Empty;
        _imeCursorPosition = 0;
        SetImeEnabled(false);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerButtonEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Button is not MouseButton.Left)
            return;

        int hitIndex = HitTestPoint(e.LocalPosition);
        if ((e.Modifiers & KeyModifiers.Shift) is 0)
            _selectionAnchor = hitIndex;

        _caretIndex = hitIndex;
        _isPointerSelecting = true;
        CapturePointer();
        EnsureCaretVisible();
        ResetCaretBlink();
        SyncImePosition();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isPointerSelecting)
            return;

        int hitIndex = HitTestPoint(e.LocalPosition);
        if (hitIndex != _caretIndex)
        {
            _caretIndex = hitIndex;
            EnsureCaretVisible();
            InvalidateVisual();
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerButtonEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Button is not MouseButton.Left
            || !_isPointerSelecting)
        {
            return;
        }

        _isPointerSelecting = false;
        ReleasePointerCapture();
        SyncImePosition();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(UiKeyEventArgs e)
    {
        base.OnKeyDown(e);

        bool hasPrimaryModifier = OperatingSystem.IsMacOS()
            ? (e.Modifiers & KeyModifiers.Super) is not 0
            : (e.Modifiers & KeyModifiers.Control) is not 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) is not 0;

        if (hasPrimaryModifier)
        {
            switch (e.Key)
            {
                case Key.A:
                    SelectAll();
                    e.Handled = true;
                    return;

                case Key.C:
                    if (CanCopyText)
                        CopySelectionToClipboard();

                    e.Handled = true;
                    return;

                case Key.X:
                    if (!IsReadOnly && CanCopyText)
                        CutSelectionToClipboard();

                    e.Handled = true;
                    return;

                case Key.V:
                    if (!IsReadOnly)
                        PasteFromClipboard();

                    e.Handled = true;
                    return;

                case Key.Home:
                    MoveCaretTo(0, shift);
                    e.Handled = true;
                    return;

                case Key.End:
                    MoveCaretTo(Text.Length, shift);
                    e.Handled = true;
                    return;
            }
        }

        switch (e.Key)
        {
            case Key.Left:
                MoveCaretHorizontal(-1, shift);
                e.Handled = true;
                break;

            case Key.Right:
                MoveCaretHorizontal(1, shift);
                e.Handled = true;
                break;

            case Key.Up:
                if (AcceptsReturn)
                {
                    MoveCaretVertical(-1, shift);
                    e.Handled = true;
                }

                break;

            case Key.Down:
                if (AcceptsReturn)
                {
                    MoveCaretVertical(1, shift);
                    e.Handled = true;
                }

                break;

            case Key.Home:
                MoveCaretToLineBoundary(toEnd: false, shift);
                e.Handled = true;
                break;

            case Key.End:
                MoveCaretToLineBoundary(toEnd: true, shift);
                e.Handled = true;
                break;

            case Key.Backspace:
                if (!IsReadOnly)
                    DeleteBackward();

                e.Handled = true;
                break;

            case Key.Delete:
                if (!IsReadOnly)
                    DeleteForward();

                e.Handled = true;
                break;

            case Key.Enter:
            case Key.KeypadEnter:
                if (!IsReadOnly
                    && AcceptsReturn)
                {
                    InsertText("\n");
                    e.Handled = true;
                }

                break;
        }
    }

    /// <inheritdoc />
    protected override void OnTextInput(UiTextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (IsReadOnly
            || string.IsNullOrEmpty(e.Text))
        {
            return;
        }

        string filtered = FilterInputText(e.Text);
        if (filtered.Length is 0)
            return;

        _imeCompositionText = string.Empty;
        _imeCursorPosition = 0;
        InsertText(filtered);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnImeComposition(UiImeCompositionEventArgs e)
    {
        base.OnImeComposition(e);
        if (IsReadOnly)
            return;

        switch (e.State)
        {
            case ImeCompositionState.Start:
                _imeCompositionText = string.Empty;
                _imeCursorPosition = 0;
                SyncImePosition();
                break;

            case ImeCompositionState.Update:
                _imeCompositionText = NormalizeLineEndings(e.Text);
                _imeCursorPosition = Math.Clamp(e.CursorPosition, 0, _imeCompositionText.Length);
                EnsureCaretVisible();
                SyncImePosition();
                InvalidateVisual();
                break;

            case ImeCompositionState.End:
                _imeCompositionText = string.Empty;
                _imeCursorPosition = 0;
                SyncImePosition();
                InvalidateVisual();
                break;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext context)
    {
        Rect outerRect = new(Bounds.Size);
        var background = Background;
        var border = IsEnabled && IsFocused
            ? FocusedBorderBrush
            : BorderBrush;

        context.FillRoundedRectangle(outerRect, CornerRadius, background);
        if (BorderThickness > 0)
            context.DrawRoundedRectangle(outerRect, CornerRadius, border, BorderThickness);

        double accentLine = AccentLineThickness;
        if (IsFocused && IsEnabled && accentLine > 0)
        {
            double lineY = Math.Max(0, outerRect.Height - accentLine);
            Rect accentRect = new(0, lineY, outerRect.Width, accentLine);
            context.FillRectangle(accentRect, FocusedBorderBrush);
        }

        var contentRect = GetContentRect();
        if (contentRect.Width <= 0
            || contentRect.Height <= 0)
        {
            return;
        }

        using var clipScope = context.PushClip(contentRect);
        using var translateScope = context.PushTranslate(
            contentRect.X - _scrollOffsetX,
            contentRect.Y - _scrollOffsetY);

        string displayText = GetDisplayText();
        var (_, lineHeight) = TextShaperService.GetLineMetrics(FontSize);

        if (displayText.Length is 0)
        {
            string placeholder = PlaceholderText;
            if (placeholder.Length > 0)
            {
                var placeholderLayout = EnsurePlaceholderLayout(placeholder);
                double py = 0;
                foreach (var line in placeholderLayout.Lines)
                {
                    if (line.Blob is not null)
                        context.DrawTextBlob(line.Blob, 0, py + line.BaselineOffset, PlaceholderForeground);

                    py += line.Height;
                }
            }
        }
        else
        {
            var lines = SplitLineSpans(displayText);

            // 绘制选区高亮（仅在无 IME 预编辑文本时显示选区）
            if (_imeCompositionText.Length is 0
                && SelectionLength > 0)
            {
                DrawSelection(context, displayText, lines, lineHeight);
            }

            var layout = EnsureDisplayLayout(displayText);
            var foreground = Foreground;
            double y = 0;
            foreach (var line in layout.Lines)
            {
                if (line.Blob is not null)
                    context.DrawTextBlob(line.Blob, 0, y + line.BaselineOffset, foreground);

                y += line.Height;
            }

            // 绘制 IME 预编辑文本下划线
            if (_imeCompositionText.Length > 0)
                DrawImeUnderline(context, displayText, lines, lineHeight);
        }

        // 绘制闪烁插入符
        if (IsFocused
            && _caretVisible
            && !IsReadOnly)
        {
            int visualCaret = _imeCompositionText.Length > 0
                ? SelectionStart + _imeCursorPosition
                : _caretIndex;
            var caretPos = GetCaretLocalContentPosition(displayText, visualCaret, lineHeight);
            Rect caretRect = new(caretPos.X, caretPos.Y + 1, CaretWidth, Math.Max(1, lineHeight - 2));
            context.FillRectangle(caretRect, CaretBrush);
        }
    }

    private Rect GetContentRect() => new Rect(Bounds.Size).Deflate(TotalInset);

    private string GetDisplayText()
    {
        string text = TransformDisplayText(Text);
        if (_imeCompositionText.Length is 0)
            return text;

        int start = SelectionStart;
        int end = start + SelectionLength;
        string composition = TransformDisplayText(_imeCompositionText);
        return string.Concat(text.AsSpan(0, start), composition, text.AsSpan(end));
    }

    private ShapedTextLayout EnsureDisplayLayout(string displayText)
    {
        double fontSize = FontSize;
        if (_cachedDisplayLayout is not null
            && string.Equals(_cachedDisplayText, displayText, StringComparison.Ordinal)
            && _cachedDisplayFontSize.Equals(fontSize))
        {
            return _cachedDisplayLayout;
        }

        _cachedDisplayLayout?.Dispose();
        _cachedDisplayLayout = TextShaperService.Shape(displayText, fontSize);
        _cachedDisplayText = displayText;
        _cachedDisplayFontSize = fontSize;
        return _cachedDisplayLayout;
    }

    private ShapedTextLayout EnsurePlaceholderLayout(string placeholderText)
    {
        double fontSize = FontSize;
        if (_cachedPlaceholderLayout is not null
            && string.Equals(_cachedPlaceholderText, placeholderText, StringComparison.Ordinal)
            && _cachedPlaceholderFontSize.Equals(fontSize))
        {
            return _cachedPlaceholderLayout;
        }

        _cachedPlaceholderLayout?.Dispose();
        _cachedPlaceholderLayout = TextShaperService.Shape(placeholderText, fontSize);
        _cachedPlaceholderText = placeholderText;
        _cachedPlaceholderFontSize = fontSize;
        return _cachedPlaceholderLayout;
    }

    private void DrawSelection(
        DrawingContext context,
        string text,
        List<LineSpan> lines,
        double lineHeight)
    {
        int selStart = SelectionStart;
        int selEnd = selStart + SelectionLength;
        double fontSize = FontSize;

        for (int i = 0; i < lines.Count; i++)
        {
            var span = lines[i];
            int lineEnd = span.Start + span.Length;
            if (selEnd <= span.Start
                || selStart > lineEnd)
            {
                continue;
            }

            int localStart = Math.Clamp(selStart - span.Start, 0, span.Length);
            int localEnd = Math.Clamp(selEnd - span.Start, 0, span.Length);
            string lineText = text.Substring(span.Start, span.Length);
            double x1 = TextShaperService.MeasurePrefixWidth(lineText, localStart, fontSize);
            double x2 = TextShaperService.MeasurePrefixWidth(lineText, localEnd, fontSize);
            if (selEnd > lineEnd)
                x2 += 4;

            if (x2 > x1)
                context.FillRectangle(new(x1, i * lineHeight, x2 - x1, lineHeight), SelectionBrush);
        }
    }

    private void DrawImeUnderline(
        DrawingContext context,
        string displayText,
        List<LineSpan> lines,
        double lineHeight)
    {
        int imeStart = SelectionStart;
        int imeEnd = imeStart + _imeCompositionText.Length;
        double fontSize = FontSize;
        SolidColorBrush underlineBrush = new(FocusedBorderBrush);

        for (int i = 0; i < lines.Count; i++)
        {
            var span = lines[i];
            int lineEnd = span.Start + span.Length;
            if (imeEnd <= span.Start
                || imeStart >= lineEnd)
            {
                continue;
            }

            int localStart = Math.Clamp(imeStart - span.Start, 0, span.Length);
            int localEnd = Math.Clamp(imeEnd - span.Start, 0, span.Length);
            string lineText = displayText.Substring(span.Start, span.Length);
            double x1 = TextShaperService.MeasurePrefixWidth(lineText, localStart, fontSize);
            double x2 = TextShaperService.MeasurePrefixWidth(lineText, localEnd, fontSize);
            double y = ((i + 1) * lineHeight) - 1;
            context.DrawLine(new(x1, y), new(x2, y), underlineBrush, 1.5);
        }
    }

    private void InsertText(string insertion)
    {
        string text = Text;
        int start = SelectionStart;
        int end = start + SelectionLength;

        if (!AcceptsReturn)
            insertion = insertion.Replace("\n", string.Empty, StringComparison.Ordinal);

        int maxLength = MaxLength;
        if (maxLength > 0)
        {
            int available = maxLength - (text.Length - (end - start));
            if (available <= 0)
                return;

            if (insertion.Length > available)
                insertion = insertion[..available];
        }

        string next = string.Concat(text.AsSpan(0, start), insertion, text.AsSpan(end));
        _caretIndex = start + insertion.Length;
        _selectionAnchor = _caretIndex;
        CommitText(next);
    }

    private void DeleteBackward()
    {
        string text = Text;
        if (SelectionLength > 0)
        {
            DeleteSelection();
            return;
        }

        if (_caretIndex <= 0)
            return;

        int prev = MoveIndexBackward(text, _caretIndex);
        string next = string.Concat(text.AsSpan(0, prev), text.AsSpan(_caretIndex));
        _caretIndex = prev;
        _selectionAnchor = prev;
        CommitText(next);
    }

    private void DeleteForward()
    {
        string text = Text;
        if (SelectionLength > 0)
        {
            DeleteSelection();
            return;
        }

        if (_caretIndex >= text.Length)
            return;

        int nextPos = MoveIndexForward(text, _caretIndex);
        string next = string.Concat(text.AsSpan(0, _caretIndex), text.AsSpan(nextPos));
        _selectionAnchor = _caretIndex;
        CommitText(next);
    }

    private void DeleteSelection()
    {
        string text = Text;
        int start = SelectionStart;
        int end = start + SelectionLength;
        string next = string.Concat(text.AsSpan(0, start), text.AsSpan(end));
        _caretIndex = start;
        _selectionAnchor = start;
        CommitText(next);
    }

    private void CommitText(string newText)
    {
        // 使用 SetBindingValue 更新 LocalValue 而不解除现有的 TwoWay 绑定
        SetBindingValue(TextProperty, newText, BindingPriority.LocalValue);
        EnsureCaretVisible();
        ResetCaretBlink();
        SyncImePosition();
        InvalidateVisual();
    }

    private void MoveCaretHorizontal(int direction, bool extendSelection)
    {
        string text = Text;
        int nextIndex = !extendSelection
            && SelectionLength > 0
            ? direction < 0 ? SelectionStart : SelectionStart + SelectionLength
            : direction < 0
                ? MoveIndexBackward(text, _caretIndex)
                : MoveIndexForward(text, _caretIndex);
        MoveCaretTo(nextIndex, extendSelection);
    }

    private void MoveCaretVertical(int lineDelta, bool extendSelection)
    {
        string text = Text;
        var lines = SplitLineSpans(text);
        var (lineIndex, column) = GetLineAndColumn(lines, _caretIndex);
        int targetLine = Math.Clamp(lineIndex + lineDelta, 0, lines.Count - 1);
        if (targetLine == lineIndex)
            return;

        string currentLineText = text.Substring(lines[lineIndex].Start, lines[lineIndex].Length);
        double caretX = TextShaperService.MeasurePrefixWidth(currentLineText, column, FontSize);

        var nextSpan = lines[targetLine];
        string nextLineText = text.Substring(nextSpan.Start, nextSpan.Length);
        int nextColumn = TextShaperService.HitTestLine(nextLineText, caretX, FontSize);
        MoveCaretTo(nextSpan.Start + nextColumn, extendSelection);
    }

    private void MoveCaretToLineBoundary(bool toEnd, bool extendSelection)
    {
        string text = Text;
        var lines = SplitLineSpans(text);
        var (lineIndex, _) = GetLineAndColumn(lines, _caretIndex);
        var span = lines[lineIndex];
        int target = toEnd ? span.Start + span.Length : span.Start;
        MoveCaretTo(target, extendSelection);
    }

    private void MoveCaretTo(int index, bool extendSelection)
    {
        _caretIndex = Math.Clamp(index, 0, Text.Length);
        if (!extendSelection)
            _selectionAnchor = _caretIndex;

        EnsureCaretVisible();
        ResetCaretBlink();
        SyncImePosition();
        InvalidateVisual();
    }

    private void CopySelectionToClipboard()
    {
        string selected = SelectedText;
        if (selected.Length is 0)
            return;

        PlatformApplication.Current.Clipboard?.SetText(selected);
    }

    private void CutSelectionToClipboard()
    {
        if (SelectionLength is 0)
            return;

        CopySelectionToClipboard();
        DeleteSelection();
    }

    private void PasteFromClipboard()
    {
        string? clipboardText = PlatformApplication.Current.Clipboard?.GetText();
        if (string.IsNullOrEmpty(clipboardText))
            return;

        string normalized = NormalizeLineEndings(clipboardText);
        if (!AcceptsReturn)
            normalized = normalized.Replace("\n", string.Empty, StringComparison.Ordinal);

        if (normalized.Length > 0)
            InsertText(normalized);
    }

    private int HitTestPoint(Point localPoint)
    {
        var contentRect = GetContentRect();
        double contentX = localPoint.X - contentRect.X + _scrollOffsetX;
        double contentY = localPoint.Y - contentRect.Y + _scrollOffsetY;
        var (_, lineHeight) = TextShaperService.GetLineMetrics(FontSize);

        string text = Text;
        var lines = SplitLineSpans(text);
        int lineIndex = Math.Clamp((int)Math.Floor(contentY / lineHeight), 0, lines.Count - 1);
        var span = lines[lineIndex];
        string lineText = text.Substring(span.Start, span.Length);
        int column = TextShaperService.HitTestLine(lineText, contentX, FontSize);
        return span.Start + column;
    }

    private Point GetCaretLocalContentPosition(string text, int charIndex, double lineHeight)
    {
        var lines = SplitLineSpans(text);
        var (lineIndex, column) = GetLineAndColumn(lines, Math.Clamp(charIndex, 0, text.Length));
        var span = lines[lineIndex];
        string lineText = text.Substring(span.Start, span.Length);
        double x = TextShaperService.MeasurePrefixWidth(lineText, column, FontSize);
        return new(x, lineIndex * lineHeight);
    }

    private void EnsureCaretVisible()
    {
        var contentRect = GetContentRect();
        if (contentRect.Width <= 0
            || contentRect.Height <= 0)
        {
            return;
        }

        string displayText = GetDisplayText();
        var (_, lineHeight) = TextShaperService.GetLineMetrics(FontSize);
        int visualCaret = _imeCompositionText.Length > 0
            ? SelectionStart + _imeCursorPosition
            : _caretIndex;
        var caretPos = GetCaretLocalContentPosition(displayText, visualCaret, lineHeight);

        if (caretPos.X < _scrollOffsetX)
            _scrollOffsetX = Math.Max(0, caretPos.X - 4);
        else if (caretPos.X + CaretWidth > _scrollOffsetX + contentRect.Width)
            _scrollOffsetX = caretPos.X + CaretWidth - contentRect.Width + 4;

        if (caretPos.Y < _scrollOffsetY)
            _scrollOffsetY = Math.Max(0, caretPos.Y);
        else if (caretPos.Y + lineHeight > _scrollOffsetY + contentRect.Height)
            _scrollOffsetY = caretPos.Y + lineHeight - contentRect.Height;
    }

    private void SyncImePosition()
    {
        if (!IsFocused)
            return;

        var contentRect = GetContentRect();
        string displayText = GetDisplayText();
        var (_, lineHeight) = TextShaperService.GetLineMetrics(FontSize);
        int visualCaret = _imeCompositionText.Length > 0
            ? SelectionStart + _imeCursorPosition
            : _caretIndex;
        var caretPos = GetCaretLocalContentPosition(displayText, visualCaret, lineHeight);
        double localX = contentRect.X + caretPos.X - _scrollOffsetX;
        double localY = contentRect.Y + caretPos.Y - _scrollOffsetY + lineHeight;
        UpdateImePosition(new(localX, localY));
    }

    private void StartCaretTimer()
    {
        StopCaretTimer();
        _caretTimer = new()
        {
            Interval = TimeSpan.FromMilliseconds(530),
        };
        _caretTimer.Tick += OnCaretTimerTick;
        _caretTimer.Start();
    }

    private void StopCaretTimer()
    {
        if (_caretTimer is null)
            return;

        _caretTimer.Tick -= OnCaretTimerTick;
        _caretTimer.Dispose();
        _caretTimer = null;
    }

    private void ResetCaretBlink()
    {
        if (!IsFocused)
            return;

        _caretVisible = true;
        StartCaretTimer();
    }

    private void OnCaretTimerTick(object? sender, EventArgs e)
    {
        _caretVisible = !_caretVisible;
        InvalidateVisual();
    }

    private string FilterInputText(string input)
    {
        string normalized = NormalizeLineEndings(input);
        char[] buffer = new char[normalized.Length];
        int count = 0;

        foreach (char ch in normalized)
        {
            if (ch is '\n')
            {
                if (AcceptsReturn)
                    buffer[count++] = ch;

                continue;
            }

            if (char.IsControl(ch))
                continue;

            buffer[count++] = ch;
        }

        return count is 0 ? string.Empty : new(buffer, 0, count);
    }

    private static string NormalizeLineEndings(string value)
        => value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

    private static int MoveIndexBackward(string text, int index)
    {
        if (index <= 0)
            return 0;

        int prev = index - 1;
        if (prev > 0
            && char.IsLowSurrogate(text[prev])
            && char.IsHighSurrogate(text[prev - 1]))
        {
            prev--;
        }

        return prev;
    }

    private static int MoveIndexForward(string text, int index)
    {
        if (index >= text.Length)
            return text.Length;

        int next = index + 1;
        if (next < text.Length
            && char.IsHighSurrogate(text[index])
            && char.IsLowSurrogate(text[next]))
        {
            next++;
        }

        return next;
    }

    private static List<LineSpan> SplitLineSpans(string text)
    {
        List<LineSpan> lines = [];
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] is '\n')
            {
                lines.Add(new(start, i - start));
                start = i + 1;
            }
        }

        lines.Add(new(start, text.Length - start));
        return lines;
    }

    private static (int LineIndex, int Column) GetLineAndColumn(List<LineSpan> lines, int charIndex)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var span = lines[i];
            if (charIndex <= span.Start + span.Length)
                return (i, charIndex - span.Start);
        }

        var last = lines[^1];
        return (lines.Count - 1, last.Length);
    }

    /// <summary>
    /// 释放 <see cref="TextBox"/> 占用的光标定时器与文本塑形缓存资源。
    /// </summary>
    /// <param name="disposing">若为 <see langword="true"/>，则释放托管资源。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;
        if (disposing)
        {
            StopCaretTimer();
            _cachedDisplayLayout?.Dispose();
            _cachedDisplayLayout = null;
            _cachedPlaceholderLayout?.Dispose();
            _cachedPlaceholderLayout = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private readonly record struct LineSpan(int Start, int Length);
}