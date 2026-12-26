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
/// 指定音频输出流的设备共享模式。
/// </summary>
public enum AudioShareMode : byte
{
    /// <summary>
    /// 共享模式：与其他应用程序通过系统音频混音器共享设备（推荐默认）。
    /// </summary>
    Shared,

    /// <summary>
    /// 独占模式：绕过系统混音器直接访问硬件以获得更低延迟（需设备支持，且独占期间其他应用无法发声）。
    /// </summary>
    Exclusive,
}

/// <summary>
/// 指定音频输出设备变更通知的事件类型。
/// </summary>
public enum AudioDeviceChangeKind : byte
{
    /// <summary>
    /// 新音频输出设备已接入。
    /// </summary>
    Added,

    /// <summary>
    /// 音频输出设备已移除。
    /// </summary>
    Removed,

    /// <summary>
    /// 系统默认音频输出设备已切换。
    /// </summary>
    DefaultChanged,

    /// <summary>
    /// 设备激活/禁用状态发生变更。
    /// </summary>
    StateChanged,
}

/// <summary>
/// 为音频设备热插拔与默认设备切换事件提供数据。
/// </summary>
/// <param name="kind">设备变更类型。</param>
/// <param name="deviceId">发生变更的设备唯一标识符。</param>
public sealed class AudioDeviceChangedEventArgs(AudioDeviceChangeKind kind, string deviceId) : System.EventArgs
{
    /// <summary>
    /// 获取设备变更类型。
    /// </summary>
    public AudioDeviceChangeKind Kind { get; } = kind;

    /// <summary>
    /// 获取发生变更的设备唯一标识符。
    /// </summary>
    public string DeviceId { get; } = deviceId;
}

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

    /// <summary>
    /// 获取或设置设备共享模式（共享或独占），默认为 <see cref="AudioShareMode.Shared"/>。
    /// </summary>
    public AudioShareMode ShareMode { get; set; } = AudioShareMode.Shared;
}