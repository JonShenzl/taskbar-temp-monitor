# 任务栏温度监控

一个 Windows 10/11 任务栏小工具：在系统托盘左侧内嵌两行文字，实时显示 CPU 核心温度 / 占用率和 GPU 核心温度 / 占用率。无菜单、无设置界面、无托盘图标，开机自启由注册表开关控制。

![任务栏温度监控](docs/preview.png)

## 功能

- 两行显示：`CPU 52.5°C 11%`、`GPU 42°C 3%`
  - CPU：所有核心的平均温度（保留 1 位小数）+ 总占用率
  - GPU：核心温度（整数）+ 核心占用率
- 温度与占用率随数值变色（按显示出来的数值判定）：
  - 正常：白色（浅色任务栏为深灰）
  - 稍高：温度 ≥ 70°C 或占用率 ≥ 60% → 黄色（浅色任务栏为深琥珀色）
  - 过高：温度 ≥ 85°C 或占用率 ≥ 85% → 红色（浅色任务栏为深红色）
- 直接内嵌在任务栏托盘图标左侧，透明背景、不占额外空间、不抢焦点
- 文字使用 GDI 系统级 ClearType 微调渲染（13px Segoe UI Semibold），小字号下笔画锐利清晰，与任务栏系统文字观感一致
- 无菜单、无设置窗口、无托盘图标，点击控件不会弹出任何菜单
- 支持开机自启动：安装程序勾选，或双击 `.reg` 文件启用 / 取消（当前用户注册表 `Run` 项作开关，实际由自动注册的登录计划任务以管理员权限拉起）
- 单实例运行，重复启动不会出现第二个控件
- 自动适配任务栏 DPI 缩放与深色 / 浅色主题
- 检测到 TrafficMonitor 的任务栏窗口时自动停靠到其左侧，两者可同时使用不重叠
- 感知任务栏重建（资源管理器重启）与睡眠唤醒，传感器异常自动重连

## 运行要求

- Windows 10 / 11 x64
- .NET Framework 4.8（Windows 10 1903+ 与 Windows 11 已内置）
- 管理员权限：读取 CPU 核心温度需要访问 CPU MSR（通过 LibreHardwareMonitor 0.9.6 + PawnIO 内核驱动），程序清单声明了 `requireAdministrator`，启动时会触发 UAC 确认
- GPU 温度与占用率来自 NVIDIA 驱动（NVML），无需额外组件

## 安装与使用

### 安装程序（推荐）

1. 运行 `TaskbarTempMonitor_v1.3.1_Setup.exe`（同意 UAC），确认安装目录（默认 `C:\Tools\TaskbarTempMonitor`），按需勾选“开机自动启动”和“安装完成后立即运行”，点击“安装”
2. 安装程序会依次完成：关闭已运行的实例 → 复制程序文件 → 如系统尚未安装 PawnIO 则静默安装随包附带的 `PawnIO_setup.exe` → 写入开机自启动注册表项 → 在“应用和功能”中注册卸载信息 → 启动程序
3. 任务栏托盘左侧出现温度控件后即可使用；程序没有菜单与设置界面，退出请在任务管理器中结束 `TaskbarTempMonitor.exe`

卸载：在 Windows“设置 → 应用 → 已安装的应用”中选择“任务栏温度监控”卸载，或运行安装目录下的 `Uninstall.exe`。卸载会关闭程序、删除程序文件、开机自启动项和登录计划任务，并移除卸载注册信息；安装目录中不属于本程序的其它文件会保留。PawnIO 内核驱动为共用组件，卸载时不会移除。

| 参数 | 适用程序 | 作用 |
|---|---|---|
| `/S` | 安装程序、卸载程序 | 静默运行，不显示界面（安装结果记录到 `%TEMP%\TaskbarTempMonitor_setup.log`，卸载记录到 `%TEMP%\TaskbarTempMonitor_uninstall.log`） |
| `/D=<目录>` | 安装程序 | 指定安装目录（默认 `C:\Tools\TaskbarTempMonitor`） |
| `/NOAUTOSTART` | 安装程序 | 不写入开机自启动项 |
| `/NOLAUNCH` | 安装程序 | 安装完成后不启动程序 |

示例：`TaskbarTempMonitor_v1.3.1_Setup.exe /S /D=C:\Tools\TaskbarTempMonitor`、`"C:\Tools\TaskbarTempMonitor\Uninstall.exe" /S`

### 便携版

1. 将 `TaskbarTempMonitor_v1.3.1.zip` 解压到 `C:\Tools\TaskbarTempMonitor`
2. 双击 `TaskbarTempMonitor.exe` 运行（同意 UAC），任务栏托盘左侧即出现温度控件

> 便携版首次运行时若系统未安装 PawnIO 内核驱动，程序会自动静默安装同目录附带的 `PawnIO_setup.exe`（开源、已签名，见下方第三方组件），之后直接使用，无需手工操作。原版 WinRing0 驱动会被 Windows Defender 判定为易受攻击驱动并拦截，因此不再使用。
> 温度 / 占用率传感器不可用时对应位置显示 `--°C` / `--%`。运行错误会记录到程序目录下的 `error.log`。

## 开机自启动（注册表控制）

| 文件 | 作用 |
|---|---|
| `TaskbarTempMonitor_AutoStart_Enable.reg` | 写入 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `TaskbarTempMonitor` 值，开启开机自启 |
| `TaskbarTempMonitor_AutoStart_Disable.reg` | 删除该值，取消开机自启 |

双击对应 `.reg` 文件并确认导入即可（仅影响当前用户，无需管理员权限；导入后立即生效，不需要重新登录）。

> 说明：Windows 登录时不会启动 `Run` 项中要求管理员权限（UAC）的程序，会直接静默跳过。因此程序在每次运行时（管理员身份）会自动在“任务计划程序”中注册一个名为 `TaskbarTempMonitor` 的登录触发任务（最高权限、登录 5 秒后启动、无运行时长限制），由它负责在登录时拉起程序；`Run` 里的 `TaskbarTempMonitor` 值只作为开关——存在则登录时常驻，删除则登录时直接退出。所以 `Run` 值在任务管理器“启动应用”里开关并不生效，请始终用上面两个 `.reg` 文件控制。

> 自启项按固定路径 `C:\Tools\TaskbarTempMonitor\TaskbarTempMonitor.exe` 注册，程序放在其他目录时请先修改 reg 文件中的路径。

如果同时保留了 TrafficMonitor 的开机自启，本工具会自动停在 TrafficMonitor 任务栏窗口左侧，互不重叠；若想只保留本工具，删除 TrafficMonitor 的 `HKCU\...\Run` 对应值即可（本工具不会修改 TrafficMonitor 的任何配置）。

## 构建

```powershell
.\build.ps1        # 编译主程序、Uninstall.exe 与安装程序 TaskbarTempMonitor_v1.3.1_Setup.exe，输出到 dist\
.\build.ps1 -Zip   # 同时打包便携版 dist\TaskbarTempMonitor_v1.3.1.zip（不含安装程序）
```

只依赖 Windows 自带的 .NET Framework 编译器（`csc.exe`）和 `lib\` 下的 LibreHardwareMonitorLib 及其运行依赖，无需安装 Visual Studio。安装程序与卸载程序源码位于 `src\Installer.cs`、`src\Uninstaller.cs`、`src\SetupCommon.cs`；构建时会把 `dist\` 中的程序文件压缩后嵌入 `Setup.exe`，安装时释放到所选目录。

## 说明

- exe 未做代码签名（主程序、安装程序、卸载程序均未签名），首次运行可能触发 SmartScreen 提示
- CPU 温度通过 PawnIO 内核驱动读取（LibreHardwareMonitor 0.9.6 起改用 PawnIO 取代 WinRing0）：PawnIO 安装后会作为系统驱动保留（服务名 `PawnIO`，位于驱动存储中），不再像旧驱动那样随程序退出而清理；如需卸载可运行 `"C:\Program Files\PawnIO\uninstall.exe" -uninstall`
- 采用分层窗口逐像素 Alpha 渲染，背景不可见但仍可拦截鼠标点击（避免右击穿透弹出系统任务栏菜单）

## 第三方组件

- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) 0.9.6 — Mozilla Public License 2.0，随程序附带 `LICENSE-LibreHardwareMonitor.txt` 及运行依赖（DiskInfoToolkit、HidSharp、RAMSPDToolkit-NDD、BlackSharp.Core、System.Memory、System.Buffers、System.Numerics.Vectors、System.Runtime.CompilerServices.Unsafe）
- [PawnIO](https://pawnio.eu) 2.2.0（[源码](https://github.com/namazso/PawnIO)） — GNU General Public License v2，随程序附带未修改的官方安装包 `PawnIO_setup.exe` 及 `LICENSE-PawnIO.txt`

## 许可

本项目采用自定义非商业许可：自由复制、修改，禁止商业使用；整合或再分发时必须注明出处（作者 Jon.Shen）。详见 [LICENSE](LICENSE)。

## 相关工具

- [世界时钟动态壁纸](https://github.com/JonShenzl/world-clock-wallpaper)
- [图片格式转换器](https://github.com/JonShenzl/img-convert-to-jpg)
- [公网IP查询](https://github.com/JonShenzl/public-ip-query)
