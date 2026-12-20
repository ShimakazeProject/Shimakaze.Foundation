using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示剪贴板中携带的单一 MIME 媒体类型数据载荷。
/// </summary>
/// <param name="MediaType">数据的 MIME 媒体类型（例如 <c>text/plain</c>、<c>text/html</c>、<c>image/png</c>）。</param>
/// <param name="Data">数据的原始字节内容。</param>
public readonly record struct ClipboardPayload(string MediaType, ReadOnlyMemory<byte> Data);
