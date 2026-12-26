using System;
using System.Threading;

using Shimakaze.Foundation.Media;

namespace Shimakaze.Foundation.Styling;

/// <summary>
/// 指定应用程序主题的明暗变体。
/// </summary>
public enum ThemeVariant : byte
{
    /// <summary>
    /// 深色主题变体。
    /// </summary>
    Dark = 0,

    /// <summary>
    /// 浅色主题变体。
    /// </summary>
    Light = 1,
}

/// <summary>
/// 定义主题调色板的标准语义色板，并提供内置深色与浅色预设。
/// </summary>
public sealed record class ThemePalette
{
    /// <summary>
    /// 内置深色主题预设。
    /// </summary>
    public static ThemePalette Dark { get; } = new()
    {
        Variant = ThemeVariant.Dark,
        WindowBackground = Color.FromUInt32(0xFF202020),
        SurfaceBackground = Color.FromUInt32(0xFF2C2C2C),
        CardBackground = Color.FromUInt32(0xFF343434),
        PrimaryAccent = Color.FromUInt32(0xFF0078D4),
        BorderBrush = Color.FromUInt32(0xFF484848),
        TextPrimary = Color.FromUInt32(0xFFFFFFFF),
        TextSecondary = Color.FromUInt32(0xFFA0A0A0),
        ControlHover = Color.FromUInt32(0xFF383838),
        ControlPressed = Color.FromUInt32(0xFF005A9E),
        ControlDisabled = Color.FromUInt32(0xFF484848),
    };

    /// <summary>
    /// 内置浅色主题预设。
    /// </summary>
    public static ThemePalette Light { get; } = new()
    {
        Variant = ThemeVariant.Light,
        WindowBackground = Color.FromUInt32(0xFFF3F3F3),
        SurfaceBackground = Color.FromUInt32(0xFFFFFFFF),
        CardBackground = Color.FromUInt32(0xFFF9F9F9),
        PrimaryAccent = Color.FromUInt32(0xFF0078D4),
        BorderBrush = Color.FromUInt32(0xFFD4D4D4),
        TextPrimary = Color.FromUInt32(0xFF202020),
        TextSecondary = Color.FromUInt32(0xFF616161),
        ControlHover = Color.FromUInt32(0xFFE8E8E8),
        ControlPressed = Color.FromUInt32(0xFFDCDCDC),
        ControlDisabled = Color.FromUInt32(0xFFE5E5E5),
    };

    /// <summary>
    /// 获取当前调色板所属的明暗主题变体。
    /// </summary>
    public required ThemeVariant Variant { get; init; }

    /// <summary>
    /// 获取窗口背景色。
    /// </summary>
    public required Color WindowBackground { get; init; }

    /// <summary>
    /// 获取主表面容器背景色。
    /// </summary>
    public required Color SurfaceBackground { get; init; }

    /// <summary>
    /// 获取卡片与次级分组容器背景色。
    /// </summary>
    public required Color CardBackground { get; init; }

    /// <summary>
    /// 获取主强调色（用于高亮按钮、焦点与选中态）。
    /// </summary>
    public required Color PrimaryAccent { get; init; }

    /// <summary>
    /// 获取通用边框描边色。
    /// </summary>
    public required Color BorderBrush { get; init; }

    /// <summary>
    /// 获取主要文本前景色。
    /// </summary>
    public required Color TextPrimary { get; init; }

    /// <summary>
    /// 获取次要说明文本前景色。
    /// </summary>
    public required Color TextSecondary { get; init; }

    /// <summary>
    /// 获取控件悬停态背景色。
    /// </summary>
    public required Color ControlHover { get; init; }

    /// <summary>
    /// 获取控件按下态背景色。
    /// </summary>
    public required Color ControlPressed { get; init; }

    /// <summary>
    /// 获取控件禁用态背景色。
    /// </summary>
    public required Color ControlDisabled { get; init; }

    /// <summary>
    /// 将当前调色板的所有语义颜色写入指定的 <see cref="ResourceDictionary"/>。
    /// </summary>
    public void PopulateResources(ResourceDictionary target)
    {
        target[nameof(WindowBackground)] = WindowBackground;
        target[nameof(SurfaceBackground)] = SurfaceBackground;
        target[nameof(CardBackground)] = CardBackground;
        target[nameof(PrimaryAccent)] = PrimaryAccent;
        target[nameof(BorderBrush)] = BorderBrush;
        target[nameof(TextPrimary)] = TextPrimary;
        target[nameof(TextSecondary)] = TextSecondary;
        target[nameof(ControlHover)] = ControlHover;
        target[nameof(ControlPressed)] = ControlPressed;
        target[nameof(ControlDisabled)] = ControlDisabled;
    }

    /// <summary>
    /// 创建包含当前调色板全部语义颜色的新 <see cref="ResourceDictionary"/>。
    /// </summary>
    public ResourceDictionary ToResourceDictionary()
    {
        ResourceDictionary dictionary = [];
        PopulateResources(dictionary);
        return dictionary;
    }
}

/// <summary>
/// 为 <see cref="ThemeManager.ThemeChanged"/> 事件提供主题切换前后的调色板信息。
/// </summary>
/// <param name="oldTheme">切换前的主题调色板。</param>
/// <param name="newTheme">切换后的主题调色板。</param>
public sealed class ThemeChangedEventArgs(ThemePalette oldTheme, ThemePalette newTheme) : EventArgs
{
    /// <summary>
    /// 获取切换前的主题调色板。
    /// </summary>
    public ThemePalette OldTheme { get; } = oldTheme;

    /// <summary>
    /// 获取切换后的主题调色板。
    /// </summary>
    public ThemePalette NewTheme { get; } = newTheme;
}

/// <summary>
/// 管理全局当前主题调色板与主题资源字典，并在主题切换时广播变更通知。
/// </summary>
public static class ThemeManager
{
    private static readonly Lock SyncLock = new();

    /// <summary>
    /// 当 <see cref="CurrentTheme"/> 发生切换时发生。
    /// </summary>
    public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    /// <summary>
    /// 获取随当前主题自动同步的全局语义资源字典。
    /// </summary>
    public static ResourceDictionary ThemeResources { get; } = ThemePalette.Dark.ToResourceDictionary();

    /// <summary>
    /// 获取当前主题的明暗变体。
    /// </summary>
    public static ThemeVariant CurrentVariant => CurrentTheme.Variant;

    /// <summary>
    /// 获取或设置当前全局主题调色板；设置新主题时会同步更新 <see cref="ThemeResources"/> 并触发 <see cref="ThemeChanged"/>。
    /// </summary>
    public static ThemePalette CurrentTheme
    {
        get
        {
            using (SyncLock.EnterScope())
                return field;
        }
        set
        {
            ThemePalette oldTheme;
            using (SyncLock.EnterScope())
            {
                if (Equals(field, value))
                    return;

                oldTheme = field;
                field = value;
            }

            value.PopulateResources(ThemeResources);
            ThemeChanged?.Invoke(null, new(oldTheme, value));
        }
    } = ThemePalette.Dark;

    /// <summary>
    /// 按明暗变体快速切换至内置的 <see cref="ThemePalette.Dark"/> 或 <see cref="ThemePalette.Light"/> 预设。
    /// </summary>
    public static void SetTheme(ThemeVariant variant)
        => CurrentTheme = variant is ThemeVariant.Light
            ? ThemePalette.Light
            : ThemePalette.Dark;
}