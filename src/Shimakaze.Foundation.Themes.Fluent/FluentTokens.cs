using System;

using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Rendering;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Themes.Fluent;

/// <summary>
/// 定义 Fluent 2 设计系统的不可变视觉令牌集合，涵盖层级表面、四态控件填充、立体描边、文本层级、语义状态色、圆角与阴影参数。
/// </summary>
public sealed record class FluentTokens
{
    /// <summary>
    /// 深色模式默认 Windows 11 强调色（<c>#FF60CDFF</c>）。
    /// </summary>
    public static readonly Color DefaultDarkAccent = Color.FromUInt32(0xFF60CDFF);

    /// <summary>
    /// 浅色模式默认 Windows 11 强调色（<c>#FF005FB8</c>）。
    /// </summary>
    public static readonly Color DefaultLightAccent = Color.FromUInt32(0xFF005FB8);

    /// <summary>
    /// 获取当前令牌所属的明暗主题变体。
    /// </summary>
    public required ThemeVariant Variant { get; init; }

    /// <summary>
    /// 获取默认强调色填充。
    /// </summary>
    public required Color AccentFillDefault { get; init; }

    /// <summary>
    /// 获取悬停态强调色填充。
    /// </summary>
    public required Color AccentFillSecondary { get; init; }

    /// <summary>
    /// 获取按下态强调色填充。
    /// </summary>
    public required Color AccentFillTertiary { get; init; }

    /// <summary>
    /// 获取禁用态强调色填充。
    /// </summary>
    public required Color AccentFillDisabled { get; init; }

    /// <summary>
    /// 获取文本选区高亮填充色（由强调色派生）。
    /// </summary>
    public required Color AccentSelectionFill { get; init; }

    /// <summary>
    /// 获取强调色背景上的主要文本前景色（依据强调色亮度自动对比派生）。
    /// </summary>
    public required Color TextOnAccentPrimary { get; init; }

    /// <summary>
    /// 获取强调色背景上的次要文本前景色（依据强调色亮度自动对比派生）。
    /// </summary>
    public required Color TextOnAccentSecondary { get; init; }

    /// <summary>
    /// 获取最底层窗口纯色背景填充。
    /// </summary>
    public required Color SolidBackgroundFillBase { get; init; }

    /// <summary>
    /// 获取次级窗口或导航栏纯色背景填充。
    /// </summary>
    public required Color SolidBackgroundFillSecondary { get; init; }

    /// <summary>
    /// 获取主内容分区表面层背景填充。
    /// </summary>
    public required Color LayerFillDefault { get; init; }

    /// <summary>
    /// 获取默认卡片容器背景填充。
    /// </summary>
    public required Color CardBackgroundFillDefault { get; init; }

    /// <summary>
    /// 获取次级卡片容器背景填充。
    /// </summary>
    public required Color CardBackgroundFillSecondary { get; init; }

    /// <summary>
    /// 获取浮层、菜单与对话框的不透明背景填充。
    /// </summary>
    public required Color FlyoutBackground { get; init; }

    /// <summary>
    /// 获取应用内亚克力（In-App Acrylic）半透明着色背景。
    /// </summary>
    public required Color AcrylicTintBackground { get; init; }

    /// <summary>
    /// 获取标准控件默认态填充色。
    /// </summary>
    public required Color ControlFillDefault { get; init; }

    /// <summary>
    /// 获取标准控件悬停态填充色。
    /// </summary>
    public required Color ControlFillSecondary { get; init; }

    /// <summary>
    /// 获取标准控件按下态填充色。
    /// </summary>
    public required Color ControlFillTertiary { get; init; }

    /// <summary>
    /// 获取标准控件禁用态填充色。
    /// </summary>
    public required Color ControlFillDisabled { get; init; }

    /// <summary>
    /// 获取输入控件获得焦点时的激活填充色。
    /// </summary>
    public required Color ControlFillInputActive { get; init; }

    /// <summary>
    /// 获取轻量化（Subtle）控件空闲态透明填充色。
    /// </summary>
    public required Color SubtleFillTransparent { get; init; }

    /// <summary>
    /// 获取轻量化（Subtle）控件悬停态填充色。
    /// </summary>
    public required Color SubtleFillSecondary { get; init; }

    /// <summary>
    /// 获取轻量化（Subtle）控件按下态填充色。
    /// </summary>
    public required Color SubtleFillTertiary { get; init; }

    /// <summary>
    /// 获取控件默认边框描边色。
    /// </summary>
    public required Color ControlStrokeDefault { get; init; }

    /// <summary>
    /// 获取控件次级边框描边色（用于高光边或悬停描边）。
    /// </summary>
    public required Color ControlStrokeSecondary { get; init; }

    /// <summary>
    /// 获取卡片与表面容器的默认边框描边色。
    /// </summary>
    public required Color CardStrokeDefault { get; init; }

    /// <summary>
    /// 获取浮层、菜单与对话框的外框描边色。
    /// </summary>
    public required Color SurfaceStrokeFlyout { get; init; }

    /// <summary>
    /// 获取分隔线默认描边色。
    /// </summary>
    public required Color DividerStrokeDefault { get; init; }

    /// <summary>
    /// 获取主要文本前景色。
    /// </summary>
    public required Color TextFillPrimary { get; init; }

    /// <summary>
    /// 获取次要说明文本前景色。
    /// </summary>
    public required Color TextFillSecondary { get; init; }

    /// <summary>
    /// 获取三级提示或占位文本前景色。
    /// </summary>
    public required Color TextFillTertiary { get; init; }

    /// <summary>
    /// 获取禁用态文本前景色。
    /// </summary>
    public required Color TextFillDisabled { get; init; }

    /// <summary>
    /// 获取信息状态语义背景色。
    /// </summary>
    public required Color InfoBackground { get; init; }

    /// <summary>
    /// 获取信息状态语义强调色。
    /// </summary>
    public required Color InfoAccent { get; init; }

    /// <summary>
    /// 获取成功状态语义背景色。
    /// </summary>
    public required Color SuccessBackground { get; init; }

    /// <summary>
    /// 获取成功状态语义强调色。
    /// </summary>
    public required Color SuccessAccent { get; init; }

    /// <summary>
    /// 获取警告状态语义背景色。
    /// </summary>
    public required Color WarningBackground { get; init; }

    /// <summary>
    /// 获取警告状态语义强调色。
    /// </summary>
    public required Color WarningAccent { get; init; }

    /// <summary>
    /// 获取错误状态语义背景色。
    /// </summary>
    public required Color ErrorBackground { get; init; }

    /// <summary>
    /// 获取错误状态语义强调色。
    /// </summary>
    public required Color ErrorAccent { get; init; }

    /// <summary>
    /// 获取标准交互控件的圆角半径（4 DIP）。
    /// </summary>
    public required CornerRadius ControlCornerRadius { get; init; }

    /// <summary>
    /// 获取浮层、菜单与对话框的圆角半径（8 DIP）。
    /// </summary>
    public required CornerRadius OverlayCornerRadius { get; init; }

    /// <summary>
    /// 获取卡片与容器表面的圆角半径（8 DIP）。
    /// </summary>
    public required CornerRadius CardCornerRadius { get; init; }

    /// <summary>
    /// 获取浮层与弹出菜单的投影参数。
    /// </summary>
    public required BoxShadow FlyoutShadow { get; init; }

    /// <summary>
    /// 获取模态对话框的投影参数。
    /// </summary>
    public required BoxShadow DialogShadow { get; init; }

    /// <summary>
    /// 获取应用内亚克力背景高斯模糊标准差（逻辑像素）。
    /// </summary>
    public required double BackdropBlurSigma { get; init; }

    /// <summary>
    /// 创建 Fluent 2 深色主题令牌预设；传入自定义 <paramref name="accent"/> 时会自动派生强调色多态填充与高对比度前景文本色。
    /// </summary>
    public static FluentTokens CreateDark(Color? accent = null)
    {
        var accentPrimary = accent ?? DefaultDarkAccent;
        DeriveAccentColors(
            accentPrimary,
            out var accentSecondary,
            out var accentTertiary,
            out var selectionFill,
            out var textOnAccentPrimary,
            out var textOnAccentSecondary);

        return new()
        {
            Variant = ThemeVariant.Dark,
            AccentFillDefault = accentPrimary,
            AccentFillSecondary = accentSecondary,
            AccentFillTertiary = accentTertiary,
            AccentFillDisabled = Color.FromUInt32(0x28FFFFFF),
            AccentSelectionFill = selectionFill,
            TextOnAccentPrimary = textOnAccentPrimary,
            TextOnAccentSecondary = textOnAccentSecondary,
            SolidBackgroundFillBase = Color.FromUInt32(0xFF202020),
            SolidBackgroundFillSecondary = Color.FromUInt32(0xFF1C1C1C),
            LayerFillDefault = Color.FromUInt32(0x4C3A3A3A),
            CardBackgroundFillDefault = Color.FromUInt32(0x0DFFFFFF),
            CardBackgroundFillSecondary = Color.FromUInt32(0x08FFFFFF),
            FlyoutBackground = Color.FromUInt32(0xFF2C2C2C),
            AcrylicTintBackground = Color.FromUInt32(0xCC2C2C2C),
            ControlFillDefault = Color.FromUInt32(0x0FFFFFFF),
            ControlFillSecondary = Color.FromUInt32(0x15FFFFFF),
            ControlFillTertiary = Color.FromUInt32(0x08FFFFFF),
            ControlFillDisabled = Color.FromUInt32(0x0BFFFFFF),
            ControlFillInputActive = Color.FromUInt32(0xB31E1E1E),
            SubtleFillTransparent = Color.Transparent,
            SubtleFillSecondary = Color.FromUInt32(0x0FFFFFFF),
            SubtleFillTertiary = Color.FromUInt32(0x0AFFFFFF),
            ControlStrokeDefault = Color.FromUInt32(0x12FFFFFF),
            ControlStrokeSecondary = Color.FromUInt32(0x18FFFFFF),
            CardStrokeDefault = Color.FromUInt32(0x19000000),
            SurfaceStrokeFlyout = Color.FromUInt32(0x33000000),
            DividerStrokeDefault = Color.FromUInt32(0x15FFFFFF),
            TextFillPrimary = Color.FromUInt32(0xFFFFFFFF),
            TextFillSecondary = Color.FromUInt32(0xC5FFFFFF),
            TextFillTertiary = Color.FromUInt32(0x87FFFFFF),
            TextFillDisabled = Color.FromUInt32(0x5DFFFFFF),
            InfoBackground = Color.FromUInt32(0xFF272727),
            InfoAccent = DefaultDarkAccent,
            SuccessBackground = Color.FromUInt32(0xFF393D1B),
            SuccessAccent = Color.FromUInt32(0xFF6CCB5F),
            WarningBackground = Color.FromUInt32(0xFF433519),
            WarningAccent = Color.FromUInt32(0xFFFCE100),
            ErrorBackground = Color.FromUInt32(0xFF442726),
            ErrorAccent = Color.FromUInt32(0xFFFF99A4),
            ControlCornerRadius = new(4),
            OverlayCornerRadius = new(8),
            CardCornerRadius = new(8),
            FlyoutShadow = new(0, 8, 16, Color.FromUInt32(0x42000000)),
            DialogShadow = new(0, 16, 32, Color.FromUInt32(0x5E000000)),
            BackdropBlurSigma = 18.0,
        };
    }

    /// <summary>
    /// 创建 Fluent 2 浅色主题令牌预设；传入自定义 <paramref name="accent"/> 时会自动派生强调色多态填充与高对比度前景文本色。
    /// </summary>
    public static FluentTokens CreateLight(Color? accent = null)
    {
        var accentPrimary = accent ?? DefaultLightAccent;
        DeriveAccentColors(
            accentPrimary,
            out var accentSecondary,
            out var accentTertiary,
            out var selectionFill,
            out var textOnAccentPrimary,
            out var textOnAccentSecondary);

        return new()
        {
            Variant = ThemeVariant.Light,
            AccentFillDefault = accentPrimary,
            AccentFillSecondary = accentSecondary,
            AccentFillTertiary = accentTertiary,
            AccentFillDisabled = Color.FromUInt32(0x37000000),
            AccentSelectionFill = selectionFill,
            TextOnAccentPrimary = textOnAccentPrimary,
            TextOnAccentSecondary = textOnAccentSecondary,
            SolidBackgroundFillBase = Color.FromUInt32(0xFFF3F3F3),
            SolidBackgroundFillSecondary = Color.FromUInt32(0xFFEEEEEE),
            LayerFillDefault = Color.FromUInt32(0x80FFFFFF),
            CardBackgroundFillDefault = Color.FromUInt32(0xB3FFFFFF),
            CardBackgroundFillSecondary = Color.FromUInt32(0x80F6F6F6),
            FlyoutBackground = Color.FromUInt32(0xFFFCFCFC),
            AcrylicTintBackground = Color.FromUInt32(0xCCFCFCFC),
            ControlFillDefault = Color.FromUInt32(0xB3FFFFFF),
            ControlFillSecondary = Color.FromUInt32(0x80F9F9F9),
            ControlFillTertiary = Color.FromUInt32(0x4DF9F9F9),
            ControlFillDisabled = Color.FromUInt32(0x4DF9F9F9),
            ControlFillInputActive = Color.FromUInt32(0xFFFFFFFF),
            SubtleFillTransparent = Color.Transparent,
            SubtleFillSecondary = Color.FromUInt32(0x09000000),
            SubtleFillTertiary = Color.FromUInt32(0x06000000),
            ControlStrokeDefault = Color.FromUInt32(0x0F000000),
            ControlStrokeSecondary = Color.FromUInt32(0x29000000),
            CardStrokeDefault = Color.FromUInt32(0x0F000000),
            SurfaceStrokeFlyout = Color.FromUInt32(0x0F000000),
            DividerStrokeDefault = Color.FromUInt32(0x0F000000),
            TextFillPrimary = Color.FromUInt32(0xE4000000),
            TextFillSecondary = Color.FromUInt32(0x9E000000),
            TextFillTertiary = Color.FromUInt32(0x72000000),
            TextFillDisabled = Color.FromUInt32(0x5C000000),
            InfoBackground = Color.FromUInt32(0xFFF4F4F4),
            InfoAccent = DefaultLightAccent,
            SuccessBackground = Color.FromUInt32(0xFFDFF6DD),
            SuccessAccent = Color.FromUInt32(0xFF0F7B0F),
            WarningBackground = Color.FromUInt32(0xFFFFF4CE),
            WarningAccent = Color.FromUInt32(0xFF9D5D00),
            ErrorBackground = Color.FromUInt32(0xFFFDE7E9),
            ErrorAccent = Color.FromUInt32(0xFFC42B1C),
            ControlCornerRadius = new(4),
            OverlayCornerRadius = new(8),
            CardCornerRadius = new(8),
            FlyoutShadow = new(0, 8, 16, Color.FromUInt32(0x24000000)),
            DialogShadow = new(0, 16, 32, Color.FromUInt32(0x30000000)),
            BackdropBlurSigma = 18.0,
        };
    }

    /// <summary>
    /// 创建标准控件的 1px 顶部微高光立体边框渐变画刷（深色模式顶部微亮、浅色模式底部微暗）。
    /// </summary>
    public LinearGradientBrush CreateControlElevationBorderBrush()
    {
        LinearGradientBrush brush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(0, 1),
        };

        if (Variant is ThemeVariant.Dark)
        {
            brush.GradientStops.Add(new(ControlStrokeSecondary, 0.0));
            brush.GradientStops.Add(new(ControlStrokeDefault, 0.08));
            brush.GradientStops.Add(new(ControlStrokeDefault, 1.0));
        }
        else
        {
            brush.GradientStops.Add(new(ControlStrokeDefault, 0.0));
            brush.GradientStops.Add(new(ControlStrokeDefault, 0.90));
            brush.GradientStops.Add(new(ControlStrokeSecondary, 1.0));
        }

        return brush;
    }

    /// <summary>
    /// 创建强调色控件的 1px 立体高光边框渐变画刷（顶部柔和白光、底部微阴影）。
    /// </summary>
    public LinearGradientBrush CreateAccentControlElevationBorderBrush()
    {
        LinearGradientBrush brush = new()
        {
            StartPoint = new(0, 0),
            EndPoint = new(0, 1),
        };

        var bottomShadow = Variant is ThemeVariant.Dark
            ? Color.FromUInt32(0x24000000)
            : Color.FromUInt32(0x66000000);

        brush.GradientStops.Add(new(Color.FromUInt32(0x14FFFFFF), 0.0));
        brush.GradientStops.Add(new(Color.FromUInt32(0x14FFFFFF), 0.90));
        brush.GradientStops.Add(new(bottomShadow, 1.0));
        return brush;
    }

    /// <summary>
    /// 将当前 Fluent 2 令牌映射为通用的 <see cref="ThemePalette"/>，以便与核心框架的 <see cref="ThemeManager"/> 互操作。
    /// </summary>
    public ThemePalette ToThemePalette()
        => new()
        {
            Variant = Variant,
            WindowBackground = SolidBackgroundFillBase,
            SurfaceBackground = LayerFillDefault,
            CardBackground = CardBackgroundFillDefault,
            PrimaryAccent = AccentFillDefault,
            BorderBrush = ControlStrokeDefault,
            TextPrimary = TextFillPrimary,
            TextSecondary = TextFillSecondary,
            ControlHover = ControlFillSecondary,
            ControlPressed = ControlFillTertiary,
            ControlDisabled = ControlFillDisabled,
        };

    /// <summary>
    /// 将当前 Fluent 2 令牌与对应的通用语义调色板键值写入目标 <see cref="ResourceDictionary"/>。
    /// </summary>
    public void PopulateResources(ResourceDictionary target)
    {
        ToThemePalette().PopulateResources(target);

        target[nameof(Variant)] = Variant;
        target[nameof(AccentFillDefault)] = AccentFillDefault;
        target[nameof(AccentFillSecondary)] = AccentFillSecondary;
        target[nameof(AccentFillTertiary)] = AccentFillTertiary;
        target[nameof(AccentFillDisabled)] = AccentFillDisabled;
        target[nameof(AccentSelectionFill)] = AccentSelectionFill;
        target[nameof(TextOnAccentPrimary)] = TextOnAccentPrimary;
        target[nameof(TextOnAccentSecondary)] = TextOnAccentSecondary;

        target[nameof(SolidBackgroundFillBase)] = SolidBackgroundFillBase;
        target[nameof(SolidBackgroundFillSecondary)] = SolidBackgroundFillSecondary;
        target[nameof(LayerFillDefault)] = LayerFillDefault;
        target[nameof(CardBackgroundFillDefault)] = CardBackgroundFillDefault;
        target[nameof(CardBackgroundFillSecondary)] = CardBackgroundFillSecondary;
        target[nameof(FlyoutBackground)] = FlyoutBackground;
        target[nameof(AcrylicTintBackground)] = AcrylicTintBackground;

        target[nameof(ControlFillDefault)] = ControlFillDefault;
        target[nameof(ControlFillSecondary)] = ControlFillSecondary;
        target[nameof(ControlFillTertiary)] = ControlFillTertiary;
        target[nameof(ControlFillDisabled)] = ControlFillDisabled;
        target[nameof(ControlFillInputActive)] = ControlFillInputActive;
        target[nameof(SubtleFillTransparent)] = SubtleFillTransparent;
        target[nameof(SubtleFillSecondary)] = SubtleFillSecondary;
        target[nameof(SubtleFillTertiary)] = SubtleFillTertiary;

        target[nameof(ControlStrokeDefault)] = ControlStrokeDefault;
        target[nameof(ControlStrokeSecondary)] = ControlStrokeSecondary;
        target[nameof(CardStrokeDefault)] = CardStrokeDefault;
        target[nameof(SurfaceStrokeFlyout)] = SurfaceStrokeFlyout;
        target[nameof(DividerStrokeDefault)] = DividerStrokeDefault;
        target["ControlElevationBorderBrush"] = CreateControlElevationBorderBrush();
        target["AccentControlElevationBorderBrush"] = CreateAccentControlElevationBorderBrush();

        target[nameof(TextFillPrimary)] = TextFillPrimary;
        target[nameof(TextFillSecondary)] = TextFillSecondary;
        target[nameof(TextFillTertiary)] = TextFillTertiary;
        target[nameof(TextFillDisabled)] = TextFillDisabled;

        target[nameof(InfoBackground)] = InfoBackground;
        target[nameof(InfoAccent)] = InfoAccent;
        target[nameof(SuccessBackground)] = SuccessBackground;
        target[nameof(SuccessAccent)] = SuccessAccent;
        target[nameof(WarningBackground)] = WarningBackground;
        target[nameof(WarningAccent)] = WarningAccent;
        target[nameof(ErrorBackground)] = ErrorBackground;
        target[nameof(ErrorAccent)] = ErrorAccent;

        target[nameof(ControlCornerRadius)] = ControlCornerRadius;
        target[nameof(OverlayCornerRadius)] = OverlayCornerRadius;
        target[nameof(CardCornerRadius)] = CardCornerRadius;
        target[nameof(FlyoutShadow)] = FlyoutShadow;
        target[nameof(DialogShadow)] = DialogShadow;
        target[nameof(BackdropBlurSigma)] = BackdropBlurSigma;
    }

    private static void DeriveAccentColors(
        Color accent,
        out Color secondary,
        out Color tertiary,
        out Color selectionFill,
        out Color textOnAccentPrimary,
        out Color textOnAccentSecondary)
    {
        secondary = ScaleAlpha(accent, 0.90);
        tertiary = ScaleAlpha(accent, 0.80);
        selectionFill = ScaleAlpha(accent, 0.40);

        double luminance = ComputeRelativeLuminance(accent);
        if (luminance > 0.45)
        {
            textOnAccentPrimary = Color.Black;
            textOnAccentSecondary = Color.FromUInt32(0x80000000);
        }
        else
        {
            textOnAccentPrimary = Color.White;
            textOnAccentSecondary = Color.FromUInt32(0xB3FFFFFF);
        }
    }

    private static Color ScaleAlpha(Color color, double factor)
    {
        byte alpha = (byte)Math.Clamp(Math.Round(color.A * factor), 0, 255);
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    private static double ComputeRelativeLuminance(Color color)
    {
        double r = LinearizeChannel(color.R / 255.0);
        double g = LinearizeChannel(color.G / 255.0);
        double b = LinearizeChannel(color.B / 255.0);
        return (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
    }

    private static double LinearizeChannel(double channel)
        => channel <= 0.03928
            ? channel / 12.92
            : Math.Pow((channel + 0.055) / 1.055, 2.4);
}