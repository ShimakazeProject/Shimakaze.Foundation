using System;

namespace Shimakaze.Foundation.Audio;

/// <summary>
/// 指定单个音频采样的数值编码格式。
/// </summary>
public enum AudioSampleFormat : byte
{
    /// <summary>
    /// 32 位 IEEE 浮点采样，有效幅值范围为 <c>[-1.0, 1.0]</c>（现代音频管线首选）。
    /// </summary>
    IeeeFloat32,

    /// <summary>
    /// 16 位有符号整数 PCM 采样。
    /// </summary>
    Pcm16,

    /// <summary>
    /// 32 位有符号整数 PCM 采样。
    /// </summary>
    Pcm32,
}

/// <summary>
/// 表示扬声器声道空间布局掩码（与 Windows <c>WAVEFORMATEXTENSIBLE</c> 标准位定义对齐）。
/// </summary>
[Flags]
public enum AudioChannelMask : uint
{
    /// <summary>
    /// 未指定声道布局（由系统按声道数默认映射）。
    /// </summary>
    None = 0,

    /// <summary>
    /// 前左声道（FL）。
    /// </summary>
    FrontLeft = 1u << 0,

    /// <summary>
    /// 前右声道（FR）。
    /// </summary>
    FrontRight = 1u << 1,

    /// <summary>
    /// 中置声道（FC）。
    /// </summary>
    FrontCenter = 1u << 2,

    /// <summary>
    /// 低频效果 / 低音炮声道（LFE）。
    /// </summary>
    LowFrequency = 1u << 3,

    /// <summary>
    /// 后左环绕声道（BL）。
    /// </summary>
    BackLeft = 1u << 4,

    /// <summary>
    /// 后右环绕声道（BR）。
    /// </summary>
    BackRight = 1u << 5,

    /// <summary>
    /// 侧左环绕声道（SL）。
    /// </summary>
    SideLeft = 1u << 9,

    /// <summary>
    /// 侧右环绕声道（SR）。
    /// </summary>
    SideRight = 1u << 10,

    /// <summary>
    /// 标准单声道布局（中置）。
    /// </summary>
    Mono = FrontCenter,

    /// <summary>
    /// 标准立体声布局（前左 + 前右）。
    /// </summary>
    Stereo = FrontLeft | FrontRight,

    /// <summary>
    /// 标准 5.1 环绕声布局。
    /// </summary>
    Surround51 = FrontLeft | FrontRight | FrontCenter | LowFrequency | BackLeft | BackRight,

    /// <summary>
    /// 标准 7.1 环绕声布局。
    /// </summary>
    Surround71 = Surround51 | SideLeft | SideRight,
}

/// <summary>
/// 描述交错 PCM 音频流的采样率、声道数、采样格式与声道空间布局。
/// </summary>
/// <param name="SampleRate">每秒采样帧数（Hz），例如 48000 或 44100。</param>
/// <param name="Channels">声道数量，例如 1（单声道）、2（立体声）、6（5.1）、8（7.1）。</param>
/// <param name="SampleFormat">单个采样点的数据编码格式。</param>
/// <param name="ChannelMask">扬声器声道空间布局掩码；为 <see cref="AudioChannelMask.None"/> 时按声道数自动推断。</param>
public readonly record struct AudioFormat(
    int SampleRate,
    int Channels,
    AudioSampleFormat SampleFormat = AudioSampleFormat.IeeeFloat32,
    AudioChannelMask ChannelMask = AudioChannelMask.None)
{
    /// <summary>
    /// 48 kHz 立体声 32 位浮点预设格式。
    /// </summary>
    public static readonly AudioFormat Stereo48kFloat = new(48_000, 2, AudioSampleFormat.IeeeFloat32, AudioChannelMask.Stereo);

    /// <summary>
    /// 48 kHz 单声道 32 位浮点预设格式。
    /// </summary>
    public static readonly AudioFormat Mono48kFloat = new(48_000, 1, AudioSampleFormat.IeeeFloat32, AudioChannelMask.Mono);

    /// <summary>
    /// 48 kHz 5.1 环绕声 32 位浮点预设格式。
    /// </summary>
    public static readonly AudioFormat Surround51At48kFloat = new(48_000, 6, AudioSampleFormat.IeeeFloat32, AudioChannelMask.Surround51);

    /// <summary>
    /// 获取单个采样点占用的字节数。
    /// </summary>
    public int BytesPerSample => SampleFormat switch
    {
        AudioSampleFormat.Pcm16 => 2,
        AudioSampleFormat.Pcm32 => 4,
        _ => 4,
    };

    /// <summary>
    /// 获取单帧（包含所有声道各 1 个采样点）占用的字节数。
    /// </summary>
    public int FrameSizeInBytes => Channels * BytesPerSample;

    /// <summary>
    /// 获取每秒传输的字节率。
    /// </summary>
    public int BytesPerSecond => SampleRate * FrameSizeInBytes;

    /// <summary>
    /// 获取解析后的有效声道布局掩码（当未显式指定时按常见声道数自动补全）。
    /// </summary>
    public AudioChannelMask EffectiveChannelMask => ChannelMask is not AudioChannelMask.None
        ? ChannelMask
        : Channels switch
        {
            1 => AudioChannelMask.Mono,
            2 => AudioChannelMask.Stereo,
            6 => AudioChannelMask.Surround51,
            8 => AudioChannelMask.Surround71,
            _ => AudioChannelMask.None,
        };
}