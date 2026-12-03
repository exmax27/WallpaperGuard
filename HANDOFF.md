# WallpaperGuard 交接说明（v1.1.8）

日期：2026-12-03 18:30（本次只更新状态与排查记录，交付物仍是 v1.1.8）
工作区：`D:\Work place\DSH\wallpaper`
状态：**v1.1.8 为当前版本**（已构建、自检 229 项 / 0 失败、发布并部署到 `D:\WallpaperGuard\app`）；源码自 1.1.8 发布后**没有任何运行时改动**，只有文档（见 `CHANGELOG.md` 的 `[未发布]` 两条：git 落地、144 DPI 蓝线排查）。
**注意：安装位进程现在没在跑**——2026-12-03 排查蓝线时探针脚本用了不带路径过滤的 `Get-Process WallpaperGuard | Stop-Process`，把真实实例（PID 25208）一起停了。需要时双击 `D:\WallpaperGuard\app\WallpaperGuard.exe`，或重新登录让自启动项拉起（自启动注册表项未被改动）。

> 本文件是**当前状态快照 + 历史部署记录**。接手规矩以 `AGENTS.md` 为准、实时进度以 `PROGRESS.md` 为准；本文件回答"这东西现在是什么样、以前怎么演进、下次升级怎么走"。

## 1. 当前交付

- **保护核心（v1.0.0 起未变）**：同卷硬链接影子、三类工坊事件（取消订阅 / 下架或未知删除 / 更新）、启动全量对账 + 2s 轮询、下架备份、取消订阅只清理、**绝不覆盖已有备份**。
- **主界面（v1.1.0 起）**：状态胶囊 + 三张统计卡（已保护 / 最近备份 / 最近更新）+ 最近错误条 + 六个操作按钮 + 数据路径卡 + 页脚（自启动开关、结果提示、退出）。
- **按系统 DPI 等比缩放（v1.1.5）**：`src/WallpaperGuard.Core/DpiLayout.cs` 规划客户区尺寸与行盒，`src/WallpaperGuard.App/UiControls.cs` 的 `UiScale` 提供 `Px(...)` 统一缩放；所有像素过 `UiScale.Px`，字号走 `GraphicsUnit.Pixel`；`--dpi-override 96|120|144` 可强制渲染档位。
- **备份触发详情（v1.1.6）**：「最近备份」卡第二行显示 `备份成功｜触发：下架/未知删除 21:10:01 · workshop_log.txt:3`，失败时红色显示原因；完整文案同时挂 ToolTip 与气泡。`BackupDetail` 记录作品 id、路径、成功/失败、触发事件（含工坊日志行号）。
- **暂停监控（v1.1.7）**：托盘「暂停监控 ▸ 15 分钟 / 30 分钟 / 1 小时」与「立即恢复监控」；主界面「暂停监控 / 恢复监控」按钮。暂停期间 `PollOnceAsync` 直接返回且**不推进日志偏移**，到点自动恢复并补一次对账。
- **备份容量统计（v1.1.8）**：主界面「备份目录」行标题变为 `备份目录 · 备份 3 张 · 1.5 KB`，悬停给文件数与最大一张；托盘菜单加只读项 `备份：备份 3 张 · 1.5 KB`。程序**不代删备份**，清理靠「打开备份目录」。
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

## 3. 运行方式

- 双击 `D:\WallpaperGuard\app\WallpaperGuard.exe`：显示主界面并驻留托盘。
- 开机自启动：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WallpaperGuard`，命令带 `--minimized`。
- 关闭主界面 = 隐藏到托盘，保护继续；彻底退出用主界面「退出」或托盘「退出」。
- 程序已运行时再次双击：命名事件唤醒旧实例主界面，第二实例退出码 0。
- 托盘菜单顺序：打开主界面 / 状态 / 备份容量（只读）/ 分隔 / 打开备份·影子·日志·配置 / 分隔 / 立即对账 / 暂停监控 ▸ 15·30·60 分钟 / 立即恢复监控 / 分隔 / 退出。
- 命令行参数（`CommandLineOptions.cs`）：`--config` `--log-dir` `--state` `--smoke-ms` `--skip-startup` `--minimized` `--dpi-override <96|120|144>`。

## 4. 关键代码位置

**Core（`src/WallpaperGuard.Core/`，14 个文件 = 13 个 .cs + csproj）**

- `GuardEngine.cs`：`GuardStatus`(14，8 个参数：ProtectedCount / Phase / LastError / LastBackupPath / UpdatedUtc / LastBackupDetail / PauseUntilUtc / BackupUsage)、`BackupDetail`(16)、`IsPaused`(167)、`PauseUntilUtc`(177)、`Pause`(187)、`Resume`(206)、`RemainingPause`(223)、`EndPauseAsync`(241)、`PollOnceAsync`(369)、`ProcessPendingUpdatesAsync`(455)、`ReconcileCore`(487，尾部 584 扫容量)、`BackupShadowLocked`(639，成功分支 682 扫容量)、`HandleUnsubscribedRemoval`(738)、`HandleUnknownRemoval`(759)、`UpdateStatus`(991，1024 下发 `_backupUsage`)。
- `ShadowStore.cs`：`Build`（临时目录 → 原子 Move）、`Backup`（同卷 Move / 跨卷复制后实测文件数+字节）、`MeasureDirectory`(266) 委托给 `MeasureTree`(269)、`IsDestinationComplete`、`FormatBytes`。
- `BackupInventory.cs`（v1.1.8 新增）：`record BackupInventory`(7)、`Empty`(14)、`Scan`(21)——只认 `uint.TryParse` 成功的子目录，`.copying-*` 自动跳过。
- `WorkshopLog.cs`：解析 5 类事件；`LastRemovalEvent`(72) 供备份详情取触发行号。
- `DashboardText.cs`（纯文案，P8 断言）：`ProtectedSummary`(13)、`LastBackup`(16)、`RelativeTime`(29)、`BackupTrigger`(45)、`BackupStatusWord`(70)、`BackupDetailText`(74)、`RemainingText`(78)、`PauseStatus`(95)、`PauseMenuText`(106)、`BackupUsage`(115)、`BackupUsageDetail`(126)、`ReconcileResult`(145)。
- 其余：`DpiLayout.cs`（缩放规划）、`SteamWorkshop.cs` / `KeyValues.cs`（ACF 与 libraryfolders.vdf）、`AppConfig.cs`、`PathUtil.cs`（`Long()` 长路径）、`Logger.cs`、`Notifier.cs`、`NativeMethods.cs`。

**App（`src/WallpaperGuard.App/`，12 个文件 = 10 个 .cs + app.manifest + csproj）**

- `DashboardForm.cs`：`BuildLayout`(95)、`BuildHeader`(144)、`BuildCards`(210)、`BuildCard`(237)、`BuildError`(338)、`BuildActions`(366)、`BuildPaths`(406)、`AddPathRow`(459)、`BuildFooter`(478)、`LayoutFooter`(531)、`UpdateStatus`(565，593 写容量标题)、`PhasePalette`(613)、`OnTogglePause`(627)、`OnReconcile`(653)、`Icon = AppIcon.App`(109)、`OnFormClosing`(726)。
- `TrayContext.cs`：`_usageItem`(16)、`_pauseItem`(18)、`_resumeItem`(19)、菜单装配(52 起)、`UpdateStatus`(81)、`RefreshPauseItems`(112)、`RefreshUsageItem`(125)、`Pause`(131)、`ResumeMonitor`(146)、`TrayIconColor`(160)、`IconForPhase`(169)。
- `UiControls.cs`：`UiTheme`、`UiScale`、`RoundedPanel`、`RoundedButton`、`StatusPill`、`Glyph`/`GlyphBadge`、`PathRow`(494，`Caption` 535 可写、`SetHint` 554)。
- 其余：`Program.cs`（单实例、`UiScale.Initialize`、冒烟）、`AppIcon.cs`、`ShellLauncher.cs`、`StartupManager.cs`、`CommandLineOptions.cs`、`ShowDashboardSignal.cs`、`WinNotifier.cs`（含 `UiText.Truncate`）。

**自检（`tests/WallpaperGuard.SelfTest/Program.cs`，单文件 229 项）**

`RunP0`(151) 路径与配置 / `RunP1`(197) KeyValues / `RunP2`(245) 工坊日志解析 / `RunP3`(361) 影子构建 / `RunP4`(424，含备份容量 7 项) 备份与清理 / `RunP4Events`(545) 端到端事件 / `RunP5`(622) 启停 / `RunP10`(669) 暂停监控 21 项 / `RunP8`(760，含容量文案) 纯文案 / `RunP9`(847) DPI 规划。

## 5. 验证命令与结果（2026-12-02 实测）

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 两份构建：**0 警告、0 错误**。
- 自检 `--phase all`：**229 项、失败 0 项、退出码 0**（日志 `.test-temp/selftest-v118-final.log`，`OK` 计数 229 / `FAIL` 计数 0）。
- publish 退出码 0：`dist\WallpaperGuard.exe` 533,504 B / FileVersion **1.1.8.0** / `ExtractAssociatedIcon` **32x32**；`WallpaperGuard.dll` 3,121,664 B / SHA256 前 16 位 `0AA485C93AAE28D4`；`WallpaperGuard.Core.dll` 80,896 B / `5EE3D79A9F23FADD`；exe `88EECF8E8EDF74FC`。
- DPI 实测：96 档客户区 900x680、外框 918x727（`.test-temp/dual-96.print.png`）；125%（系统实际）系数 1.25、客户区 1125x850、外框 1143x897（`.test-temp/dpi-125.png`）；144 档本机收缩到系数 1.399、客户区 1259x951、外框 1277x998（`.test-temp/dual-144.print.png`）。
- 冒烟（隔离配置，不碰真实数据）：

      ./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json --log-dir .test-temp/v11smoke/logs1 --state .test-temp/v11smoke/state1.json --smoke-ms 6000 --minimized --skip-startup

## 6. 环境注意事项

- **DSH 沙箱**：workspace-write 下 Bash 起不来（`MSYS requires internal named pipes`），任何 `dotnet` / `powershell` / 截图都要一次性 `sandbox_permissions:"danger-full-access"`；只读校验也可直接用 `run_code` 的 Node 文件 API（已用于读部署后的 dll 字符串）。
- **覆盖安装位必须用户本人在聊天里授权**：`ask_user_question` 的选项不算，auto-mode 审核会拒。
- **PowerShell 引号**：bash 双引号会吃掉 `$p` / `$env:`，一律写 ASCII-only `.ps1` 再 `-File`。
- **文件占用**：publish / 构建前先停掉 `bin` 里跑着的实例，否则 `MSB3027/MSB3021`；停测试实例用 `.test-temp/stop-test-instance.ps1`（按路径过滤，避免误杀安装位）。**已踩过**：2026-12-03 的探针脚本写成 `Get-Process WallpaperGuard | Stop-Process`，把 `D:\WallpaperGuard\app` 的真实实例一起杀了——凡是要停进程，必须先过滤 `Path` 前缀。
- **中文乱码**：bash 管道里 dotnet/PowerShell 输出是 GBK，判定只看计数与退出码，要看干净输出就重定向到文件再 `read`。
- **截图**：必须 `SetProcessDPIAware()` 后 `PrintWindow`；截新构建前先停真实实例（单实例互斥量会让第二个进程只唤醒旧窗口后退出）。
- **托盘 Win11 折叠面板**是 XAML 岛，`GetWindowRect` 返回 0x0 截不到；托盘验收靠读嵌入资源主色 + 日志里的状态切换。
- **git 已启用**（2026-12-02 起，git 2.56.1）：仓库根即项目根、分支 `master`，仓库级占位身份 `WallpaperGuard Dev <dev@localhost>`。`git log` 记改了什么，`CHANGELOG.md` 记为什么这么改。
- **Git 在 Machine PATH**（`C:\Program Files\Git\cmd`，2026-12-02 22:44 安装）：新的终端能直接解析到；**在 Git 安装之前打开的终端（含启动更早的 Explorer 派生的子进程）持有旧环境变量**，表现为 `'git' 不是内部或外部命令`——重开终端即可，不是 PATH 配置错误，不要去改系统 PATH。

## 7. 未完成与边界

- **暂停不落盘**：只在内存生效，退出即恢复监控（有意的数据安全取舍）。
- **暂停态外观无截图**：自动点击桌面控件被权限审核拦过，改由 `RunP10` 断言 + 日志覆盖；要图需用户手动点一次。
- **备份容量是按需全量扫描**：每次对账结束与每次备份成功后各遍历一次备份根，不做缓存/增量；备份目录很大时对账略慢。
- **清理入口只到「打开备份目录」**：程序不代删任何备份。
- **备份详情只占一行**：`AutoEllipsis` 省略，完整文案在 ToolTip / 气泡。
- **150%（144 DPI）退出按钮左上圆角有 1px 半透明蓝线**：2026-12-03 已专项排查一轮（`VERIFICATION.md` 第 17 节，10 组假设全部排除），确认是**叠加在自绘之上的系统层**且**随按钮移动**（左移 40px 时 x 1109 → 1069），根因未定位，已按约定停手降级为已知外观问题。首次发现记录见 `VERIFICATION.md` 13.5 节。**别再加临时探针或掩盖式补丁。**
- 深色主题 / 高对比度未适配；无代码签名，SmartScreen 可能提示未知发布者。
- 开机自启动注册表写入未进自动化（冒烟统一 `--skip-startup`），由代码审查与自检覆盖。
- 真实 Steam 库只做过只读扫描，未执行任何写操作。

## 8. 后续建议

1. 想要暂停态外观证据：手动点托盘「暂停监控 → 15 分钟」，再跑 `.test-temp/dpi-run.ps1` 截 96 / 144 两档。
2. 下一批候选（见 `PROGRESS.md` 第 7 节，按价值排序）：**深色模式**（`UiTheme` 改为按主题取值，牵动 `RoundedPanel`/`StatusPill`/`Glyph` 自绘）→ **首次运行引导**（要先改 `PRD.md` 第 9 节「不做图形化配置编辑器」的范围，属需求决定）→ 程序内删除旧备份。144 DPI 蓝线本轮已挖过、优先级最低（若要继续，只剩 `RoundedButton.WndProc` 记消息 + `OnPaint` 返回后局部 `CopyFromScreen` 一条路）。
3. 升级流程固定为：退出程序 → 用新 `dist\` **整目录**覆盖 `D:\WallpaperGuard\app`（不要只换 exe）→ 先整份备份旧目录为 `app.bak-vXXX` → 启动后核对 `FileVersion` 与日志 WARN/ERROR 计数。

## 9. 部署历史

| 时间 | 版本 | 说明 |
|---|---|---|
| 2026-12-01 22:18 | 1.1.0 | 首次把 dist 覆盖到 `D:\WallpaperGuard\app`（原 v1.0.0 改名 `app.v1.0-backup-20261201`） |
| 2026-12-01 23:19 | 1.1.1 | 主界面 918x727 截图与关闭/唤醒测试通过 |
| 2026-12-02 12:47 | 1.1.2 | 换骑士盾 P 图标后重新发布覆盖 |
| 2026-12-02 22:04 | 1.1.7 | 部署前整份备份为 `app.bak-v114`（1.1.4）；日志 148 行、WARN/ERROR 0 |
| 2026-12-02 22:29 | 1.1.8 | 用户 m01300「部署」授权；旧版备份 `app.bak-v117`；7 文件覆盖；`FileVersion 1.1.8.0`、exe `88EECF8E8EDF74FC`、dll `0AA485C93AAE28D4`；PID 25208；日志 155 行、WARN/ERROR 0 |

- v1.1.5 / v1.1.6 从未单独部署：本项目是 xcopy 全量覆盖、无增量步骤，它们的内容已包含在 1.1.8 的二进制里。
- 回滚：把 `D:\WallpaperGuard\app.bak-v117`（1.1.7）或 `app.bak-v114`（1.1.4）整目录复制回 `app`。
- 自启动项当前为 `"D:\WallpaperGuard\app\WallpaperGuard.exe" --minimized`。
