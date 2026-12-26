using System;
using System.Collections.Generic;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 轻量级实时多轨音频混音器，支持自动采样率重采样、声道路由矩阵、立体声声像（Pan）、DSP 效果链、逐声道主增益/静音与实时峰值电平表。
/// </summary>
/// <remarks>
/// 可直接将 <see cref="Render"/> 方法作为 <see cref="AudioRenderCallback"/> 传递给 <see cref="IAudioBackend.OpenOutput"/>。
/// </remarks>
public sealed class AudioMixer
{
    private readonly Lock _tracksLock = new();
    private readonly Lock _effectsLock = new();
    private readonly List<AudioMixerTrack> _tracks = [];
    private readonly List<IAudioEffect> _masterEffects = [];
    private readonly float[] _masterChannelGains;
    private readonly float[] _masterChannelPeaks;
    private float[] _scratchBuffer = [];

    /// <summary>
    /// 初始化面向指定输出格式的实时混音器。
    /// </summary>
    public AudioMixer(AudioFormat outputFormat)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputFormat.Channels);
        OutputFormat = outputFormat;
        _masterChannelGains = new float[outputFormat.Channels];
        _masterChannelPeaks = new float[outputFormat.Channels];
        Array.Fill(_masterChannelGains, 1.0f);
    }

    /// <summary>
    /// 获取混音器的目标输出格式。
    /// </summary>
    public AudioFormat OutputFormat { get; }

    /// <summary>
    /// 获取或设置主输出音量（0.0 为静音，1.0 为原始电平）。
    /// </summary>
    public float MasterVolume
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Max(0f, value));
    } = 1.0f;

    /// <summary>
    /// 获取当前活跃音轨数量。
    /// </summary>
    public int ActiveTrackCount
    {
        get
        {
            using (_tracksLock.EnterScope())
                return _tracks.Count;
        }
    }

    /// <summary>
    /// 设置单个输出声道的主增益系数（设为 <c>0</c> 即可独立静音该声道，例如仅静音左声道或低音炮）。
    /// </summary>
    public void SetMasterChannelGain(int outputChannel, float gain)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(outputChannel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(outputChannel, _masterChannelGains.Length);
        Volatile.Write(ref _masterChannelGains[outputChannel], Math.Max(0f, gain));
    }

    /// <summary>
    /// 获取指定输出声道当前的主增益系数。
    /// </summary>
    public float GetMasterChannelGain(int outputChannel)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(outputChannel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(outputChannel, _masterChannelGains.Length);
        return Volatile.Read(ref _masterChannelGains[outputChannel]);
    }

    /// <summary>
    /// 获取指定输出声道的实时平滑峰值电平（范围 <c>0.0</c> 到 <c>1.0</c>），可用于渲染音量电平表（VU Meter）。
    /// </summary>
    public float GetMasterChannelPeak(int outputChannel)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(outputChannel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(outputChannel, _masterChannelPeaks.Length);
        return Volatile.Read(ref _masterChannelPeaks[outputChannel]);
    }

    /// <summary>
    /// 向主输出总线上追加一个 DSP 效果器（按添加顺序依次处理）。
    /// </summary>
    public void AddMasterEffect(IAudioEffect effect)
    {
        using (_effectsLock.EnterScope())
            _masterEffects.Add(effect);
    }

    /// <summary>
    /// 移除主输出总线上的指定 DSP 效果器。
    /// </summary>
    public bool RemoveMasterEffect(IAudioEffect effect)
    {
        using (_effectsLock.EnterScope())
            return _masterEffects.Remove(effect);
    }

    /// <summary>
    /// 向混音器添加一个音轨并返回可实时调节参数的 <see cref="AudioMixerTrack"/>。
    /// 若输入源采样率与 <see cref="OutputFormat"/> 不一致，将自动包装 <see cref="ResamplingAudioSource"/>。
    /// </summary>
    public AudioMixerTrack AddSource(IAudioSource source, AudioChannelRoute? route = null)
    {
        var effectiveSource = source.Format.SampleRate != OutputFormat.SampleRate
            ? new ResamplingAudioSource(source, OutputFormat.SampleRate)
            : source;

        AudioMixerTrack track = new(effectiveSource, route);
        using (_tracksLock.EnterScope())
            _tracks.Add(track);

        return track;
    }

    /// <summary>
    /// 移除指定音轨。
    /// </summary>
    public bool RemoveTrack(AudioMixerTrack track)
    {
        track.Stop();
        using (_tracksLock.EnterScope())
            return _tracks.Remove(track);
    }

    /// <summary>
    /// 清空并停止所有正在播放的音轨。
    /// </summary>
    public void Clear()
    {
        using (_tracksLock.EnterScope())
        {
            foreach (var track in _tracks)
                track.Stop();

            _tracks.Clear();
        }
    }

    /// <summary>
    /// 供 <see cref="AudioRenderCallback"/> 调用的实时混音渲染入口。
    /// </summary>
    public void Render(Span<float> interleavedBuffer, AudioFormat format)
    {
        interleavedBuffer.Clear();

        int outChannels = format.Channels;
        if (outChannels <= 0 || interleavedBuffer.Length < outChannels)
            return;

        int frameCount = interleavedBuffer.Length / outChannels;
        AudioMixerTrack[]? snapshot = null;
        using (_tracksLock.EnterScope())
        {
            if (_tracks.Count > 0)
                snapshot = [.. _tracks];
        }

        if (snapshot is not null)
        {
            bool hasStoppedTracks = false;
            foreach (var track in snapshot)
            {
                if (track.IsStopped)
                {
                    hasStoppedTracks = true;
                    continue;
                }

                MixTrack(track, interleavedBuffer, frameCount, outChannels);
                if (track.IsStopped)
                    hasStoppedTracks = true;
            }

            if (hasStoppedTracks)
            {
                using (_tracksLock.EnterScope())
                    _tracks.RemoveAll(static t => t.IsStopped);
            }
        }

        ProcessMasterEffects(interleavedBuffer, format);
        ApplyMasterGainsClampAndMeter(interleavedBuffer, frameCount, outChannels);
    }

    private void MixTrack(
        AudioMixerTrack track,
        Span<float> output,
        int frameCount,
        int outChannels)
    {
        int inChannels = Math.Max(1, track.Source.Format.Channels);
        int neededSamples = frameCount * inChannels;
        if (_scratchBuffer.Length < neededSamples)
            _scratchBuffer = new float[neededSamples];

        var inputSpan = _scratchBuffer.AsSpan(0, neededSamples);
        inputSpan.Clear();

        int samplesRead = track.Source.Read(inputSpan);
        if (samplesRead <= 0)
        {
            track.MarkFinished();
            return;
        }

        int framesRead = Math.Min(frameCount, samplesRead / inChannels);
        if (framesRead <= 0 || track.IsMuted)
            return;

        track.ProcessEffects(inputSpan[..(framesRead * inChannels)], track.Source.Format);

        float trackVolume = track.Volume;
        if (trackVolume <= 0f)
            return;

        var route = track.Route;
        if (route is null
            || route.InputChannels != inChannels
            || route.OutputChannels != outChannels)
        {
            route = AudioChannelRoute.CreateDefault(inChannels, outChannels);
        }

        // 等功率立体声声像系数（仅当目标输出至少有左右 2 声道且 Pan 非 0 时应用）
        float pan = track.Pan;
        float leftPanGain = 1.0f;
        float rightPanGain = 1.0f;
        if (outChannels >= 2 && pan is not 0f)
        {
            float angle = (pan + 1.0f) * (MathF.PI * 0.25f);
            leftPanGain = MathF.Cos(angle) * MathF.Sqrt(2.0f);
            rightPanGain = MathF.Sin(angle) * MathF.Sqrt(2.0f);
        }

        for (int frame = 0; frame < framesRead; frame++)
        {
            int inBase = frame * inChannels;
            int outBase = frame * outChannels;

            for (int outCh = 0; outCh < outChannels; outCh++)
            {
                float sum = 0f;
                for (int inCh = 0; inCh < inChannels; inCh++)
                {
                    float matrixGain = route.GetGain(inCh, outCh);
                    if (matrixGain is not 0f)
                        sum += inputSpan[inBase + inCh] * matrixGain;
                }

                if (outCh is 0)
                    sum *= leftPanGain;
                else if (outCh is 1)
                    sum *= rightPanGain;

                output[outBase + outCh] += sum * trackVolume;
            }
        }
    }

    private void ProcessMasterEffects(Span<float> buffer, AudioFormat format)
    {
        IAudioEffect[]? snapshot = null;
        using (_effectsLock.EnterScope())
        {
            if (_masterEffects.Count > 0)
                snapshot = [.. _masterEffects];
        }

        if (snapshot is null)
            return;

        foreach (var effect in snapshot)
        {
            if (effect.IsEnabled)
                effect.Process(buffer, format);
        }
    }

    private void ApplyMasterGainsClampAndMeter(Span<float> output, int frameCount, int outChannels)
    {
        float masterVolume = MasterVolume;
        int gainCount = _masterChannelGains.Length;
        var framePeaks = outChannels <= 16
            ? stackalloc float[outChannels]
            : new float[outChannels];

        for (int frame = 0; frame < frameCount; frame++)
        {
            int baseIdx = frame * outChannels;
            for (int ch = 0; ch < outChannels; ch++)
            {
                float chGain = ch < gainCount ? Volatile.Read(ref _masterChannelGains[ch]) : 1.0f;
                float sample = Math.Clamp(output[baseIdx + ch] * masterVolume * chGain, -1.0f, 1.0f);
                output[baseIdx + ch] = sample;

                float abs = MathF.Abs(sample);
                if (abs > framePeaks[ch])
                    framePeaks[ch] = abs;
            }
        }

        int peakCount = Math.Min(outChannels, _masterChannelPeaks.Length);
        for (int ch = 0; ch < peakCount; ch++)
        {
            float prev = Volatile.Read(ref _masterChannelPeaks[ch]);
            float next = MathF.Max(framePeaks[ch], prev * 0.82f);
            Volatile.Write(ref _masterChannelPeaks[ch], next);
        }
    }
}