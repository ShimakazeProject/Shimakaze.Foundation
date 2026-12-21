using System;

using Shimakaze.Foundation.Windowing.Cocoa;
using Shimakaze.Foundation.Windowing.Wayland;
using Shimakaze.Foundation.Windowing.Win32;
using Shimakaze.Foundation.Windowing.X;

namespace Shimakaze.Foundation.Windowing;

/// <summary>
/// 提供 <see cref="Application"/> 的跨平台后端自动注册扩展方法。
/// </summary>
public static class ApplicationExtensions
{
    extension(Application)
    {
        /// <summary>
        /// 按当前运行环境或指定的首选后端，向 <see cref="WindowingPlatform"/> 注册窗口平台后端。
        /// </summary>
        /// <param name="preferredBackend">
        /// 首选窗口平台后端；默认为 <see cref="WindowingBackend.Auto"/>，按当前操作系统自动注册默认后端。
        /// </param>
        public static void Initialize(WindowingBackend preferredBackend = WindowingBackend.Auto)
        {
            switch (preferredBackend)
            {
                case WindowingBackend.Win32:
                    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
                        Win32Application.Initialize();
                    break;

                case WindowingBackend.Cocoa:
                    if (OperatingSystem.IsMacOS())
                        CocoaApplication.Initialize();
                    break;

                case WindowingBackend.X11:
                    if (OperatingSystem.IsLinux())
                        XApplication.Initialize();
                    break;

                case WindowingBackend.Wayland:
                    if (OperatingSystem.IsLinux())
                        WaylandApplication.Initialize();
                    break;

                case WindowingBackend.Auto:
                default:
                    if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
                    {
                        Win32Application.Initialize();
                    }
                    else if (OperatingSystem.IsMacOS())
                    {
                        CocoaApplication.Initialize();
                    }
                    else if (OperatingSystem.IsLinux())
                    {
                        WaylandApplication.Initialize();
                        XApplication.Initialize();
                    }

                    break;
            }
        }
    }
}