namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示系统剪贴板访问接口。
/// </summary>
public interface IClipboard
{
    /// <summary>
    /// 获取一个值，指示当前平台是否支持 HTML 富文本剪贴板操作。
    /// </summary>
    bool IsHtmlSupported => false;

    /// <summary>
    /// 获取一个值，指示当前平台是否支持图像剪贴板操作。
    /// </summary>
    bool IsImageSupported => false;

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
    /// 从剪贴板获取 HTML 富文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的 HTML 文本；如果剪贴板为空、不包含 HTML 或不支持该功能，则返回 <see langword="null"/>。
    /// </returns>
    string? GetHtml() => null;

    /// <summary>
    /// 将 HTML 富文本内容写入剪贴板。
    /// </summary>
    /// <param name="html">
    /// 要写入剪贴板的 HTML 文本。
    /// </param>
    void SetHtml(string html)
    {
    }

    /// <summary>
    /// 从剪贴板获取图像数据（通常为 PNG 编码字节）。
    /// </summary>
    /// <returns>
    /// 剪贴板中的图像字节数据；如果剪贴板为空、不包含图像或不支持该功能，则返回 <see langword="null"/>。
    /// </returns>
    byte[]? GetImage() => null;

    /// <summary>
    /// 将图像数据写入剪贴板（通常为 PNG 编码字节）。
    /// </summary>
    /// <param name="imageData">
    /// 要写入剪贴板的图像字节数据。
    /// </param>
    void SetImage(byte[] imageData)
    {
    }

    /// <summary>
    /// 清空剪贴板内容。
    /// </summary>
    void Clear();
}
