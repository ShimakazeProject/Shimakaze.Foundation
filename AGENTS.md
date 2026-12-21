# AGENTS.md

本文件面向在 `Shimakaze.Foundation` 仓库中协作的 AI 编码代理，约定架构约束、编码规范与验证流程。

## 1. 仓库概览

跨平台 .NET 窗口与图形基础抽象库（解决方案 `Shimakaze.Foundation.slnx`）：

| 项目 | 职责 |
|---|---|
| `src/Shimakaze.Foundation.Windowing.Abstractions` | 跨平台窗口接口与基类（`Application`、`Window`、`IWindowNativeHandle`、`Dispatcher`、`IClipboard` 等） |
| `src/Shimakaze.Foundation.Windowing.Win32` | Windows 后端（`CsWin32` + `NativeMethods.json`，TSF 使用 `ComWrappers`） |
| `src/Shimakaze.Foundation.Windowing.Cocoa` | macOS 后端（Objective-C Runtime / AppKit / QuartzCore `CAMetalLayer` / Carbon） |
| `src/Shimakaze.Foundation.Windowing.Linux.Common` | Linux 公共组件（`libdbus`、XDG Portal、托盘、通知、全局热键） |
| `src/Shimakaze.Foundation.Windowing.X` | Linux X11 后端 |
| `src/Shimakaze.Foundation.Windowing.Wayland` | Linux Wayland 后端 |
| `src/Shimakaze.Foundation.Windowing` | 窗口聚合门面 |
| `src/Shimakaze.Foundation.Graphics.Abstractions` | 跨平台绘图契约（`IGraphicsSurface`、`IGraphicsFrame`，集成 `SkiaSharp` + `SkiaSharp.HarfBuzz`） |
| `src/Shimakaze.Foundation.Graphics.Windowing` | 窗口到图形 API 后端桥接（基于 Google Dawn / `WebGPUSharp` 的 `DawnWindowSurface`） |
| `src/Shimakaze.Foundation.Graphics` | 图形聚合门面 |
| `example/Shimakaze.Foundation.Windowing.Example` | 窗口能力示例程序（`<IsPackable>false</IsPackable>`） |
| `example/Shimakaze.Foundation.Graphics.Example` | 图形绘制示例程序（`<IsPackable>false</IsPackable>`） |

## 2. 技术红线（必须遵守）

- **工具链与编译选项**：`net11.0`、`LangVersion=latest`、`Nullable=enable`、`AllowUnsafeBlocks=true`、`IsAotCompatible=true`、`DisableRuntimeMarshalling=true`、`EnforceCodeStyleInBuild=True`、`AnalysisLevel=latest-recommended`。
- **NativeAOT 与零运行时封送**：
  - 原生互操作使用 `[LibraryImport]`（禁用 `[DllImport]`），声明为 `private` 或 `internal` 并置于类末尾；方法名与 `EntryPoint` 保持一致（C 变参/重载别名除外，如 `objc_msgSend_*`）。
  - `[LibraryImport]` 禁止依赖运行时封送（如会导致 `CA1420` 的 `ref`/`out` 非 blittable 封送）；必要时使用显式指针。
  - 结构体大小使用 `Unsafe.SizeOf<T>()`，禁用 `Marshal.SizeOf<T>()`。
  - Win32 COM 互操作通过 `CsWin32` 的 `NativeMethods.json`（`"allowMarshaling": false`）配合 `ComWrappers` / `PopulateVTable` 实现；禁用内置 COM Interop（`Marshal.GetObjectForIUnknown`、`Marshal.ReleaseComObject`），避免手写大段原生虚表。
  - 原生回调使用 `[UnmanagedCallersOnly]` 与非托管函数指针，并按目标平台/API 约定指定调用约定（如 Win32 使用 `CallConvStdcall`，Linux / macOS 使用 `CallConvCdecl` 或平台默认调用约定）。
- **跨平台与资源安全**：
  - 禁止使用平台相关的条件编译指令（`#if DEBUG` 等与平台无关的除外）；统一通过运行时检测（如 `OperatingSystem.IsWindows()`、`OperatingSystem.IsLinux()`、`OperatingSystem.IsMacOS()`）与 `if` 分支编写一次编写、处处运行（WORA）的跨平台代码。
  - 原生动态库加载应延迟探测（`NativeLibrary.TryLoad` / `TryGetExport`），避免在缺失库的环境抛出 `TypeInitializationException`。
  - 涉及 `GCHandle` 的字段不得标记为 `readonly`，释放后置为 `default` 并防止双重释放。
- **剪贴板契约**：`IClipboard` 以 `GetPayloads()`、`GetPayload(string mediaType)`、`SetPayloads(params ReadOnlySpan<ClipboardPayload> payloads)` 为核心原语；`SetText` / `SetHtml` / `SetImage` 等便捷方法通过接口默认实现复用 `SetPayloads`，确保多格式可同时写入并共存。
- **图形表面生命周期**：绑定到 `Window` 的图形表面（如 `DawnWindowSurface`）必须在销毁所属 `Window` 之前完成释放与解绑（例如在 `Window.Closing` 中停止渲染线程并释放表面）；渲染循环可运行在独立渲染线程，UI 线程仅负责维护窗口对象与事件派发。
- **文件编码**：所有源码与配置文件统一使用 UTF-8 编码。如果 PowerShell 7 可用，优先使用它；否则在使用 Windows PowerShell 5.1 时应特别注意编码问题。

## 3. C# 编码风格

- **语言与注释**：文档与代码注释使用中文；公共 API 使用多行 `<summary>`，注释重点说明原因与约束而非复述代码；仅在必要时添加 `<param>` / `<returns>` / `<exception>`。
- **命名**（与 `.editorconfig` 保持一致）：
  - 命名空间、类型、枚举、方法、属性、事件、局部函数、`public`/`internal` 字段、所有 `const` 字段及所有 `static readonly` 字段：`PascalCase`。
  - 接口：`I` + `PascalCase`；泛型类型参数：`T` + `PascalCase`。
  - 私有/受保护实例字段：`_` + `camelCase`；私有/受保护 `static` 字段（非 `readonly`/`const`）：`s_` + `camelCase`。
  - 局部变量、局部常量、参数：`camelCase`。
  - 异步方法以 `Async` 结尾。
- **变量与实例化**：
  - 内置基础类型（`string`、`int`、`bool`、`char`、`double` 等）显式声明类型，不用 `var`。
  - 复杂类型在右侧清晰可推断（方法调用、属性访问等）时使用 `var`。
  - 创建对象优先 `T x = new();`，集合创建优先 `[]` / `[..a, ..b]`（显式声明目标类型）。
  - 适用的构造函数参数按编译器支持使用 C# 15 `with()` 语法（注意与 `with { ... }` 区分）。
- **控制流与换行**（保持花括号洁癖，尽可能谨慎使用 `{}`）：
  - 单条简单语句省略花括号，但必须另起一行（禁止与 `if`/`foreach` 同行）。
  - 多条语句或多行/复杂条件必须使用花括号。
  - 每个 `&&` 和 `||` 必须换行，逻辑运算符放在续行开头。
  - 优先使用文件范围命名空间（`namespace X;`）、表达式体成员、`using` 声明、集合表达式 `[]` 等减少冗余花括号。
- **模式匹配与表达式**：
  - 常量与空值比较优先 `is null`、`is not null`、`is 0`、`is not 0`、`is { Length: > 0 }` 等模式匹配（确认语义等价）。
  - 纯结果映射优先 `switch` 表达式；多行字符串使用 C# 11 原始字符串 `"""`。
  - 简单方法优先表达式体成员与提前返回。
- **枚举**：值域可容纳于 `0–255` 的纯托管枚举显式指定 `: byte`（原生 ABI 要求 `int` 的除外）。
- **Nullable 与参数校验**：
  - 信任 NRT 契约，不对非空引用类型参数机械添加 `ArgumentNullException.ThrowIfNull`。
  - 仅对可空参数、外部输入、反序列化与原生互操作边界做必要校验；内部不变量可使用 `Debug.Assert`。
  - 保持非空断言洁癖，尽量不要使用空值抑制符 `!`；若逻辑上确实不为 `null` 但分析器无法推断，使用 `Debug.Assert(x is not null)` 断言而非 `!`。
- **并发与异步**：
  - 线程同步锁使用 `System.Threading.Lock` 与 `using (lockObj.EnterScope())`，禁止使用 `object` 作为锁对象。
  - 异步调用链使用 `async`/`await`，禁用 `.Result` / `.Wait()`；按需支持 `CancellationToken`。
  - 不为直接返回现有 `Task` 且无其他逻辑的方法多余添加 `async`。

## 4. 修改规范

- 修改前先读相关实现与调用方，保持改动最小，不擅自更改公共 API 或无关文件。
- 避免空 `catch` 或吞噬异常；涉及资源、D-Bus Match Rule、原生句柄等必须成对释放。

## 5. 验证流程

修改完成后，按顺序执行以下命令，目标为 **0 错误、0 警告、无格式/info 诊断差异**：

```bash
dotnet build --no-incremental -v:normal
dotnet format --severity info --verify-no-changes -v:normal
```

- 在当前操作系统无法实机验证的平台后端（例如在 Windows 下验证 Cocoa / Wayland / X11 运行时行为）必须如实说明，不得声称已完成运行时验证。
