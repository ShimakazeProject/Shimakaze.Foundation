using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Audio.CoreAudio;
using Shimakaze.Foundation.Audio.Linux;
using Shimakaze.Foundation.Audio.Wasapi;

namespace Shimakaze.Foundation.Audio;

/// <summary>
/// 跨平台音频输出门面，按当前运行操作系统自动选择并管理原生音频后端。
/// </summary>
public sealed class AudioEngine : IDisposable
{
    private readonly IAudioBackend _backend;
    private bool _disposed;

    private AudioEngine(IAudioBackend backend) => _backend = backend;

    /// <summary>
    /// 当系统音频输出设备发生接入、移除或默认设备切换时发生。
    /// </summary>
    public event EventHandler<AudioDeviceChangedEventArgs>? DeviceChanged
    {
        add => _backend.DeviceChanged += value;
        remove => _backend.DeviceChanged -= value;
    }

    /// <summary>
    /// 获取当前激活的底层音频后端类型。
    /// </summary>
    public AudioBackendKind BackendKind => _backend.BackendKind;

    /// <summary>
    /// 创建并初始化 <see cref="AudioEngine"/> 实例。
    /// </summary>
    /// <param name="preferredBackend">首选音频后端，默认为 <see cref="AudioBackendKind.Auto"/>。</param>
    public static AudioEngine Create(AudioBackendKind preferredBackend = AudioBackendKind.Auto)
    {
        var backend = preferredBackend switch
        {
            AudioBackendKind.Wasapi => new WasapiAudioBackend(),
            AudioBackendKind.CoreAudio => new CoreAudioBackend(),
            AudioBackendKind.PulseAudio => new LinuxAudioBackend(AudioBackendKind.PulseAudio),
            AudioBackendKind.Alsa => new LinuxAudioBackend(AudioBackendKind.Alsa),
            _ => CreateAutoBackend(),
        };

        if (!backend.IsAvailable)
        {
            var kind = backend.BackendKind;
            backend.Dispose();
            throw new PlatformNotSupportedException($"请求的音频后端 {kind} 在当前操作系统环境下不可用。");
        }

        return new(backend);
    }

    /// <summary>
    /// 枚举当前系统中所有可用的音频输出设备。
    /// </summary>
    public IReadOnlyList<AudioDeviceInfo> EnumerateOutputDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _backend.EnumerateOutputDevices();
    }

    /// <summary>
    /// 获取系统默认的音频输出设备；若无可用设备则返回 <see langword="null"/>。
    /// </summary>
    public AudioDeviceInfo? GetDefaultOutputDevice()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _backend.GetDefaultOutputDevice();
    }

    /// <summary>
    /// 使用默认配置打开音频输出流并绑定渲染回调。
    /// </summary>
    public IAudioOutput OpenOutput(AudioRenderCallback callback)
        => OpenOutput(new(), callback);

    /// <summary>
    /// 使用指定选项打开音频输出流并绑定渲染回调。
    /// </summary>
    public IAudioOutput OpenOutput(AudioStreamOptions options, AudioRenderCallback callback)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _backend.OpenOutput(options, callback);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _backend.Dispose();
    }

    private static IAudioBackend CreateAutoBackend()
    {
        if (OperatingSystem.IsWindows())
            return new WasapiAudioBackend();

        if (OperatingSystem.IsMacOS())
            return new CoreAudioBackend();

        if (OperatingSystem.IsLinux())
            return new LinuxAudioBackend();

        throw new PlatformNotSupportedException("当前操作系统暂不支持原生音频输出后端。");
    }
}