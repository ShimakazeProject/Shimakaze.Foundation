using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace Shimakaze.Foundation.Audio.CoreAudio;

/// <summary>
/// 基于 macOS CoreAudio（AudioToolbox AudioQueue）的跨平台音频输出后端（零运行时封送、NativeAOT 兼容）。
/// </summary>
public sealed class CoreAudioBackend : IAudioBackend
{
    private const string AudioToolboxLib = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
    private bool _disposed;

    /// <inheritdoc />
    public event EventHandler<AudioDeviceChangedEventArgs>? DeviceChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public AudioBackendKind BackendKind => AudioBackendKind.CoreAudio;

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            if (!OperatingSystem.IsMacOS())
                return false;

            if (!NativeLibrary.TryLoad(AudioToolboxLib, out nint handle))
                return false;

            NativeLibrary.Free(handle);
            return true;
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

        return new(
            "coreaudio-default",
            "macOS Default Output (CoreAudio)",
            true,
            AudioFormat.Stereo48kFloat,
            AudioBackendKind.CoreAudio);
    }

    /// <inheritdoc />
    public IAudioOutput OpenOutput(AudioStreamOptions options, AudioRenderCallback callback)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsAvailable)
            throw new PlatformNotSupportedException("CoreAudio 音频后端仅支持 macOS 平台。");

        var device = GetDefaultOutputDevice()
            ?? throw new InvalidOperationException("未找到可用的 macOS 音频输出设备。");
        return new CoreAudioOutputStream(device, options, callback);
    }

    /// <inheritdoc />
    public void Dispose() => _disposed = true;
}

internal sealed unsafe partial class CoreAudioOutputStream : IAudioOutput
{
    private const string AudioToolboxLib = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
    private const uint AudioFormatLinearPcm = 0x6C70636D; // 'lpcm'
    private const uint AudioFormatFlagIsFloat = 1u << 0;
    private const uint AudioFormatFlagIsPacked = 1u << 3;
    private const int BufferCount = 3;

    private readonly AudioRenderCallback _callback;
    private readonly int _framesPerBuffer;

    private nint _queue;
    private AudioQueueBuffer*[] _buffers = [];
    private GCHandle _selfHandle;
    private bool _running;
    private bool _disposed;

    public CoreAudioOutputStream(
        AudioDeviceInfo device,
        AudioStreamOptions options,
        AudioRenderCallback callback)
    {
        Device = device;
        _callback = callback;

        int sampleRate = Math.Max(8_000, options.Format.SampleRate);
        int channels = Math.Max(1, options.Format.Channels);
        Format = new(sampleRate, channels, AudioSampleFormat.IeeeFloat32, options.Format.EffectiveChannelMask);

        int durationMs = Math.Clamp(options.BufferDurationMs, 10, 200);
        _framesPerBuffer = Math.Max(128, sampleRate * durationMs / 1000);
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

        AudioStreamBasicDescription desc = new()
        {
            SampleRate = Format.SampleRate,
            FormatId = AudioFormatLinearPcm,
            FormatFlags = AudioFormatFlagIsFloat | AudioFormatFlagIsPacked,
            BytesPerPacket = (uint)(Format.Channels * sizeof(float)),
            FramesPerPacket = 1,
            BytesPerFrame = (uint)(Format.Channels * sizeof(float)),
            ChannelsPerFrame = (uint)Format.Channels,
            BitsPerChannel = 32,
            Reserved = 0,
        };

        _selfHandle = GCHandle.Alloc(this);
        nint queue = 0;
        delegate* unmanaged[Cdecl]<void*, nint, AudioQueueBuffer*, void> callbackPtr = &OnAudioQueueOutput;

        int status = AudioQueueNewOutput(
            &desc,
            callbackPtr,
            (void*)GCHandle.ToIntPtr(_selfHandle),
            0,
            0,
            0,
            &queue);
        if (status is not 0 || queue is 0)
        {
            CleanupNativeResources();
            Volatile.Write(ref _running, false);
            throw new InvalidOperationException($"AudioQueueNewOutput 失败，OSStatus={status}。");
        }

        _queue = queue;
        uint bufferByteSize = (uint)(_framesPerBuffer * Format.Channels * sizeof(float));
        _buffers = new AudioQueueBuffer*[BufferCount];

        for (int i = 0; i < BufferCount; i++)
        {
            AudioQueueBuffer* buf = null;
            status = AudioQueueAllocateBuffer(_queue, bufferByteSize, &buf);
            if (status is not 0 || buf is null)
            {
                CleanupNativeResources();
                Volatile.Write(ref _running, false);
                throw new InvalidOperationException($"AudioQueueAllocateBuffer 失败，OSStatus={status}。");
            }

            _buffers[i] = buf;
            FillAndEnqueueBuffer(buf);
        }

        status = AudioQueueStart(_queue, null);
        if (status is not 0)
        {
            CleanupNativeResources();
            Volatile.Write(ref _running, false);
            throw new InvalidOperationException($"AudioQueueStart 失败，OSStatus={status}。");
        }
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (!Interlocked.Exchange(ref _running, false) && _queue is 0)
            return;

        CleanupNativeResources();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Pause();
    }

    private void FillAndEnqueueBuffer(AudioQueueBuffer* buffer)
    {
        if (!Volatile.Read(ref _running) || _queue is 0 || buffer is null)
            return;

        int sampleCount = (int)(buffer->AudioDataBytesCapacity / sizeof(float));
        Span<float> samples = new(buffer->AudioData, sampleCount);
        _callback(samples, Format);
        buffer->AudioDataByteSize = (uint)(sampleCount * sizeof(float));

        _ = AudioQueueEnqueueBuffer(_queue, buffer, 0, null);
    }

    private void CleanupNativeResources()
    {
        if (_queue is not 0)
        {
            _ = AudioQueueStop(_queue, 1);
            _ = AudioQueueDispose(_queue, 1);
            _queue = 0;
        }

        _buffers = [];

        if (_selfHandle.IsAllocated)
        {
            _selfHandle.Free();
            _selfHandle = default;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnAudioQueueOutput(void* userData, nint queue, AudioQueueBuffer* buffer)
    {
        if (userData is null)
            return;

        var handle = GCHandle.FromIntPtr((nint)userData);
        if (handle.Target is CoreAudioOutputStream stream)
            stream.FillAndEnqueueBuffer(buffer);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioStreamBasicDescription
    {
        public double SampleRate;
        public uint FormatId;
        public uint FormatFlags;
        public uint BytesPerPacket;
        public uint FramesPerPacket;
        public uint BytesPerFrame;
        public uint ChannelsPerFrame;
        public uint BitsPerChannel;
        public uint Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioQueueBuffer
    {
        public uint AudioDataBytesCapacity;
        public void* AudioData;
        public uint AudioDataByteSize;
        public void* UserData;
        public uint PacketDescriptionCapacity;
        public void* PacketDescriptions;
        public uint PacketDescriptionCount;
    }

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueNewOutput(
        AudioStreamBasicDescription* inFormat,
        delegate* unmanaged[Cdecl]<void*, nint, AudioQueueBuffer*, void> inCallbackProc,
        void* inUserData,
        nint inCallbackRunLoop,
        nint inCallbackRunLoopMode,
        uint inFlags,
        nint* outAQ);

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueAllocateBuffer(
        nint inAQ,
        uint inBufferByteSize,
        AudioQueueBuffer** outBuffer);

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueEnqueueBuffer(
        nint inAQ,
        AudioQueueBuffer* inBuffer,
        uint inNumPacketDescs,
        void* inPacketDescs);

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueStart(nint inAQ, void* inStartTime);

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueStop(nint inAQ, byte inImmediate);

    [LibraryImport(AudioToolboxLib)]
    private static partial int AudioQueueDispose(nint inAQ, byte inImmediate);
}