# WallpaperGuard 交接说明（v1.1.18 全量快照 + v1.1.24 / v1.1.25 交接补记）

> **最新状态以 `PROGRESS.md` 为准**：当前代码是 **v1.1.25**（第二轮审计修复 19 条），已过门禁（构建 0 警告 0 错误、`SelfTest --phase all` **673 项** / 0 失败 / 退出码 0），**已 publish（19:21，dist = 1.1.25.0）、已出两种安装包（19:22）、已跑 96/144 截图（19:20）、已提交 git（`b70db31` / `090953b` / `2bb02c7`）、已部署（19:32，安装位 1.1.25.0 / PID 45328，旧版备份 `app.bak-v1124`）** —— v1.1.25 发布链 5 件事全部完成，无遗留待办。本文件正文其余部分是 v1.1.18 时点的快照（部署历史、结构行号等），数字以 `PROGRESS.md` 为准。

日期：2026-12-05 18:13（**v1.1.18 已构建、自检 468 项 / 0 失败、publish 为 1.1.18.0，18:13 已部署到安装位**。v1.1.18 是 `PERF.md` 阶段二的高危优化 4 条：空转不写 state.json、日志无变化不开句柄、`UpdateStatus` 不再枚举影子根、影子体检移到对账之后后台跑——功能语义零变化，实测空转 CPU 归零、启动对账关键路径 1852.53 ms → 45.27 ms。**上一版 v1.1.17 已构建、自检 468 项 / 0 失败、publish 为 1.1.17.0，12:20 已部署到安装位**。v1.1.17 是 `AUDIT.md` 阶段二的 5 条 Medium 修复：配置不再被误判损坏、命令行写错直接退出、工坊日志单次读取加 8 MB 上限、explorer 与自启动命令行不再裸拼路径；#5/#7 两条 Low 登记为技术债。v1.1.16 的「影子缺失气泡」、v1.1.15 的自愈/便携/多库、v1.1.14 的黑底与托盘见第 1 节与 `VERIFICATION.md` 第 21-24 节）
工作区：`D:\Work place\DSH\wallpaper`（分支 `master`，v1.1.18 的 publish/部署记录尚未提交）
状态：**`dist` 与安装位 `D:\WallpaperGuard\app` 都是 v1.1.18.0**（dist 18:13 publish / 安装位 18:13 覆盖，533,504 B，dll `A9E5494D3037C32B` / Core `04FCEDF86DD3C48D`，图标 32x32；旧版 1.1.17.0 已整份备份为 `D:\WallpaperGuard\app.bak-v1117`，再前的 1.1.16.0 为 `app.bak-v1116`）。安装位**当前正在运行 v1.1.18.0**（托盘常驻，日志 WARN/ERROR 0，60 秒空转 CPU 增量 0 秒、state.json 零写入；PID 每次重启都变，以进程 `Path` 是否以 `D:\WallpaperGuard\app\` 开头为准——部署后为 **35076**）。**覆盖安装位需要用户在聊天里说「部署」**（选项卡片不算授权）。

> 本文件是**当前状态快照 + 历史部署记录**。接手规矩以 `AGENTS.md` 为准、实时进度以 `PROGRESS.md` 为准；本文件回答"这东西现在是什么样、以前怎么演进、下次升级怎么走"。

## 1. 当前交付

- **保护核心（v1.0.0 起未变）**：同卷硬链接影子、三类工坊事件（取消订阅 / 下架或未知删除 / 更新）、启动全量对账 + 2s 轮询、下架备份、取消订阅只清理、**绝不覆盖已有备份**。
- **主界面**：状态胶囊 + 三张统计卡（已保护 / 最近备份 / 最近更新）+ 告警条（红=错误、琥珀=磁盘告警）+ **七个操作按钮**（立即对账 / 暂停监控 / 打开备份目录 / 打开影子目录 / 打开日志 / 打开配置文件 / 路径设置）+ 数据路径卡（**备份目录行多一个次级按钮「清理」**）+ 页脚（自启动开关、结果提示、退出）。
- **按系统 DPI 等比缩放（v1.1.5）**：`src/WallpaperGuard.Core/DpiLayout.cs` 规划客户区尺寸与行盒，`src/WallpaperGuard.App/UiControls.cs` 的 `UiScale` 提供 `Px(...)` 统一缩放；所有像素过 `UiScale.Px`，字号走 `GraphicsUnit.Pixel`；`--dpi-override 96|120|144` 可强制渲染档位。
- **备份触发详情（v1.1.6）**：「最近备份」卡第二行显示 `备份成功｜触发：下架/未知删除 21:10:01 · workshop_log.txt:3`，失败时红色显示原因；完整文案同时挂 ToolTip 与气泡。
- **暂停监控（v1.1.7）**：托盘「暂停监控 ▸ 15 分钟 / 30 分钟 / 1 小时」与「立即恢复监控」；主界面「暂停监控 / 恢复监控」按钮。暂停期间 `PollOnceAsync` 直接返回且**不推进日志偏移**，到点自动恢复并补一次对账。
- **备份容量统计（v1.1.8）**：主界面「备份目录」行标题 `备份目录 · 备份 3 张 · 1.5 KB` + 悬停明细；托盘只读项 `备份：…`。
- **首次运行引导（v1.1.9）**：缺 `config.json` 时先弹向导，用注册表探测 Steam 根目录并预填影子 / 备份推荐路径，三项分别校验（空 / 缺目录 / 缺 `steamapps` / 影子跨卷 / 放进工坊内容 / 备份与影子相同），全通过才亮起「保存并启动」；`--setup` 可强制打开，`--no-wizard` 与所有自动化参数（`--config` / `--dpi-override` / `--smoke-ms`）都不会弹窗。
- **路径设置入口（v1.1.10）**：同一个向导加 `settingsMode`，运行中可从主界面「路径设置」按钮或托盘「路径设置…」重开，改 Steam / 影子 / 备份三路径。改的是 `AppConfig.Clone()` 副本（`IgnoreItemIds` 独立），只写 `config.json`，界面提示**重启后生效**（不做进程内热重载）。
- **磁盘空间预警（v1.1.11）**：`DiskSpaceProbe` 读备份卷余量（读不到返回 null 且不阻断）；跨卷复制前按实测字节数预检、复制后须仍留 2 GB，否则 `BackupOutcome.NotEnoughSpace` 并**原样保留影子**；同卷 `Directory.Move` 不预检。
- **影子健康检查（v1.1.11）**：`ShadowStore.InspectHealth` 拿 `index.json` 与实际目录对账（与索引不符 / 目录缺失 / 索引无记录），只读不修，结果显示在「已保护壁纸」卡详情行（正常收起）。
- **程序内清理旧备份（v1.1.12）**：备份目录行「清理」按钮 / 托盘「清理旧备份…」打开 `CleanupForm`，按修改时间倒序列出备份根下的作品 id 目录（文件数 / 占用 / 最后修改），勾选后**移入 Windows 回收站**（二次确认，默认按钮「否」）；三重路径校验，**绝不永久删除**，`config.DryRun` 打开时只演练。
- **回收站双层实测保险（v1.1.13）**：删除**前**逐卷 `SHQueryRecycleBin`，读不到回收站就一张都不删；删除**后**再查条目数，没严格增加就判失败并提示"可能已被永久删除"。理由见 `VERIFICATION.md` 第 20 节——实测到过 `SHFileOperation` 返回 0、目录消失、回收站却没多条目。
- **按钮黑底修复 + 托盘图标放大（v1.1.14）**：圆角控件（`RoundedPanel`/`RoundedButton`/`StatusPill`/`GlyphBadge`/`PathRow`）原来只填圆角路径**内部**，外侧那圈靠系统擦除，首次显示或从托盘重新 `Show` 时未绘制即纯黑——已改为 `UiTheme.FillBackdrop`（父色 `A != 255` 时退回实色 fallback）在 `OnPaintBackground` 与 `OnPaint` 开头整块铺底，并在 `DashboardForm.RepaintAll()` 整窗 `Invalidate(true)`。托盘图标改为墨迹紧裁 `Crop(tray, 0)` + `fill=1.0` + 小尺寸补 alpha，20px 帧墨迹 15x20（旧 15x19）、meanAlpha 161→185，真实托盘实测 16x20 与邻居一致。
- **换机自愈 + 便携数据目录 + 多库展示（v1.1.15）**：①`Program.RunRepairIfNeeded`(170) 在 `LoadOrCreateAt` 之后、`Validate` 之前用 `SetupProbe.Inspect` 体检三条路径，不成立就 `logger.Warn("配置路径不可用：…")`、用 `DetectSteamPath` + `Suggest*` 覆盖 `config.Clone()` 副本、弹 `SetupWizardForm` 的 `WizardMode.Repair`（标题「WallpaperGuard 路径修复」、说明行 `DashboardText.RepairReason` 逐条点名），保存后重读配置再启动保护；`--no-wizard`/`--smoke-ms` 跳过，`--dpi-override` 不跳。②`--data-dir <path>` / `--portable` 把配置、状态、日志一起搬走（`AppConfig.UseDataDir`(40)，`DataDir`(29)/`ConfigPath`(34) 随之变化），`StartupManager.BuildCommand`(42/48) 把 `--data-dir` 写进 HKCU Run。③向导多一行「检测到的 Steam 库：…（N 张壁纸 · 可建影子 / 不在影子目录所在卷，建不了影子）」，由 `SetupProbe.ListLibraries`(68) 提供，多库且建不了影子时整行标红。**只展示、不改「影子必须同卷」这条不变量**。
- **「影子缺失」也会弹气泡（v1.1.16）**：`GuardEngine.BackupShadowLocked` 的 `BackupOutcome.ShadowMissing` 分支（原 768-783 行）此前只 `UpdateStatus("监控中", error: $"影子缺失：{id}", …)` + `_log.Warn`，是五条备份结局里唯一不弹气泡的一条。现在补 `Notify(NotificationLevel.Warning, "影子缺失，无法备份", $"{id} 的影子已丢失，无法备份（{DashboardText.BackupTrigger(missing)}）。请检查影子目录。")`(781-782)。用 Warning 而不是 Error：该分支是 TOCTOU 兜底（调用前 `HasShadow` 判过、且在作品级锁内），命中说明有人在程序外动了影子目录，不等于程序故障。Core 的通知只有一个出口 `GuardEngine.Notify`(1149)，先判 `_config.Notify`(1151)，气泡标题/正文再被 `UiText.Truncate` 截到 63/255 字符。
- **清理成功路径的 GUI 端到端验证（2026-12-04 19:30 补完，代码零改动）**：真实库的清理功能此前只在底层 Win32 与自检注入路径上验过；本轮用隔离数据（3 个假备份，1.51 KB）在 `%TEMP%\wg-gui115` 与 `D:\WallpaperGuard\probe`（**与真实备份同卷 D:**）两轮跑通完整流程——点「清理」→ 968x722、ROWS=3 → 「全选」后状态行「共 3 张 · 1.51 KB｜已选 3 张 · 1.51 KB」→ 确认框 568x222（默认「否」）→ 点「是」→ **回收站 15 → 18 条、备份目录清空、结果行「已把 3 张备份（1.51 KB）移入回收站。」**；随后用 `Shell.Application` 的 `Verbs()` 含「还原」项 `DoIt()` 全部还原，文件数/字节与删除前逐项相同。真实安装位只做「打开清理窗口 → 取消」（968x722、ROWS=41、状态行「共 41 张 · 3.31 GB｜未选择任何备份」），真实备份库全程 **42 目录 / 359 文件 / 3,567,262,318 B 未变**。过程中定位到一条环境陷阱：**工作区内自编译的 exe 调 `SHQueryRecycleBin` 返回 `0x80070005`**，换个目录就正常——是 DSH 沙箱限制，不是 bug（见 `VERIFICATION.md` 第 22 节、`AGENTS.md` 第 8 节）。
- **审计阶段二的 5 条 Medium 修复（v1.1.17）**：①**配置不再被误判损坏**——`AppConfig.Normalize()`(116) 拆出 `NormalizePaths()`(130)/`NormalizeOne`(141)，`LoadOrCreateAt`(61) 用它，单条路径为空只退回该项默认值 + 记 ERROR + 回写，**不再把整份配置改名 `config.invalid-*.json` 重写**（旧行为会丢掉 `IgnoreItemIds`/`AppId`/`BackupRoot`）。②**命令行写错不再静默继续**——`CommandLineOptions.Parse(args, out errors, out warnings)`(36)，缺值/空串/非法路径/非整数/**值本身是另一个参数**都记 error，`Program.Main`(28-46) 弹「命令行参数有误，程序未启动」+ 参数速查表后退出（旧版 `--smoke-ms abc` 会让守卫整体失败、冒烟不开、脚本永远等不到退出）；未知参数仍只记 WARN；路径参数统一过 `PathUtil.Normalize`。③**工坊日志单次读取上限 8 MB**——`WorkshopLogReader.MaxReadBytes`(86)/`LastReadTruncated`(89)/`SkippedOversizeLines`(92)，`ReadFrom`(94) 不再按剩余长度整块 `new byte[]`（GB 级日志会 OOM），`GuardEngine.PollOnceAsync`(436) 补读一次并 WARN 跳过的超长行。④**命令行不再裸拼路径**——新增 `PathUtil.QuotedArgument`(46)，`ShellLauncher`(14/30-31)/`TrayContext`(238/257)/`StartupManager`(67) 共用（旧版路径里一个引号就能给 explorer 追加参数）。⑤**同类点一起收**：`index.json`/`state.json`/`libraryfolders.vdf`/`appworkshop_*.acf`/`project.json`/`config.json` 全部改走新增的 `PathUtil.ReadAllTextLimited`(58，缺失文件返回空串)。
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
| 1.1.12 | 程序内清理旧备份（`BackupCleaner` + `IRecycler`/`ShellRecycler` + `CleanupForm` + `PathRow.actionText`），333 → 378 项；已部署（21:48） |
| 1.1.13 | 回收站双层实测保险（`SHQueryRecycleBin` + 前置校验 + 后置 `VolumesWithoutGrowth`），378 → 386 项；已部署（22:28） |
| 1.1.14 | 按钮黑底修复（`UiTheme.BackdropOf`/`FillBackdrop` + `RepaintAll`）+ 托盘图标放大（`Crop(tray,0)`、`fill=1.0`、小尺寸补 alpha），仍 386 项；已部署（12-04 18:30） |
| 1.1.15 | 换机自愈（`Program.RunRepairIfNeeded` + `WizardMode.Repair` + `SetupProbe.NeedsRepair`）+ 便携数据目录（`AppConfig.UseDataDir` + `--data-dir`/`--portable` + `StartupManager.BuildCommand(string?)`）+ 向导多库展示（`SteamLibrary`/`ListLibraries`/`LibrarySummary`），386 → **415 项**；已部署（12-04 20:36） |
| 1.1.16 | 补「影子缺失」气泡（`GuardEngine.BackupShadowLocked` 的 `BackupOutcome.ShadowMissing` 分支 + `Notify(Warning, "影子缺失，无法备份", …)` 781-782），415 → **421 项**（`RunP4` +6）；已 publish（21:15）、已提交 `447f31c`、已部署（21:22） |
| 1.1.17 | 审计阶段二 5 条 Medium 修复（配置路径不判损坏 / 命令行错误退出 / 日志 8 MB 上限 / 命令行引号转义 + 读写上限同类点），421 → **468 项**（`RunP14` 29 + `RunP0` 8 + `RunP3` 9 + `RunP1` 1）；提交 `4b65bc4`→`563aa98`→`03a595a`→`1520f37`→`5acb16a`→`3293a46`→`6f93650`→`cddfbdf`→`e37d6c4`；**已 publish（12:19）、已部署（12:20）** |

## 3. 运行方式

- 双击 `D:\WallpaperGuard\app\WallpaperGuard.exe`：显示主界面并驻留托盘。
- 开机自启动：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WallpaperGuard`，命令带 `--minimized`。
- 关闭主界面 = 隐藏到托盘，保护继续；彻底退出用主界面「退出」或托盘「退出」。
- 程序已运行时再次双击：命名事件唤醒旧实例主界面，第二实例退出码 0。
- 托盘菜单顺序（`TrayContext.cs:57-74`）：打开主界面 / 状态 / 备份容量（只读）/ 备份盘（只读）/ 分隔 / 打开备份目录 / **清理旧备份…(64)** / 打开影子目录 / 打开日志 / 打开配置 / **路径设置…(68)** / 分隔 / 立即对账 / 暂停监控 ▸ 15·30·60 分钟 / 立即恢复监控 / 分隔 / 退出。
- 命令行参数（`CommandLineOptions.cs`）：`--config` `--log-dir` `--state` `--smoke-ms` `--skip-startup` `--minimized` `--dpi-override <96|120|144>` `--setup` `--no-wizard` `--data-dir <path>` `--portable`（v1.1.15；后两个把配置/状态/日志搬到指定目录或 exe 同级 `data`，须在建 `Logger` 之前生效）。

## 4. 关键代码位置

**Core（`src/WallpaperGuard.Core/`，17 个文件 = 16 个 .cs + csproj）**

- `GuardEngine.cs`：`GuardStatus`(6，**10 个参数，末尾两个是 `Disk` / `Health`**)、`BackupDetail`(19)、`ReconcileSummary`(29)、`IsPaused`(174)、`PauseUntilUtc`(184)、`Pause`(194)、`Resume`(213)、`RemainingPause`(230)、`EndPauseAsync`(248)、`PollOnceAsync`(433)、**`ListBackups`(377)**、**`CleanupBackupsAsync`(384，抢同一个 `_reconcileGate`，403 调 `RefreshEnvironment(includeHealth:false)`)**、`ReconcileCore`(576，尾部 680 调 `RefreshEnvironment()` 后 682 调 `ScheduleHealthScan()`)、`ProcessOrphanShadowLocked`(712)、`BackupShadowLocked`(736，成功分支 779 调 `RefreshEnvironment(includeHealth: false)`，**`ShadowMissing` 分支 814**)、`HandleUnsubscribedRemoval`(854)、`HandleUnknownRemoval`(875)、**`RefreshEnvironment`(1148，容量 + 磁盘)**、**`ScheduleHealthScan`(1106，后台单飞体检)**、`UpdateStatus`(1170，下发 `_diskSpace` / `_shadowHealth`)、**`Notify`(1219，全库唯一通知出口，先判 `_config.Notify`)**。
- `BackupCleaner.cs`（v1.1.12 新增，v1.1.13 加保险）：`BackupItem`(7)、`CleanupResult`(13，`Empty` 23、`Ok` 27)、`RecycleResult`(31)、`IRecycler`(37)、**`ShellRecycler`(50)**（`_binProbe` 54 / `ctor(binProbe)` 62 / `Recycle` 67——**前置校验 72-93**、`SHFileOperationW` 97-127、**后置实测 129-140**）、**`VolumesWithoutGrowth`(151，纯函数可单测)**、`BackupCleaner`(172) 的 `List`(175) 与 `Recycle`(229，三重校验 + dryRun + 删后逐目录 `Directory.Exists`)。
- `NativeMethods.cs`：`CreateHardLink`(8)、`SHFileOperation`(20)、**`SHQueryRecycleBin`(27) + `QueryRecycleBinItems`(31)**（返回 `long?`，读不到是 null）；常量 `FoDelete`/`FofSilent`/`FofNoConfirmation`/`FofAllowUndo`/`FofNoConfirmMkDir`/`FofNoErrorUi`。
- `ShadowStore.cs`：`BackupOutcome`(19，含 `NotEnoughSpace`)、`ShadowHealth`(31)、`BeginIndexBatch`(103，批量落盘作用域)、`ShadowIds`(157)、`Build`(173，临时目录 → 原子 Move)、`Remove`(253)、`Backup`(277，跨卷复制前预检 + 复制后实测)、`IsDestinationComplete`(367)、`InspectHealth`(389)、`MeasureDirectory`(434) → `MeasureTree`(437)、`EnumerateFilesSafe`(483)、`SaveIndexLocked`(613，`File.Replace` 留 `.bak`)、`FormatBytes`。
- `DiskSpace.cs`（v1.1.11）：`DiskSpaceLevel`(6)、`record DiskSpace`(13)、`DiskSpaceProbe`(23)、`LowThresholdBytes`(26 = 10 GB)、`CriticalThresholdBytes`(29 = 2 GB)、`Level`(31)、`HasRoom`(46)、`RootOf`(57)、`Check`(76)。
- `BackupInventory.cs`：`record BackupInventory`(7)、`Empty`(14)、`Scan`(21)。
- `SetupProbe.cs`（v1.1.9，v1.1.15 扩）：`SetupIssue`(6)、`SetupInspection`(31)、**`SteamLibrary`(54，`Path`/`ItemCount`/`HasContentDir`/`CanHostShadow`)**、`DefaultAppId`、**`ListLibraries`(68，复用 SteamWorkshop.FindLibraries)**、**`NeedsRepair`(91)**、`DetectSteamPath`(94)、`SuggestShadowRoot`/`SuggestBackupRoot`、`Inspect`(140)。**只读、不建目录**。
- `AppConfig.cs`（**v1.1.17：`Normalize()` 116 / `NormalizePaths()` 130 / `NormalizeOne` 141；`LoadOrCreateAt` 61 的 try 块 75-96 用 `NormalizePaths` + 回写**）：属性 `SteamPath`/`AppId`/`ShadowRoot`/`BackupRoot`/`AutoStart`/`Notify`/`UpdateRefreshDelaySeconds`/`PollSeconds`/`DryRun`/`IgnoreItemIds`、**`DefaultDataDir`(19，=%APPDATA%\WallpaperGuard)、`DataDir`(29，=`_dataDirOverride ?? DefaultDataDir`)、`UsesCustomDataDir`(32)、`ConfigPath`(34)、`UseDataDir`(40)**、`LoadOrCreateAt`、`Normalize`、`SaveAt`、`Clone`(深拷贝)、`Validate`（只 Warn/Error、不阻断）。
- `DashboardText.cs`（纯文案，P8/P11/P12/P13 断言）：`ProtectedSummary`(13) … `BackupUsage`(115) / `BackupUsageDetail`(126)、`ReconcileResult`(145)、`SetupHeaderTitle`(154) … `SettingsWindowTitle`(218) 起整套 `Settings*`、`DiskSummary`(244) / `DiskDetail`(253) / `DiskWarning`(264) / `ShadowHealthSummary`(282) / `ShadowHealthDetail`(296)、**v1.1.12 清理段 297-400**（`CleanupIntro` 307、`CleanupMenuText` 338、`CleanupPathRowButton` 341、`CleanupSummary` 347、`CleanupSelection` 356、`CleanupConfirm` 365、`CleanupItemCaption` 371、`CleanupResultText` 377）。
- 其余：`WorkshopLog.cs`（5 类事件、`LastRemovalEvent` 72；**v1.1.17：`MaxReadBytes` 86 / `LastReadTruncated` 89 / `SkippedOversizeLines` 92 / `ReadFrom` 94，超长行跳过与偏移推进 135-141**）、`DpiLayout.cs`、`SteamWorkshop.cs` / `KeyValues.cs`、`PathUtil.cs`（`Long()`；**v1.1.17 新增 `QuotedArgument` 46、`ReadAllTextLimited` 58**）、`Logger.cs`、`Notifier.cs`。

**App（`src/WallpaperGuard.App/`，14 个文件 = 12 个 .cs + app.manifest + csproj）**

- `DashboardForm.cs`：`OpenPathSettings`(72)、`ShowDashboard`(81)、**`RepaintAll`(101，整窗 `Invalidate(true)`+`Update()`)**、`BuildLayout`(122)、`Icon = AppIcon.App`(136)、`BuildHeader`(171)、`BuildCards`(237)、`BuildCard`(270)、`BuildError`(371)、`BuildActions`(399，**7 个按钮已占满 96 DPI 一行，别加第 8 个**)、`BuildPaths`(444，**RowCount 5 + 4 行 Percent 25，别加行**)、**`_backupPathRow = AddPathRow(table,2,…)`(486-488) / `ActionRequested += OpenCleanup`(489)**、`AddPathRow`(499)、`BuildFooter`(525)、`UpdateStatus`(614)、`ApplyBannerPalette`(692)、`PhasePalette`(708)、`OnTogglePause`(722)、`OnReconcile`(748)、**`OpenCleanup`(800)**、`OpenSetupWizard`(828)、`OnFormClosing`(868)。
- `CleanupForm.cs`（v1.1.12 新增，412 行）：构造 `(GuardEngine, Logger)`(31)、`Changed`(41)、`Result`(44)、`BuildLayout`(46，`ClientSize 760x540`、root 5 行 84/56/Percent/34/56)、`BuildHeader`(82)、`BuildIntro`(128，`AutoEllipsis=false` 放两行)、`BuildList`(144，ListView + CheckBoxes)、`BuildStatus`(178)、`BuildFooter`(195)、`LoadItems`(230，**`_loading` 挡 `ItemChecked` 重入**)、`CheckedItems`(263)、`UpdateSummary`(276)、`ToggleSelected`(305)、`ToggleAll`(314)、`OnRecycle`(333，二次确认默认「否」)、`SetBusy`(384)、`SetStatus`(395)、`ProcessCmdKey`(401)。
- `SetupWizardForm.cs`（v1.1.9 新增、v1.1.10 双模式、v1.1.15 三模式）：**`WizardMode`(8，FirstRun/Settings/Repair)**，构造函数 `(seed, configPath, log, autoDetect, mode = WizardMode.FirstRun, repairReason = null)`；`BuildLayout`（说明行 `RowStyles` 用 `SizeType.AutoSize`，109-111）/ `BuildHeader` / `BuildIntro`(180，`AutoSize` + `MaximumSize` 防止长文案被裁) / `BuildFields`(含多库摘要行 `RefreshLibraries`) / `AddField` / `BuildStatus` / `BuildFooter` / `AutoFill` / `UpdateInspection` / `OnSave` / `Skip` / `ModeName`。**三种模式只在标题/说明/按钮/页头文案上不同，字段与校验共用**；`DashboardForm.OpenSetupWizard` 传 `WizardMode.Settings`。
- `TrayContext.cs`：`_usageItem`(16)、`_diskItem`(17)、`PathSettingsRequested`(29)、**`CleanupRequested`(32)**、菜单装配 57-74（清理 64、路径设置 68）、`UpdateStatus`(89)、`RefreshPauseItems`(123)、`RefreshUsageItem`(136)、`RefreshDiskItem`(143)、`TrayIconColor`(181)、`IconForPhase`(190)。
- `Program.cs`：`Main`(11)、**`AppConfig.UseDataDir(options.DataDir)`(30，必须在建 Logger 之前)**、`RunSetupIfNeeded`(44 调用 / 134 定义，返回 `bool` 表示弹过窗)、`LoadOrCreateAt`(48)、**`RunRepairIfNeeded`(50 调用 / 170 定义)**、`Validate`(52)、组件装配（`tray.PathSettingsRequested += dashboard.OpenPathSettings;`、`tray.CleanupRequested += dashboard.OpenCleanup;`）、`engine.Start()`、`Application.Run`、`SeedConfig`。**先首次引导、再自愈，两者不叠窗**；自愈保存后必须重新 `LoadOrCreateAt`，否则后续用的是旧路径。
- `UiControls.cs`：`UiTheme`(68)、`Font`(85)、`RoundedRect`(88)、**`BackdropOf`(111) / `FillBackdrop`(121，v1.1.14 黑底修复)**、`RoundedPanel`(147)、`RoundedButton`(195)、`StatusPill`(326)、`Glyph`/`GlyphBadge`(412)、**`PathRow`(524)**——`ctor(caption,value,last,actionText=null)`(534)、`Caption`(580)、`ActionRequested`(599)、`SetHint`(602)、**`TrailingWidth`(607，文本宽度与分隔线终点都按它算)**。**任何新圆角控件都必须在这两处调 `FillBackdrop`，否则会重现 v1.1.14 的黑角。**
- 其余：`AppIcon.cs`、`ShellLauncher.cs`、**`StartupManager.cs`（`BuildCommand()`(42) → `BuildCommand(string? dataDir)`(48)，第 64 行追加 `--data-dir`）**、**`CommandLineOptions.cs`（record 末位 `DataDir`(19)、`PortableDataFolderName`(22)、`ShouldRunSetup`、`--portable`(49)/`--data-dir`(52)、收尾 `AppConfig.UseDataDir`(90)）**、`ShowDashboardSignal.cs`、`WinNotifier.cs`。

**自检（`tests/WallpaperGuard.SelfTest/Program.cs`，单文件 502 项（v1.1.20；本文件其他处的 468/483 是历史快照）；另有 `WallpaperGuard.SelfTest.csproj` 第 18 行以 `<Compile Include>` 链入 App 的 `CommandLineOptions.cs`——App 是 WinExe 不能被引用，该文件只依赖 Core）**

`RunP0`(157，含 `Clone` 深拷贝 4 项 + v1.1.15 数据目录切换/复位 5 项) / `RunP1`(223) / `RunP2`(271) / `RunP3`(387) / `RunP4`(450，含备份容量 7 项 + **v1.1.16 的「影子缺失（TOCTOU 兜底）」子场景 6 项**) / `RunP4Events`(604) / `RunP5`(681) / `RunP10`(728，暂停监控 21 项) / `RunP8`(819，纯文案，含 v1.1.13 的"说明里讲清删除前后都会实测回收站") / `RunP9`(906) / `RunP11`(965，引导探测 + 路径设置文案 + v1.1.15 的 `NeedsRepair`/`RepairReason`/三种窗口标题互不相同/`ListLibraries` 双库与 `CanHostShadow`/`LibrarySummary` 三说法/`DataDirSummary` 共 24 项) / `RunP12`(1154，磁盘余量 + 影子体检 53 项) / **`RunP13`(1270，清理旧备份 52 项：文案 9、`CleanupResultText` 四结局、List 过滤与倒序、dryRun/Skipped/回收站失败保留、引擎端到端、v1.1.13 的"读不到回收站一张不删" + `VolumesWithoutGrowth` 四条纯函数断言)** / **`RunP14`(1564，命令行解析 29 项：`--config/--log-dir/--state` 归一化、只给 `--log-dir` 时 state 落日志目录、11 组错误参数（含「值本身是另一个参数」）、未知参数只警告、负数冒烟归零、`PathUtil.QuotedArgument` 剥引号四条)**；夹具 `FakeRecycler`(1418)。

**影子缺失子场景怎么确定性触发（v1.1.16）**：正常流程里 `BackupOutcome.ShadowMissing` 几乎不可达（前置 `HasShadow` + 作品级锁），所以不加钩子而是让它"可达"——在影子根下建一个名为 `000999` 的目录：`ShadowIds()` 用 `uint.TryParse(目录名)` 解析出 999，而 `ShadowItemPath(999)` 指向 `999` 目录（不存在），于是 `_shadows.Backup(999, …)` 稳定返回 `ShadowMissing`。没有引入 `InternalsVisibleTo`、反射或 Core 侧可测性钩子。断言 6 项：`summary.Failed == 1`、`summary.Backups == 0`、备份目录不出现 999、通知以 `Warning: 影子缺失，无法备份` 开头且含 999、`LastBackupDetail` 是 999 的失败详情、`LastError` 含「影子缺失：999」。

## 5. 验证命令与结果（2026-12-05 v1.1.17 实测；v1.1.16 / v1.1.15 数据见下方并列行）

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- Core / App / SelfTest 三份构建：**0 警告、0 错误**（v1.1.18 实测，2026-12-05 18:12 逐个 build）。
- 自检 `--phase all`：**468 项、失败 0 项、退出码 0**（v1.1.18 实测，与 v1.1.17 同基线——4 条高危都是等价改造，未新增断言）；**PERF 第三轮后为 483 项 / 0 失败 / 退出码 0**（新增 `.bak` 回退 4 项 + `RunP4IndexBatch` 11 项）；**PERF 第四轮（v1.1.20）后为 502 项 / 0 失败 / 退出码 0**（新增 `ShadowStore.HasAnyFile` 4 项 + `BackupInventory.AddItem` 纯函数 10 项 + `RunP4Events` 增量累加 5 项）。
- **部署（2026-12-05 18:13，用户 m01104 授权，脚本 `.test-temp/deploy-v1118.ps1` → `.test-temp/deploy-v1118.log`）**：停 **PID 12624** → 1.1.17.0 整份备份为 `app.bak-v1117`（7 文件，版本 1.1.17.0）→ 覆盖 7 文件 → `FILEVERSION=1.1.18.0`、`PRODUCTVERSION=1.1.18+01bce51e5e07e136…`、dll `A9E5494D3037C32B` / Core `04FCEDF86DD3C48D`（与 dist 逐位相同）、图标 32x32 → 以 `--minimized` 重启 **PID 35076**；当日日志 22 行、`WARNERR_ALL=0`，配置哈希前后同为 `22B4BDD7D5E0996B`。
- **部署后空转实测（60 秒，脚本 `.test-temp/probe-v1118.ps1`）**：CPU 增量 **0 秒**（优化前 0.0469 秒/60 秒）、`state.json` mtime **未变化**（优化前每 ~2.0 秒重写）、句柄 327→**320**、工作集 **87.2 MB** / 私有 **43 MB**。
- **v1.1.18 未跑 UI 截图**：只改 Core 三个文件的 IO 路径，没动布局或文案，96/144 两档不需要重截。
- Core / App / SelfTest 三份构建：**0 警告、0 错误**（v1.1.17 实测，三个 csproj 逐个 build；编译前曾误把 `cd "/d/Work place/..."` 写进命令导致一次 `APP_EXIT=1`，重跑无 cd 后通过——路径要用 `D:/...` 或直接以仓库为 cwd）。
- 自检 `--phase all`：**468 项、失败 0 项、退出码 0**（v1.1.17 实测，日志 `.test-temp/selftest-468.log` / 复跑 `.test-temp/selftest-final.log`，grep '  OK' 计数 468、末行「检查 468 项，失败 0 项。」；基线 v1.1.16 421、v1.1.15 415）。
- publish（2026-12-05 12:19，v1.1.17，脚本 `.test-temp/publish-v1117.ps1` → `.test-temp/publish-v1117.log`）：`PUBLISH_EXIT=0`，`dist\WallpaperGuard.exe` **533,504 B**、FileVersion **1.1.17.0**、ProductVersion `1.1.17+cddfbdfc46cc862d…`，`ExtractAssociatedIcon` **32x32**；`WallpaperGuard.dll` SHA256 前 16 位 **`83DFDD426DDE8C3A`**、`WallpaperGuard.Core.dll` **`58829663F26BF736`**。
- **部署（2026-12-05 12:20，用户 m01848「部署」授权，脚本 `.test-temp/deploy-v1117.ps1` → `.test-temp/deploy-v1117.log`）**：停 **PID 20524** → 1.1.16.0 整份备份为 `app.bak-v1116`（7 文件，版本 1.1.16.0）→ 覆盖 7 文件 → `FILEVERSION=1.1.17.0`、`PRODUCTVERSION=1.1.17+cddfbdfc46cc862d…`、dll `83DFDD426DDE8C3A` / Core `58829663F26BF736`（与 dist 逐位相同）、图标 32x32 → 以 `--minimized` 重启 **PID 12624**（`NEWPATH=D:\WallpaperGuard\app\WallpaperGuard.exe`）；日志 `CONFIG_SHA16_BEFORE/ AFTER = 22B4BDD7D5E0996B` 未变，当日日志 14 行、`WARNERR_ALL=0`，走完「WallpaperGuard 启动 → 界面缩放 DPI 120 系数 1.25 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」。
- **v1.1.17 未跑 UI 截图**：只改 Core/App 的输入处理与断言，没动任何布局或文案函数，96/144 两档不需要重截。
- Core / App / SelfTest 三份构建：**0 警告、0 错误**（v1.1.16：App 与 SelfTest 两个 csproj 各一行「0 个警告 / 0 个错误」，日志 `.test-temp/build-116-app.log` / `.test-temp/build-116-test.log`）。
- 自检 `--phase all`：**421 项、失败 0 项、退出码 0**（v1.1.16 实测，日志 `.test-temp/selftest-116.log`，grep '  OK' 计数 421、末行「检查 421 项，失败 0 项。」；基线：v1.1.15 415、v1.1.14 386、v1.1.13 386、v1.1.12 378）。
- publish 退出码 0（2026-12-04 21:15，v1.1.16）：`dist\WallpaperGuard.exe` 533,504 B / FileVersion **1.1.16.0** / ProductVersion `1.1.16+547447fde8d59c9e…` / `ExtractAssociatedIcon` **32x32**；`WallpaperGuard.dll` SHA256 前 16 位 **`EBFAFE337EC7A92C`**；`WallpaperGuard.Core.dll` **`5AD509415220924E`**（校验脚本 `.test-temp/verify-116.ps1` → `.test-temp/verify-116.log`）。
- **v1.1.16 未跑 UI 截图**：只改了一条 `Notify` 调用与自检断言，没有动任何布局或文案函数，96/144 两档不需要重截。**已部署（2026-12-04 21:22）**：脚本 `.test-temp/deploy-v1116.ps1`，旧版 1.1.15.0 备份为 `app.bak-v1115`，重启 PID 38288，日志 WARN/ERROR 0，配置哈希未变。
- publish 记录（v1.1.15，2026-12-04 20:27）：`dist\WallpaperGuard.exe` 533,504 B / FileVersion **1.1.15.0** / ProductVersion `1.1.15+76b81340…`；`WallpaperGuard.dll` **`B512C0C66D123052`**；`WallpaperGuard.Core.dll` **`4A3DDA769E83E92C`**。
- **v1.1.15 新增验证**：向导/自愈 96 与 144 两档外框 **798x627 / 1109x858**（说明行改 `AutoSize` 后连 3 行也不裁，`.test-temp/cleanup-gui/wiz-repair-96.png` / `-144.png` / `wiz-firstrun-96.png` / `-144.png`）；便携冒烟 `--data-dir .test-temp/portable-smoke-… --smoke-ms 4000 --skip-startup --minimized` 退出码 0 且该目录同时出现 `config.json` + `state.json` + `logs/`；自愈端到端（`.test-temp/repair-115.ps1`，隔离配置 `SteamPath=Q:\no-such-steam`）点「保存并继续」后配置被写回 `d:\steam` / `d:\WallpaperGuard\shadow` / `d:\steam\…\myprojects`，日志记「配置路径不可用：…」→「路径已修复：…」→ 进入「监控中」；**部署后界面复核**（`.test-temp/v115-main-print.png`，1143x897）四角干净、7 按钮同行、「清理」仍在备份目录行、页脚对齐。
- **黑底量化（v1.1.14）**：Node 自解 PNG 逐像素统计，纯黑 = RGB 全 ≤8。96 档按钮带 x50..870 y292..350 **0 个**、144 档 x70..1210 y400..470 **0 个**、**已部署实例** `v114-main.png`（1143x897，125%）按钮带 y355..405 与整个客户区、页脚带 **全 0**。
- **真实托盘（v1.1.14，2026-12-04 18:36）**：点托盘 `^` 打开 Win11 溢出面板后整屏截图，连通域实测**我方 P 盾 16x20**（绿色像素 120 个 → 用的是 `tray-running.ico`），邻居 8 个 18x20 / 20x20 / 16x20 / 20x20 / 20x20 / 15x20 / 19x20 / 20x20——高度全部 20px（125% 托盘格子高度），**已顶满**。对比图 `.test-temp/v114-tray-compare.png`。
- 主界面实测（v1.1.14 重截）：96 档外框 **918x727**，7 按钮同行，备份目录行「清理」仍在（`.test-temp/dpi-96.png`）；144 档外框 **1277x998**，无裁剪、页脚对齐（`.test-temp/dpi-144.png`）；部署实例 125% 为 **1143x897**（`.test-temp/v114-main.png`）。
- 清理窗口实测：96 档 **778x587**，说明两行 x=55 w=710，按钮 `全选 372 / 刷新列表 466 / 取消 567 / 移入回收站 661`（`.test-temp/v1113-clean-96.png`）；144 档 **1081x802**（系数 1.399），按钮 `525 / 656 / 790 / 921`（`.test-temp/v1113-clean-144.png`）。
- **真实回收站端到端（用户自机执行）**：`.test-temp\verify-recycle.cmd` 把 `D:\steam\...\myprojects\2503271373`（4 文件 / 11,841 B）移入回收站，用户当面确认"文件确实在回收站"，随后还原；还原后备份根仍 `42 目录 / 41 张 / 350 文件 / 3,554,770,888 B`，与基线逐项相同。
- 冒烟（隔离配置，不碰真实数据）：

      ./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json --log-dir .test-temp/v11smoke/logs1 --state .test-temp/v11smoke/state1.json --smoke-ms 6000 --minimized --skip-startup

## 6. 环境注意事项

- **DSH 沙箱**：workspace-write 下 Bash 起不来（`MSYS requires internal named pipes`），任何 `dotnet` / `powershell` / 截图都要一次性 `sandbox_permissions:"danger-full-access"`；只读校验可直接用 `run_code` 的 Node 文件 API。
- **覆盖安装位必须用户本人在聊天里授权**：`ask_user_question` 的选项不算，auto-mode 审核会拒。现行授权链：m01847（构建自检）、m01947 / m00687 / m01125（各版「部署」）。
- **提权理由要具体**：说明"要编译某工程 / 跑自检 / 只读统计"，泛泛的"查一下"会被拒；同一轮里重复提权也可能被拒，尽量把一条命令链的多步 `&&` 起来一次跑完。
- **PowerShell 引号与编码**：bash 双引号会吃掉 `$p` / `$env:` / `$f`，一律写 `.ps1` 再 `-File`。**含中文的脚本必须前置 BOM（`\uFEFF`）**，否则按 GBK 解析报 `ParserError`，且 `$c.Name -eq '清理'` 这类中文比较会**假阴性**（曾因此误判"按钮不存在"）。更稳的做法是正文纯 ASCII、中文用 `[char]0xXXXX` 拼。
- **PowerShell 类型要先加载程序集**：`[System.Windows.Automation.AutomationElement]` 需 `Add-Type -AssemblyName UIAutomationClient` + `UIAutomationTypes`；`[System.Drawing.Icon]` 需 `Add-Type -AssemblyName System.Drawing`。
- **点按钮别用 UIA `InvokePattern`**：对 WinForms 按钮会超时（`HRESULT:0x80131505`）。改用 `SetCursorPos` + `mouse_event(0x0002/0x0004)` 真点击；实测**第一次常失败、第二次成功**，脚本要重试 2~3 次。
- **文件占用**：publish / 构建前先停掉 `bin` 里跑着的实例，否则 `MSB3027/MSB3021`；停测试实例用 `.test-temp/stop-test-instance.ps1`（按 `Path` 前缀过滤）。**已踩过**：探针脚本写成 `Get-Process WallpaperGuard | Stop-Process` 把安装位真实实例一起杀了。反过来，**跑截图脚本前必须把安装位实例也停掉**（单实例互斥量会让新进程只唤醒旧窗口后退出，表现为 `NOWINDOW`），脚本收尾要重启真实实例。
- **停进程别信 `Stop-Process -Force`**：实测停完立刻 `Get-Process` 还能看到旧 PID；正确写法是循环最多 6 次 `$p.Kill(); $p.WaitForExit(5000)` + `Start-Sleep -Milliseconds 1200`，清零前绝不进入备份/覆盖步骤（脚本用 `ABORT_STILL_RUNNING` 提前退出）。
- **中文乱码**：bash 管道里 dotnet/PowerShell 输出是 GBK，判定只看计数与退出码；要看干净输出就重定向到文件再读，用 Node 的 `TextDecoder("gbk")` 解码（`read` 直接读会报 invalid UTF-8）。
- **截图**：必须 `SetProcessDPIAware()` 后 `PrintWindow`。
- **托盘 Win11 折叠面板**是 XAML 岛，`GetWindowRect` 返回 0x0、`PrintWindow` 截出来通知区全黑。**要拿托盘证据就点开它**：`SetCursorPos(1626,1050)` + `mouse_event(0x0002/0x0004)` 点 `^` 箭头 → 等 600ms → `CopyFromScreen` 整屏 → 再点空白处关掉（`.test-temp/verify-114b.ps1`）。前提是任务栏没被全屏应用自动隐藏（用户打游戏时会隐藏，屏幕拷贝只能拿到游戏画面）。
- **像素分析一律走 Node，不要提权跑 PowerShell**：`run_code` 里用 `zlib.inflateSync` 手写 PNG 解码（filter 0-4）逐像素统计即可；`GetPixel` 全画面遍历会 600s 超时，而提权跑 PowerShell 裁图会被 auto-mode 拒（"裁图不需要全权限"）。合成放大图/对比图也一样，自写 `crc32` + 最小 PNG 编码器就够（产出 `.test-temp/v114-tray-compare.png` 等）。
- **git 已启用**（2026-12-02 起，git 2.56.1）：仓库根即项目根、分支 `master`，仓库级占位身份 `WallpaperGuard Dev <dev@localhost>`。

## 7. 未完成与边界

> **v1.1.25 交接补记（2026-12-06 19:25 更新）**——第二轮审计的 19 条已全部修完并通过门禁（构建 0 警告 0 错误、`SelfTest --phase all` **673 项 / 0 失败 / 退出码 0**，输出 `.test-temp/all-v1125g.out`）。改动 **18 个文件**（16 个源码/测试 + `tools/Setup` 两个 + `WallpaperGuard.App.csproj` 版本号），**已提交 `b70db31`**。
>
> **发布链 5 件事全部完成（publish 19:21 / 两种安装包 19:22 / 96-144 截图 19:20 / 部署 19:32 / git 提交 19:28 `b70db31`），v1.1.25 无遗留待办：**
> 1. ~~**publish 到 `dist`**~~ **已完成（2026-12-06 19:21，用户 m01568「授权 publish + 出两种安装包」）**：`dist\WallpaperGuard.exe` = **1.1.25.0** / 533,504 B / 图标 32x32；dll `04666C2A27E53AFC`、Core `6F805104AB384A34`、exe `665DCF82AE003611`；dll 内嵌说明实测 v1.1.25。证据 `VERIFICATION.md` 第 29.7 节。
> 2. ~~**重出两种安装包**~~ **已完成（2026-12-06 19:22）**：`installer\WallpaperGuard-Setup-1.1.25.exe` **4,274,688 B**、`-selfcontained.exe` **72,349,184 B**，FileVersion 均 1.1.25.0、图标 32x32。自包含包解到 `.test-temp\sc1125\app` = 245 文件 / 217.2 MB、安装与冒烟退出码 0、`COREHOST_TRACE` = self-contained ×1 / framework-dependent 0 / `dotnet\shared` 0；框架依赖包解到 `.test-temp\fd1125\app` 的 dll/core/exe 与 dist 逐位相同。脚本 BOM 仍在（**以后用 edit 工具改这个 .ps1 仍会丢 BOM，改完必须用 Node 写回**）。证据 `VERIFICATION.md` 第 29.7 节。
> 3. ~~**96/144 两档截图**~~ **已完成（2026-12-06 19:20，用户 m01467「停实例截屏」授权）**：脚本 `.test-temp/v1125-run-shots.ps1` + `v1125-shot.ps1`，日志 `.test-temp/v1125-shots-b.log`；主界面 **918x727 / 1277x998**、说明窗口 **898x667 / 1249x914**，与 v1.1.24 基线逐项一致；证据 `VERIFICATION.md` 第 29.6 节。**这轮抓到 `使用说明.md:3` 仍写 v1.1.24（它嵌在 dll 里），已改成 v1.1.25 并重建 App 重截**——所以 publish 必须在这次重建之后。
> 4. ~~**部署到 `D:\WallpaperGuard\app`**~~ **已完成（2026-12-06 19:32，用户 m01676「部署」授权，脚本 `.test-temp/deploy-v1125.ps1` → `.test-temp/deploy-v1125.log`，退出码 0）**：停 PID **45004**（1.1.24.0）→ 整份备份 `app.bak-v1124`（`BACKUP_OK 7 files` / `BAK_VERSION=1.1.24.0`）→ 覆盖 7 文件（`COPIED 7 files`）→ `NEW_VERSION=1.1.25.0`、533,504 B、图标 32x32、dll `04666C2A27E53AFC` / Core `6F805104AB384A34` 与 dist 逐位相同 → `--minimized` 重启 **PID 45328**（`RUN_VERSION=1.1.25.0`）；配置哈希前后同为 `22B4BDD7D5E0996B`；启动日志当日 114 行 / **ERROR 0** / WARN 49（全是 E:\SteamLibrary 扫描不完整的预期保护告警）。证据 `VERIFICATION.md` 第 29.8 节。
> 5. ~~**提交 git**~~ **已完成（2026-12-06 19:28，`b70db31`）**：`fix(v1.1.25): 第二轮审计修复 19 条（影子不完整不算成功 / 备份根与影子根重合保护 / 清理中断仍实测 / 脱 UI 线程 / 日志偏移与积压）`，含发布链实测与文档同步；工作区已干净。
>
> **本轮 19 条的逐条理由与落点**见 `CHANGELOG.md` 的 `## [1.1.25]` 一节；**唯一不修项**：回收站条目增长校验按整卷条目数（触顶清最旧 / 并发增删会判错，改造成本高于收益，现有的两道实测闸已挡住真正的风险）。
>
> ---
>

> **v1.1.24 交接补记（2026-12-06 18:00 更新）**——本文件第 7 节分两块：**(A) 发布链 5 件**（1、2、5 已完成，剩 3、4）；**(B) 代码侧 3 条 P1/P2**（已收 2 条、1 条判定不修）。代码门禁全绿：构建 0 警告 0 错误、`SelfTest --phase all` **642 项** / 0 失败 / 退出码 0（`.test-temp/all6.out`）。
>
> 1. ~~**publish 到 `dist`**~~ **已完成（2026-12-06 17:54）**：`dist\WallpaperGuard.exe` = **1.1.24.0**（533,504 B、图标 32x32、ProductVersion `1.1.24+823c4968…`）；新 dll/core SHA16 = **`D5C6A7F26330F31A`** / **`5BA700D80ACC327A`**（已回填 `PROGRESS.md` 第 2 节；改 `使用说明.md` 的「适用版本」后重 publish 的最终产物）。
> 2. ~~**重出两种安装包**~~ **已完成（2026-12-06 17:56）**：`installer\WallpaperGuard-Setup-1.1.24.exe` **4,265,984 B** / `-selfcontained.exe` **72,345,088 B**，FileVersion 均 1.1.24.0、图标 32x32。脚本默认版本号与 `tools/Setup/Installer.cs:490` 的兜底字符串都由 1.1.23 改成 1.1.24（`build-installer.ps1` 的 BOM 已用 Node 补回）。实证：自包含包静默解到 `.test-temp\sc1124\app`（245 文件 / 217.2 MB）冒烟退出码 0，`COREHOST_TRACE` = `Executing as a self-contained app` ×1、framework-dependent 0、`dotnet\shared` 0；框架依赖包解出 7 文件，dll/Core/exe 哈希与 dist 逐位相同。
> 3. ~~**96 / 144 两档 UI 截图**~~ **已完成（2026-12-06 18:09，用户 m00335「停实例截屏」授权）**：主界面 918x727 / 1277x998、说明窗口 898x667 / 1249x914（脚本 `.test-temp/v1124-run-shots.ps1` / `v1124-shot.ps1`，截图 `shot-v1124-main-96|144.png` / `shot-v1124-help-96|144.png`，证据 `VERIFICATION.md` 第 28.7 节）。原记录：v1.1.24 的 UI 改动只有 `DashboardForm` 的三处模态单飞标记（`_wizardOpen` / `_helpOpen` / `_cleanupOpen`，不改布局与像素），所以本轮没跑截图（v1.1.23 的基线在 `VERIFICATION.md` 第 27.7 节：主界面 918x727 / 1277x998、说明窗口 898x667 / 1249x914）。发布前按 `AGENTS.md` 第 9 节第 4 条复跑一次，脚本 `.test-temp/v1123-run-shots.ps1`（改版本号即可复用）；**先停真实实例**会占用 `Global\WallpaperGuard.SingleInstance`，停实例需要单独在聊天里拿授权。
> 4. ~~**部署到 `D:\WallpaperGuard\app`**~~ **已完成（2026-12-06 18:14，用户 m00484「部署」授权，脚本 `.test-temp/deploy-v1124.ps1` → `.test-temp/deploy-v1124.log`）**：停 PID 39756 → 1.1.23.0 整份备份为 `app.bak-v1123`（7 文件）→ 覆盖 7 文件 → `NEW_VERSION=1.1.24.0`、533,504 B、图标 32x32、dll `D5C6A7F26330F31A` / Core `5BA700D80ACC327A`（与 dist 逐位相同）→ `--minimized` 重启 **PID 37972**；日志 `ERROR 0`，3 条 WARN 是 v1.1.24 的预期告警（`E:\SteamLibrary` 已声明但目录不存在 → 只补建不回收），配置哈希前后同为 `22B4BDD7D5E0996B`。原流程（供下一次参考）：停当前实例（2026-12-06 12:10 重启后 PID 17532，部署时以 `Get-Process` 实测为准）→ 整份备份旧目录为 `app.bak-v1123`（7 文件）→ `dist\` 整目录覆盖（不要只换 exe）→ `--minimized` 重启 → 核对 `FileVersion=1.1.24.0`、dll/core SHA16 与 dist 逐位一致、日志 WARN/ERROR 0。现成脚本 `.test-temp/deploy-v1123.ps1`，改 `$bak` / 日志名 / 版本预检三处。
> 5. ~~**提交 git**~~ **已完成**：提交信息 `fix(v1.1.24): 审计修复 20 项（扫描不完整不回收孤儿影子 / 归属标记 / 鲁棒性收口）`，提交号见 `git log`。
>
> ---
>
> ## **未完成代码项（P1/P2：3 条里收掉 2 条，剩 1 条判定不修）**
>
> 现状（2026-12-06 收尾）：P0 三条全部完成；原列的 P1/P2 三条中，第 1、3 条**已修完**（见下），第 2 条**判定不修**并保留说明。门禁需复跑：改动后自检项数从 639 → 642（`RunP17` 新增 3 条向导断言），构建与自检结果以 `PROGRESS.md` 第 1 节为准。
>
> ### 1) 备份根标记从未被写入 → **已删除（选「删读者」）**
>
> - **现象**：`ShadowStore.BackupMarkerName`（`ShadowStore.cs:62`）与 `BackupMarkerPath`（`:95`）只被 `SetupProbe.HasOwnershipMarker`（`SetupProbe.cs:244`）**读取**，全代码库没有调用 `ShadowStore.WriteMarkerFile(ShadowStore.BackupMarkerPath(root), …)` 的地方，所以向导对**备份根**的标记检查永远不会命中。
> - **后果**：`SetupProbe.Inspect` 里备份根只判 `Empty` / `DriveRoot` / `SameAsShadow` / `InsideWorkshop` 四项，**没有** `ForeignDirectory` 分支（只有影子根有）；`ShadowStore.cs:61` 的注释也写明备份根标记「只做提示，不用于删除判定」——默认备份根是 Steam 的 myprojects 目录，本来就非空。当前行为自洽，只是留了个没用上的常量。
> - **两条出路（选一条）**：
>   - (a) **(已采纳) 去掉读者**：删掉 `SetupProbe.HasOwnershipMarker` 里的 `BackupMarkerPath` 分支，`BackupMarkerName` / `BackupMarkerPath` 一并删除，同步改注释。改动最小，不留悬空概念。
>   - (b) **补写者**：在 `ShadowStore.Backup` 首次成功创建 `destRoot` 之后调一次 `WriteMarkerFile(BackupMarkerPath(backupRoot), …)`，并把备份根也加 `ForeignDirectory` 判定——**但这会让老用户的备份根（天然非空、无标记）一升级就报「目录里已有其他内容」**，必须同时给备份根加「含数字子目录即认领」的例外，否则是回归。
> - **落点（2026-12-06）**：`src/WallpaperGuard.Core/ShadowStore.cs` 删掉两个常量（原 :61-62、:95），`src/WallpaperGuard.Core/SetupProbe.cs:239-250` 的 `HasOwnershipMarker` 只剩 `File.Exists(ShadowStore.ShadowMarkerPath(path))`。选 (a) 的理由：备份根默认指 Steam 的 `myprojects`（本来就非空）、根级标记既不参与删除也不参与回收，补写者要用两处 `ForeignDirectory` 特例换一个没人读的常量。
>
> ### 2) `BackupInventory.Scan` / `BackupCleaner.List` 没有逐目录标记校验
>
> - **现象**：两者都只做 `uint.TryParse(Path.GetFileName(dir))` 就认（`BackupInventory.cs:44-61`、`BackupCleaner.cs:189-200`）。原计划是「只认带标记的子目录」。
> - **为什么当时没做**：真正的数据丢失风险（误搬影子）已被 P0-2 的根级 `RootOwned` 门控堵住；逐目录标记要给每个备份目录写一个标记文件，会给真实备份目录多出几百个 `.wallpaperguard-backup` 文件，进回收站时也会带上。
> - **结论**：**低优先级，建议维持现状**，只在 `PROGRESS.md` 保留说明即可。
>
> ### 3) 升级路径上旧影子根会被向导误判成 `ForeignDirectory` → **已修**
>
> - **复现**：老用户从 v1.1.23 升到 v1.1.24 时，`Program.Main` 先跑 `RunRepairIfNeeded`（在 `new GuardEngine` **之前**），它调 `SetupProbe.Inspect`。此时旧影子目录里已有 `index.json` 与数字子目录，但**还没有标记文件**（标记由 `ShadowStore` 构造函数写，此刻尚未执行）。
> - **两条判据不一致**：
>   - `SetupProbe.Inspect` 的 `isForeign`（`SetupProbe.cs:158-161`）= `Directory.Exists && !HasOwnershipMarker && !IsEmptyDirectory` → **非空且无标记就算陌生**；
>   - `ShadowStore.LooksLikeShadowRoot`（`ShadowStore.cs:140-173`）= 有 `index.json`/`.bak`、或有 uint 命名子目录 → **认作老影子根并补写标记**。
> - **后果**：`NeedsRepair` 为真 → 一升级就弹「路径修复」窗口并写 `logger.Warn`。用户点保存能过（引擎侧会认领），但这是**假警报**。
> - **修法（推荐）**：抽出一个静态判据 `internal static bool LooksLikeLegacyShadowRoot(string path)`（把 `ShadowStore.LooksLikeShadowRoot` 里「有 index.json/.bak 或有 uint 子目录」的逻辑做成静态重载），让 `SetupProbe.isForeign` 与 `ShadowStore.EnsureOwnership` **共用同一处判据**；影子根判陌生时排除掉「像老影子根」的情形。
> - **回归断言**：造一个「有 `index.json` + 数字子目录、无标记」的目录，断言 `SetupProbe.Inspect(...).ShadowIssue == SetupIssue.None`，加进 `RunP17`（预期 639 → 640+）。
> - **别踩**：`SetupProbe` 是 Core 的纯函数类，不能依赖 `ShadowStore` 实例；只能依赖它的静态成员（现状已用 `ShadowMarkerPath`）。
> - **落点（2026-12-06）**：`ShadowStore.LooksLikeLegacyShadowRoot(string path)`（`ShadowStore.cs:137`，`internal static`，判据 = 有 `index.json`/`.bak` 或有 uint 命名子目录，读不了返回 false）；实例侧 `LooksLikeShadowRoot`（`:164`）先问它、再退回「一个条目都没有才算自己的空目录」；`SetupProbe.isForeign`（`SetupProbe.cs:158-166`）追加 `!ShadowStore.LooksLikeLegacyShadowRoot(path)`。`RunP17` 加了 3 条断言（老影子根 → `None`、只有 `index.json` → `None`、只有普通名字子目录 → 仍 `ForeignDirectory`），自检 639 → 642。
>
> ### 复核后确认「无需改动」的三项（别再当缺口）
>
> - `HelpForm` Dispose 顺序：`HelpForm.cs:439-452` 现在先 Dispose 六个 `Font` 再 `base.Dispose(disposing)`，**已是正确顺序**。
> - `UiControls` 分隔线宽度：`PathRow.OnPaint`（`UiControls.cs:675-679`）终点是 `ClientSize.Width - trailing - gap`，已让开按钮与 16px 空隙，**已正确实现**。
> - `DpiLayout` 下限：`DpiLayout.cs:67-68` 在 `scale < MinScale` 时抬回 `0.75f`，`RunP9` 已断言——**刻意下限**，已在 `PROGRESS.md` 第 7 节登记为「不修」。
>
> ### 本轮最后补的两处 P1（已做完，仅备案）
>
> - `ProbeLog` 原来 catch 返回 `(0, 0)`，会把「读不到」误当「日志被清空」→ `ResetHistory()` + 偏移归零 → 重读整个日志、把老事件当新事件再处理。现在返回 `(0, 0, false)`，`PollOnceAsync` 与 `EnsurePrimed` 按 `probeOk` 决定是否判「日志变短/换了」，探测失败时不拿 0 覆盖已知创建时刻。
> - 轮询 `Task.Delay` 前夹 `Math.Max(1, _config.PollSeconds)`，并给 `Task.Delay` 加一层 catch：配置被改成非法值也只会慢一轮，不会终结整个 `while` 循环。
>
> 另外三项**判定不修**，已登记在 `PROGRESS.md` 第 7 节「v1.1.24 审计修复 · 未修项」，不要再当新问题挖：①工坊日志 UTF-8 无编码兜底（Steam 固定写 UTF-8，GBK 回退需全局 `RegisterProvider`，风险大于收益）；②托盘 `TaskbarCreated` 重建（WinForms 的 `NotifyIcon` 自身已注册并处理，`System.Windows.Forms.dll` 8.0.11 里可见 `NotifyIconNativeWindow` / `WmTaskbarCreated` 分支；**唯一未做的是真机 explorer 重启实测**）；③极小屏 `DpiLayout.MinScale` 抬回 0.75（字号再小不可读，`RunP9` 已断言夹取）。

- **回收站不能保证"一定进得去"**（v1.1.13）：程序只能"删除前确认回收站可查 + 删除后确认条目增加"，两者任一不成立就报错收手。真正的端到端只在用户自机验过一次（第 5 节），**首次真实清理仍建议看一眼结果文案**。
- **清理只认备份根下的纯数字直接子目录**（v1.1.12）：备份根里非数字目录（真实库里有一个 `plana blue archive  x-ray`）不会出现在清理列表里，程序也不碰它。
- **路径设置改完要重启才生效**（v1.1.10）：不热重载 `GuardEngine`，因为影子根/备份根一换，旧 `index.json` 与新目录就是两套状态。
- **首次运行引导只覆盖三项**（v1.1.9）：Steam / 影子 / 备份。`AppId`、`PollSeconds`、`AutoStart`、`Notify`、`DryRun`、`IgnoreItemIds` 仍只走 `config.json`。
- **磁盘余量只看备份卷、且只挡复制**（v1.1.11）：阈值固定 10 GB（偏低）/ 2 GB（危险），不做配置项；读不到按"未知"处理并**不阻断备份**。
- **影子体检不在对账主路径上**（v1.1.11 引入，2026-12-05 PERF 高危 4 改为后台）：逐目录实测文件数，1,085 张影子实测 1.3–1.8 s；现在对账切「监控中」之后由 `GuardEngine.ScheduleHealthScan`(1106) 后台单飞跑一次，`RefreshEnvironment`(1148) 的三个调用点全部 `includeHealth: false`。每次备份成功后只刷容量与磁盘余量。体检只用于展示与 WARN 日志，**不自动修复**。
- **暂停不落盘**：只在内存生效，退出即恢复监控（有意的数据安全取舍）。
- **备份容量是按需全量扫描**：每次对账结束与每次备份成功后各遍历一次备份根，不做缓存/增量。
- **备份详情只占一行**：`AutoEllipsis` 省略，完整文案在 ToolTip / 气泡。
- **150%（144 DPI）退出按钮左上圆角有 1px 半透明蓝线**：2026-12-03 已专项排查一轮（`VERIFICATION.md` 第 17 节，10 组假设全部排除），确认是**叠加在自绘之上的系统层**且**随按钮移动**，根因未定位，已按约定停手降级为已知外观问题。**别再加临时探针或掩盖式补丁。**
- **黑底现象没能在 `PrintWindow` 下复现**（v1.1.14）：修复依据是渲染路径推断 +"所有区域纯黑像素为 0"的实测，旧基线 `v1113-main-96.png` 也是 0，不构成反例。若用户再看到黑角，**第一时间用 `CopyFromScreen` 截图**（能截到系统层），不要只用 `PrintWindow`（`VERIFICATION.md` 21.7）。
- **托盘证据来自 Win11 溢出面板的折叠区**（v1.1.14）：任务栏可见区放哪些图标由系统和用户控制，程序管不到；144 DPI 下会用 24px 帧（墨迹 19x24 同样撑满），但本机只有 125%，未在 144 真实环境看托盘。
- 深色主题 / 高对比度未适配（明确不做）；无代码签名，SmartScreen 可能提示未知发布者。
- 开机自启动注册表写入未进自动化（冒烟统一 `--skip-startup`）。
- 真实 Steam 库只做过只读扫描，未执行任何写操作（v1.1.13 的回收站验证是用户手动对单张备份执行，已还原）。
- **换机自愈只在启动时判定一次，且不拦自动化**（v1.1.15）：`--no-wizard` 与 `--smoke-ms` 跳过；`--dpi-override` **不**跳过（路径失效时正该看见修复窗口，那类脚本要配无效路径就一起传 `--no-wizard`）。运行中改路径不热重载，也不会再次触发自愈。
- **便携模式不自动探测**（v1.1.15）：数据目录只由 `--data-dir` / `--portable` 决定，不会因为 exe 旁边恰好有个 `data` 目录就自动切——否则把 exe 拷到别处会静默换配置。
- **多库只展示、不改影子机制**（v1.1.15）：跨卷的库仍然建不了影子，向导只把结果说出来并标红，不替你搬影子目录。
- **换机场景还没在第二台机器上跑过**（v1.1.15）：自愈与便携都是本机用隔离配置模拟（`Q:\no-such-steam`、`--data-dir .test-temp/…`）。真换机时照 `VERIFICATION.md` 第 23 节复跑一遍。
- **清理的成功路径验证用的是假数据**（2026-12-04 19:30）：真实库只做「打开窗口 → 取消」。要对真实备份真正执行删除，需要用户在聊天里单独授权并指定作品 id；真实库回收站可写由 20.5 节用户亲手跑的 `verify-recycle.cmd` 单独证明（`VERIFICATION.md` 22.9）。
- **工作区内自编译的 exe 会被 DSH 沙箱限制 shell32/COM**（2026-12-04）：同一份 exe 在工作区内 `SHQueryRecycleBin` 返回 `0x80070005`，复制到 `%TEMP%` 或 `D:\WallpaperGuard\probe` 立刻 `hr=0`。做 GUI 验收必须把 exe 放到工作区外。
- **窗口标题匹配只用 ASCII 片段**（2026-12-04 教训）：控制台按 GBK 显示时中文标题是乱码，用码点拼的中文去 `GetWindowTextW` 比对会**假阴性**（`MAIN=0`）。找自己的窗口一律匹配 `"WallpaperGuard"` 这类 ASCII 子串；中文只在正文里用码点拼。

## 8. 后续建议

0. ~~**把 v1.1.17 部署到安装位**~~（2026-12-05 12:20 已完成）：用户 m01848「部署，然后更新交接文件」授权，脚本 `.test-temp/deploy-v1117.ps1`（由 v1116 脚本改 `$bak`/日志名/版本预检三处而来）停 PID 20524 → 1.1.16.0 整份备份为 `app.bak-v1116`（7 文件）→ 覆盖 7 文件 → `FileVersion=1.1.17.0`、ProductVersion `1.1.17+cddfbdfc46cc862d…`、dll `83DFDD426DDE8C3A` / Core `58829663F26BF736` 与 dist 逐位相同、图标 32x32 → `--minimized` 重启 **PID 12624**，日志 WARN/ERROR 0，`%APPDATA%` 配置哈希前后同为 `22B4BDD7D5E0996B`；记录 `.test-temp/deploy-v1117.log`。v1.1.17 只改输入处理与读写上限，**未跑 UI 截图**（无布局/文案改动）。
0b. ~~**把 v1.1.16 部署到安装位**~~（2026-12-04 21:22 已完成）：用户 m00359「部署」授权，脚本 `.test-temp/deploy-v1116.ps1`（由 v1115 脚本改 `$bak`/日志名/版本预检而来）停 PID 33356 → 1.1.15.0 整份备份为 `app.bak-v1115`（7 文件）→ 覆盖 7 文件 → `FileVersion=1.1.16.0`、ProductVersion `1.1.16+547447fde8d59c9e…`、dll `EBFAFE337EC7A92C` / Core `5AD509415220924E` 与 dist 逐位相同、图标 32x32 → `--minimized` 重启 **PID 38288**，日志 WARN/ERROR 0，`%APPDATA%` 配置哈希前后同为 `22B4BDD7D5E0996B`；记录 `.test-temp/deploy-v1116.log`。
1. ~~部署 1.1.15 + 部署后验证~~（2026-12-04 20:36 / 20:39 均已完成）：备份 `app.bak-v1114`（7 文件）→ 覆盖 → 重启 PID **33356**，`FileVersion 1.1.15.0`、dll `B512C0C66D123052`、Core `4A3DDA769E83E92C`、图标 32x32，日志 WARN/ERROR 0，`%APPDATA%` 配置哈希前后同为 `22B4BDD7D5E0996B`；部署实例主界面 1143x897 四角干净、7 按钮同行、页脚对齐（`.test-temp/v115-main-print.png`）。**下一步只剩「换机真实场景」**（第 7 节末条、`VERIFICATION.md` 第 23 节）；若要对真实备份真正执行一次删除，仍需用户在聊天里单独授权并指定作品 id。
2. 下一批候选（见 `PROGRESS.md` 第 7 节）：**深色模式**（工作量不小、用户价值明显，至今未做）；其余均为已划掉的历史项。144 DPI 蓝线优先级最低。
3. 升级流程固定为：退出程序（`Stop-Process` 后要循环 `Kill()` + `WaitForExit` + `Start-Sleep`）→ 先整份备份旧目录为 `app.bak-vXXX` → 用新 `dist\` **整目录**覆盖 `D:\WallpaperGuard\app`（不要只换 exe）→ 以 `--minimized` 重启 → 核对 `FileVersion` 与日志 WARN/ERROR 计数。现成脚本：`.test-temp/deploy-v1116.ps1`（改 `$bak`、日志名与版本预检三处即可复用；它比早期版本多了 dist 版本/哈希预检与配置哈希前后比对）。

## 9. 部署历史

| 时间 | 版本 | 说明 |
|---|---|---|
| 2026-12-01 22:18 | 1.1.0 | 首次把 dist 覆盖到 `D:\WallpaperGuard\app`（原 v1.0.0 改名 `app.v1.0-backup-20261201`） |
| 2026-12-01 23:19 | 1.1.1 | 主界面 918x727 截图与关闭/唤醒测试通过 |
| 2026-12-02 12:47 | 1.1.2 | 换骑士盾 P 图标后重新发布覆盖 |
| 2026-12-02 22:04 | 1.1.7 | 部署前整份备份为 `app.bak-v114`（1.1.4）；日志 148 行、WARN/ERROR 0 |
| 2026-12-02 22:29 | 1.1.8 | 用户 m01300「部署」授权；旧版备份 `app.bak-v117`；exe `88EECF8E8EDF74FC`、dll `0AA485C93AAE28D4`；PID 25208；日志 155 行、WARN/ERROR 0 |
| 2026-12-03 19:25 | 1.1.9 | 用户 m00738「部署」授权；旧版备份 `app.bak-v118`（1.1.8.0）；dll `807243C9BC1244D4`、Core `4259E93422E00F8E`；PID 23636；日志 19:25:50「对账中 → 监控中」，WARN/ERROR 0 |
| 2026-12-03 20:02 | 1.1.10 | 用户 m01140「部署」授权；旧版备份 `app.bak-v119`（1.1.9.0，7 文件）；dll `AA01B3AA0E1F9E01`、Core `D2E5609FF9A5A9F6`；PID **20256**，日志 113 行、WARN/ERROR 0 |
| 2026-12-03 20:52 | 1.1.11 | 用户 m01947「部署」授权；旧版备份 `app.bak-v1110`（1.1.10.0，7 文件）；dll `2322003689A076E2`、Core `FE8A1CAE6D553A7E`；PID **18012**，日志第 129-135 行「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0** |
| 2026-12-03 21:48 | 1.1.12 | 用户 m00687「部署」授权；旧版备份 `app.bak-v1111`（1.1.11.0，7 文件）；dll `7FC9F88FE4E7EDF2`、Core `62CE11C16C9C6A7B`；PID **36132**，日志 21:48:37 起「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**。部署后 UIA 复核：外框 918x727、清理按钮 rect=1188,619 84x36 与"打开"相差 92（=84+8 间隔） |
| 2026-12-03 22:28 | 1.1.13 | 用户 m01125「部署」授权；旧版备份 `app.bak-v1112`（1.1.12.0，7 文件）；dll `B4F3D4A4A4241E7B`、Core `A53FA7403EAB3169`；PID **38660**，日志 22:28:23 起「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0** |
| 2026-12-04 18:30 | 1.1.14 | 用户 m01217「部署」授权；旧版备份 `app.bak-v1113`（1.1.13.0，7 文件）；dll `A13E7380EBDDEA07`、Core `A0A5907DA11918AA`；PID **31200**，日志 18:30:33 起「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0** |
| 2026-12-05 12:20 | 1.1.17 | 用户 m01848「部署，然后更新交接文件」授权；旧版备份 `app.bak-v1116`（1.1.16.0，7 文件）；dll `83DFDD426DDE8C3A`、Core `58829663F26BF736`、ProductVersion `1.1.17+cddfbdfc46cc862d…`；停旧 PID **20524** → 新 PID **12624**，日志 14 行、WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B`；脚本 `.test-temp/deploy-v1117.ps1`、记录 `.test-temp/deploy-v1117.log` |
| 2026-12-05 23:20 | 1.1.22 | 用户 m00570「部署」授权（脚本由用户本人双击 `deploy-1.1.22.cmd` 执行，auto-mode 拒绝 agent 提权跑部署）；旧版备份 `app.bak-v1121`（1.1.21.0，7 文件）；部署前 `NO_PROCESS`（实例已退出）；dll `4C9A6AE1CEBFCD65`、Core `117396FC13ECAC61`、`NEW_BYTES=533504`、`NEW_ICON=32x32`；新 PID **46960**，日志 23:20:19 起「启动 → DPI 120 系数 1.25 客户区 1125x850 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，WARN/ERROR **0**；记录 `.test-temp/deploy-v1122.log` |
| 2026-12-06 11:59 | 1.1.23 | 用户 m01713「部署」授权；旧版备份 `app.bak-v1122`（1.1.22.0，7 文件）；dll `59AE2A1D1ADEA0FC`、Core `CF7CBB00572D52B7`；PID **26140** |
| 2026-12-06 18:14 | 1.1.24 | 用户 m00484「部署」授权；旧版备份 `app.bak-v1123`（1.1.23.0，7 文件）；dll `D5C6A7F26330F31A`、Core `5BA700D80ACC327A`；停 PID 39756 → 新 PID **37972**；日志 46 行、WARN 3（均为 E:\SteamLibrary 扫描不完整）、ERROR 0 |
| 2026-12-06 19:32 | 1.1.25 | 用户 m01676「部署」授权；旧版备份 `app.bak-v1124`（1.1.24.0，7 文件）；dll `04666C2A27E53AFC`、Core `6F805104AB384A34`；停 PID 45004 → 新 PID **45328**；配置哈希前后 `22B4BDD7D5E0996B`；日志 114 行、WARN 49（E:\SteamLibrary 扫描不完整 + 跳过孤儿回收）、ERROR 0 |
| 2026-12-04 21:22 | 1.1.16 | 用户 m00359「部署」授权；旧版备份 `app.bak-v1115`（1.1.15.0，7 文件）；dll `EBFAFE337EC7A92C`、Core `5AD509415220924E`；PID **38288**，日志 WARN/ERROR **0** |
| 2026-12-04 20:36 | 1.1.15 | 用户 m01920「部署」授权；旧版备份 `app.bak-v1114`（1.1.14.0，7 文件）；dll `B512C0C66D123052`、Core `4A3DDA769E83E92C`；PID **33356**，日志 20:36:19 起「WallpaperGuard 启动 → 界面缩放 DPI 120 系数 1.25 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，WARN/ERROR **0**；配置哈希前后同为 `22B4BDD7D5E0996B`；部署脚本 `.test-temp/deploy-v1115.ps1`、记录 `.test-temp/deploy-v1115.log` |

- v1.1.5 / v1.1.6 从未单独部署，其内容已包含在后继版本的二进制里。
- 回滚：把 `app.bak-v1121`（1.1.21）、`app.bak-v1119`（1.1.19）、`app.bak-v1116`（1.1.16）、`app.bak-v1115`（1.1.15）、`app.bak-v1114`（1.1.14）、`app.bak-v1113`（1.1.13）、`app.bak-v1112`（1.1.12）、`app.bak-v1111`（1.1.11）、`app.bak-v1110`（1.1.10）、`app.bak-v119`（1.1.9）、`app.bak-v118`（1.1.8）、`app.bak-v117`（1.1.7）、`app.bak-v114`（1.1.4）整目录复制回 `app`。
- 自启动项当前为 `"D:\WallpaperGuard\app\WallpaperGuard.exe" --minimized`。
