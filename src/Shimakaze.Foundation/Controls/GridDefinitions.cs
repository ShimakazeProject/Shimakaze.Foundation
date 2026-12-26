using System;
using System.Collections.Generic;
using System.Globalization;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 指定 <see cref="GridLength"/> 的度量单位类型。
/// </summary>
public enum GridUnitType : byte
{
    /// <summary>
    /// 自动根据子元素期望尺寸决定大小。
    /// </summary>
    Auto,

    /// <summary>
    /// 固定设备无关像素（DIP）大小。
    /// </summary>
    Pixel,

    /// <summary>
    /// 按剩余可用空间的权重比例分配大小（<c>*</c>）。
    /// </summary>
    Star,
}

/// <summary>
/// 表示 <see cref="Grid"/> 行高或列宽的尺寸定义，支持固定像素、自动与星号比例。
/// </summary>
/// <param name="Value">数值（<see cref="GridUnitType.Auto"/> 时忽略；<see cref="GridUnitType.Star"/> 时表示权重）。</param>
/// <param name="GridUnitType">尺寸单位类型。</param>
public readonly record struct GridLength(double Value, GridUnitType GridUnitType)
{
    /// <summary>
    /// 表示自动尺寸（<c>Auto</c>）。
    /// </summary>
    public static readonly GridLength Auto = new(1, GridUnitType.Auto);

    /// <summary>
    /// 表示权重为 1 的比例尺寸（<c>*</c>）。
    /// </summary>
    public static readonly GridLength Star = new(1, GridUnitType.Star);

    /// <summary>
    /// 使用固定逻辑像素值构造 <see cref="GridLength"/>。
    /// </summary>
    public GridLength(double pixels)
        : this(Math.Max(0, pixels), GridUnitType.Pixel)
    {
    }

    /// <summary>
    /// 获取一个值，指示该尺寸是否为自动尺寸。
    /// </summary>
    public bool IsAuto => GridUnitType is GridUnitType.Auto;

    /// <summary>
    /// 获取一个值，指示该尺寸是否为固定像素尺寸。
    /// </summary>
    public bool IsAbsolute => GridUnitType is GridUnitType.Pixel;

    /// <summary>
    /// 获取一个值，指示该尺寸是否为星号比例尺寸。
    /// </summary>
    public bool IsStar => GridUnitType is GridUnitType.Star;

    /// <summary>
    /// 创建指定固定像素值的 <see cref="GridLength"/>。
    /// </summary>
    public static GridLength FromPixels(double pixels) => new(Math.Max(0, pixels), GridUnitType.Pixel);

    /// <summary>
    /// 创建指定比例权重的 <see cref="GridLength"/>。
    /// </summary>
    public static GridLength FromStar(double weight) => new(Math.Max(0, weight), GridUnitType.Star);

    /// <summary>
    /// 解析单个网格长度字符串（如 <c>"Auto"</c>、<c>"*"</c>、<c>"2*"</c>、<c>"120"</c>）。
    /// </summary>
    public static GridLength Parse(string text)
    {
        var span = text.AsSpan().Trim();
        if (span.Equals("Auto", StringComparison.OrdinalIgnoreCase))
            return Auto;

        if (span.EndsWith('*'))
        {
            var numberPart = span[..^1].Trim();
            if (numberPart.IsEmpty)
                return Star;

            double weight = double.Parse(numberPart, CultureInfo.InvariantCulture);
            return FromStar(weight);
        }

        double pixels = double.Parse(span, CultureInfo.InvariantCulture);
        return FromPixels(pixels);
    }

    /// <summary>
    /// 解析以逗号分隔的网格长度列表（如 <c>"Auto, *, 2*, 120"</c>）。
    /// </summary>
    public static GridLength[] ParseList(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        string[] parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        List<GridLength> result = [with(parts.Length)];
        foreach (string part in parts)
            result.Add(Parse(part));

        return [.. result];
    }
}

/// <summary>
/// 表示 <see cref="Grid"/> 中的单行尺寸定义。
/// </summary>
/// <remarks>
/// 使用指定高度初始化行定义。
/// </remarks>
public sealed class RowDefinition(GridLength height)
{
    /// <summary>
    /// 使用默认比例高度（<c>*</c>）初始化行定义。
    /// </summary>
    public RowDefinition()
        : this(GridLength.Star)
    {
    }

    /// <summary>
    /// 使用固定像素高度初始化行定义。
    /// </summary>
    public RowDefinition(double pixels)
        : this(GridLength.FromPixels(pixels))
    {
    }

    /// <summary>
    /// 获取或设置期望行高。
    /// </summary>
    public GridLength Height { get; set; } = height;

    /// <summary>
    /// 获取或设置最小行高（DIP）。
    /// </summary>
    public double MinHeight { get; set; }

    /// <summary>
    /// 获取或设置最大行高（DIP）。
    /// </summary>
    public double MaxHeight { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// 获取最近一次排列后该行的实际逻辑高度。
    /// </summary>
    public double ActualHeight { get; internal set; }
}

/// <summary>
/// 表示 <see cref="Grid"/> 中的单列尺寸定义。
/// </summary>
/// <remarks>
/// 使用指定宽度初始化列定义。
/// </remarks>
public sealed class ColumnDefinition(GridLength width)
{
    /// <summary>
    /// 使用默认比例宽度（<c>*</c>）初始化列定义。
    /// </summary>
    public ColumnDefinition()
        : this(GridLength.Star)
    {
    }

    /// <summary>
    /// 使用固定像素宽度初始化列定义。
    /// </summary>
    public ColumnDefinition(double pixels)
        : this(GridLength.FromPixels(pixels))
    {
    }

    /// <summary>
    /// 获取或设置期望列宽。
    /// </summary>
    public GridLength Width { get; set; } = width;

    /// <summary>
    /// 获取或设置最小列宽（DIP）。
    /// </summary>
    public double MinWidth { get; set; }

    /// <summary>
    /// 获取或设置最大列宽（DIP）。
    /// </summary>
    public double MaxWidth { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// 获取最近一次排列后该列的实际逻辑宽度。
    /// </summary>
    public double ActualWidth { get; internal set; }
}