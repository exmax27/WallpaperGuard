# WallpaperGuard 交接说明（v1.1.11）

日期：2026-12-03 20:55（v1.1.11 已构建、自检 333 项 / 0 失败、96/144 截图复核、publish 并**已部署到安装位**）
工作区：`D:\Work place\DSH\wallpaper`
状态：**`dist` 与安装位 `D:\WallpaperGuard\app` 都是 v1.1.11.0**（dist 20:43 publish，533,504 B，图标 32x32；安装位 20:52 覆盖，旧版 1.1.10.0 已整份备份为 `D:\WallpaperGuard\app.bak-v1110`）。安装位**当前正在运行**（PID 18012，托盘常驻，日志 WARN/ERROR 0）。

> 本文件是**当前状态快照 + 历史部署记录**。接手规矩以 `AGENTS.md` 为准、实时进度以 `PROGRESS.md` 为准；本文件回答"这东西现在是什么样、以前怎么演进、下次升级怎么走"。

## 1. 当前交付

- **保护核心（v1.0.0 起未变）**：同卷硬链接影子、三类工坊事件（取消订阅 / 下架或未知删除 / 更新）、启动全量对账 + 2s 轮询、下架备份、取消订阅只清理、**绝不覆盖已有备份**。
- **主界面**：状态胶囊 + 三张统计卡（已保护 / 最近备份 / 最近更新）+ 告警条（红=错误、琥珀=磁盘告警）+ **七个操作按钮**（立即对账 / 暂停监控 / 打开备份目录 / 打开影子目录 / 打开日志 / 打开配置文件 / 路径设置）+ 数据路径卡 + 页脚（自启动开关、结果提示、退出）。
- **按系统 DPI 等比缩放（v1.1.5）**：`src/WallpaperGuard.Core/DpiLayout.cs` 规划客户区尺寸与行盒，`src/WallpaperGuard.App/UiControls.cs` 的 `UiScale` 提供 `Px(...)` 统一缩放；所有像素过 `UiScale.Px`，字号走 `GraphicsUnit.Pixel`；`--dpi-override 96|120|144` 可强制渲染档位。
- **备份触发详情（v1.1.6）**：「最近备份」卡第二行显示 `备份成功｜触发：下架/未知删除 21:10:01 · workshop_log.txt:3`，失败时红色显示原因；完整文案同时挂 ToolTip 与气泡。
- **暂停监控（v1.1.7）**：托盘「暂停监控 ▸ 15 分钟 / 30 分钟 / 1 小时」与「立即恢复监控」；主界面「暂停监控 / 恢复监控」按钮。暂停期间 `PollOnceAsync` 直接返回且**不推进日志偏移**，到点自动恢复并补一次对账。
- **备份容量统计（v1.1.8）**：主界面「备份目录」行标题 `备份目录 · 备份 3 张 · 1.5 KB` + 悬停明细；托盘只读项 `备份：…`。程序**不代删备份**（v1.1.12 起可由同一行的「清理」按钮把它们移入回收站，仍不永久删除）。
- **首次运行引导（v1.1.9）**：缺 `config.json` 时先弹向导，用注册表探测 Steam 根目录并预填影子 / 备份推荐路径，三项分别校验（空 / 缺目录 / 缺 `steamapps` / 影子跨卷 / 放进工坊内容 / 备份与影子相同），全通过才亮起「保存并启动」；`--setup` 可强制打开，`--no-wizard` 与所有自动化参数（`--config` / `--dpi-override` / `--smoke-ms`）都不会弹窗。
- **路径设置入口（v1.1.10）**：同一个向导加 `settingsMode`，运行中可从主界面「路径设置」按钮或托盘「路径设置…」重开，改 Steam / 影子 / 备份三路径。改的是 `AppConfig.Clone()` 副本（`IgnoreItemIds` 独立），只写 `config.json`，界面提示**重启后生效**（不做进程内热重载）。
- **磁盘空间预警（v1.1.11）**：`DiskSpaceProbe` 读备份卷余量（读不到返回 null 且不阻断）；跨卷复制前按实测字节数预检、复制后须仍留 2 GB，否则 `BackupOutcome.NotEnoughSpace` 并**原样保留影子**；同卷 `Directory.Move` 不预检。
- **影子健康检查（v1.1.11）**：`ShadowStore.InspectHealth` 拿 `index.json` 与实际目录对账（与索引不符 / 目录缺失 / 索引无记录），只读不修，结果显示在「已保护壁纸」卡详情行（正常收起）。
- **图标（v1.1.4 起）**：全部来自用户原图（`assets/icon-src.png` 蓝盾 / `assets/tray-src.png` 线稿盾），`tools/IconPack` 只裁水印、缩放、按状态换 RGB；禁止自绘。
- 发布产物在 `dist\`：7 个文件（exe / dll ×2 / pdb ×2 / deps.json / runtimeconfig.json）。

## 2. 版本演进速查

| 版本 | 主要内容 |
|---|---|
| 1.0.0 | 保护核心：影子、事件、对账、备份（无界面） |
| 1.1.0 | 操作主界面、托盘常驻、单实例唤醒 |
| 1.1.1 | 浅色瓷片视觉、圆角控件、状态胶囊、数据路径卡；修 125% 裁剪与页脚错位 |
| 1.1.2 | 骑士盾 P 图标、统计卡字形徽标、托盘按状态着色 |
| 1.1.3 | 试过自绘图标（已废弃） |
| 1.1.4 | 图标改用用户原图 + `tools/IconPack`；标题栏改用应用图标 |
| 1.1.5 | DPI 等比缩放（`DpiLayout` / `UiScale` / `--dpi-override`），145 → 178 项自检 |
| 1.1.6 | 备份触发详情（`BackupDetail` / `LastRemovalEvent` / 三个文案函数），178 → 190 项 |
| 1.1.7 | 暂停监控（`Pause`/`Resume`/`EndPauseAsync`、`Phase="已暂停"`、托盘入口），190 → 217 项 |
| 1.1.8 | 备份容量统计（`BackupInventory.Scan`、路径行标题、托盘只读项），217 → 229 项 |
| 1.1.9 | 首次运行引导（`SetupProbe` + `SetupWizardForm` + `--setup`/`--no-wizard`），229 → 264 项；已部署 |
| 1.1.10 | 路径设置入口（`SetupWizardForm` 双模式、`AppConfig.Clone`、主界面第 7 按钮、托盘菜单项），264 → 280 项；已部署（20:02） |
| 1.1.11 | 磁盘空间预警（`DiskSpace` + 跨卷复制预检 + 琥珀告警条 + 托盘备份盘项）+ 影子体检（`InspectHealth`），280 → 333 项；已部署（20:52） |

## 3. 运行方式

- 双击 `D:\WallpaperGuard\app\WallpaperGuard.exe`：显示主界面并驻留托盘。
- 开机自启动：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WallpaperGuard`，命令带 `--minimized`。
- 关闭主界面 = 隐藏到托盘，保护继续；彻底退出用主界面「退出」或托盘「退出」。
- 程序已运行时再次双击：命名事件唤醒旧实例主界面，第二实例退出码 0。
- 托盘菜单顺序：打开主界面 / 状态 / 备份容量（只读）/ **备份盘（只读，v1.1.11）** / 分隔 / 打开备份·影子·日志·配置 / **路径设置…** / 分隔 / 立即对账 / 暂停监控 ▸ 15·30·60 分钟 / 立即恢复监控 / 分隔 / 退出。
- 命令行参数（`CommandLineOptions.cs`）：`--config` `--log-dir` `--state` `--smoke-ms` `--skip-startup` `--minimized` `--dpi-override <96|120|144>` `--setup` `--no-wizard`。

## 4. 关键代码位置

**Core（`src/WallpaperGuard.Core/`，16 个文件 = 15 个 .cs + csproj）**

- `GuardEngine.cs`：`GuardStatus`(6，**10 个参数，末尾两个是 `Disk` / `Health`**)、`BackupDetail`(19)、`ReconcileSummary`(29)、`IsPaused`(171)、`PauseUntilUtc`(181)、`Pause`(191)、`Resume`(210)、`RemainingPause`(227)、`EndPauseAsync`(245)、`PollOnceAsync`(373)、`ReconcileCore`(491，尾部 588 调 `RefreshEnvironment()`)、`BackupShadowLocked`(643，成功分支 686 调 `RefreshEnvironment(includeHealth: false)`)、`HandleUnsubscribedRemoval`(759)、`HandleUnknownRemoval`(780)、**`RefreshEnvironment`(1016，容量 + 磁盘 + 体检)**、`UpdateStatus`(1038，下发 `_diskSpace` / `_shadowHealth`)。
- `ShadowStore.cs`：`BackupOutcome`(19，含 `NotEnoughSpace`)、`ShadowHealth`(31)、`Build`(94，临时目录 → 原子 Move)、`Backup`(192，跨卷复制前预检 + 复制后实测)、`IsDestinationComplete`(282)、**`InspectHealth`(304)**、`MeasureDirectory`(349) → `MeasureTree`(352)、`FormatBytes`。
- `DiskSpace.cs`（v1.1.11 新增）：`DiskSpaceLevel`(6)、`record DiskSpace`(13，`UsedBytes` 15 / `NeedsAttention` 19)、`DiskSpaceProbe`(23)、`LowThresholdBytes`(26 = 10 GB)、`CriticalThresholdBytes`(29 = 2 GB)、`Level`(31)、`HasRoom`(46)、`RootOf`(57)、`Check`(76)。
- `BackupInventory.cs`：`record BackupInventory`(7)、`Empty`(14)、`Scan`(21)。
- `SetupProbe.cs`（v1.1.9）：`SetupIssue`(6)、`SetupInspection`(31)、`DefaultAppId`(55)、`DetectSteamPath`(58)、`SuggestShadowRoot`(82)、`SuggestBackupRoot`(95)、`Inspect`(104)。**只读、不建目录**。
- `AppConfig.cs`：属性 7-16、`DataDir`(18)、`ConfigPath`(22)、`LoadOrCreateAt`(34)、`Normalize`(74)、`Save`(84)、`SaveAt`(86)、**`Clone`(87，v1.1.10 深拷贝)**、`Validate`(97)。
- `DashboardText.cs`（纯文案，P8/P11/P12 断言）：`ProtectedSummary`(13) … `BackupUsage`(115) / `BackupUsageDetail`(126)、`ReconcileResult`(145)、**`SetupHeaderTitle`(154)** … `SetupSaveFailed`(210)、**`SettingsWindowTitle`(218)** 起的整套 `Settings*`（约到 240）、**v1.1.11 的 `DiskSummary`(244) / `DiskDetail`(253) / `DiskWarning`(264) / `ShadowHealthSummary`(282) / `ShadowHealthDetail`(296)**。
- `WorkshopLog.cs`：5 类事件；`LastRemovalEvent`(72)。
- 其余：`DpiLayout.cs`、`SteamWorkshop.cs` / `KeyValues.cs`、`PathUtil.cs`（`Long()`）、`Logger.cs`、`Notifier.cs`、`NativeMethods.cs`。

**App（`src/WallpaperGuard.App/`，13 个文件 = 11 个 .cs + app.manifest + csproj）**

- `DashboardForm.cs`：`OpenPathSettings`(72)、`ShowDashboard`(81)、`BuildLayout`(108)、**`Icon = AppIcon.App`(122)**、`BuildHeader`(157)、`BuildCards`(223)、`BuildCard`(256)、`BuildError`(357)、`BuildActions`(385，第 7 个按钮在 414 之后)、`BuildPaths`(430，**RowCount 5、下面 4 行 Percent 25，别再为 PathRow 加行**)、`AddPathRow`(483)、`BuildFooter`(502)、`UpdateStatus`(589，含 `_protectedDetail` 体检摘要与备份目录行「· 空间不足」)、`ApplyBannerPalette`(667)、`PhasePalette`(683)、`OnTogglePause`(697)、`OnReconcile`(723)、`OpenSetupWizard`(778)、`OnFormClosing`(818)、告警条行高 663。
- `SetupWizardForm.cs`（v1.1.9 新增、v1.1.10 双模式）：构造函数 5 参 `(seed, configPath, log, autoDetect, settingsMode = false)`(37)；`BuildLayout` 52 / `BuildHeader` 88 / `BuildIntro` 134 / `BuildFields` 149 / `AddField` 207 / `BuildStatus` 276 / `BuildFooter` 293 / `AutoFill` 335 / `UpdateInspection` 369 / `OnSave` 408 / `Skip` 442。
- `TrayContext.cs`：`_usageItem`(16)、**`_diskItem`(17)**、`PathSettingsRequested`(29)、菜单装配 55-70（**「备份盘」只读项在 58**，`"路径设置…"` 在 64）、`UpdateStatus`(89)、`RefreshPauseItems`(123)、`RefreshUsageItem`(136)、**`RefreshDiskItem`(143)**、`TrayIconColor`(181)、`IconForPhase`(190)。
- `Program.cs`：`Main`(11)、`RunSetupIfNeeded`(39 调用 / 122 定义)、`LoadOrCreateAt`(41)、组件装配 53-57（**`tray.PathSettingsRequested += dashboard.OpenPathSettings;` 在 57**）、`engine.Start()`(79)、`Application.Run`(82)、`SeedConfig`(149)。
- `UiControls.cs`：`UiTheme`、`UiScale`、`RoundedPanel`、`RoundedButton`、`StatusPill`、`Glyph`/`GlyphBadge`、`PathRow`(494，`Caption` 535、`SetHint` 554)。
- 其余：`AppIcon.cs`、`ShellLauncher.cs`、`StartupManager.cs`、`CommandLineOptions.cs`（`ShouldRunSetup` 24）、`ShowDashboardSignal.cs`、`WinNotifier.cs`。

**自检（`tests/WallpaperGuard.SelfTest/Program.cs`，单文件 333 项）**

`RunP0`(155，含 `Clone` 深拷贝 4 项) 路径与配置 / `RunP1`(210) KeyValues 与真实 ACF / `RunP2`(258) 工坊日志解析 / `RunP3`(374) 影子构建 / `RunP4`(437，含备份容量 7 项) 备份与清理 / `RunP4Events`(558) 端到端事件 / `RunP5`(635) 启停 / `RunP10`(682) 暂停监控 21 项 / `RunP8`(773，含容量与路径设置文案) 纯文案 / `RunP9`(860) DPI 规划 / `RunP11`(919) 首次运行引导探测 + 路径设置文案 / **`RunP12`(1053，v1.1.11 新增 53 项：磁盘阈值与 `HasRoom` 边界、`RootOf`/`Check` 空值、体检三态、空间不足不写盘不删影子、探测 null 降级复制、全部新文案)**。

## 5. 验证命令与结果（2026-12-03 实测）

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 两份构建：**0 警告、0 错误**。
- 自检 `--phase all`：**333 项、失败 0 项、退出码 0**（v1.1.10 基线 280，v1.1.9 基线 264）。
- publish 退出码 0：`dist\WallpaperGuard.exe` 533,504 B / FileVersion **1.1.11.0** / ProductVersion `1.1.11+02827937…` / `ExtractAssociatedIcon` **32x32**；`WallpaperGuard.dll` SHA256 前 16 位 **`2322003689A076E2`**；`WallpaperGuard.Core.dll` **`FE8A1CAE6D553A7E`**。
- DPI 实测：96 档客户区 900x680、外框 918x727（`.test-temp/v1111-main-96.png`）；144 档本机收缩到系数 1.399、客户区 1259x951、外框 1277x998（`.test-temp/v1111-main-144.png`）；7 个按钮在两种档位都同排不换行。
- 影子体检异常态：隔离配置下索引记 2 张、其中 1 张少文件 → 「已保护壁纸」卡第二行红字 `影子 2 张，2 张对不上索引`，说明行未被裁（`.test-temp/v1111-health-96.png`）。
- 路径设置窗体（v1.1.10 基线）：96 档外框 798x587（`.test-temp/v1110-wizard-96.png`）、144 档 1109x802（`.test-temp/v1110-wizard-144.png`），标题 `WallpaperGuard 路径设置`，按钮 `重新检测 / 取消 / 保存`。
- 冒烟（隔离配置，不碰真实数据）：

      ./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json --log-dir .test-temp/v11smoke/logs1 --state .test-temp/v11smoke/state1.json --smoke-ms 6000 --minimized --skip-startup

## 6. 环境注意事项

- **DSH 沙箱**：workspace-write 下 Bash 起不来（`MSYS requires internal named pipes`），任何 `dotnet` / `powershell` / 截图都要一次性 `sandbox_permissions:"danger-full-access"`；只读校验可直接用 `run_code` 的 Node 文件 API。
- **覆盖安装位必须用户本人在聊天里授权**：`ask_user_question` 的选项不算，auto-mode 审核会拒。（现行授权：m01847「允许用 danger-full-access 跑构建和自检」、m01947「部署，部署完更新交接文件」。）
- **PowerShell 引号与编码**：bash 双引号会吃掉 `$p` / `$env:` / `$f`，一律写 `.ps1` 再 `-File`。**含中文的脚本必须前置 BOM（`﻿`）**，否则按 GBK 解析报 `ParserError: UnexpectedToken` / `MissingEndParenthesisInMethodCall`；更稳的做法是正文纯 ASCII、中文用 `[char]0xXXXX` 拼。
- **PowerShell 类型要先加载程序集**：`[System.Windows.Automation.AutomationElement]` 需 `Add-Type -AssemblyName UIAutomationClient` + `UIAutomationTypes`；`[System.Drawing.Icon]` 需 `Add-Type -AssemblyName System.Drawing`，否则报「找不到类型」。
- **点按钮别用 UIA `InvokePattern`**：对 WinForms 按钮会超时（`HRESULT:0x80131505`）。改用 `SetCursorPos` + `mouse_event(0x0002/0x0004)` 真点击；实测**第一次常失败、第二次成功**，脚本要重试 2~3 次。
- **文件占用**：publish / 构建前先停掉 `bin` 里跑着的实例，否则 `MSB3027/MSB3021`；停测试实例用 `.test-temp/stop-test-instance.ps1`（按 `Path` 前缀过滤）。**已踩过**：2026-12-03 的探针脚本写成 `Get-Process WallpaperGuard | Stop-Process`，把安装位真实实例一起杀了——凡是停进程必须先过滤 `Path`。反过来，**跑截图脚本前必须把安装位实例也停掉**（单实例互斥量会让新进程只唤醒旧窗口后退出，表现为 `NOWINDOW`），脚本收尾要重启真实实例。
- **停进程别信 `Stop-Process -Force`**：实测停完立刻 `Get-Process` 还能看到旧 PID；正确写法是循环最多 6 次 `$p.Kill(); $p.WaitForExit(5000)` + `Start-Sleep -Milliseconds 1200`，清零前绝不进入备份/覆盖步骤（脚本用 `ABORT_STILL_RUNNING` 提前退出）。
- **bash 工具的 workdir 要用 Windows 路径**：`cd "/d/Work place/..."` 会报 No such file or directory，改用 `workdir` 参数；重定向路径含空格时 `.test-temp/x.log` 可能被拼成 `.test-tempx.log`。
- **中文乱码**：bash 管道里 dotnet/PowerShell 输出是 GBK，判定只看计数与退出码；要看干净输出就重定向到文件再 `read`（`read` 按 UTF-8 解码会失败，可用 Node 的 `TextDecoder("gbk")` 读）。
- **截图**：必须 `SetProcessDPIAware()` 后 `PrintWindow`。
- **托盘 Win11 折叠面板**是 XAML 岛，`GetWindowRect` 返回 0x0 截不到。
- **git 已启用**（2026-12-02 起，git 2.56.1）：仓库根即项目根、分支 `master`，仓库级占位身份 `WallpaperGuard Dev <dev@localhost>`。
- **Git 在 Machine PATH**（`C:\Program Files\Git\cmd`）：Git 安装之前打开的终端持有旧环境变量，表现为 `'git' 不是内部或外部命令`——重开终端即可。

## 7. 未完成与边界

- **路径设置改完要重启才生效**（v1.1.10）：不热重载 `GuardEngine`，因为影子根/备份根一换，旧 `index.json` 与新目录就是两套状态；程序只写配置并提示重启。
- **首次运行引导只覆盖三项**（v1.1.9）：Steam / 影子 / 备份。`AppId`、`PollSeconds`、`AutoStart`、`Notify`、`DryRun`、`IgnoreItemIds` 仍只走 `config.json`，刻意不做通用配置编辑器（`PRD.md` 第 3 节）。
- **磁盘余量只看备份卷、且只挡复制**（v1.1.11）：同卷 `Directory.Move` 不额外占空间，不做预检；阈值固定 10 GB（偏低）/ 2 GB（危险）写在 `DiskSpaceProbe`，不做配置项；读不到磁盘（网络盘断开 / 盘符消失）按「未知」处理并**不阻断备份**。
- **影子体检只在启动对账与手动对账时跑**（v1.1.11）：逐目录实测文件数，1,085 张影子时开销不小；每次备份成功后只刷容量与磁盘余量。体检只用于展示与 WARN 日志，**程序不会自动修复或删除对不上的影子**。
- **暂停不落盘**：只在内存生效，退出即恢复监控（有意的数据安全取舍）。
- **备份容量是按需全量扫描**：每次对账结束与每次备份成功后各遍历一次备份根，不做缓存/增量。
- **清理入口只到「打开备份目录」**：程序**永远不永久删除**任何备份；v1.1.12 起可在清理窗口勾选后**移入回收站**（可还原），本章其余内容仍是 v1.1.11 时点的记录。
- **备份详情只占一行**：`AutoEllipsis` 省略，完整文案在 ToolTip / 气泡。
- **150%（144 DPI）退出按钮左上圆角有 1px 半透明蓝线**：2026-12-03 已专项排查一轮（`VERIFICATION.md` 第 17 节，10 组假设全部排除），确认是**叠加在自绘之上的系统层**且**随按钮移动**（左移 40px 时 x 1109 → 1069），根因未定位，已按约定停手降级为已知外观问题。**别再加临时探针或掩盖式补丁。**
- 深色主题 / 高对比度未适配（明确不做）；无代码签名，SmartScreen 可能提示未知发布者。
- 开机自启动注册表写入未进自动化（冒烟统一 `--skip-startup`）。
- 真实 Steam 库只做过只读扫描，未执行任何写操作。

## 8. 后续建议

1. ~~部署 1.1.11~~（2026-12-03 20:52 已完成）：备份 `app.bak-v1110` → 覆盖 → 重启 PID 18012，`FileVersion 1.1.11.0`、dll `2322003689A076E2`、Core `FE8A1CAE6D553A7E`、图标 32x32，日志 WARN/ERROR 0。**下一步建议**：在真实库上手动点一次「立即对账」，看备份目录行是否出现 `备份盘 D:\ 剩余 …` 的悬停文案、以及 WARN 日志里有没有影子体检告警（自动化只覆盖了隔离目录的假数据）。
2. 下一批候选（见 `PROGRESS.md` 第 7 节）：**程序内清理旧备份**（要设计回收站语义，删错不可恢复）→ **深色模式**（明确不做，除非用户改主意）。144 DPI 蓝线优先级最低（若要继续，只剩 `RoundedButton.WndProc` 记消息 + `OnPaint` 返回后局部 `CopyFromScreen` 一条路）。
3. 升级流程固定为：退出程序（`Stop-Process` 后要循环 `Kill()` + `WaitForExit` + `Start-Sleep`，实测 `Stop-Process -Force` 后进程仍可能存活数秒）→ 先整份备份旧目录为 `app.bak-vXXX` → 用新 `dist\` **整目录**覆盖 `D:\WallpaperGuard\app`（不要只换 exe）→ 以 `--minimized` 重启 → 核对 `FileVersion` 与日志 WARN/ERROR 计数。

## 9. 部署历史

| 时间 | 版本 | 说明 |
|---|---|---|
| 2026-12-01 22:18 | 1.1.0 | 首次把 dist 覆盖到 `D:\WallpaperGuard\app`（原 v1.0.0 改名 `app.v1.0-backup-20261201`） |
| 2026-12-01 23:19 | 1.1.1 | 主界面 918x727 截图与关闭/唤醒测试通过 |
| 2026-12-02 12:47 | 1.1.2 | 换骑士盾 P 图标后重新发布覆盖 |
| 2026-12-02 22:04 | 1.1.7 | 部署前整份备份为 `app.bak-v114`（1.1.4）；日志 148 行、WARN/ERROR 0 |
| 2026-12-02 22:29 | 1.1.8 | 用户 m01300「部署」授权；旧版备份 `app.bak-v117`；`FileVersion 1.1.8.0`、exe `88EECF8E8EDF74FC`、dll `0AA485C93AAE28D4`；PID 25208；日志 155 行、WARN/ERROR 0 |
| 2026-12-03 19:25 | 1.1.9 | 用户 m00738「部署」授权；旧版备份 `app.bak-v118`（1.1.8.0）；覆盖后 `FileVersion 1.1.9.0`、dll `807243C9BC1244D4`、Core `4259E93422E00F8E`；重启 PID 23636，日志 19:25:50 走完「对账中 → 监控中」，WARN/ERROR 0 |
| 2026-12-03 20:02 | 1.1.10 | 用户 m01140「部署」授权；旧版备份 `app.bak-v119`（1.1.9.0，7 文件）；覆盖后 `FileVersion 1.1.10.0`、exe 533,504 B、dll `AA01B3AA0E1F9E01`、Core `D2E5609FF9A5A9F6`、图标 32x32；重启 PID **20256**，日志 113 行、WARN/ERROR 0 |
| 2026-12-03 20:52 | 1.1.11 | 用户 m01947「部署」授权；旧版备份 `app.bak-v1110`（1.1.10.0，7 文件）；覆盖后 `FileVersion 1.1.11.0`、exe 533,504 B、dll `2322003689A076E2`、Core `FE8A1CAE6D553A7E`、图标 32x32；重启 PID **18012**，日志第 129-135 行走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0** |

- v1.1.5 / v1.1.6 从未单独部署，其内容已包含在后继版本的二进制里。
- 回滚：把 `D:\WallpaperGuard\app.bak-v1110`（1.1.10）或 `app.bak-v119`（1.1.9）、`app.bak-v118`（1.1.8）、`app.bak-v117`（1.1.7）、`app.bak-v114`（1.1.4）整目录复制回 `app`。
- 自启动项当前为 `"D:\WallpaperGuard\app\WallpaperGuard.exe" --minimized`。
