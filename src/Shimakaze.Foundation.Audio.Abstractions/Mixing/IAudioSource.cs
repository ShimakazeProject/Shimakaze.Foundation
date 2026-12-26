using System;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 表示可被 <see cref="AudioMixer"/> 实时拉取交错 <c>Float32</c> 采样的音频数据源契约。
/// </summary>
/// <remarks>
/// 本接口仅面向已解码或实时合成的 PCM 采样流，不包含任何容器或压缩音频格式解码职责。
/// </remarks>
public interface IAudioSource
{
    /// <summary>
    /// 获取该音频源输出的采样格式（采样率与声道数）。
    /// </summary>
    AudioFormat Format { get; }

    /// <summary>
    /// 向指定缓冲区写入交错 <c>Float32</c> 采样数据。
    /// </summary>
    /// <param name="buffer">目标采样缓冲区（长度保证为 <c>Format.Channels</c> 的整数倍）。</param>
    /// <returns>实际写入的采样点数（非帧数）；返回 <c>0</c> 表示音频源已播放结束。</returns>
    int Read(Span<float> buffer);
}