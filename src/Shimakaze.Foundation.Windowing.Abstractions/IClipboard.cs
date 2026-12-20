using System;
using System.Collections.Generic;
using System.Text;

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
    /// 获取当前剪贴板中可用的所有数据载荷。
    /// </summary>
    /// <returns>
    /// 剪贴板中的载荷枚举；如果剪贴板为空则返回空序列。
    /// </returns>
    IEnumerable<ClipboardPayload> GetPayloads();

    /// <summary>
    /// 获取当前剪贴板中指定 MIME 媒体类型的数据载荷。
    /// </summary>
    /// <param name="mediaType">
    /// 要查询的 MIME 媒体类型（忽略大小写）。
    /// </param>
    /// <returns>
    /// 匹配的 <see cref="ClipboardPayload"/>；如果不存在则返回 <see langword="null"/>。
    /// </returns>
    ClipboardPayload? GetPayload(string mediaType)
    {
        foreach (var payload in GetPayloads())
        {
            if (string.Equals(payload.MediaType, mediaType, StringComparison.OrdinalIgnoreCase))
                return payload;
        }

        return null;
    }

    /// <summary>
    /// 将一组数据载荷写入剪贴板，替换现有内容。
    /// </summary>
    /// <param name="payloads">
    /// 要写入剪贴板的载荷集合。
    /// </param>
    void SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads);

    /// <summary>
    /// 从剪贴板获取纯文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的文本；如果剪贴板为空或不包含文本，则返回 <see langword="null"/>。
    /// </returns>
    string? GetText()
        => GetPayload("text/plain") is { } p ? Encoding.UTF8.GetString(p.Data.Span) : null;

    /// <summary>
    /// 将纯文本内容写入剪贴板。
    /// </summary>
    /// <param name="text">
    /// 要写入剪贴板的文本。
    /// </param>
    void SetText(string text)
        => SetPayloads(new ClipboardPayload("text/plain", Encoding.UTF8.GetBytes(text)));

    /// <summary>
    /// 从剪贴板获取 HTML 富文本内容。
    /// </summary>
    /// <returns>
    /// 剪贴板中的 HTML 文本；如果剪贴板为空、不包含 HTML 或不支持该功能，则返回 <see langword="null"/>。
    /// </returns>
    string? GetHtml()
        => GetPayload("text/html") is { } p ? Encoding.UTF8.GetString(p.Data.Span) : null;

    /// <summary>
    /// 将 HTML 富文本内容写入剪贴板，并可选附带纯文本回退内容。
    /// </summary>
    /// <param name="html">
    /// 要写入剪贴板的 HTML 文本。
    /// </param>
    /// <param name="text">
    /// 可选的纯文本回退内容。
    /// </param>
    void SetHtml(string html, string? text = null)
    {
        if (text is not null)
        {
            SetPayloads(
                new ClipboardPayload("text/html", Encoding.UTF8.GetBytes(html)),
                new ClipboardPayload("text/plain", Encoding.UTF8.GetBytes(text)));
        }
        else
        {
            SetPayloads(new ClipboardPayload("text/html", Encoding.UTF8.GetBytes(html)));
        }
    }

    /// <summary>
    /// 从剪贴板获取图像数据（通常为 PNG 编码字节）。
    /// </summary>
    /// <returns>
    /// 剪贴板中的图像字节数据；如果剪贴板为空、不包含图像或不支持该功能，则返回 <see langword="null"/>。
    /// </returns>
    byte[]? GetImage()
        => GetPayload("image/png")?.Data.ToArray();

    /// <summary>
    /// 将图像数据写入剪贴板，并可选附带纯文本回退内容。
    /// </summary>
    /// <param name="data">
    /// 要写入剪贴板的图像字节数据。
    /// </param>
    /// <param name="mediaType">
    /// 图像的 MIME 媒体类型（例如 <c>image/png</c>）。
    /// </param>
    /// <param name="text">
    /// 可选的纯文本回退内容。
    /// </param>
    void SetImage(ReadOnlySpan<byte> data, string mediaType, string? text = null)
    {
        if (text is not null)
        {
            SetPayloads(
                new ClipboardPayload(mediaType, data.ToArray()),
                new ClipboardPayload("text/plain", Encoding.UTF8.GetBytes(text)));
        }
        else
        {
            SetPayloads(new ClipboardPayload(mediaType, data.ToArray()));
        }
    }

    /// <summary>
    /// 清空剪贴板内容。
    /// </summary>
    void Clear();
}
