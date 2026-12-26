using System;
using System.Collections.Generic;

namespace Shimakaze.Foundation.Controls;

/// <summary>
/// 通过行列定义与附加属性（<c>Grid.Row</c> / <c>Grid.Column</c> / <c>RowSpan</c> / <c>ColumnSpan</c>）
/// 将子元素排列在二维网格中的布局面板。
/// </summary>
public class Grid : Panel
{
    /// <summary>
    /// 标识指定子元素所在行索引的附加属性。
    /// </summary>
    public static readonly AttachedProperty<int> RowProperty =
        FoundationProperty.RegisterAttached<Grid, int>(
            "Row",
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识指定子元素所在列索引的附加属性。
    /// </summary>
    public static readonly AttachedProperty<int> ColumnProperty =
        FoundationProperty.RegisterAttached<Grid, int>(
            "Column",
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识指定子元素跨越行数的附加属性。
    /// </summary>
    public static readonly AttachedProperty<int> RowSpanProperty =
        FoundationProperty.RegisterAttached<Grid, int>(
            "RowSpan",
            1,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(1, value));

    /// <summary>
    /// 标识指定子元素跨越列数的附加属性。
    /// </summary>
    public static readonly AttachedProperty<int> ColumnSpanProperty =
        FoundationProperty.RegisterAttached<Grid, int>(
            "ColumnSpan",
            1,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(1, value));

    /// <summary>
    /// 标识相邻行之间逻辑间距的样式属性。
    /// </summary>
    public static readonly StyledProperty<double> RowSpacingProperty =
        FoundationProperty.Register<Grid, double>(
            nameof(RowSpacing),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 标识相邻列之间逻辑间距的样式属性。
    /// </summary>
    public static readonly StyledProperty<double> ColumnSpacingProperty =
        FoundationProperty.Register<Grid, double>(
            nameof(ColumnSpacing),
            0,
            PropertyMetadataOptions.AffectsMeasure,
            static (_, value) => Math.Max(0, value));

    /// <summary>
    /// 获取行定义集合；为空时默认视为单行 <c>*</c>。
    /// </summary>
    public IList<RowDefinition> RowDefinitions { get; } = [];

    /// <summary>
    /// 获取列定义集合；为空时默认视为单列 <c>*</c>。
    /// </summary>
    public IList<ColumnDefinition> ColumnDefinitions { get; } = [];

    /// <summary>
    /// 获取或设置相邻行之间的逻辑间距。
    /// </summary>
    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    /// <summary>
    /// 获取或设置相邻列之间的逻辑间距。
    /// </summary>
    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    /// <summary>
    /// 读取指定元素的 <see cref="RowProperty"/> 附加属性值。
    /// </summary>
    public static int GetRow(ShimakazeObject element) => element.GetValue(RowProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="RowProperty"/> 附加属性值。
    /// </summary>
    public static void SetRow(ShimakazeObject element, int value) => element.SetValue(RowProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="ColumnProperty"/> 附加属性值。
    /// </summary>
    public static int GetColumn(ShimakazeObject element) => element.GetValue(ColumnProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="ColumnProperty"/> 附加属性值。
    /// </summary>
    public static void SetColumn(ShimakazeObject element, int value) => element.SetValue(ColumnProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="RowSpanProperty"/> 附加属性值。
    /// </summary>
    public static int GetRowSpan(ShimakazeObject element) => element.GetValue(RowSpanProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="RowSpanProperty"/> 附加属性值。
    /// </summary>
    public static void SetRowSpan(ShimakazeObject element, int value) => element.SetValue(RowSpanProperty, value);

    /// <summary>
    /// 读取指定元素的 <see cref="ColumnSpanProperty"/> 附加属性值。
    /// </summary>
    public static int GetColumnSpan(ShimakazeObject element) => element.GetValue(ColumnSpanProperty);

    /// <summary>
    /// 设置指定元素的 <see cref="ColumnSpanProperty"/> 附加属性值。
    /// </summary>
    public static void SetColumnSpan(ShimakazeObject element, int value) => element.SetValue(ColumnSpanProperty, value);

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var rows = BuildRowTracks();
        var cols = BuildColumnTracks();
        double rowSpacing = RowSpacing;
        double colSpacing = ColumnSpacing;

        double totalRowSpacing = rows.Length > 1 ? rowSpacing * (rows.Length - 1) : 0;
        double totalColSpacing = cols.Length > 1 ? colSpacing * (cols.Length - 1) : 0;

        bool finiteWidth = !double.IsInfinity(availableSize.Width);
        bool finiteHeight = !double.IsInfinity(availableSize.Height);

        // 1. 初始化固定像素轨道与最小尺寸
        InitializeTracks(rows);
        InitializeTracks(cols);

        // 2. 测量不依赖 Star 的子元素，确定 Auto 行列基础尺寸
        List<(UIElement Child, int Row, int RowSpan, int Col, int ColSpan)> starChildren = [];
        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            var (row, rowSpan, col, colSpan) = GetCellBounds(child, rows.Length, cols.Length);
            bool usesStarCol = HasStar(cols, col, colSpan);
            bool usesStarRow = HasStar(rows, row, rowSpan);

            if ((usesStarCol && finiteWidth)
                || (usesStarRow && finiteHeight))
            {
                starChildren.Add((child, row, rowSpan, col, colSpan));
                continue;
            }

            double cellW = ComputeAvailableSpan(cols, col, colSpan, colSpacing, treatStarAsInfinity: !finiteWidth);
            double cellH = ComputeAvailableSpan(rows, row, rowSpan, rowSpacing, treatStarAsInfinity: !finiteHeight);
            child.Measure(new(cellW, cellH));

            ExpandAutoTracks(cols, col, colSpan, colSpacing, child.DesiredSize.Width, includeStar: !finiteWidth);
            ExpandAutoTracks(rows, row, rowSpan, rowSpacing, child.DesiredSize.Height, includeStar: !finiteHeight);
        }

        // 3. 在有限空间下按权重分配 Star 轨道尺寸
        if (finiteWidth)
            ResolveStarTracks(cols, Math.Max(0, availableSize.Width - totalColSpacing));

        if (finiteHeight)
            ResolveStarTracks(rows, Math.Max(0, availableSize.Height - totalRowSpacing));

        // 4. 测量依赖 Star 轨道的子元素，并反向补齐其可能跨越的 Auto 轨道（无限空间下的 Star 轨道亦按 Auto 撑开）
        foreach (var (child, row, rowSpan, col, colSpan) in starChildren)
        {
            double cellW = ComputeAvailableSpan(cols, col, colSpan, colSpacing, treatStarAsInfinity: !finiteWidth);
            double cellH = ComputeAvailableSpan(rows, row, rowSpan, rowSpacing, treatStarAsInfinity: !finiteHeight);
            child.Measure(new(cellW, cellH));

            ExpandAutoTracks(cols, col, colSpan, colSpacing, child.DesiredSize.Width, includeStar: !finiteWidth);
            ExpandAutoTracks(rows, row, rowSpan, rowSpacing, child.DesiredSize.Height, includeStar: !finiteHeight);
        }

        // 若 Auto 轨道在步骤 4 被撑大，重新收敛一次 Star 轨道；无限空间下则按权重对齐 Star 轨道比例
        if (!finiteWidth)
            EqualizeStarTracks(cols);
        else if (starChildren.Count > 0)
            ResolveStarTracks(cols, Math.Max(0, availableSize.Width - totalColSpacing));

        if (!finiteHeight)
            EqualizeStarTracks(rows);
        else if (starChildren.Count > 0)
            ResolveStarTracks(rows, Math.Max(0, availableSize.Height - totalRowSpacing));

        double desiredWidth = SumSizes(cols) + totalColSpacing;
        double desiredHeight = SumSizes(rows) + totalRowSpacing;
        return new(desiredWidth, desiredHeight);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var rows = BuildRowTracks();
        var cols = BuildColumnTracks();
        double rowSpacing = RowSpacing;
        double colSpacing = ColumnSpacing;

        double totalRowSpacing = rows.Length > 1 ? rowSpacing * (rows.Length - 1) : 0;
        double totalColSpacing = cols.Length > 1 ? colSpacing * (cols.Length - 1) : 0;

        InitializeTracks(rows);
        InitializeTracks(cols);

        // 先用子元素的 DesiredSize 填充 Auto 轨道，再按 finalSize 分配 Star 轨道
        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            var (row, rowSpan, col, colSpan) = GetCellBounds(child, rows.Length, cols.Length);
            ExpandAutoTracks(cols, col, colSpan, colSpacing, child.DesiredSize.Width);
            ExpandAutoTracks(rows, row, rowSpan, rowSpacing, child.DesiredSize.Height);
        }

        ResolveStarTracks(cols, Math.Max(0, finalSize.Width - totalColSpacing));
        ResolveStarTracks(rows, Math.Max(0, finalSize.Height - totalRowSpacing));

        double[] colOffsets = ComputeOffsets(cols, colSpacing);
        double[] rowOffsets = ComputeOffsets(rows, rowSpacing);

        for (int i = 0; i < ColumnDefinitions.Count; i++)
            ColumnDefinitions[i].ActualWidth = cols[i].Size;

        for (int i = 0; i < RowDefinitions.Count; i++)
            RowDefinitions[i].ActualHeight = rows[i].Size;

        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;

            var (row, rowSpan, col, colSpan) = GetCellBounds(child, rows.Length, cols.Length);
            double x = colOffsets[col];
            double y = rowOffsets[row];
            double width = ComputeSpanSize(cols, col, colSpan, colSpacing);
            double height = ComputeSpanSize(rows, row, rowSpan, rowSpacing);

            child.Arrange(new(x, y, width, height));
        }

        return finalSize;
    }

    private Track[] BuildRowTracks()
    {
        if (RowDefinitions.Count is 0)
            return [new(GridLength.Star, 0, double.PositiveInfinity)];

        var tracks = new Track[RowDefinitions.Count];
        for (int i = 0; i < RowDefinitions.Count; i++)
        {
            var def = RowDefinitions[i];
            tracks[i] = new(def.Height, Math.Max(0, def.MinHeight), Math.Max(0, def.MaxHeight));
        }

        return tracks;
    }

    private Track[] BuildColumnTracks()
    {
        if (ColumnDefinitions.Count is 0)
            return [new(GridLength.Star, 0, double.PositiveInfinity)];

        var tracks = new Track[ColumnDefinitions.Count];
        for (int i = 0; i < ColumnDefinitions.Count; i++)
        {
            var def = ColumnDefinitions[i];
            tracks[i] = new(def.Width, Math.Max(0, def.MinWidth), Math.Max(0, def.MaxWidth));
        }

        return tracks;
    }

    private static (int Row, int RowSpan, int Col, int ColSpan) GetCellBounds(
        UIElement child,
        int rowCount,
        int colCount)
    {
        int row = Math.Clamp(GetRow(child), 0, rowCount - 1);
        int col = Math.Clamp(GetColumn(child), 0, colCount - 1);
        int rowSpan = Math.Clamp(GetRowSpan(child), 1, rowCount - row);
        int colSpan = Math.Clamp(GetColumnSpan(child), 1, colCount - col);
        return (row, rowSpan, col, colSpan);
    }

    private static void InitializeTracks(Track[] tracks)
    {
        for (int i = 0; i < tracks.Length; i++)
        {
            double max = Math.Max(tracks[i].Min, tracks[i].Max);
            tracks[i].Max = max;
            tracks[i].Size = tracks[i].Length.IsAbsolute
                ? Math.Clamp(tracks[i].Length.Value, tracks[i].Min, max)
                : tracks[i].Min;
        }
    }

    private static bool HasStar(Track[] tracks, int start, int span)
    {
        for (int i = start; i < start + span; i++)
        {
            if (tracks[i].Length.IsStar)
                return true;
        }

        return false;
    }

    private static double ComputeAvailableSpan(
        Track[] tracks,
        int start,
        int span,
        double spacing,
        bool treatStarAsInfinity)
    {
        double total = span > 1 ? spacing * (span - 1) : 0;
        for (int i = start; i < start + span; i++)
        {
            if (tracks[i].Length.IsAuto
                || (treatStarAsInfinity && tracks[i].Length.IsStar))
            {
                return double.PositiveInfinity;
            }

            total += tracks[i].Size;
        }

        return total;
    }

    private static void ExpandAutoTracks(
        Track[] tracks,
        int start,
        int span,
        double spacing,
        double desired,
        bool includeStar = false)
    {
        double existing = span > 1 ? spacing * (span - 1) : 0;
        int autoCount = 0;
        int lastAutoIndex = -1;

        for (int i = start; i < start + span; i++)
        {
            existing += tracks[i].Size;
            if (tracks[i].Length.IsAuto
                || (includeStar && tracks[i].Length.IsStar))
            {
                autoCount++;
                lastAutoIndex = i;
            }
        }

        double deficit = desired - existing;
        if (deficit <= 0
            || autoCount is 0)
        {
            return;
        }

        if (autoCount is 1)
        {
            tracks[lastAutoIndex].Size = Math.Clamp(
                tracks[lastAutoIndex].Size + deficit,
                tracks[lastAutoIndex].Min,
                tracks[lastAutoIndex].Max);
            return;
        }

        double share = deficit / autoCount;
        for (int i = start; i < start + span; i++)
        {
            if (tracks[i].Length.IsAuto
                || (includeStar && tracks[i].Length.IsStar))
            {
                tracks[i].Size = Math.Clamp(
                    tracks[i].Size + share,
                    tracks[i].Min,
                    tracks[i].Max);
            }
        }
    }

    private static void EqualizeStarTracks(Track[] tracks)
    {
        double unit = 0;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i].Length.IsStar
                && tracks[i].Length.Value > 0)
            {
                unit = Math.Max(unit, tracks[i].Size / tracks[i].Length.Value);
            }
        }

        if (unit <= 0)
            return;

        for (int i = 0; i < tracks.Length; i++)
        {
            if (!tracks[i].Length.IsStar
                || tracks[i].Length.Value <= 0)
            {
                continue;
            }

            double target = Math.Clamp(unit * tracks[i].Length.Value, tracks[i].Min, tracks[i].Max);
            tracks[i].Size = Math.Max(tracks[i].Size, target);
        }
    }

    private static void ResolveStarTracks(Track[] tracks, double available)
    {
        double fixedUsed = 0;
        double totalWeight = 0;

        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i].Length.IsStar)
                totalWeight += tracks[i].Length.Value;
            else
                fixedUsed += tracks[i].Size;
        }

        if (totalWeight <= 0)
            return;

        double remaining = Math.Max(0, available - fixedUsed);
        for (int i = 0; i < tracks.Length; i++)
        {
            if (!tracks[i].Length.IsStar)
                continue;

            double allocated = remaining * (tracks[i].Length.Value / totalWeight);
            tracks[i].Size = Math.Clamp(allocated, tracks[i].Min, tracks[i].Max);
        }
    }

    private static double SumSizes(Track[] tracks)
    {
        double sum = 0;
        for (int i = 0; i < tracks.Length; i++)
            sum += tracks[i].Size;

        return sum;
    }

    private static double[] ComputeOffsets(Track[] tracks, double spacing)
    {
        double[] offsets = new double[tracks.Length];
        double current = 0;
        for (int i = 0; i < tracks.Length; i++)
        {
            offsets[i] = current;
            current += tracks[i].Size + spacing;
        }

        return offsets;
    }

    private static double ComputeSpanSize(Track[] tracks, int start, int span, double spacing)
    {
        double total = span > 1 ? spacing * (span - 1) : 0;
        for (int i = start; i < start + span; i++)
            total += tracks[i].Size;

        return total;
    }

    private struct Track(GridLength length, double min, double max)
    {
        public GridLength Length = length;
        public double Min = min;
        public double Max = max;
        public double Size;
    }
}