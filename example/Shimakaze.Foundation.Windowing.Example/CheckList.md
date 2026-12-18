### 1. 启动与系统信息
- [ ] 控制台输出 `系统主题`（Light / Dark）与所有显示器信息（`Bounds`、`Work`、`Scale`、`Hz`、`Primary`）
- [ ] 切换系统浅色/深色主题，控制台触发 `系统主题变更`
- [ ] 托盘图标出现，左键/右键点击控制台输出 `TrayIcon Clicked` / `RightClicked`
- [ ] 每 5 秒控制台输出一次 `DispatcherTimer Tick`
- [ ] 全局热键注册输出 `True`；切到其他软件后按 `Ctrl + Alt + H`，控制台输出 `HotkeyPressed`

### 2. 窗口操作与快捷键
- [ ] 拖动/缩放窗口：控制台输出 `LocationChanged`、`SizeChanged`、`StateChanged`
- [ ] 拖到不同 DPI 显示器：输出 `DpiChanged`（Win32 已支持 Per-Monitor V2 及旧系统回落）
- [ ] 切换窗口焦点：`GotFocus` / `LostFocus`；鼠标进出：`MouseEnter` / `MouseLeave`
- [ ] `F1`：最小化；`F2`：最大化；`F3`：还原
- [ ] `F4`：切换全屏（`IsFullscreen`）
- [ ] `F5`：切换无边框（`IsBorderless`）
- [ ] `F6`：切换置顶（`IsTopMost`）

### 3. 输入、IME 与文件拖放
- [ ] 键盘按下/松开：`KeyDown` / `KeyUp`（含 `Repeat` 与 `Modifiers`）
- [ ] 鼠标点击/移动/滚轮：`MouseDown` / `MouseUp` / `MouseMove` / `MouseWheel`
- [ ] 中文输入法打字：触发 `ImeCompositionStart`、`ImeCompositionUpdate`、`ImeCompositionEnd`、`TextInput`
- [ ] `F7`：开关输入法（`IsImeEnabled`），关闭后不再弹出输入法组合
- [ ] `F8`：切换 `Standard` / `Raw` 输入模式（可在 `MouseMove` 中观察差异）
- [ ] 从资源管理器拖入文件到窗口：输出 `FileDrop` 与文件路径

### 4. 剪贴板、对话框、光标与退出
- [ ] `F9`：先读取剪贴板内容（`[图片]` / `[HTML]` / `[文本]`），再写入示例内容（`Shift + F9` 写入纯文本）
- [ ] `F10`：弹出系统“打开文件”对话框并输出选中路径（Linux 通过 `libdbus-1.so.3` 调用 XDG Desktop Portal）
- [ ] `F11`：鼠标光标变为 16×16 红色方块自定义光标
- [ ] 点击关闭按钮：弹出 `MessageBox` 确认框，选“否”取消关闭，选“是”正常退出（Linux 通过 `libdbus-1.so.3` 调用 `org.freedesktop.Notifications`）
