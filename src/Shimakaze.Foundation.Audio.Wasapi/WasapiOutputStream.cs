using System;
using System.Runtime.Versioning;
using System.Threading;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;

namespace Shimakaze.Foundation.Audio.Wasapi;

/// <summary>
/// 表示基于 Windows WASAPI 事件驱动高优先级线程的音频输出流。
/// </summary>
[SupportedOSPlatform("windows6.0.6000")]
internal sealed unsafe class WasapiOutputStream : IAudioOutput
{
    private const uint AudclntEBufferSizeNotAligned = 0x88890019;

    private readonly AudioRenderCallback _callback;
    private readonly int _bufferDurationMs;
    private readonly AudioShareMode _shareMode;
    private readonly string? _requestedDeviceId;

    private Thread? _pumpThread;
    private HANDLE _stopEvent;
    private bool _running;
    private bool _disposed;

    public WasapiOutputStream(AudioStreamOptions options, AudioRenderCallback callback)
    {
        _callback = callback;
        _bufferDurationMs = Math.Clamp(options.BufferDurationMs, 10, 200);
        _shareMode = options.ShareMode;
        _requestedDeviceId = options.DeviceId;

        var requestedFormat = options.Format;
        Format = new(
            Math.Max(8_000, requestedFormat.SampleRate),
            Math.Max(1, requestedFormat.Channels),
            AudioSampleFormat.IeeeFloat32,
            requestedFormat.EffectiveChannelMask);

        Device = ResolveDeviceInfo(_requestedDeviceId)
            ?? throw new InvalidOperationException("未找到可用的 Windows 音频输出设备。");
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

        _stopEvent = PInvoke.CreateEvent(null, (BOOL)true, (BOOL)false, default(PCWSTR));
        if (_stopEvent.IsNull)
        {
            Volatile.Write(ref _running, false);
            throw new InvalidOperationException("无法创建 WASAPI 停止同步事件句柄。");
        }

        Exception? initError = null;
        using ManualResetEventSlim readySignal = new(false);

        _pumpThread = new(() => PumpLoop(readySignal, out initError))
        {
            Name = "Shimakaze.Audio.WASAPI",
            IsBackground = true,
            Priority = ThreadPriority.Highest,
        };
        _pumpThread.Start();

        readySignal.Wait();
        if (initError is not null)
        {
            Pause();
            throw new InvalidOperationException("启动 WASAPI 音频流失败。", initError);
        }
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (!Interlocked.Exchange(ref _running, false) && _pumpThread is null)
            return;

        if (!_stopEvent.IsNull)
            _ = PInvoke.SetEvent(_stopEvent);

        if (_pumpThread is { IsAlive: true })
            _pumpThread.Join();

        _pumpThread = null;

        if (!_stopEvent.IsNull)
        {
            _ = PInvoke.CloseHandle(_stopEvent);
            _stopEvent = default;
        }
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
        IMMDeviceEnumerator* enumerator = null;
        IMMDevice* device = null;
        IAudioClient* audioClient = null;
        IAudioRenderClient* renderClient = null;
        HANDLE bufferReadyEvent = default;
        bool started = false;

        try
        {
            using WasapiAudioBackend.ComScope comScope = new();

            enumerator = WasapiAudioBackend.CreateDeviceEnumerator();
            if (enumerator is null)
                throw new InvalidOperationException("无法创建 MMDeviceEnumerator COM 实例。");

            if (string.IsNullOrEmpty(_requestedDeviceId))
            {
                enumerator->GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, &device).ThrowOnFailure();
            }
            else
            {
                fixed (char* idPtr = _requestedDeviceId)
                    enumerator->GetDevice(new(idPtr), &device).ThrowOnFailure();
            }

            var clientIid = IAudioClient.IID_Guid;
            void* clientPtr = null;
            device->Activate(&clientIid, CLSCTX.CLSCTX_ALL, null, &clientPtr).ThrowOnFailure();
            audioClient = (IAudioClient*)clientPtr;

            var waveFormat = WasapiAudioBackend.BuildFloatWaveFormat(Format);
            if (_shareMode is AudioShareMode.Exclusive)
            {
                long defaultPeriod = 0;
                long minPeriod = 0;
                audioClient->GetDevicePeriod(&defaultPeriod, &minPeriod).ThrowOnFailure();
                long requestedPeriod = Math.Max(minPeriod, _bufferDurationMs * 10_000L);

                var initHr = audioClient->Initialize(
                    AUDCLNT_SHAREMODE.AUDCLNT_SHAREMODE_EXCLUSIVE,
                    PInvoke.AUDCLNT_STREAMFLAGS_EVENTCALLBACK,
                    requestedPeriod,
                    requestedPeriod,
                    &waveFormat.Format,
                    null);

                if (unchecked((uint)initHr.Value) == AudclntEBufferSizeNotAligned)
                {
                    uint alignedFrames = 0;
                    audioClient->GetBufferSize(&alignedFrames).ThrowOnFailure();
                    long alignedDuration = (long)Math.Round(10_000_000.0 * alignedFrames / Format.SampleRate);

                    audioClient->Release();
                    audioClient = null;
                    device->Activate(&clientIid, CLSCTX.CLSCTX_ALL, null, &clientPtr).ThrowOnFailure();
                    audioClient = (IAudioClient*)clientPtr;

                    audioClient->Initialize(
                        AUDCLNT_SHAREMODE.AUDCLNT_SHAREMODE_EXCLUSIVE,
                        PInvoke.AUDCLNT_STREAMFLAGS_EVENTCALLBACK,
                        alignedDuration,
                        alignedDuration,
                        &waveFormat.Format,
                        null).ThrowOnFailure();
                }
                else
                {
                    initHr.ThrowOnFailure();
                }
            }
            else
            {
                long bufferDuration100Ns = _bufferDurationMs * 10_000L;
                uint streamFlags =
                    PInvoke.AUDCLNT_STREAMFLAGS_EVENTCALLBACK
                    | PInvoke.AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM
                    | PInvoke.AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;

                audioClient->Initialize(
                    AUDCLNT_SHAREMODE.AUDCLNT_SHAREMODE_SHARED,
                    streamFlags,
                    bufferDuration100Ns,
                    0,
                    &waveFormat.Format,
                    null).ThrowOnFailure();
            }

            bufferReadyEvent = PInvoke.CreateEvent(null, (BOOL)false, (BOOL)false, default(PCWSTR));
            if (bufferReadyEvent.IsNull)
                throw new InvalidOperationException("无法创建 WASAPI 缓冲就绪事件句柄。");

            audioClient->SetEventHandle(bufferReadyEvent).ThrowOnFailure();

            uint bufferFrameCount = 0;
            audioClient->GetBufferSize(&bufferFrameCount).ThrowOnFailure();

            var renderIid = IAudioRenderClient.IID_Guid;
            void* renderPtr = null;
            audioClient->GetService(&renderIid, &renderPtr).ThrowOnFailure();
            renderClient = (IAudioRenderClient*)renderPtr;

            // 先预填一帧静音/初始缓冲，避免启动瞬间出现爆音
            FillAvailableBuffer(audioClient, renderClient, bufferFrameCount);

            audioClient->Start().ThrowOnFailure();
            started = true;
            readySignal.Set();

            var waitHandles = stackalloc HANDLE[2];
            waitHandles[0] = _stopEvent;
            waitHandles[1] = bufferReadyEvent;

            while (Volatile.Read(ref _running))
            {
                var waitResult = PInvoke.WaitForMultipleObjects(2, waitHandles, false, 200);
                if (waitResult == WAIT_EVENT.WAIT_OBJECT_0)
                    break;

                if (!Volatile.Read(ref _running))
                    break;

                FillAvailableBuffer(audioClient, renderClient, bufferFrameCount);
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
            if (started && audioClient is not null)
                _ = audioClient->Stop();

            if (renderClient is not null)
                renderClient->Release();

            if (audioClient is not null)
                audioClient->Release();

            if (device is not null)
                device->Release();

            if (enumerator is not null)
                enumerator->Release();

            if (!bufferReadyEvent.IsNull)
                _ = PInvoke.CloseHandle(bufferReadyEvent);
        }
    }

    private void FillAvailableBuffer(
        IAudioClient* audioClient,
        IAudioRenderClient* renderClient,
        uint bufferFrameCount)
    {
        uint paddingFrames = 0;
        if (audioClient->GetCurrentPadding(&paddingFrames).Failed)
            return;

        if (paddingFrames >= bufferFrameCount)
            return;

        uint framesToWrite = bufferFrameCount - paddingFrames;
        byte* dataPtr = null;
        if (renderClient->GetBuffer(framesToWrite, &dataPtr).Failed || dataPtr is null)
            return;

        try
        {
            int sampleCount = checked((int)framesToWrite * Format.Channels);
            Span<float> samples = new(dataPtr, sampleCount);
            _callback(samples, Format);
        }
        finally
        {
            _ = renderClient->ReleaseBuffer(framesToWrite, 0);
        }
    }

    private static AudioDeviceInfo? ResolveDeviceInfo(string? deviceId)
    {
        using WasapiAudioBackend.ComScope comScope = new();
        var enumerator = WasapiAudioBackend.CreateDeviceEnumerator();
        if (enumerator is null)
            return null;

        try
        {
            IMMDevice* device = null;
            if (string.IsNullOrEmpty(deviceId))
            {
                if (enumerator->GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, &device).Failed)
                    return null;
            }
            else
            {
                fixed (char* idPtr = deviceId)
                {
                    if (enumerator->GetDevice(new(idPtr), &device).Failed)
                        return null;
                }
            }

            if (device is null)
                return null;

            try
            {
                string? resolvedId = WasapiAudioBackend.ReadDeviceId(device);
                return WasapiAudioBackend.ReadDeviceInfo(device, string.IsNullOrEmpty(deviceId) ? resolvedId : null);
            }
            finally
            {
                device->Release();
            }
        }
        finally
        {
            enumerator->Release();
        }
    }
}