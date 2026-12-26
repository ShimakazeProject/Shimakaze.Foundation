using System;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 基于无锁单生产者单消费者（SPSC）环形缓冲区的推拉桥接音频源，允许任意业务线程安全推入 PCM 采样并由实时音频线程无锁拉取。
/// </summary>
public sealed class AudioRingBufferSource : IAudioSource
{
    private readonly float[] _buffer;
    private readonly int _capacity;
    private long _writeIndex;
    private long _readIndex;
    private bool _completed;

    /// <summary>
    /// 初始化指定格式与缓冲容量的环形缓冲音频源。
    /// </summary>
    /// <param name="format">PCM 数据格式。</param>
    /// <param name="capacityFrames">环形缓冲区可容纳的最大帧数。</param>
    public AudioRingBufferSource(AudioFormat format, int capacityFrames = 16_384)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(format.Channels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacityFrames);

        Format = format;
        _capacity = capacityFrames * format.Channels;
        _buffer = new float[_capacity];
    }

    /// <inheritdoc />
    public AudioFormat Format { get; }

    /// <summary>
    /// 获取当前缓冲区中已写入但尚未播放的采样点数。
    /// </summary>
    public int AvailableSamples
    {
        get
        {
            long write = Volatile.Read(ref _writeIndex);
            long read = Volatile.Read(ref _readIndex);
            return (int)Math.Clamp(write - read, 0, _capacity);
        }
    }

    /// <summary>
    /// 获取当前缓冲区剩余可写入的采样点数。
    /// </summary>
    public int FreeSamples => _capacity - AvailableSamples;

    /// <summary>
    /// 从生产者线程向环形缓冲区推入交错 <c>Float32</c> 采样数据。
    /// </summary>
    /// <returns>实际写入的采样点数（若缓冲区已满可能小于输入长度）。</returns>
    public int Write(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty || Volatile.Read(ref _completed))
            return 0;

        long write = Volatile.Read(ref _writeIndex);
        long read = Volatile.Read(ref _readIndex);
        int free = _capacity - (int)(write - read);
        int toWrite = Math.Min(samples.Length, free);
        if (toWrite <= 0)
            return 0;

        int start = (int)(write % _capacity);
        int firstPart = Math.Min(toWrite, _capacity - start);
        samples[..firstPart].CopyTo(_buffer.AsSpan(start, firstPart));

        int secondPart = toWrite - firstPart;
        if (secondPart > 0)
            samples.Slice(firstPart, secondPart).CopyTo(_buffer.AsSpan(0, secondPart));

        Volatile.Write(ref _writeIndex, write + toWrite);
        return toWrite;
    }

    /// <summary>
    /// 清空当前尚未播放的缓冲数据。
    /// </summary>
    public void Clear() => Volatile.Write(ref _readIndex, Volatile.Read(ref _writeIndex));

    /// <summary>
    /// 标记不会再写入新数据，缓冲读空后将向混音器返回 <c>0</c> 以自动结束音轨。
    /// </summary>
    public void Complete() => Volatile.Write(ref _completed, true);

    /// <inheritdoc />
    public int Read(Span<float> buffer)
    {
        long write = Volatile.Read(ref _writeIndex);
        long read = Volatile.Read(ref _readIndex);
        int available = (int)(write - read);

        if (available <= 0)
        {
            if (Volatile.Read(ref _completed))
                return 0;

            buffer.Clear();
            return buffer.Length;
        }

        int toRead = Math.Min(buffer.Length, available);
        int start = (int)(read % _capacity);
        int firstPart = Math.Min(toRead, _capacity - start);
        _buffer.AsSpan(start, firstPart).CopyTo(buffer[..firstPart]);

        int secondPart = toRead - firstPart;
        if (secondPart > 0)
            _buffer.AsSpan(0, secondPart).CopyTo(buffer.Slice(firstPart, secondPart));

        Volatile.Write(ref _readIndex, read + toRead);

        if (toRead < buffer.Length)
        {
            if (Volatile.Read(ref _completed))
                return toRead;

            buffer[toRead..].Clear();
            return buffer.Length;
        }

        return toRead;
    }
}