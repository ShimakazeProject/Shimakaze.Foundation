using System;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 基于线性插值的零分配实时重采样音频源包装器，自动将输入采样率转换至目标采样率，并支持实时调节播放倍速（<see cref="PlaybackRate"/>）。
/// </summary>
public sealed class ResamplingAudioSource : IAudioSource
{
    private readonly IAudioSource _source;
    private readonly int _channels;
    private readonly float[] _prevFrame;
    private readonly float[] _currFrame;
    private float[] _inputBuffer = [];
    private int _inputFramesAvailable;
    private int _inputFrameOffset;
    private double _position;
    private bool _initialized;
    private bool _sourceEnded;

    /// <summary>
    /// 初始化将 <paramref name="source"/> 重采样至 <paramref name="targetSampleRate"/> 的包装源。
    /// </summary>
    public ResamplingAudioSource(IAudioSource source, int targetSampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetSampleRate);
        _source = source;
        _channels = Math.Max(1, source.Format.Channels);
        _prevFrame = new float[_channels];
        _currFrame = new float[_channels];
        Format = source.Format with { SampleRate = targetSampleRate };
    }

    /// <inheritdoc />
    public AudioFormat Format { get; }

    /// <summary>
    /// 获取或设置额外播放倍速（1.0 为原速，2.0 为 2 倍速升八度，0.5 为半速降八度）。
    /// </summary>
    public float PlaybackRate
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 0.1f, 8.0f));
    } = 1.0f;

    /// <inheritdoc />
    public int Read(Span<float> buffer)
    {
        int outFrames = buffer.Length / _channels;
        if (outFrames <= 0)
            return 0;

        if (!_initialized)
        {
            if (!TryReadNextFrame(_prevFrame))
                return 0;

            if (!TryReadNextFrame(_currFrame))
                Array.Copy(_prevFrame, _currFrame, _channels);

            _initialized = true;
        }

        double step = (double)_source.Format.SampleRate / Format.SampleRate * PlaybackRate;
        int writtenFrames = 0;

        for (int frame = 0; frame < outFrames; frame++)
        {
            while (_position >= 1.0)
            {
                Array.Copy(_currFrame, _prevFrame, _channels);
                _position -= 1.0;

                if (!TryReadNextFrame(_currFrame))
                {
                    if (_sourceEnded)
                        return writtenFrames * _channels;
                }
            }

            float t = (float)_position;
            float invT = 1.0f - t;
            int outBase = frame * _channels;
            for (int ch = 0; ch < _channels; ch++)
                buffer[outBase + ch] = (_prevFrame[ch] * invT) + (_currFrame[ch] * t);

            _position += step;
            writtenFrames++;
        }

        return writtenFrames * _channels;
    }

    private bool TryReadNextFrame(float[] destination)
    {
        if (_inputFrameOffset >= _inputFramesAvailable)
        {
            if (_sourceEnded)
                return false;

            const int chunkFrames = 256;
            int requiredSamples = chunkFrames * _channels;
            if (_inputBuffer.Length < requiredSamples)
                _inputBuffer = new float[requiredSamples];

            int readSamples = _source.Read(_inputBuffer.AsSpan(0, requiredSamples));
            _inputFramesAvailable = readSamples / _channels;
            _inputFrameOffset = 0;

            if (_inputFramesAvailable <= 0)
            {
                _sourceEnded = true;
                return false;
            }
        }

        int srcBase = _inputFrameOffset * _channels;
        Array.Copy(_inputBuffer, srcBase, destination, 0, _channels);
        _inputFrameOffset++;
        return true;
    }
}