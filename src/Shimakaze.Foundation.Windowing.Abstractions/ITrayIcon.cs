using System;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 表示系统托盘（通知区域）图标接口。
/// </summary>
public interface ITrayIcon : IDisposable
{
    /// <summary>
    /// 获取或设置托盘图标的悬停提示文本。
    /// </summary>
    string Tooltip { get; set; }

    /// <summary>
    /// 获取或设置一个值，指示托盘图标是否可见。
    /// </summary>
    bool IsVisible { get; set; }

    /// <summary>
    /// 设置托盘图标的图像（RGBA32 像素数据）。
    /// </summary>
    /// <param name="rgbaData">
    /// RGBA32 格式的像素字节数据（长度应为 <c>width * height * 4</c>）。
    /// </param>
    /// <param name="width">
    /// 图标宽度（像素）。
    /// </param>
    /// <param name="height">
    /// 图标高度（像素）。
    /// </param>
    void SetIcon(ReadOnlySpan<byte> rgbaData, int width, int height);

    /// <summary>
    /// 当用户左键点击托盘图标时发生。
    /// </summary>
    event EventHandler? Clicked;

    /// <summary>
    /// 当用户右键点击托盘图标时发生。
    /// </summary>
    event EventHandler? RightClicked;
}