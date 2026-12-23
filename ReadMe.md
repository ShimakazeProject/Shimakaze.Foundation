# Shimakaze.Foundation

面向 **.NET 11** 的跨平台窗口与图形基础抽象库，原生支持 **NativeAOT** 与 **零运行时封送（`DisableRuntimeMarshalling`）**，通过运行时平台探测实现一次编写、处处运行（WORA）。

---

## 使用

### 特性

- **窗口与多显示器**：`Application`、`Window`、逻辑坐标与 DPI 缩放、最小/最大尺寸、透明度、窗口状态、图标、自定义光标与文件拖放。
- **输入与 IME**：键盘/鼠标/原始输入；Windows 基于 `CsWin32` + `ComWrappers` 实现 TSF，Linux 集成 XDG/IBus，macOS 接入 AppKit/Carbon。
- **多格式剪贴板**：`IClipboard` 以 `GetPayloads()`、`GetPayload(string mediaType)`、`SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads)` 为核心原语；`SetText`、`SetHtml`、`SetImage` 通过接口默认实现复用 `SetPayloads`，支持多格式共存。
- **桌面集成**：文件/文件夹选择器、消息框、系统主题监听、系统托盘、桌面通知与全局热键。
- **图形与绘制**：`IGraphicsSurface` / `IGraphicsFrame` 基于 `SkiaSharp` 与 `SkiaSharp.HarfBuzz` 提供 2D 矢量与复杂文本塑形绘制能力；`Shimakaze.Foundation.Graphics.Windowing` 通过 Google Dawn（`WebGPUSharp`）对接各平台原生窗口句柄（Win32 `HWND`、macOS `CAMetalLayer`、Wayland `wl_surface`、X11 `Window`），支持 `Fifo` / `Mailbox` / `Immediate` 呈现模式动态切换与独立渲染线程驱动。
- **调度**：内置 `Dispatcher`、无锁原子实现的 `DispatcherTimer` 与 `DispatcherSynchronizationContext`。
- **AOT 与零封送**：全库启用 `IsAotCompatible` 与 `DisableRuntimeMarshalling`，原生库采用延迟加载（`NativeLibrary.TryLoad`）。

### 支持的目标平台

最低操作系统版本以 .NET 11 官方支持矩阵为准（代码中对旧版 API 的版本判断仅用于回退，不代表支持 Windows XP 等未受 .NET 11 支持的系统）：

- **Windows**
- **macOS**
- **GNU/Wayland/Linux**
  - `libdbus-1.so.3`
  - `libwayland-client.so.0`（延迟加载，缺失时自动回退）
  - `libfontconfig.so.1`
  - `libfreetype.so.6`
- **GNU/X/Linux**
  - `libdbus-1.so.3`
  - `libX11.so.6`
  - `libXcursor.so.1`
  - `libXrandr.so.2`
- **GNU/Linux 图形后端（`Shimakaze.Foundation.Graphics` / Dawn + SkiaSharp）**
  - `libfontconfig.so.1`（`SkiaSharp.NativeAssets.Linux`）
  - `libstdc++.so.6`（`SkiaSharp.NativeAssets.Linux` / `HarfBuzzSharp.NativeAssets.Linux`）
  - `libc++.so.1`（Dawn）
  - `libc++abi.so.1`（Dawn）
  - `libunwind.so.1`（LLVM `libunwind`，Dawn）
  - `libvulkan.so.1` 及对应 GPU / Mesa Vulkan 驱动（Dawn，WSL2/WSLg 建议安装 `mesa-vulkan-drivers`）

各平台能力支持矩阵与已知差异见 [docs/capabilities.md](docs/capabilities.md)。

### 快速开始

```csharp
using Shimakaze.Foundation.Windowing;

Application.Initialize();

using var app = Application.Create();
using var window = app.CreateWindow();
window.Title = "Shimakaze.Foundation 示例";
window.Size = new(960, 640);

app.Clipboard.SetHtml("<b>Hello HTML</b>", "Hello from Shimakaze.Foundation!");

window.Show();
app.Run(window);
```

窗口示例见 `example/Shimakaze.Foundation.Windowing.Example/Program.cs`，图形绘制示例见 `example/Shimakaze.Foundation.Graphics.Example/Program.cs`（默认 60 FPS，`F1` 切换 60 帧锁，`F2` 切换 `Fifo` / `Mailbox` / `Immediate`），两者均可通过命令行参数指定窗口后端（`win32`、`cocoa`、`wayland`、`x11`）。

---

## 开发

### 环境要求

- **.NET SDK 11.0**（见 `global.json`）

### 项目结构

| 项目 | 说明 |
|---|---|
| `Shimakaze.Foundation.Windowing.Abstractions` | 跨平台窗口接口与基类 |
| `Shimakaze.Foundation.Windowing.Win32` | Windows 后端（`CsWin32` + `NativeMethods.json` + `ComWrappers`） |
| `Shimakaze.Foundation.Windowing.Cocoa` | macOS 后端（Objective-C Runtime / AppKit / QuartzCore / Carbon） |
| `Shimakaze.Foundation.Windowing.Linux.Common` | Linux 公共组件（`libdbus`、XDG Portal、托盘、通知、全局热键） |
| `Shimakaze.Foundation.Windowing.X` | GNU/X/Linux 后端 |
| `Shimakaze.Foundation.Windowing.Wayland` | GNU/Wayland/Linux 后端 |
| `Shimakaze.Foundation.Windowing` | 窗口聚合门面 |
| `Shimakaze.Foundation.Graphics.Abstractions` | 跨平台绘图契约（`SkiaSharp` + `SkiaSharp.HarfBuzz`） |
| `Shimakaze.Foundation.Graphics.Windowing` | 窗口到图形 API 后端桥接（Google Dawn / `WebGPUSharp`） |
| `Shimakaze.Foundation.Graphics` | 图形聚合门面 |
| `example/Shimakaze.Foundation.Windowing.Example` | 窗口能力示例程序（`<IsPackable>false</IsPackable>`） |
| `example/Shimakaze.Foundation.Graphics.Example` | 图形绘制示例程序（`<IsPackable>false</IsPackable>`） |

### 构建与验证

```bash
dotnet build --no-incremental -v:normal
dotnet format --severity info --verify-no-changes -v:normal
```

编码与架构规范见 `AGENTS.md`。

---

## 鸣谢

- 特别感谢 **Hayama Umi（[@shby0527](https://github.com/shby0527)）** 提供代码并在真实 Linux 环境下测试 Wayland 与 X（XWayland）。
- 特别感谢 **Prixii（[@Prixii](https://github.com/Prixii)）** 在真实 macOS 环境下测试 Cocoa。

## 许可证

本项目采用 [MIT License](LICENSE) 开源。
