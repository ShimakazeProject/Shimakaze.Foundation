namespace Shimakaze.Foundation.Audio;

/// <summary>
/// 描述系统中的一个音频输出设备信息。
/// </summary>
/// <param name="Id">平台相关的设备唯一标识符。</param>
/// <param name="Name">人类可读的设备友好名称。</param>
/// <param name="IsDefault">指示该设备是否为系统默认输出设备。</param>
/// <param name="DefaultFormat">设备推荐的默认混音音频格式。</param>
/// <param name="BackendKind">提供该设备的底层音频后端类型。</param>
public sealed record AudioDeviceInfo(
    string Id,
    string Name,
    bool IsDefault,
    AudioFormat DefaultFormat,
    AudioBackendKind BackendKind);

/// <summary>
/// 表示打开音频输出流时的配置选项。
/// </summary>
public sealed class AudioStreamOptions
{
    /// <summary>
    /// 获取或设置目标输出设备的唯一标识符；为 <see langword="null"/> 时使用系统默认输出设备。
    /// </summary>
    public string? DeviceId { get; set; }

    /// <summary>
    /// 获取或设置期望的音频输出格式，默认为 48 kHz 立体声 <c>Float32</c>。
    /// </summary>
    public AudioFormat Format { get; set; } = AudioFormat.Stereo48kFloat;

    /// <summary>
    /// 获取或设置期望的音频缓冲区时长（毫秒），用于权衡延迟与抗抖动稳定性，默认 20 毫秒。
    /// </summary>
    public int BufferDurationMs { get; set; } = 20;
}