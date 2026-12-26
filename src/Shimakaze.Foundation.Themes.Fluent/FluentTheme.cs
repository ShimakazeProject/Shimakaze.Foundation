using System;
using System.Threading;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Media;
using Shimakaze.Foundation.Styling;
using Shimakaze.Foundation.Themes.Fluent.Styles;

namespace Shimakaze.Foundation.Themes.Fluent;

/// <summary>
/// 提供 Fluent 2 主题的全局状态管理、动态明暗/强调色切换以及窗口级样式挂载门面。
/// </summary>
public static class FluentTheme
{
    private static readonly Lock SyncLock = new();
    private static ThemeVariant s_currentVariant = ThemeVariant.Dark;
    private static Color? s_customAccent;
    private static FluentTokens s_currentTokens;
    private static StyleCollection s_currentStyles;

    static FluentTheme()
    {
        s_currentTokens = FluentTokens.CreateDark();
        s_currentStyles = FluentControlStyles.CreateStyles(s_currentTokens);
        Resources = [];
        s_currentTokens.PopulateResources(Resources);
    }

    /// <summary>
    /// 当 Fluent 2 主题变体或强调色发生变更并生成新令牌时发生。
    /// </summary>
    public static event EventHandler<FluentTokens>? ThemeChanged;

    /// <summary>
    /// 获取当前激活的明暗主题变体。
    /// </summary>
    public static ThemeVariant CurrentVariant
    {
        get
        {
            using (SyncLock.EnterScope())
                return s_currentVariant;
        }
    }

    /// <summary>
    /// 获取当前生效的强调色。
    /// </summary>
    public static Color AccentColor
    {
        get
        {
            using (SyncLock.EnterScope())
                return s_currentTokens.AccentFillDefault;
        }
    }

    /// <summary>
    /// 获取当前生效的不可变 Fluent 2 视觉令牌集合。
    /// </summary>
    public static FluentTokens CurrentTokens
    {
        get
        {
            using (SyncLock.EnterScope())
                return s_currentTokens;
        }
    }

    /// <summary>
    /// 获取随当前 Fluent 2 主题自动同步的资源字典。
    /// </summary>
    public static ResourceDictionary Resources { get; }

    /// <summary>
    /// 将 Fluent 2 主题样式挂载到指定窗口，同步窗口背景色与全局 <see cref="ThemeManager.CurrentTheme"/>，
    /// 并在后续调用 <see cref="SetTheme(ThemeVariant)"/> 或 <see cref="SetAccentColor(Color)"/> 时自动重新应用样式与背景。
    /// </summary>
    public static IDisposable Apply(
        Window window,
        ThemeVariant variant = ThemeVariant.Dark,
        Color? accentColor = null)
    {
        if (accentColor is { } explicitAccent)
            SetTheme(variant, explicitAccent);
        else
            SetTheme(variant);

        FluentTokens tokens;
        StyleCollection styles;
        using (SyncLock.EnterScope())
        {
            tokens = s_currentTokens;
            styles = s_currentStyles;
        }

        ThemeManager.CurrentTheme = tokens.ToThemePalette();
        return new FluentThemeScope(window, tokens, styles);
    }

    /// <summary>
    /// 切换全局 Fluent 2 明暗主题变体；若此前未显式指定自定义强调色，则自动切换至目标变体的默认强调色。
    /// </summary>
    public static void SetTheme(ThemeVariant variant)
    {
        FluentTokens? updatedTokens = null;

        using (SyncLock.EnterScope())
        {
            if (s_currentVariant != variant)
            {
                s_currentVariant = variant;
                updatedTokens = BuildTokensLocked(variant, s_customAccent);
                s_currentTokens = updatedTokens;
                s_currentStyles = FluentControlStyles.CreateStyles(updatedTokens);
            }
        }

        if (updatedTokens is not null)
            BroadcastThemeChange(updatedTokens);
    }

    /// <summary>
    /// 更新全局 Fluent 2 强调色，自动重新派生多态填充与高对比度文本色并通知已挂载窗口刷新。
    /// </summary>
    public static void SetAccentColor(Color accentColor)
    {
        FluentTokens? updatedTokens = null;

        using (SyncLock.EnterScope())
        {
            if (s_customAccent != accentColor
                || s_currentTokens.AccentFillDefault != accentColor)
            {
                s_customAccent = accentColor;
                updatedTokens = BuildTokensLocked(s_currentVariant, accentColor);
                s_currentTokens = updatedTokens;
                s_currentStyles = FluentControlStyles.CreateStyles(updatedTokens);
            }
        }

        if (updatedTokens is not null)
            BroadcastThemeChange(updatedTokens);
    }

    /// <summary>
    /// 同时切换全局 Fluent 2 明暗主题变体与强调色，仅触发一次样式重建与通知。
    /// </summary>
    public static void SetTheme(ThemeVariant variant, Color accentColor)
    {
        FluentTokens? updatedTokens = null;

        using (SyncLock.EnterScope())
        {
            if (s_currentVariant != variant
                || s_customAccent != accentColor
                || s_currentTokens.AccentFillDefault != accentColor)
            {
                s_currentVariant = variant;
                s_customAccent = accentColor;
                updatedTokens = BuildTokensLocked(variant, accentColor);
                s_currentTokens = updatedTokens;
                s_currentStyles = FluentControlStyles.CreateStyles(updatedTokens);
            }
        }

        if (updatedTokens is not null)
            BroadcastThemeChange(updatedTokens);
    }

    private static FluentTokens BuildTokensLocked(ThemeVariant variant, Color? accent)
        => variant is ThemeVariant.Light
            ? FluentTokens.CreateLight(accent)
            : FluentTokens.CreateDark(accent);

    private static StyleCollection GetCurrentStyles()
    {
        using (SyncLock.EnterScope())
            return s_currentStyles;
    }

    private static void BroadcastThemeChange(FluentTokens tokens)
    {
        tokens.PopulateResources(Resources);
        ThemeManager.CurrentTheme = tokens.ToThemePalette();
        ThemeChanged?.Invoke(null, tokens);
    }

    private sealed class FluentThemeScope : IDisposable
    {
        private readonly Window _window;
        private StyleScope? _styleScope;
        private bool _disposed;

        public FluentThemeScope(Window window, FluentTokens tokens, StyleCollection styles)
        {
            _window = window;
            _window.Background = tokens.SolidBackgroundFillBase;
            _styleScope = StyleEngine.Attach(_window, styles);
            _window.Closed += OnWindowClosed;
            ThemeChanged += OnThemeChanged;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            ThemeChanged -= OnThemeChanged;
            _window.Closed -= OnWindowClosed;
            _styleScope?.Dispose();
            _styleScope = null;
        }

        private void OnThemeChanged(object? sender, FluentTokens tokens)
        {
            if (_disposed)
                return;

            var styles = GetCurrentStyles();
            _styleScope?.Dispose();
            _window.Background = tokens.SolidBackgroundFillBase;
            _styleScope = StyleEngine.Attach(_window, styles);
        }

        private void OnWindowClosed(object? sender, EventArgs e) => Dispose();
    }
}