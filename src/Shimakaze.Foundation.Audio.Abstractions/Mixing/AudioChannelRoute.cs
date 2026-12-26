using System;

namespace Shimakaze.Foundation.Audio.Mixing;

/// <summary>
/// 描述源声道到目标输出声道的增益路由矩阵，用于实现分声道输出、立体声声像（Panning）与多声道混音映射。
/// </summary>
public sealed class AudioChannelRoute
{
    private readonly float[] _matrix;

    private AudioChannelRoute(int inputChannels, int outputChannels, float[] matrix)
    {
        InputChannels = inputChannels;
        OutputChannels = outputChannels;
        _matrix = matrix;
    }

    /// <summary>
    /// 获取输入源声道数。
    /// </summary>
    public int InputChannels { get; }

    /// <summary>
    /// 获取目标输出声道数。
    /// </summary>
    public int OutputChannels { get; }

    /// <summary>
    /// 读取从指定输入声道路由到指定输出声道的增益系数。
    /// </summary>
    public float GetGain(int inputChannel, int outputChannel)
        => _matrix[(inputChannel * OutputChannels) + outputChannel];

    /// <summary>
    /// 创建默认映射矩阵：同声道数按 1:1 直通；单声道输入自动复制到所有输出声道；多声道输入折叠或截断到目标声道。
    /// </summary>
    public static AudioChannelRoute CreateDefault(int inputChannels, int outputChannels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inputChannels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputChannels);

        float[] matrix = new float[inputChannels * outputChannels];
        if (inputChannels is 1)
        {
            for (int outCh = 0; outCh < outputChannels; outCh++)
                matrix[outCh] = 1.0f;
        }
        else if (outputChannels is 1)
        {
            float scale = 1.0f / inputChannels;
            for (int inCh = 0; inCh < inputChannels; inCh++)
                matrix[inCh] = scale;
        }
        else
        {
            int common = Math.Min(inputChannels, outputChannels);
            for (int ch = 0; ch < common; ch++)
                matrix[(ch * outputChannels) + ch] = 1.0f;
        }

        return new(inputChannels, outputChannels, matrix);
    }

    /// <summary>
    /// 创建独奏路由矩阵：将所有输入声道混合后仅输出到指定的单个目标声道（例如 <c>0</c> 为仅左声道，<c>1</c> 为仅右声道）。
    /// </summary>
    public static AudioChannelRoute SoloOutputChannel(int inputChannels, int outputChannels, int targetOutputChannel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inputChannels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputChannels);
        ArgumentOutOfRangeException.ThrowIfNegative(targetOutputChannel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(targetOutputChannel, outputChannels);

        float[] matrix = new float[inputChannels * outputChannels];
        float scale = 1.0f / inputChannels;
        for (int inCh = 0; inCh < inputChannels; inCh++)
            matrix[(inCh * outputChannels) + targetOutputChannel] = scale;

        return new(inputChannels, outputChannels, matrix);
    }

    /// <summary>
    /// 使用自定义二维增益数组创建路由矩阵（行索引为输入声道，列索引为输出声道）。
    /// </summary>
    public static AudioChannelRoute FromMatrix(int inputChannels, int outputChannels, ReadOnlySpan<float> rowMajorGains)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inputChannels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputChannels);

        int expected = inputChannels * outputChannels;
        if (rowMajorGains.Length < expected)
            throw new ArgumentException($"矩阵元素数量不足，期望至少 {expected} 个，实际 {rowMajorGains.Length} 个。", nameof(rowMajorGains));

        return new(inputChannels, outputChannels, rowMajorGains[..expected].ToArray());
    }
}