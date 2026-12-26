namespace Shimakaze.Foundation.Audio;

/// <summary>
/// 指定底层音频输出后端类型。
/// </summary>
public enum AudioBackendKind : byte
{
    /// <summary>
    /// 按当前运行操作系统自动选择最佳可用音频后端。
    /// </summary>
    Auto,

    /// <summary>
    /// Windows Audio Session API（WASAPI）。
    /// </summary>
    Wasapi,

    /// <summary>
    /// macOS CoreAudio（AudioToolbox AudioQueue）。
    /// </summary>
    CoreAudio,

    /// <summary>
    /// Linux PulseAudio / PipeWire（<c>libpulse-simple</c>）。
    /// </summary>
    PulseAudio,

    /// <summary>
    /// Linux ALSA（<c>libasound</c>）。
    /// </summary>
    Alsa,
}