namespace Shimakaze.Foundation.Animation;

/// <summary>
/// 定义将归一化动画进度映射为缓动后进度的缓动函数契约。
/// </summary>
public interface IEasing
{
    /// <summary>
    /// 计算指定归一化进度（通常在 <c>0.0</c> 到 <c>1.0</c> 之间）对应的缓动值。
    /// </summary>
    /// <param name="progress">归一化时间进度。</param>
    /// <returns>缓动后的插值进度（部分弹性或回弹曲线可能超出 <c>[0, 1]</c> 范围）。</returns>
    double Ease(double progress);
}

/// <summary>
/// 线性缓动函数，以恒定速率推进动画进度。
/// </summary>
public sealed class LinearEasing : IEasing
{
    /// <summary>
    /// 获取全局共享的 <see cref="LinearEasing"/> 实例。
    /// </summary>
    public static LinearEasing Instance { get; } = new();

    /// <inheritdoc />
    public double Ease(double progress) => progress;
}

/// <summary>
/// 二次方缓出函数，初始速度较快并平滑减速至终点。
/// </summary>
public sealed class QuadraticEaseOut : IEasing
{
    /// <summary>
    /// 获取全局共享的 <see cref="QuadraticEaseOut"/> 实例。
    /// </summary>
    public static QuadraticEaseOut Instance { get; } = new();

    /// <inheritdoc />
    public double Ease(double progress)
    {
        double inv = 1.0 - progress;
        return 1.0 - (inv * inv);
    }
}

/// <summary>
/// 二次方缓入缓出函数，前半段平滑加速、后半段平滑减速。
/// </summary>
public sealed class QuadraticEaseInOut : IEasing
{
    /// <summary>
    /// 获取全局共享的 <see cref="QuadraticEaseInOut"/> 实例。
    /// </summary>
    public static QuadraticEaseInOut Instance { get; } = new();

    /// <inheritdoc />
    public double Ease(double progress)
    {
        if (progress < 0.5)
            return 2.0 * progress * progress;

        double t = (-2.0 * progress) + 2.0;
        return 1.0 - (t * t * 0.5);
    }
}

/// <summary>
/// 三次方缓出函数，提供比二次方更明显的柔和减速收尾效果。
/// </summary>
public sealed class CubicEaseOut : IEasing
{
    /// <summary>
    /// 获取全局共享的 <see cref="CubicEaseOut"/> 实例。
    /// </summary>
    public static CubicEaseOut Instance { get; } = new();

    /// <inheritdoc />
    public double Ease(double progress)
    {
        double inv = 1.0 - progress;
        return 1.0 - (inv * inv * inv);
    }
}

/// <summary>
/// 三次方缓入缓出函数，适合界面布局与卡片切换等自然过渡场景。
/// </summary>
public sealed class CubicEaseInOut : IEasing
{
    /// <summary>
    /// 获取全局共享的 <see cref="CubicEaseInOut"/> 实例。
    /// </summary>
    public static CubicEaseInOut Instance { get; } = new();

    /// <inheritdoc />
    public double Ease(double progress)
    {
        if (progress < 0.5)
            return 4.0 * progress * progress * progress;

        double t = (-2.0 * progress) + 2.0;
        return 1.0 - (t * t * t * 0.5);
    }
}

/// <summary>
/// 回弹缓出函数，到达目标值前略微过冲再平滑回落至终点。
/// </summary>
/// <param name="amplitude">控制过冲幅度的系数，默认为标准值 <c>1.70158</c>。</param>
public sealed class BackEaseOut(double amplitude = 1.70158) : IEasing
{
    /// <summary>
    /// 获取使用默认过冲幅度的共享 <see cref="BackEaseOut"/> 实例。
    /// </summary>
    public static BackEaseOut Instance { get; } = new();

    /// <summary>
    /// 获取回弹过冲系数。
    /// </summary>
    public double Amplitude { get; } = amplitude;

    /// <inheritdoc />
    public double Ease(double progress)
    {
        double c1 = Amplitude;
        double c3 = c1 + 1.0;
        double t = progress - 1.0;
        return 1.0 + (c3 * t * t * t) + (c1 * t * t);
    }
}