# Windowing 跨平台测试清单

> 适用于 Win32 / X11 (XWayland) / Wayland / Cocoa。各平台请按实际能力标注通过、失败或平台不支持。

## 1. 启动与系统信息
- [ ] 控制台输出 `系统主题`（`Light` / `Dark`），且启动时不为 `Unknown`
- [ ] 控制台输出所有显示器信息（`Bounds`、`Work`、`Scale`、`Hz`、`Primary`，逻辑坐标）
- [ ] 切换系统浅色/深色主题，控制台触发 `系统主题变更`
- [ ] 托盘图标出现，左键/右键点击控制台输出 `TrayIcon Clicked` / `RightClicked`
- [ ] 每 5 秒控制台输出一次 `DispatcherTimer Tick`
- [ ] 全局热键注册输出 `True`；切到其他软件后按 `Ctrl + Alt + H`，控制台输出 `HotkeyPressed`（含 `Id`、`Key`、`Modifiers`）

## 2. 窗口操作与快捷键
- [ ] 拖动/缩放窗口：控制台输出 `LocationChanged`、`SizeChanged`（逻辑坐标）及 `StateChanged`
- [ ] 拖到不同 DPI 显示器：输出 `DpiChanged`（含 `ScaleFactor`）
- [ ] 拖动/缩放窗口期间：`DispatcherTimer Tick` 仍正常触发
- [ ] 切换窗口焦点：`GotFocus` / `LostFocus`；鼠标进出：`MouseEnter` / `MouseLeave`
- [ ] `F1`：最小化；`F2`：最大化；`F3`：还原
- [ ] `F4`：切换全屏（`IsFullscreen`）
- [ ] `F5`：切换无边框（`IsBorderless`）
- [ ] `F6`：切换置顶（`IsTopMost`）

## 3. 输入、IME 与文件拖放
- [ ] 键盘按下/松开：`KeyDown` / `KeyUp`
- [ ] 长按键盘：触发 `Repeat = True`
- [ ] 鼠标点击/滚轮：`MouseDown` / `MouseUp` / `MouseWheel`
- [ ] 按 `F12` 开启 `MouseMove` 日志：移动鼠标输出 `MouseMove`
- [ ] 中文输入法打字：触发 `ImeCompositionStart`、`ImeCompositionUpdate`、`ImeCompositionEnd`、`TextInput`
- [ ] `F7`：开关输入法（`IsImeEnabled`），关闭后不再弹出输入法组合
- [ ] `F8`：切换 `Standard` / `Raw` 输入模式
- [ ] 从系统文件管理器拖入文件到窗口：输出 `FileDrop` 与文件路径

## 4. 剪贴板、对话框、光标与退出
- [ ] `F9`：写入并读取剪贴板文本与 HTML
- [ ] `F10`：弹出系统“打开文件”对话框（异步，不阻塞 UI），选择文件后输出选中路径；直接取消/关闭弹窗不卡住
- [ ] `F11`：鼠标光标变为 16×16 红色方块自定义光标
- [ ] 点击关闭按钮：弹出 `MessageBox` 确认框（异步，不阻塞 UI），选“否”保持窗口，选“是”正常退出且无报错/卡顿
