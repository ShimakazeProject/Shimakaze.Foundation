using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Linux;

/// <summary>
/// 基于 Linux PulseAudio / PipeWire（<c>libpulse-simple</c>）与 ALSA（<c>libasound</c>）的跨平台音频输出后端。
/// </summary>
/// <remarks>
/// 运行时通过 <see cref="NativeLibrary.TryLoad(string, out nint)"/> 延迟探测原生库，避免在缺失音频服务的环境中触发类型初始化异常。
/// </remarks>
/// <remarks>
/// 初始化 Linux 音频输出后端。
/// </remarks>
/// <param name="preferredKind">首选后端（<see cref="AudioBackendKind.PulseAudio"/>、<see cref="AudioBackendKind.Alsa"/> 或 <see cref="AudioBackendKind.Auto"/>）。</param>
public sealed class LinuxAudioBackend(AudioBackendKind preferredKind = AudioBackendKind.Auto) : IAudioBackend
{
    private const string PulseSimpleLib = "libpulse-simple.so.0";
    private const string AlsaLib = "libasound.so.2";
    private bool _disposed;


    /// <inheritdoc />
    public event EventHandler<AudioDeviceChangedEventArgs>? DeviceChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public AudioBackendKind BackendKind => ResolveActiveKind();

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            if (!OperatingSystem.IsLinux())
                return false;

            return preferredKind switch
            {
                AudioBackendKind.PulseAudio => TryProbeLibrary(PulseSimpleLib),
                AudioBackendKind.Alsa => TryProbeLibrary(AlsaLib),
                _ => TryProbeLibrary(PulseSimpleLib) || TryProbeLibrary(AlsaLib),
            };
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<AudioDeviceInfo> EnumerateOutputDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var defaultDevice = GetDefaultOutputDevice();
        return defaultDevice is not null ? [defaultDevice] : [];
    }

    /// <inheritdoc />
    public AudioDeviceInfo? GetDefaultOutputDevice()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsAvailable)
            return null;

        var kind = ResolveActiveKind();
        string name = kind is AudioBackendKind.PulseAudio
            ? "Linux Default Output (PulseAudio / PipeWire)"
            : "Linux Default Output (ALSA)";
        return new("default", name, true, AudioFormat.Stereo48kFloat, kind);
    }

    /// <inheritdoc />
    public IAudioOutput OpenOutput(AudioStreamOptions options, AudioRenderCallback callback)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsAvailable)
            throw new PlatformNotSupportedException("当前环境未检测到可用的 Linux 音频库（libpulse-simple 或 libasound）。");

        var kind = ResolveActiveKind();
        var device = GetDefaultOutputDevice()
            ?? throw new InvalidOperationException("未找到可用的 Linux 音频输出设备。");

        return kind is AudioBackendKind.PulseAudio
            ? new PulseSimpleOutputStream(device, options, callback)
            : new AlsaOutputStream(device, options, callback);
    }

    /// <inheritdoc />
    public void Dispose() => _disposed = true;

    private AudioBackendKind ResolveActiveKind()
    {
        if (preferredKind is AudioBackendKind.PulseAudio or AudioBackendKind.Alsa)
            return preferredKind;

        return TryProbeLibrary(PulseSimpleLib)
            ? AudioBackendKind.PulseAudio
            : AudioBackendKind.Alsa;
    }

    private static bool TryProbeLibrary(string libraryName)
    {
        if (!NativeLibrary.TryLoad(libraryName, out nint handle))
            return false;

        NativeLibrary.Free(handle);
        return true;
    }
}

internal sealed unsafe partial class PulseSimpleOutputStream : IAudioOutput
{
    private const string PulseSimpleLib = "libpulse-simple.so.0";
    private const int PaStreamPlayback = 1;
    private const int PaSampleFloat32Le = 5;

    private readonly AudioRenderCallback _callback;
    private readonly int _framesPerChunk;
    private Thread? _pumpThread;
    private bool _running;
    private bool _disposed;

    public PulseSimpleOutputStream(
        AudioDeviceInfo device,
        AudioStreamOptions options,
        AudioRenderCallback callback)
    {
        Device = device;
        _callback = callback;

        int sampleRate = Math.Max(8_000, options.Format.SampleRate);
        int channels = Math.Clamp(options.Format.Channels, 1, 32);
        Format = new(sampleRate, channels, AudioSampleFormat.IeeeFloat32, options.Format.EffectiveChannelMask);

        int durationMs = Math.Clamp(options.BufferDurationMs, 10, 200);
        _framesPerChunk = Math.Max(128, sampleRate * durationMs / 1000);
    }

    /// <inheritdoc />
    public AudioFormat Format { get; }

    /// <inheritdoc />
    public AudioDeviceInfo Device { get; }

    /// <inheritdoc />
    public bool IsRunning => Volatile.Read(ref _running);

    /// <inheritdoc />
    public void Play()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Interlocked.Exchange(ref _running, true))
            return;

        Exception? initError = null;
        using ManualResetEventSlim readySignal = new(false);

        _pumpThread = new(() => PumpLoop(readySignal, out initError))
        {
            Name = "Shimakaze.Audio.PulseAudio",
            IsBackground = true,
            Priority = ThreadPriority.Highest,
        };
        _pumpThread.Start();

        readySignal.Wait();
        if (initError is not null)
        {
            Pause();
            throw new InvalidOperationException("启动 PulseAudio 音频流失败。", initError);
        }
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (!Interlocked.Exchange(ref _running, false) && _pumpThread is null)
            return;

        if (_pumpThread is { IsAlive: true })
            _pumpThread.Join();

        _pumpThread = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Pause();
    }

    private void PumpLoop(ManualResetEventSlim readySignal, out Exception? initError)
    {
        initError = null;
        nint paHandle = 0;
        bool started = false;

        try
        {
            PaSampleSpec spec = new()
            {
                Format = PaSampleFloat32Le,
                Rate = (uint)Format.SampleRate,
                Channels = (byte)Format.Channels,
            };

            byte[] appName = Encoding.UTF8.GetBytes("Shimakaze.Foundation\0");
            byte[] streamName = Encoding.UTF8.GetBytes("AudioOutput\0");
            int error = 0;

            fixed (byte* appPtr = appName)
            fixed (byte* streamPtr = streamName)
            {
                paHandle = pa_simple_new(
                    null,
                    appPtr,
                    PaStreamPlayback,
                    null,
                    streamPtr,
                    &spec,
                    null,
                    null,
                    &error);
            }

            if (paHandle is 0)
                throw new InvalidOperationException($"pa_simple_new 失败，错误码={error}。");

            started = true;
            readySignal.Set();

            float[] buffer = new float[_framesPerChunk * Format.Channels];
            nuint byteLength = (nuint)(buffer.Length * sizeof(float));

            while (Volatile.Read(ref _running))
            {
                _callback(buffer, Format);
                fixed (float* bufPtr = buffer)
                {
                    if (pa_simple_write(paHandle, bufPtr, byteLength, &error) < 0)
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            if (!started)
            {
                initError = ex;
                readySignal.Set();
            }
        }
        finally
        {
            if (paHandle is not 0)
                pa_simple_free(paHandle);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaSampleSpec
    {
        public int Format;
        public uint Rate;
        public byte Channels;
    }

    [LibraryImport(PulseSimpleLib)]
    private static partial nint pa_simple_new(
        byte* server,
        byte* name,
        int dir,
        byte* dev,
        byte* streamName,
        PaSampleSpec* ss,
        void* map,
        void* attr,
        int* error);

    [LibraryImport(PulseSimpleLib)]
    private static partial int pa_simple_write(
        nint s,
        void* data,
        nuint bytes,
        int* error);

    [LibraryImport(PulseSimpleLib)]
    private static partial void pa_simple_free(nint s);
}

internal sealed unsafe partial class AlsaOutputStream : IAudioOutput
{
    private const string AlsaLib = "libasound.so.2";
    private const int SndPcmStreamPlayback = 0;
    private const int SndPcmFormatFloatLe = 14;
    private const int SndPcmAccessRwInterleaved = 3;
    private const int ErrnoPipe = 32;

    private readonly AudioRenderCallback _callback;
    private readonly int _framesPerChunk;
    private readonly int _latencyUs;
    private Thread? _pumpThread;
    private bool _running;
    private bool _disposed;

    public AlsaOutputStream(
        AudioDeviceInfo device,
        AudioStreamOptions options,
        AudioRenderCallback callback)
    {
        Device = device;
        _callback = callback;

        int sampleRate = Math.Max(8_000, options.Format.SampleRate);
        int channels = Math.Clamp(options.Format.Channels, 1, 32);
        Format = new(sampleRate, channels, AudioSampleFormat.IeeeFloat32, options.Format.EffectiveChannelMask);

        int durationMs = Math.Clamp(options.BufferDurationMs, 10, 200);
        _latencyUs = durationMs * 1000;
        _framesPerChunk = Math.Max(128, sampleRate * durationMs / 1000);
    }

    /// <inheritdoc />
    public AudioFormat Format { get; }

    /// <inheritdoc />
    public AudioDeviceInfo Device { get; }

    /// <inheritdoc />
    public bool IsRunning => Volatile.Read(ref _running);

    /// <inheritdoc />
    public void Play()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Interlocked.Exchange(ref _running, true))
            return;

        Exception? initError = null;
        using ManualResetEventSlim readySignal = new(false);

        _pumpThread = new(() => PumpLoop(readySignal, out initError))
        {
            Name = "Shimakaze.Audio.ALSA",
            IsBackground = true,
            Priority = ThreadPriority.Highest,
        };
        _pumpThread.Start();

        readySignal.Wait();
        if (initError is not null)
        {
            Pause();
            throw new InvalidOperationException("启动 ALSA 音频流失败。", initError);
        }
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (!Interlocked.Exchange(ref _running, false) && _pumpThread is null)
            return;

        if (_pumpThread is { IsAlive: true })
            _pumpThread.Join();

        _pumpThread = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Pause();
    }

    private void PumpLoop(ManualResetEventSlim readySignal, out Exception? initError)
    {
        initError = null;
        nint pcmHandle = 0;
        bool started = false;

        try
        {
            byte[] deviceName = Encoding.UTF8.GetBytes("default\0");
            int err;
            fixed (byte* devPtr = deviceName)
                err = snd_pcm_open(&pcmHandle, devPtr, SndPcmStreamPlayback, 0);

            if (err < 0 || pcmHandle is 0)
                throw new InvalidOperationException($"snd_pcm_open 失败，错误码={err}。");

            err = snd_pcm_set_params(
                pcmHandle,
                SndPcmFormatFloatLe,
                SndPcmAccessRwInterleaved,
                (uint)Format.Channels,
                (uint)Format.SampleRate,
                1,
                (uint)_latencyUs);
            if (err < 0)
                throw new InvalidOperationException($"snd_pcm_set_params 失败，错误码={err}。");

            started = true;
            readySignal.Set();

            float[] buffer = new float[_framesPerChunk * Format.Channels];
            while (Volatile.Read(ref _running))
            {
                _callback(buffer, Format);
                fixed (float* bufPtr = buffer)
                {
                    nint written = snd_pcm_writei(pcmHandle, bufPtr, (nuint)_framesPerChunk);
                    if (written == -ErrnoPipe)
                        _ = snd_pcm_prepare(pcmHandle);
                }
            }
        }
        catch (Exception ex)
        {
            if (!started)
            {
                initError = ex;
                readySignal.Set();
            }
        }
        finally
        {
            if (pcmHandle is not 0)
            {
                _ = snd_pcm_drop(pcmHandle);
                _ = snd_pcm_close(pcmHandle);
            }
        }
    }

    [LibraryImport(AlsaLib)]
    private static partial int snd_pcm_open(nint* pcm, byte* name, int stream, int mode);

    [LibraryImport(AlsaLib)]
    private static partial int snd_pcm_set_params(
        nint pcm,
        int format,
        int access,
        uint channels,
        uint rate,
        int softResample,
        uint latency);

    [LibraryImport(AlsaLib)]
    private static partial nint snd_pcm_writei(nint pcm, void* buffer, nuint size);

    [LibraryImport(AlsaLib)]
    private static partial int snd_pcm_prepare(nint pcm);

    [LibraryImport(AlsaLib)]
    private static partial int snd_pcm_drop(nint pcm);

    [LibraryImport(AlsaLib)]
    private static partial int snd_pcm_close(nint pcm);
}