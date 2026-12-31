# 屏幕小管家 · ScreenTray

一个放在 Windows 托盘里的小工具：右键图标，快速旋转屏幕方向、开关 HDR。

[下载最新版](https://github.com/xfhrv/screen-tray/releases/latest) · [官网页面](https://xfhr.work/screentray/) · [更新日志](CHANGELOG.md)

Windows 10 / 11 · .NET Framework 4.8 · 免安装 · 不需要管理员权限 · MIT

![屏幕小管家：托盘菜单、屏幕旋转和 HDR 开关](assets/screentray-hero.png)

> A tiny Windows tray utility for rotating the display and toggling HDR. Right-click the tray icon, pick an orientation, or switch HDR on/off. No driver, no admin rights, no background service.

## 为什么做它

Windows 的显示方向藏在「设置 → 系统 → 屏幕 → 显示方向」里，HDR 又在另一层菜单。偶尔把屏幕竖过来看文档、打代码，或者临时关掉 HDR 截图，都要点很多下。

屏幕小管家把这两个高频操作放进托盘右键菜单：一次右键，直接切换。

## 功能

- **旋转屏幕**：0° 横向、90° 纵向、180° 倒置、270° 纵向翻转；当前方向前有 `✓`。
- **顺时针旋转 90°**：不想选具体角度时，一键转到下一个方向。
- **多显示器**：每台显示器单独选择方向；HDR 也按显示器分别切换。
- **HDR 开关**：当前显示器支持 HDR 时直接一键开启 / 关闭；不支持的显示器会置灰。支持 HDR 的显示器会显示 `开启 HDR` 或 `关闭 HDR`。
- **开机自动启动**：菜单里可选，默认关闭；只写当前用户注册表，不需要管理员。
- **其他**：打开 Windows 显示设置、单实例运行（再次启动会唤出托盘图标和菜单）、操作日志、错误提示。
- **无驱动、无服务、不联网**：只在点击菜单时调用 Windows 系统显示接口。

## 使用

1. 从 [Releases](https://github.com/xfhrv/screen-tray/releases/latest) 下载 `ScreenTray-v1.0.2-windows.zip`。
2. 解压到任意文件夹，保持 `ScreenTray.exe` 和 `ScreenTray.exe.config` 在一起。
3. 双击 `ScreenTray.exe`。
4. Windows 11 默认会把新图标收进任务栏右下角的 `^` 溢出区。点开 `^`，找到蓝色显示器图标，可以把它拖到任务栏常驻。
5. 右键（或左键单击）图标打开菜单。

手动启动时菜单会自动弹出一次，方便确认程序已启动；如果图标被 Windows 收进 `^`，把图标拖到任务栏即可。再次双击程序会唤出已有的托盘图标并打开菜单，不会重复启动。

### 首次运行可能看到 SmartScreen 提示

当前发布包没有代码签名，从浏览器下载后首次运行可能看到「Windows 已保护你的电脑 / 发布者未知」。点「仍要运行」即可。

如果不想看到这个提示：下载 zip 后，先右键 zip → 属性 → 勾选「解除锁定」→ 确定，再解压运行。这样解压出来的 exe 不会带“来自互联网”的标记。

### 菜单说明

| 菜单项 | 作用 |
| --- | --- |
| 旋转屏幕 → 顺时针旋转 90° | 转到下一个方向 |
| 旋转屏幕 → 0° / 90° / 180° / 270° | 直接选方向，当前方向打勾 |
| 开启 HDR / 关闭 HDR | 当前显示器支持 HDR 时一键切换 |
| HDR → 显示器名 | 多显示器时逐台切换 |
| 开机自动启动 | 可选，默认关闭 |
| 打开 Windows 显示设置 | 打开系统显示设置 |
| 关于 / 使用说明 | 版本、日志路径 |
| 退出 | 退出程序 |

### 开机自动启动

菜单勾选后写入：

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

只对当前用户生效，不需要管理员权限。取消勾选即可移除。

## 系统要求

- Windows 10 22H2 / Windows 11（在 Windows 11 23H2 上开发和实测）。
- .NET Framework 4.8（系统自带，不需要额外安装运行库）。
- HDR 开关需要显示器、显卡和连接方式支持；不支持时菜单项会置灰。
- 屏幕旋转使用 Windows DisplayConfig API，不修改显卡驱动设置。

## 已知限制

- 旋转后 Windows 可能会重新排列已打开的窗口；这是系统行为。
- HDR 切换时屏幕可能短暂黑屏或闪烁，属于正常现象。
- 部分虚拟显示器、远程桌面或克隆模式下可能不支持旋转 / HDR，菜单会尽量提示失败原因。
- 开机自启记录的是 exe 当前路径；移动程序后需要重新勾选一次。
- 发布包暂未做代码签名，SmartScreen 会在首次运行时提示“发布者未知”；点「仍要运行」或先解除 zip 的锁定。

### 提示「错误码 5 / 拒绝访问」怎么办

错误码 5 表示 Windows 当前不允许这个程序修改显示设置，不是旋转参数写错，也不是显示器不支持。
这通常发生在：屏幕锁着或正在显示 UAC 授权框、正被远程桌面 / 远控接管、或睡眠唤醒 / 用过虚拟副屏之后，Windows 的显示会话状态没有恢复。

1. 回到这台电脑的桌面（关掉锁屏 / UAC 授权框，断开远控）后再点一次「顺时针旋转 90°」。
2. 还是不行就重启电脑，一般可以恢复。
3. 需要进一步排查时，看日志 `%LOCALAPPDATA%\ScreenTray\ScreenTray.log`，里面会记录错误码 5 时的会话号、控制台会话、当前桌面和输入桌面。

程序遇到错误码 5 会先自动重试 3 次（每次重新读取显示配置），仍失败才弹出提示。

## 从源码构建

需要 Windows + .NET Framework 4.8。不需要安装 .NET SDK，使用系统自带的 `csc.exe`：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

生成 `ScreenTray.exe`。打包发布 zip：

```powershell
powershell -ExecutionPolicy Bypass -File .\package.ps1 -Version 1.0.2
```

## 项目结构

```text
ScreenTray.exe.config   DPI 感知配置（随 exe 发布）
Program.cs              入口、单实例
TrayApplicationContext.cs  托盘、菜单、动作、通知
TaskbarWatcher.cs       Explorer 重启后恢复托盘图标
TrayFeatures.cs         旋转屏幕 / HDR 菜单功能
DisplayApi.cs           DisplayConfig P/Invoke 封装
StartupManager.cs       开机自启
AppLog.cs               日志
app.ico / app.manifest  图标与清单
tools/                  图标、页面配图等辅助脚本
assets/                 README / 文档图片
```

### 加新功能

菜单功能按 `TrayFeature` 拆分：

1. 在 `TrayFeatures.cs` 新建一个 `TrayFeature` 子类，实现 `Build(...)`，向 `items` 添加菜单项。
2. 在 `TrayApplicationContext` 构造函数的 `features` 列表里加入这个实例。

菜单每次打开都会重新构建，因此新功能可以直接读取最新的系统状态。

## 实现说明

- 屏幕旋转：`QueryDisplayConfig` 读出当前拓扑，修改目标路径的 `rotation` 和源模式尺寸，再通过 `SetDisplayConfig` 应用并保存。
- HDR：`DisplayConfigGetDeviceInfo(GET_ADVANCED_COLOR_INFO)` 查询状态，`DisplayConfigSetDeviceInfo(SET_ADVANCED_COLOR_STATE)` 切换。
- 菜单：.NET Framework WinForms `NotifyIcon` + `ContextMenuStrip`，开机自启写 HKCU Run 项。

## License

[MIT](LICENSE) © 2026 xfhrv
