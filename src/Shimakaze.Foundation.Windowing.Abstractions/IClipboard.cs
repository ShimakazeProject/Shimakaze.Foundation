namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示系统剪贴板访问接口。
/// </summary>
public interface IClipboard
{
    /// <summary>
    /// 从剪贴板获取纯文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的文本；如果剪贴板为空或不包含文本，则返回 <see langword="null"/>。
    /// </returns>
    string? GetText();

    /// <summary>
    /// 将纯文本内容写入剪贴板。
    /// </summary>
    /// <param name="text">
    /// 要写入剪贴板的文本。
    /// </param>
    void SetText(string text);

    /// <summary>
    /// 清空剪贴板内容。
    /// </summary>
    void Clear();
}
