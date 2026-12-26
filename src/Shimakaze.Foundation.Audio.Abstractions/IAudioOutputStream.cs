using System;
using System.Collections.Generic;

namespace Shimakaze.Foundation.Audio;

/// <summary>
/// 表示由音频后端高优先级渲染线程周期性调用的 PCM 数据填充回调。
/// </summary>
/// <param name="interleavedBuffer">
/// 需要填充的交错 <c>Float32</c> 采样缓冲（长度为 <c>帧数 * format.Channels</c>，有效范围 <c>[-1.0, 1.0]</c>）。
/// </param>
/// <param name="format">当前音频流的实际格式（采样率与声道数）。</param>
public delegate void AudioRenderCallback(Span<float> interleavedBuffer, AudioFormat format);

/// <summary>
/// 表示一个已打开的跨平台音频输出流。
/// </summary>
public interface IAudioOutput : IDisposable
{
    /// <summary>
    /// 获取当前流实际生效的音频格式。
    /// </summary>
    AudioFormat Format { get; }

    /// <summary>
    /// 获取当前流绑定的目标输出设备信息。
    /// </summary>
    AudioDeviceInfo Device { get; }

    /// <summary>
    /// 获取一个值，指示音频流当前是否正在播放。
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// 开始或恢复音频播放并启动后台回调泵。
    /// </summary>
    void Play();

    /// <summary>
    /// 暂停音频播放并停止向设备提交新帧。
    /// </summary>
    void Pause();
}

/// <summary>
/// 表示单个平台音频输出后端的抽象契约。
/// </summary>
public interface IAudioBackend : IDisposable
{
    /// <summary>
    /// 获取当前后端的类型标识。
    /// </summary>
    AudioBackendKind BackendKind { get; }

    /// <summary>
    /// 获取一个值，指示当前运行环境下该后端是否可用。
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// 当系统音频输出设备发生接入、移除或默认设备切换时发生。
    /// </summary>
    event EventHandler<AudioDeviceChangedEventArgs>? DeviceChanged;

    /// <summary>
    /// 枚举当前系统中所有可用的音频输出设备。
    /// </summary>
    IReadOnlyList<AudioDeviceInfo> EnumerateOutputDevices();

    /// <summary>
    /// 获取系统默认的音频输出设备；若无可用设备则返回 <see langword="null"/>。
    /// </summary>
    AudioDeviceInfo? GetDefaultOutputDevice();

    /// <summary>
    /// 打开指定配置的音频输出流并绑定渲染回调。
    /// </summary>
    IAudioOutput OpenOutput(AudioStreamOptions options, AudioRenderCallback callback);
}