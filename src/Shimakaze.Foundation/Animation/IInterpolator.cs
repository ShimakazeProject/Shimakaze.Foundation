using System;

using Shimakaze.Foundation.Media;

namespace Shimakaze.Foundation.Animation;

/// <summary>
/// 定义在起止值之间按给定进度计算中间值的强类型零反射插值器契约。
/// </summary>
/// <typeparam name="TValue">参与插值的属性值类型。</typeparam>
public interface IInterpolator<TValue>
{
    /// <summary>
    /// 按指定进度在起始值与目标值之间执行插值。
    /// </summary>
    /// <param name="source">起始值。</param>
    /// <param name="target">目标值。</param>
    /// <param name="progress">缓动后的插值进度。</param>
    /// <returns>当前进度对应的插值结果。</returns>
    TValue Interpolate(TValue source, TValue target, double progress);
}

/// <summary>
/// 提供内置零反射默认插值器的静态查找入口，兼容 NativeAOT 编译。
/// </summary>
public static class Interpolators
{
    /// <summary>
    /// 尝试获取指定值类型对应的内置默认插值器；若无内置实现则返回 <see langword="null"/>。
    /// </summary>
    public static IInterpolator<TValue>? TryGetDefault<TValue>()
    {
        if (typeof(TValue) == typeof(double))
            return (IInterpolator<TValue>)(object)DoubleInterpolator.Instance;

        if (typeof(TValue) == typeof(Color))
            return (IInterpolator<TValue>)(object)ColorInterpolator.Instance;

        if (typeof(TValue) == typeof(Color?))
            return (IInterpolator<TValue>)(object)NullableColorInterpolator.Instance;

        if (typeof(TValue) == typeof(Thickness))
            return (IInterpolator<TValue>)(object)ThicknessInterpolator.Instance;

        if (typeof(TValue) == typeof(CornerRadius))
            return (IInterpolator<TValue>)(object)CornerRadiusInterpolator.Instance;

        if (typeof(TValue) == typeof(Point))
            return (IInterpolator<TValue>)(object)PointInterpolator.Instance;

        return null;
    }

    /// <summary>
    /// 获取指定值类型对应的内置默认插值器；若未注册内置实现则抛出 <see cref="NotSupportedException"/>。
    /// </summary>
    public static IInterpolator<TValue> GetDefault<TValue>()
        => TryGetDefault<TValue>()
            ?? throw new NotSupportedException($"类型 {typeof(TValue).Name} 没有内置默认插值器，请显式提供 IInterpolator<{typeof(TValue).Name}> 实例。");
}

/// <summary>
/// 对双精度浮点数 <see cref="double"/> 执行线性插值的插值器。
/// </summary>
public sealed class DoubleInterpolator : IInterpolator<double>
{
    /// <summary>
    /// 获取全局共享的 <see cref="DoubleInterpolator"/> 实例。
    /// </summary>
    public static DoubleInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public double Interpolate(double source, double target, double progress)
        => source + ((target - source) * progress);
}

/// <summary>
/// 对 <see cref="Color"/> 的 A/R/G/B 四个通道执行平滑插值的插值器。
/// </summary>
public sealed class ColorInterpolator : IInterpolator<Color>
{
    /// <summary>
    /// 获取全局共享的 <see cref="ColorInterpolator"/> 实例。
    /// </summary>
    public static ColorInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public Color Interpolate(Color source, Color target, double progress)
        => new(
            LerpChannel(source.A, target.A, progress),
            LerpChannel(source.R, target.R, progress),
            LerpChannel(source.G, target.G, progress),
            LerpChannel(source.B, target.B, progress));

    private static byte LerpChannel(byte source, byte target, double progress)
        => (byte)Math.Clamp(Math.Round(source + ((target - source) * progress)), 0, 255);
}

/// <summary>
/// 对可空颜色 <see cref="Color"/> 执行平滑插值的插值器；当一端为 <see langword="null"/> 时从另一端的透明色平滑淡入或淡出。
/// </summary>
public sealed class NullableColorInterpolator : IInterpolator<Color?>
{
    /// <summary>
    /// 获取全局共享的 <see cref="NullableColorInterpolator"/> 实例。
    /// </summary>
    public static NullableColorInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public Color? Interpolate(Color? source, Color? target, double progress)
    {
        if (source is { } fromColor
            && target is { } toColor)
        {
            return ColorInterpolator.Instance.Interpolate(fromColor, toColor, progress);
        }

        if (source is null
            && target is { } fadeInTarget)
        {
            Color transparentTarget = new(0, fadeInTarget.R, fadeInTarget.G, fadeInTarget.B);
            return ColorInterpolator.Instance.Interpolate(transparentTarget, fadeInTarget, progress);
        }

        if (source is { } fadeOutSource
            && target is null)
        {
            if (progress >= 1.0)
                return null;

            Color transparentSource = new(0, fadeOutSource.R, fadeOutSource.G, fadeOutSource.B);
            return ColorInterpolator.Instance.Interpolate(fadeOutSource, transparentSource, progress);
        }

        return null;
    }
}

/// <summary>
/// 对 <see cref="Thickness"/> 四边厚度执行分量线性插值的插值器。
/// </summary>
public sealed class ThicknessInterpolator : IInterpolator<Thickness>
{
    /// <summary>
    /// 获取全局共享的 <see cref="ThicknessInterpolator"/> 实例。
    /// </summary>
    public static ThicknessInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public Thickness Interpolate(Thickness source, Thickness target, double progress)
        => new(
            source.Left + ((target.Left - source.Left) * progress),
            source.Top + ((target.Top - source.Top) * progress),
            source.Right + ((target.Right - source.Right) * progress),
            source.Bottom + ((target.Bottom - source.Bottom) * progress));
}

/// <summary>
/// 对 <see cref="CornerRadius"/> 四个圆角半径执行分量线性插值的插值器（自动钳制下界为 0 以兼容过冲缓动）。
/// </summary>
public sealed class CornerRadiusInterpolator : IInterpolator<CornerRadius>
{
    /// <summary>
    /// 获取全局共享的 <see cref="CornerRadiusInterpolator"/> 实例。
    /// </summary>
    public static CornerRadiusInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public CornerRadius Interpolate(CornerRadius source, CornerRadius target, double progress)
        => new(
            Math.Max(0, source.TopLeft + ((target.TopLeft - source.TopLeft) * progress)),
            Math.Max(0, source.TopRight + ((target.TopRight - source.TopRight) * progress)),
            Math.Max(0, source.BottomRight + ((target.BottomRight - source.BottomRight) * progress)),
            Math.Max(0, source.BottomLeft + ((target.BottomLeft - source.BottomLeft) * progress)));
}

/// <summary>
/// 对二维坐标 <see cref="Point"/> 的 X/Y 分量执行线性插值的插值器。
/// </summary>
public sealed class PointInterpolator : IInterpolator<Point>
{
    /// <summary>
    /// 获取全局共享的 <see cref="PointInterpolator"/> 实例。
    /// </summary>
    public static PointInterpolator Instance { get; } = new();

    /// <inheritdoc />
    public Point Interpolate(Point source, Point target, double progress)
        => new(
            source.X + ((target.X - source.X) * progress),
            source.Y + ((target.Y - source.Y) * progress));
}