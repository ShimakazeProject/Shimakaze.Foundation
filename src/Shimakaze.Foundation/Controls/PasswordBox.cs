namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 表示用于输入敏感口令的密码框控件，默认将输入内容掩码显示并禁止复制明文。
/// </summary>
public class PasswordBox : TextBox
{
    /// <summary>
    /// 标识 <see cref="PasswordChar"/> 样式属性（默认掩码字符为 <c>'●'</c>）。
    /// </summary>
    public static readonly StyledProperty<char> PasswordCharProperty =
        FoundationProperty.Register<PasswordBox, char>(
            nameof(PasswordChar),
            '●',
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender,
            static (_, value) => value is '\0' ? '●' : value);

    /// <summary>
    /// 标识 <see cref="RevealPassword"/> 样式属性（默认 <see langword="false"/>）。
    /// </summary>
    public static readonly StyledProperty<bool> RevealPasswordProperty =
        FoundationProperty.Register<PasswordBox, bool>(
            nameof(RevealPassword),
            false,
            PropertyMetadataOptions.AffectsMeasure | PropertyMetadataOptions.AffectsRender);

    /// <summary>
    /// 获取或设置隐藏密码时用于替换每个字符的掩码字符。
    /// </summary>
    public char PasswordChar
    {
        get => GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    /// <summary>
    /// 获取或设置一个值，指示是否以明文显示密码并允许复制。
    /// </summary>
    public bool RevealPassword
    {
        get => GetValue(RevealPasswordProperty);
        set => SetValue(RevealPasswordProperty, value);
    }

    /// <inheritdoc />
    protected override bool CanCopyText => RevealPassword;

    /// <inheritdoc />
    protected override string TransformDisplayText(string rawText)
        => RevealPassword || rawText.Length is 0
            ? rawText
            : new(PasswordChar, rawText.Length);
}