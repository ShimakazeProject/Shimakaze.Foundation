using System;
using System.Threading;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 表示 <see cref="AudioMixer"/> 中的单路可控音轨，支持线程安全的音量、静音、左右声像（Pan）与自定义声道路由。
/// </summary>
public sealed class AudioMixerTrack
{
    private bool _isStopped;
    private AudioChannelRoute? _route;

    internal AudioMixerTrack(IAudioSource source, AudioChannelRoute? route)
    {
        Source = source;
        _route = route;
    }

    /// <summary>
    /// 获取该音轨绑定的底层 PCM 数据源。
    /// </summary>
    public IAudioSource Source { get; }

    /// <summary>
    /// 获取或设置音轨音量增益（0.0 为静音，1.0 为原始音量，允许大于 1.0 增益）。
    /// </summary>
    public float Volume
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Max(0f, value));
    } = 1.0f;

    /// <summary>
    /// 获取或设置立体声声像平衡（<c>-1.0</c> 为完全左声道，<c>0.0</c> 为居中，<c>+1.0</c> 为完全右声道）。
    /// </summary>
    public float Pan
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, Math.Clamp(value, -1f, 1f));
    }

    /// <summary>
    /// 获取或设置一个值，指示该音轨是否静音。
    /// </summary>
    public bool IsMuted
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    }

    /// <summary>
    /// 获取或设置该音轨的声道路由矩阵；为 <see langword="null"/> 时按源与目标声道数使用默认映射。
    /// </summary>
    public AudioChannelRoute? Route
    {
        get => Volatile.Read(ref _route);
        set => Volatile.Write(ref _route, value);
    }

    /// <summary>
    /// 获取一个值，指示该音轨是否已停止或播放完毕。
    /// </summary>
    public bool IsStopped => Volatile.Read(ref _isStopped);

    /// <summary>
    /// 停止该音轨并从混音器中移除。
    /// </summary>
    public void Stop() => Volatile.Write(ref _isStopped, true);

    internal void MarkFinished() => Volatile.Write(ref _isStopped, true);
}