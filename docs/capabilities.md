# 平台能力与已知差异

本文档汇总各后端通过 `Application.Capabilities` 与 `Window.Capabilities` 暴露的能力支持情况及已知平台差异。

## 应用级能力（`ApplicationCapabilities`）

| 能力 | Windows | macOS | GNU/Wayland/Linux | GNU/X/Linux |
|---|---|---|---|---|
| `Clipboard` | 支持 | 支持 | 视合成器协议（动态探测） | 支持 |
| `FileDialog` | 支持 | 支持 | 经 `libdbus-1.so.3` / XDG Portal（动态探测） | 经 `libdbus-1.so.3` / XDG Portal（动态探测） |
| `MessageBox` | 支持 | 支持 | 经 `libdbus-1.so.3` / XDG Portal（动态探测） | 经 `libdbus-1.so.3` / XDG Portal（动态探测） |
| `TrayIcon` | 支持 | 支持 | 经 `libdbus-1.so.3` / SNI（动态探测） | 经 `libdbus-1.so.3` / SNI（动态探测） |
| `GlobalHotkey` | 支持 | 支持 | 经 `libdbus-1.so.3` / XDG Portal（动态探测） | 支持 |
| `SystemTheme` | 支持 | 支持 | 经 `libdbus-1.so.3` / XDG Portal（动态探测） | 经 `libdbus-1.so.3` / XDG Portal（动态探测） |
| `Monitors` | 支持 | 支持 | 视合成器协议（动态探测） | 支持 |

## 窗口级能力（`WindowCapabilities`）

| 能力 | Windows | macOS | GNU/Wayland/Linux | GNU/X/Linux |
|---|---|---|---|---|
| `Location` | 支持 | 支持 | 不支持（协议限制） | 支持 |
| `Opacity` | 支持 | 支持 | 不支持 | 支持 |
| `TopMost` | 支持 | 支持 | 不支持 | 支持 |
| `Borderless` | 支持 | 支持 | 视合成器协议 | 支持 |
| `Fullscreen` | 支持 | 支持 | 支持 | 支持 |
| `MinMaxSize` | 支持 | 支持 | 支持 | 支持 |
| `Icon` | 支持 | 支持（见下方说明） | 不支持 | 支持 |
| `CustomCursor` | 支持 | 支持 | 视合成器协议 | 支持 |
| `MouseCapture` | 支持 | 支持 | 不支持 | 支持 |
| `Ime` | 支持（TSF） | 支持 | 视合成器 / D-Bus 环境 | 支持 |
| `FileDrop` | 支持 | 支持 | 视合成器协议 | 支持 |

## 已知差异与注意事项

- **Windows**：
  - `Win32Window` 通过 `GetDpiForWindow` 实现 Per-Monitor DPI 缩放；不支持该 API 的旧版系统会自动回退到 `96 DPI`（`1.0f`）。
  - TSF 输入法基于 `CsWin32`（`NativeMethods.json` `"allowMarshaling": false`）与 `ComWrappers` 实现，兼容 NativeAOT 与零运行时封送。
  - 文件/文件夹对话框运行在专用 STA 线程中。
- **macOS**：
  - `CocoaWindow.SetIcon` 修改的是整个应用程序的 Dock 图标，而非单个窗口图标。
  - `CocoaWindow` 创建内容视图时会自动加载 `QuartzCore` 并绑定 `CAMetalLayer`，通过 `CocoaNativeHandle.MetalLayer` 供图形后端直接使用。
  - `CocoaWindow` 依赖 AppKit/Carbon，相关运行时行为需在 macOS 实机验证。
- **GNU/Wayland/Linux**：
  - `libwayland-client.so.0` 采用延迟探测加载，缺失时可自动回退到 X11 后端。
  - Wayland 协议不允许客户端自由定位窗口（`Location`）或设置全局置顶（`TopMost`）。
  - 内部 `wl_shm` 占位缓冲区采用双槽位偏移交替写入，避免覆盖合成器尚未释放的帧。
- **GNU/X/Linux**：
  - 主循环通过 `eventfd` + `poll` 实现跨线程立即唤醒（不可用时回退轮询）。
  - 剪贴板、窗口属性、拖放等功能依赖 X11 原子与桌面环境实现。
- **剪贴板通用语义**：
  - 连续调用 `SetText` 与 `SetHtml` 会替换剪贴板内容；如需多格式共存，请使用 `SetHtml(html, text)`、`SetImage(data, mediaType, text)` 或 `SetPayloads(...)` 一次性写入。

## 图形表面与 Dawn 后端（`Shimakaze.Foundation.Graphics`）

| 窗口后端 | 原生句柄类型 | Dawn 表面来源 |
|---|---|---|
| Windows（Win32） | `Win32NativeHandle`（`Hwnd`、`Hinstance`） | `SurfaceSourceWindowsHWND` |
| macOS（Cocoa） | `CocoaNativeHandle`（`NsWindow`、`NsView`、`MetalLayer`） | `SurfaceSourceMetalLayer` |
| GNU/Wayland/Linux | `WaylandNativeHandle`（`Display`、`Surface`） | `SurfaceSourceWaylandSurface` |
| GNU/X/Linux | `X11NativeHandle`（`Display`、`Window`、`Screen`） | `SurfaceSourceXlibWindow` |

- **渲染管线自动适配**：若当前 `libSkiaSharp` 编译了 Graphite Dawn 后端，则直接通过 `SKGraphiteContext.CreateDawn` 渲染到交换链纹理；否则自动采用 Skia 光栅画布 + Dawn 纹理上传与 WGSL 全屏着色器流水线呈现。
- **呈现模式**：支持 `Fifo`、`Mailbox`、`Immediate` 运行时动态切换；若驱动不支持所选模式会自动回退到 `Fifo`，可通过 `DawnWindowSurface.ActualPresentMode` 查询实际生效模式。
