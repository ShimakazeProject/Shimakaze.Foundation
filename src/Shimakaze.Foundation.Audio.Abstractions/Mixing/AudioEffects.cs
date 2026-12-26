using System;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 表示可挂载到单条音轨或混音器主输出上的实时 DSP 音频效果器契约。
/// </summary>
public interface IAudioEffect
{
    /// <summary>
    /// 获取或设置一个值，指示该效果器当前是否启用。
    /// </summary>
    bool IsEnabled { get; set; }

    /// <summary>
    /// 原地处理交错 <c>Float32</c> 采样缓冲区。
    /// </summary>
    void Process(Span<float> interleavedBuffer, AudioFormat format);
}

/// <summary>
/// 指定二阶双二阶滤波器的滤波模式。
/// </summary>
public enum BiquadFilterMode : byte
{
    /// <summary>
    /// 低通滤波器（保留低频、衰减高频，常用于闷声/水下/隔墙效果）。
    /// </summary>
    LowPass,

    /// <summary>
    /// 高通滤波器（保留高频、衰减低频）。
    /// </summary>
    HighPass,

    /// <summary>
    /// 带通滤波器（仅保留截止频率附近频段，常用于对讲机/电话音效果）。
    /// </summary>
    BandPass,
}

/// <summary>
/// 基于二阶 IIR 双二阶结构的实时多声道滤波器效果器。
/// </summary>
public sealed class BiquadFilterEffect : IAudioEffect
{
    private int _mode = (int)BiquadFilterMode.LowPass;
    private float[] _z1 = [];
    private float[] _z2 = [];
    private int _cachedSampleRate;
    private float _cachedCutoff;
    private float _cachedQ;
    private BiquadFilterMode _cachedMode;
    private float _b0;
    private float _b1;
    private float _b2;
    private float _a1;
    private float _a2;

    /// <inheritdoc />
    public bool IsEnabled
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    } = true;

    /// <summary>
    /// 获取或设置滤波模式。
    /// </summary>
    public BiquadFilterMode Mode
    {
        get => (BiquadFilterMode)Volatile.Read(ref _mode);
        set => Volatile.Write(ref _mode, (int)value);
    }

    /// <summary>
    /// 获取或设置截止频率（Hz）。
    /// </summary>
    public float CutoffHz
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 20f, 20_000f));
    } = 1_200f;

    /// <summary>
    /// 获取或设置品质因数（共振 Q 值，默认 0.707 为平坦响应）。
    /// </summary>
    public float Q
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 0.1f, 20f));
    } = 0.707f;

    /// <inheritdoc />
    public void Process(Span<float> interleavedBuffer, AudioFormat format)
    {
        if (!IsEnabled || format.Channels <= 0)
            return;

        int channels = format.Channels;
        if (_z1.Length != channels)
        {
            _z1 = new float[channels];
            _z2 = new float[channels];
        }

        UpdateCoefficients(format.SampleRate);

        int frames = interleavedBuffer.Length / channels;
        for (int frame = 0; frame < frames; frame++)
        {
            int baseIdx = frame * channels;
            for (int ch = 0; ch < channels; ch++)
            {
                float x = interleavedBuffer[baseIdx + ch];
                float y = (_b0 * x) + _z1[ch];
                _z1[ch] = (_b1 * x) - (_a1 * y) + _z2[ch];
                _z2[ch] = (_b2 * x) - (_a2 * y);
                interleavedBuffer[baseIdx + ch] = y;
            }
        }
    }

    private void UpdateCoefficients(int sampleRate)
    {
        float cutoff = Math.Clamp(CutoffHz, 20f, sampleRate * 0.45f);
        float q = Q;
        var mode = Mode;

        if (_cachedSampleRate == sampleRate
            && _cachedCutoff.Equals(cutoff)
            && _cachedQ.Equals(q)
            && _cachedMode == mode)
        {
            return;
        }

        _cachedSampleRate = sampleRate;
        _cachedCutoff = cutoff;
        _cachedQ = q;
        _cachedMode = mode;

        double omega = 2.0 * Math.PI * cutoff / sampleRate;
        double sinW = Math.Sin(omega);
        double cosW = Math.Cos(omega);
        double alpha = sinW / (2.0 * q);

        double b0;
        double b1;
        double b2;
        double a0 = 1.0 + alpha;
        double a1 = -2.0 * cosW;
        double a2 = 1.0 - alpha;

        switch (mode)
        {
            case BiquadFilterMode.HighPass:
                b0 = (1.0 + cosW) * 0.5;
                b1 = -(1.0 + cosW);
                b2 = (1.0 + cosW) * 0.5;
                break;
            case BiquadFilterMode.BandPass:
                b0 = alpha;
                b1 = 0.0;
                b2 = -alpha;
                break;
            default:
                b0 = (1.0 - cosW) * 0.5;
                b1 = 1.0 - cosW;
                b2 = (1.0 - cosW) * 0.5;
                break;
        }

        _b0 = (float)(b0 / a0);
        _b1 = (float)(b1 / a0);
        _b2 = (float)(b2 / a0);
        _a1 = (float)(a1 / a0);
        _a2 = (float)(a2 / a0);
    }
}

/// <summary>
/// 轻量级多声道回声 / 延迟（Delay）效果器。
/// </summary>
public sealed class DelayEffect : IAudioEffect
{
    private float[] _delayLine = [];
    private int _writeFrame;
    private int _delayLineFrames;
    private int _delayLineChannels;

    /// <inheritdoc />
    public bool IsEnabled
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    } = true;

    /// <summary>
    /// 获取或设置回声延迟时长（毫秒，范围 10~2000）。
    /// </summary>
    public float DelayMs
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 10f, 2_000f));
    } = 240f;

    /// <summary>
    /// 获取或设置回声反馈衰减系数（0.0~0.92）。
    /// </summary>
    public float Feedback
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 0f, 0.92f));
    } = 0.38f;

    /// <summary>
    /// 获取或设置湿声混合比例（0.0 为纯干声，1.0 为纯回声）。
    /// </summary>
    public float WetMix
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, 0f, 1f));
    } = 0.35f;

    /// <inheritdoc />
    public void Process(Span<float> interleavedBuffer, AudioFormat format)
    {
        if (!IsEnabled || format.Channels <= 0)
            return;

        int channels = format.Channels;
        int maxFrames = Math.Max(1, format.SampleRate * 2);
        if (_delayLineFrames != maxFrames || _delayLineChannels != channels)
        {
            _delayLineFrames = maxFrames;
            _delayLineChannels = channels;
            _delayLine = new float[maxFrames * channels];
            _writeFrame = 0;
        }

        int delayFrames = Math.Clamp((int)(format.SampleRate * (DelayMs / 1000f)), 1, _delayLineFrames - 1);
        float feedback = Feedback;
        float wet = WetMix;
        float dry = 1.0f - wet;

        int frames = interleavedBuffer.Length / channels;
        for (int frame = 0; frame < frames; frame++)
        {
            int readFrame = _writeFrame - delayFrames;
            if (readFrame < 0)
                readFrame += _delayLineFrames;

            int inBase = frame * channels;
            int readBase = readFrame * channels;
            int writeBase = _writeFrame * channels;

            for (int ch = 0; ch < channels; ch++)
            {
                float input = interleavedBuffer[inBase + ch];
                float delayed = _delayLine[readBase + ch];
                _delayLine[writeBase + ch] = input + (delayed * feedback);
                interleavedBuffer[inBase + ch] = (input * dry) + (delayed * wet);
            }

            _writeFrame++;
            if (_writeFrame >= _delayLineFrames)
                _writeFrame = 0;
        }
    }
}