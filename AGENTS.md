# AGENTS.md — WallpaperGuard 接手须知

> 目标：**零上下文接手**。先读本文件（约 12K tok）就能开工；这张表告诉你**每个事实在哪份文件里**，需要哪个再翻哪一段。
> **没有「必须一次读完」的一组文件**：第 3–9 节已把命令、架构、不变量、坑、门禁讲全；下面每一份都含有**别处没有的信息**，只是按问题定向查比通读省事——真到那类问题上，它就不是可选项了。

## 0. 文档地图：每份文件里有什么（全都有用，按需定向查）

| 文档 | 它独有、别处查不到的东西 | 体积（实测） | 什么时候翻 |
|---|---|---|---|
| `AGENTS.md`（本文件） | 命令表、启动链、不变量、环境坑、门禁清单、代码风格 | 约 12K tok | **开工先读**；是规矩的唯一权威 |
| `PROGRESS.md` | 现在什么状态：版本台账、当前门禁数字、**快速定位表（改 X 去哪个文件的哪一行）**、已知边界、待办候选、技术债 | 约 13.5K tok | **动手前读**；「改哪 / 还差什么」几乎都翻它 |
| `HANDOFF.md` | 部署 6 步逐条、备份目录 ↔ 版本映射、23 次部署的 PID / 哈希 / 字节数、回滚步骤 | 约 2.4K tok | 部署、回滚、回答「上一版备份叫什么」 |
| `CHANGELOG.md` | 每一版的**理由**与**踩过的坑**：为什么判据收窄、为什么回退某个优化、哪次差点删数据 | 约 60K tok | 问「这版为什么这么改」；按版本号定位单节，别通读 |
| `VERIFICATION.md` | 逐条**证据**：截图、实测数字、被排除的假设（17 节 144 DPI 蓝线 10 组排除、23 节自愈/便携/多库、25 节审计修复、26–28 节 v1.1.22–1.1.24 截图与部署） | 约 50K tok | 要复现某结论、或要证明「这个 bug 真不是 X」 |
| `PROGRESS-ARCHIVE.md` | v1.1.25 及以前每次门禁的实跑明细、每版 dll/Core 哈希与部署实测值 | 约 13K tok | 回答「这个数字 / 提交号哪来的」 |
| `PERF-HISTORY.md` | 六轮性能优化的方法、测量口径修正、逐项收益与回退理由 | 约 23K tok | 再动性能时；结论已摘进 `PROGRESS.md` 第 7 节 |
| `README.md` | 面向用户的说明：功能、安装、FAQ、卸载行为 | 约 8.6K tok | 改用户可见行为 / 文案 / 安装步骤 |
| `PRD.md` | 需求范围与第 9 节「不做」清单 | 约 4.5K tok | 判断某功能**该不该做** |
| `DEVELOPMENT_PLAN.md` | 阶段划分与每阶段门禁定义 | 约 6.2K tok | 排新阶段、对齐验收标准 |
| `AUDIT.md`（9 KB）/ `check.md`（4 KB）/ `PERF.md`（5 KB） | 三份通用**操作手册**：代码审计与修复、功能收尾只读验收、性能与资源优化——各自带阶段划分、检查清单、报告格式，与本项目代码无关 | 约 6K tok 合计（9 KB + 4 KB + 5 KB） | 要跑「审计一轮」「收尾验收」「性能优化」时，按里面写的阶段执行；不跑这三类任务就别读 |

接手时只需两条命令确认“环境是好的”，不要跑全量验证：

```bash
cd "D:\Work place\DSH\wallpaper"
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release   # 期望 0 警告 0 错误
dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all  # 期望 782 项 / 0 失败 / 退出码 0
```

## 1. 项目是什么

Windows 托盘小工具，保护 Steam 创意工坊（Wallpaper Engine，**AppID 431960**）里已订阅的壁纸：创作者下架时 Steam 会从 `steamapps/workshop/content/431960/<id>` 删文件，本程序**提前用同卷硬链接**建“影子”，一旦内容消失就把影子移到备份目录。

- 形态：WinForms 托盘常驻 + 可选主界面；单实例；开机自启动（`--minimized`）。
- 技术栈：C# / .NET 8 / `net8.0-windows` / WinForms；**零第三方 NuGet**（仅 BCL + System.Drawing + Win32 P/Invoke）。
- 默认未签名（`tools/Setup/build-installer.ps1` 支持可选代码签名证书，见 README 第 4 节；当前无受信任证书，产物仍为 NotSigned，SmartScreen 可能提示“未知发布者”）。分发两种形态：①**net48 单文件安装包**（`installer/*.exe`，`tools/Setup/` 编译，见第 3 节）；②xcopy 复制 `dist/`。

## 2. 结构与引用

```
WallpaperGuard.App      (WinForms 外壳) ──> WallpaperGuard.Core (保护逻辑，无 UI 依赖)
WallpaperGuard.SelfTest (控制台自检)   ──> WallpaperGuard.Core      ← App 不能被测试引用（WinExe）
```

| 路径 | 内容 |
|---|---|
| `src/WallpaperGuard.Core/` | 19 个文件（18 个 .cs + csproj）：GuardEngine / ShadowStore / BackupInventory / BackupCleaner / DiskSpace / WorkshopLog / SteamWorkshop / KeyValues / AppConfig / PathUtil / Logger / Notifier / DashboardText / NativeMethods / DpiLayout / SetupProbe / **AutoReconcilePolicy**（v1.1.22 自动对账判定，纯函数）/ **ManualText**（v1.1.22 说明书解析，纯函数） |
| `src/WallpaperGuard.App/` | 17 个文件（15 个 .cs + app.manifest + csproj）：Program / TrayContext / DashboardForm / CleanupForm / **HelpForm**（v1.1.22 说明窗口）/ SetupWizardForm / UiControls / AppIcon / AppInfo（v1.3.0 版本读取）/ ShellLauncher / StartupManager / CommandLineOptions / ShowDashboardSignal / SingleInstanceGuard / WinNotifier |
| `tests/WallpaperGuard.SelfTest/` | `Program.cs` 单文件，782 项断言（v1.3.0 新增 12 条界面版本号/仓库链接文案；v1.2.2 自检不再误删真实影子根 +7）（另以 `<Compile Include>` 链入 App 的 `CommandLineOptions.cs` 与 `SingleInstanceGuard.cs`，因为 App 是 WinExe 不能被引用；这两个文件都不含 WinForms 类型） |
| `tools/IconPack/` | 控制台工具：用户原图 → 多尺寸 ICO（不重绘） |
| `tools/Setup/` | **安装包**（net48 WinForms，7 个 .cs + app.manifest + build-installer.ps1）：Program / Installer / InstallerForm / **UninstallResultForm**（v1.1.28 卸载结果窗口）/ AssemblyInfo / app.manifest / build-installer.ps1。产物在 `installer/`（已 gitignore，可由脚本重建）。**v1.1.29 起安装时写 `install-manifest.txt`（登记本程序装了哪些文件），卸载只删清单里登记的文件**；`Installer.cs` 里清单三件套 `ManifestFileName` / `WriteInstallManifest` / `ReadInstallManifest` / `IsInstalledFile` / `LooksLikeProgramFile` / `CleanupPreviousVersionFiles` |
| `tools/Bundler/` | **离线单文件打包器**（net8 控制台，v1.1.28）：用 SDK 自带 `singlefilehost.exe` + `Microsoft.NET.HostModel.dll` 把扁平负载打成一个 exe（`dotnet publish -p:PublishSingleFile` 需要 NuGet，本机离线不可用）。`build-installer.ps1 -SelfContained` 会自动构建并调用它 |
| `assets/` | `icon-src.png` / `tray-src.png`（**唯一图标来源**）+ 生成产物 |
| `dist/` | 发布产物（xcopy 部署源） |

**没有 `.sln`**：`dotnet build WallpaperGuard.sln` 会报 `MSB1009`，请按 csproj 逐个构建。

## 3. 命令速查（在项目根执行；唯一权威版本，PROGRESS 不再重复）

```bash
# 构建
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release

# 自检（门禁）
dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
# 单阶段：--phase p0|p1|p2|p3|p4|p5|p8|p9|p10|p11|p12|p13|p14|p15|p16|p17    真实库只读扫描：--real "D:\steam"

# 图标（只在换了 assets/*-src.png 或托盘配色后需要）
dotnet run --project tools/IconPack/IconPack.csproj -c Release -- "D:\Work place\DSH\wallpaper"

# 发布（若 dist 里的 exe 在跑，先 Stop-Process -Name WallpaperGuard，否则 MSB3027 文件被锁）
dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

# 安装包（两种；脚本自己 publish，产物落 installer/，单一版本号参数）
# 版本号 1.2.0 起是「主.次.修订」三段语义化编号；-Version 必须等于 csproj <Version>，脚本会校验
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Setup/build-installer.ps1                    # 框架依赖，约 4 MB
powershell -NoProfile -ExecutionPolicy Bypass -File tools/Setup/build-installer.ps1 -SelfContained    # 自带 .NET 8 运行时、单文件 exe，约 68 MB
```

冒烟（隔离配置，不碰真实数据）：

```bash
./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json \
  --log-dir .test-temp/v11smoke/logs1 --state .test-temp/v11smoke/state1.json \
  --smoke-ms 6000 --minimized --skip-startup
```

命令行参数（`CommandLineOptions.cs`）：`--config` `--log-dir` `--state` `--smoke-ms` `--skip-startup` `--minimized` `--dpi-override <int>`（强制按 96/120/144 渲染，用于 DPI 回归；给了 `--log-dir` 未给 `--state` 时，state 落在 logDir\state.json）`--setup`（强制打开首次运行向导）`--no-wizard`（跳过向导）`--data-dir <path>` `--portable`（v1.1.15，数据目录换成指定目录 / exe 同级 `data`，配置、状态、日志一起搬；见下文“便携”）。**v1.1.17 起解析有错误出口**：`CommandLineOptions.Parse(args, out errors, out warnings)`(36) 把缺值 / 空串 / 非法路径 / 非整数记进 errors，`Program.Main`(29-49) 弹「命令行参数有误，程序未启动」+ 参数速查表后直接退出（旧版是静默跳过整条 case，`--smoke-ms abc` 会让脚本永远等不到退出）；不认识的参数只记 WARN。路径参数统一过 `PathUtil.Normalize`。

**首次运行引导（v1.1.9）**：`CommandLineOptions.ShouldRunSetup`(28) 只有同时满足 `ForceSetup` 或（`!NoWizard` && `SmokeMilliseconds == 0` && `DpiOverride == 0` && `ConfigPath == AppConfig.ConfigPath`）才为真——**`.test-temp` 里的脚本都传 `--config` 或 `--dpi-override`，所以永不弹窗**，改触发条件时别破坏这条。命中后 `Program.RunSetupIfNeeded`(161) 在 `LoadOrCreateAt`(72) 之前 `ShowDialog` 弹 `SetupWizardForm`；用户点「稍后再说」且原本没有配置时，仍会把探测结果写成初始配置（否则会落到硬编码的 `D:\steam`）。

**换机自愈 + 便携（v1.1.15）**：`Program.RunRepairIfNeeded`(197) 在 `LoadOrCreateAt` 之后、`Validate` 之前跑一次 `SetupProbe.Inspect`，三条路径不成立（换机器/换盘符/目录被移走）就弹 `SetupWizardForm` 的 `WizardMode.Repair`——说明行由 `DashboardText.RepairReason` 逐条点名“Steam 根目录：目录不存在 / 影子目录：与 Steam 不在同一磁盘卷”，字段预填本机探测结果，保存后重新读配置再启动保护；`--no-wizard` 与 `--smoke-ms` 跳过，`--dpi-override` 不跳过。便携模式：`AppConfig.UseDataDir`(40) 覆盖 `DataDir`(29)（默认 `%APPDATA%\WallpaperGuard`），`ConfigPath` 随之变化；`StartupManager.BuildCommand(string?)`(48) 会把 `--data-dir` 写进 HKCU Run，否则开机启动读的是另一份配置。**`UseDataDir` 必须在建 `Logger` 之前调用**，否则日志仍落 `%APPDATA%`。

**路径设置（v1.1.10）**：同一个 `SetupWizardForm` 加了 `settingsMode`（构造函数第 5 个参数，默认 `false`；`Program.cs` 的既有调用不动）。运行中改路径有两个入口——主界面操作栏第 7 个按钮「路径设置」（`DashboardForm.BuildActions` 399 之后的 `settings`）与托盘菜单「路径设置…」（`TrayContext` 68，事件 `PathSettingsRequested` 29 → `Program.cs:94` → `DashboardForm.OpenPathSettings` 72 → `OpenSetupWizard` 828）。**传进去的是 `_config.Clone()`（`AppConfig.cs:157` 的深拷贝，含 `IgnoreItemIds` 独立副本）**，所以改的是副本、正在跑的 `GuardEngine` 不受影响；保存只写 `config.json`，界面用 `SetResult(DashboardText.SettingsSavedHint)` 提示「重启后生效」，**不做进程内热重载**（影子/备份要按新路径重新对账）。文案全部在 `DashboardText.cs` 150-240：`SetupHeaderTitle`(154) / `SetupHeaderSubtitle` / `SettingsWindowTitle`(218) 等，`RunP8`+`RunP11` 断言两套文案互不相同。

## 4. 运行逻辑（够用版，细节看代码）

**启动链**：`Program.Main` → `SingleInstanceGuard.Acquire` 拿互斥量（v1.1.21 起先试 `Global\WallpaperGuard.SingleInstance`，抛异常则退回 `Local\` 并记 WARN；已存在则 `ShowDashboardSignal.RequestShow(scope)` 后直接退出）→ `CommandLineOptions.Parse` → `AppConfig.UseDataDir`（便携）→ `SetHighDpiMode(PerMonitorV2)` → Logger → 首次引导（仅缺配置）→ `AppConfig.LoadOrCreateAt` → 换机自愈（路径失效才弹）→ `Validate` → `StartupManager.Apply(AutoStart)` → `NotifyIcon(AppIcon.Tray)` → `WinNotifier` → `GuardEngine` → `TrayContext` → `DashboardForm` → `engine.Start()` → `Application.Run(tray)`；退出时 `engine.StopAsync()`。

**保护核心**：

| 环节 | 做法 | 关键约束 |
|---|---|---|
| 建影子 | 在 `ShadowRoot` 建 `.{id}.building-{guid}`，逐文件 `CreateHardLinkW`，完成后整目录 `Move` 成 `{id}`，并更新 `<ShadowRoot>/index.json` | **必须同卷**，跨卷 `Build` 直接失败（设计约束，不是 bug） |
| 对账 | `ReconcileCore` 用 `SemaphoreSlim` 串行：刷新内容索引（ACF + 内容目录）→ 回收孤儿影子 → 按 ACF `TimeUpdated` 与 index 比对决定建/刷新 | 启动做一次，之后每 `PollSeconds`（默认 2s）轮询日志 |
| 事件 | `WorkshopLogReader` 解析 5 类：`Unsubscribed` / `RemovalUnsubscribed` / `RemovalUnknown` / `ChangedCached` / `DetailsFailed` | **v1.1.30 起所有删除指令一律备份**（`removing unsubscribed item` 不再只删影子，由用户自行到备份目录删主动取消的项）；更新=延迟重建 |
| 备份 | `ShadowStore.Backup`：同卷 `Directory.Move`（O(1)），跨卷复制前按实测字节数预检目标卷剩余空间（复制后须仍留 2 GB，否则 `NotEnoughSpace`、影子原样保留），复制后 `MeasureDirectory` 比对**文件数+字节数** | **绝不覆盖已存在备份**；目标不完整则保留影子并告警 |
| 状态 | `UpdateStatus` 写 `GuardStatus(ProtectedCount, Phase, LastError, LastBackupPath, UpdatedUtc, LastBackupDetail, PauseUntilUtc, BackupUsage, Disk, Health)` 并触发 `StatusChanged`；`ProtectedCount` 取 `ShadowStore.IndexedCount`(`ShadowStore.cs:87`，锁内存字典)，**不要改回 `ShadowIds().Count`**（那会枚举影子根 + 排序，`UpdateStatus` 有 21 个调用点）；`BackupDetail` 记录最近一次备份的作品 id、路径、成功/失败、触发事件（含工坊日志行号）；`BackupUsage` 是备份目录容量快照；`Disk` 是备份卷余量、`Health` 是影子体检 | UI 侧必须 `InvokeRequired → BeginInvoke` |

`Phase` 取值固定：`未启动` / `启动对账` / `对账中` / `监控中` / `已暂停` / `错误`。**新增阶段必须同步改三处**：`TrayContext.IconForPhase`（`TrayContext.cs:194`）、`TrayContext.TrayIconColor`（`TrayContext.cs:185`）、`DashboardForm.PhasePalette`（`DashboardForm.cs:708`）。

**暂停监控（v1.1.7）**：`GuardEngine.Pause(TimeSpan)`(198) / `Resume(string)`(217) / `IsPaused`(178) / `PauseUntilUtc`(188) 只在内存里生效；`PollOnceAsync`(437) 开头判断 `RemainingPause()`(234)——暂停中直接返回 0（**不读日志、不推进 offset**，事件留到恢复后补处理），到点走 `EndPauseAsync`(252) 自动恢复并补一次对账；`ProcessPendingUpdatesAsync`(544) 暂停时也直接返回。`UpdateStatus`(1170) 内部有 `if (_paused && phase == "监控中") phase = "已暂停"`，防止后台动作把药丸刷回绿色，并把 `PauseUntilUtc` 作为 `GuardStatus` 第 7 个参数下发。 **v1.1.25 起 `ReconcileAsync(CancellationToken ct = default, bool ignorePause = false)` 在暂停时会直接返回空 summary（暂停期间不动影子），但主界面「立即对账」与托盘菜单传 `ignorePause: true`**——暂停的语义是「别自动动影子」，用户亲手点的按钮仍要能救急；改这两处调用时别把 `ignorePause` 漏掉。文案纯函数在 `DashboardText.cs`：`RemainingText`(78) / `PauseStatus`(95) / `PauseMenuText`(106)。托盘入口 `RefreshPauseItems`(127) / `Pause`(156) / `ResumeMonitor`(171)，主界面 `OnTogglePause`(722)。

**磁盘余量 + 影子体检（v1.1.11）**：`src/WallpaperGuard.Core/DiskSpace.cs` 的 `DiskSpaceProbe`（`LowThresholdBytes` 26 = 10 GB、`CriticalThresholdBytes` 29 = 2 GB、`HasRoom` 46、`RootOf` 57、`Check` 76；读不到返回 null 且**不阻断**备份）。预检点在 `ShadowStore.Backup` 的复制分支前（`probe` 参数可注入假值方便自检），同卷 `Move` 不预检。`ShadowStore.InspectHealth`(389) 只读体检：先按 `index.json` 逐条实测（目录没了→Missing，文件数/字节数不等→Mismatched），再按磁盘反查索引外目录（→Untracked）。**PERF 高危 4 之后体检不再挡启动**：`GuardEngine.RefreshEnvironment(includeHealth)`(1148) 的三个生产调用点（清理后 `:407` / 对账尾 `:680` / 备份成功 `:779`）**全部 `includeHealth: false`**，只刷容量+磁盘；体检由 `ScheduleHealthScan()`(`:1106`) 在对账切「监控中」之后后台跑一次（`Interlocked.Exchange` 单飞、`Task.Run` **不传 token**——任务若在开跑前被取消，委托不执行、`finally` 里的复位也不会跑，之后体检会被永久挡在门外）。实测对账尾关键路径 1852.53 ms → 45.27 ms。展示：主界面备份目录行标题在空间不足时追加「· 空间不足」（**不为它加行**），告警条一格两用（`DashboardForm.ApplyBannerPalette` 692：有错误红、否则琥珀）；「已保护壁纸」卡片详情行显示体检摘要（正常收起）；托盘 `_diskItem`（`RefreshDiskItem` 147）。文案 `DashboardText` 241-311。

**清理旧备份（v1.1.12）**：`src/WallpaperGuard.Core/BackupCleaner.cs` 的 `BackupCleaner.List(backupRoot)`(175) 按修改时间倒序列出备份根下能 `uint.TryParse` 的直接子目录；`BackupCleaner.Recycle(backupRoot, ids, recycler, log, dryRun)`(229) 逐个做**三重校验**（`Directory.Exists` + 目录名 == id + 父目录 == 归一化后的备份根，重解析点跳过）后才交给 `IRecycler`(37)。真实实现 `ShellRecycler`(50) 走 `NativeMethods.SHFileOperationW` + `FOF_ALLOWUNDO`，**只进回收站、绝不降级为永久删除**（`SHFileOperation` 不认 `\\?\` 长路径前缀，必须传普通绝对路径）；回收站返回后再逐目录 `Directory.Exists` 实测，仍在盘上的算失败。**v1.1.13 起还多两道实测闸**（`_binProbe`(54) 可注入，默认 `NativeMethods.QueryRecycleBinItems`）：删除前任一卷 `SHQueryRecycleBin` 读不到就**一张都不删**（前置校验 67-93），删除后条目数没严格增加就判失败并提示"可能已被永久删除"（后置实测 132-141，判定逻辑是纯函数 `VolumesWithoutGrowth`(151)）。理由：实测到过 `SHFileOperation` 返回 0、目录消失、回收站却没多条目——**返回值不能当"可还原"的证据**。`BackupCleaner.List/Recycle` 都是纯静态、回收站可注入（`FakeRecycler`(SelfTest Program.cs:1556)），`config.DryRun` 打开时只演练。引擎侧 `GuardEngine.ListBackups`(381) / `CleanupBackupsAsync`(388) 抢同一个 `_reconcileGate`，完成后 `RefreshEnvironment(includeHealth:false)` 刷容量。入口：主界面「备份目录」行的次级按钮「清理」（`DashboardForm.BuildPaths` 486-489 + `OpenCleanup`(800)）与托盘「清理旧备份…」（`TrayContext.CleanupRequested`(32)、菜单项 64），共用 `src/WallpaperGuard.App/CleanupForm.cs`。文案 `DashboardText.cs` 295-400。

**备份容量（v1.1.8）**：`src/WallpaperGuard.Core/BackupInventory.cs` 的 `BackupInventory.Scan(backupRoot)`(21) 遍历备份根，只把能 `uint.TryParse` 的子目录算作一张（`.copying-*` 自动跳过），用 `ShadowStore.MeasureTree`(437) 累加文件数/字节数并记最大一张；两处刷新在 `GuardEngine`：对账尾部（`ReconcileCore` 576，刷新点 `:680`）与备份成功后（`BackupShadowLocked` 736，刷新点 `:779`），随 `GuardStatus.BackupUsage` 下发。展示：主界面「备份目录」行标题 `备份目录 · 备份 3 张 · 1.5 KB`（`DashboardForm.UpdateStatus` 614）+ 悬停明细（`PathRow.SetHint` 602），托盘只读项 `_usageItem`（`TrayContext.RefreshUsageItem` 140）。文案纯函数 `DashboardText.BackupUsage`(115) / `BackupUsageDetail`(126)。

持久化位置：配置 `%APPDATA%\WallpaperGuard\config.json`、状态 `...\state.json`（损坏自动改名 `.bad-*`）、日志 `...\logs\guard-yyyyMMdd.log`（保留 30 天）；默认日志输入 `<SteamPath>\logs\workshop_log.txt`。**v1.1.15 起三者都可随 `--data-dir` / `--portable` 搬到别处**（`AppConfig.DataDir`，日志目录是它的 `logs` 子目录）。

## 5. 不可破坏的不变量（改代码前必读）

1. **数据安全 > 整洁**：删影子前必须确认已备份（v1.1.30 起取消订阅也走备份，**不再有「只删影子」的分支**）；**任何情况下不覆盖已有备份目录**。**别拿反序列化出来的默认值去删数据**——配置缺字段时 `AppConfig.ShadowRoot` 会退回出厂默认 `D:\WallpaperGuard\shadow`，卸载清理必须先用 `DeclaresProperty` 确认配置里真的写了这个字段（v1.2.2 的教训：自检用 `{}` 空配置跑清理，把本机真实影子根删了六次）。
2. **先写临时目录再原子 rename**，失败要清临时目录，别留半成品被误判为完整备份。
3. **完整性靠实测**（文件数+字节数），不要信 `bool` 返回值。
4. **长路径**一律走 `PathUtil.Long()`（`\\?\` 前缀，UNC 转 `\\?\UNC\`）或 `EnumerateFilesSafe`。
5. **UI 线程**：`StatusChanged` 来自后台线程，必须 `BeginInvoke` 且捕获 `InvalidOperationException`（窗口可能已释放）。
6. **纯文本放 Core**：界面文案都在 `src/WallpaperGuard.Core/DashboardText.cs`，不要在 Form 里拼字符串（P8 自检直接断言它）。
7. **单实例靠互斥量**：残留进程时新进程只会唤醒旧实例并立即退出（表现为“退出码 0 但没日志”）。v1.1.21 起用 `Global\WallpaperGuard.SingleInstance`（全机唯一），拿不到时退回 `Local\` 并记 WARN；**唤醒事件必须与互斥量同 scope**，两者都从 `SingleInstanceGuard.Acquire` 返回的 `scope` 派生，别在别处硬编码名字。

## 6. UI 约定

- 主题与控件：`src/WallpaperGuard.App/UiControls.cs`（`UiTheme` / `RoundedPanel` / `RoundedButton` / `StatusPill` / `Glyph` / `PathRow`）。
- **DPI 缩放（v1.1.5 起）**：`DashboardForm` 仍 `AutoScaleMode.None`，但所有像素都过 `UiScale.Px(...)`（`src/WallpaperGuard.App/UiControls.cs` 的 `internal static class UiScale`），系数由 `UiScale.Initialize(options.DpiOverride)` 在 `Program.Main` 建窗之前定一次；客户区尺寸来自 `DpiLayout.Plan`。**改布局时禁止再写字面像素**，否则等于回到“只对 125% 碰巧正常”。
- **字号必须 `GraphicsUnit.Pixel`**：`UiTheme.Font(size, style)` 内部走 `DpiLayout.FontPx`。改回 `GraphicsUnit.Point` 会让字号不随缩放，与坐标尺度脱钩（这是 1.1.4 及之前的根因）。
- **行高不许写死**：文字行一律用 `DpiLayout.RowHeight(设计高度, 字号pt, 系数, padding)` 或 `Math.Max(设计高度, Font.Height + Px(n))` 取大，否则 150% 下行盒变高会裁掉下缘。
- 实测：96 DPI 客户区 900x680 / 外框 918x727；144 DPI 本机收缩到系数 1.399、客户区 1259x951 / 外框 1277x998；下限 `MinScale 0.75`（675x510）。
- 页脚（`BuildFooter`，`DashboardForm.cs:525`）用 `Panel` + 手算坐标，`LayoutFooter`(563 局部函数，578 存字段) 里 `buttonY=(panelHeight-exitHeight)/2`、退出按钮 x 贴右，并在 `OnShown`/`Resize` 重排；换回 `TableLayoutPanel` 会重现“垂直错位 12px”。**v1.3.0 起页头标题右侧显示版本号，页脚退出按钮左侧有「GitHub 仓库」LinkLabel；`LayoutFooter` 先按退出按钮左边界给链接留位，再算状态文字宽度，仍不写死像素。**
- 标题栏图标：`DashboardForm.cs:136` `Icon = AppIcon.App;`（v1.1.4 起；误用 `AppIcon.Tray` 会变黑色线稿）。
- 关闭窗口 = 隐藏到托盘（`OnFormClosing`：`UserClosing && !_allowClose` → 取消并 `Hide()`），诊断日志在 `DashboardForm.cs:870` 记录 `CloseReason`；`Esc` 同样隐藏。
- 布局骨架：`_root` TableLayoutPanel 6 行（设计值 92/108/0/62/percent/54，全部过 `UiScale.Px`）、Padding 设计值 (26,22,26,16)，区块由 `BuildLayout`(122) / `BuildHeader`(171) / `BuildCards`(237) / `BuildCard`(270) / `BuildError`(371) / `BuildActions`(399) / `BuildPaths`(444，RowCount 5 + 4 行 Percent 25) / `AddPathRow`(499) / `BuildFooter`(525) 生成；页脚手算在 `LayoutFooter`(563)，对账按钮 `OnReconcile`(748)，暂停按钮 `OnTogglePause`(722)，告警条配色 `ApplyBannerPalette`(692)，整窗重绘 `RepaintAll`(101)。
- 数据路径行：`PathRow`（`UiControls.cs:524`）的 `Caption`(580) 可写（v1.1.8 起），自带 `ToolTip` 并提供 `SetHint`(602)——备份目录行就是靠改标题显示容量，**行高与布局未动**，别为它加行。**v1.1.12 起 `PathRow` 支持第 4 个构造参数 `actionText`**（`_action` 次级按钮 62x28，事件 `ActionRequested`(599)，`TrailingWidth`(607)）——备份目录行用它挂了「清理」按钮；**再挂第三个按钮前必须先算 96 DPI 的文本剩余宽度**。
- **清理窗口 `CleanupForm`**（v1.1.12，v1.1.20 起统计异步）：照 `SetupWizardForm` 的骨架写（`ClientSize = UiScale.Size(760,540)`、root 5 行 84/56/Percent/34/56、Padding (24,20,24,16)），列表是 `ListView` Details + CheckBoxes。**`LoadItemsAsync()`(:236) 用 `await Task.Run(() => _engine.ListBackups())` 把统计挪出 UI 线程**（构造函数 :39、刷新按钮 :219、删后重扫 :414 都走它），统计期间 `SetBusy(true)` + 状态栏「正在统计备份…」——**不要在 UI 线程直接调 `LoadBackups`/`ListBackups`**；`_loading` 标志挡住统计填表期间 `ItemChecked` 重入（否则 `CheckedItems()` 会在集合变动中抛 NRE），说明行 `AutoEllipsis = false` 且行高 `UiScale.Px(56)` 才放得下两行。
- 卡片布局：`BuildCard` 的 `inner` 是 3 行（数值 / 详情 / 说明），"最近备份"卡与"已保护壁纸"卡都通过 `out Label detail` 拿回详情行（`BuildCards` 237 → `BuildCard` 270；`_backupDetailRow` 字段 30、`_protectedDetail*` 32-34），`UpdateStatus`(614) 里换文案并把行高在 0 与设计值之间切换。**卡片行高必须放得下三行**（v1.1.6 由 `UiScale.Px(108)` 提到 `UiScale.Px(126)`，否则 96 档说明文字被裁一半）。详情只占一行 + `AutoEllipsis`，完整文案给 ToolTip 与气泡。

## 7. 图标（换图标只走这条路）

- 唯一来源：`assets/icon-src.png`（应用/标题栏/exe）与 `assets/tray-src.png`（托盘）。**禁止自绘**（用户 m01946 明确要求用原图）。
- 生成器 `tools/IconPack/Program.cs`：应用图标先 `ClearRect(new Rectangle(780,930,W-780,H-930))` 抹掉右下角“即梦AI”水印再 `Crop(8)`；托盘 `ApplyTint` 只换 RGB 保留 alpha —— 运行中 `(96,232,138)→(7,193,96)` 竖向渐变、停止 `(148,155,165)`、其他 `null`（原图纯黑）。**v1.1.14 起托盘改 `Crop(tray, 0)`（墨迹紧裁，不留 8px 透明边）并按 `fill=1.0` 撑满高度**：源图墨迹是 908x1172 的细高盾牌，正方形画布等比缩放后横向必然剩约 25% 空白，紧裁 + 撑满后才与其它托盘图标视觉相当。
- 尺寸：应用 9 帧 `{16,20,24,32,40,48,64,128,256}`、托盘 8 帧 `{16,20,24,32,40,48,64,256}`；`Fit(fill)` 等比居中（应用 `0.96f`，托盘 `1.0f`）；**小尺寸补 alpha**（`WriteTintedIco` 传 `gainForSize`：≤24px 用 `1.35`、≤48px 用 `1.15`、其余 `1.0`），因为双三次缩小会稀释细描边，不补就发灰；**手写 ICO**（32bpp BMP 帧 + AND mask，256 宽高字节写 0），PNG 帧 `System.Drawing.Icon` 读不到。
- 嵌入：`WallpaperGuard.App.csproj` 的 `<ApplicationIcon>` + 5 个 `<EmbeddedResource LogicalName="WallpaperGuard.App.*">`；`AppIcon.cs` 按名加载，缺失回退 `SystemIcons.Shield`。
- 改完必做：IconPack → build → publish → `ExtractAssociatedIcon` 看到 32x32 → 启动截图看托盘与标题栏。

## 8. 环境陷阱（都踩过，能省一整轮试错）

- **DSH 沙箱**：workspace-write 下 Bash 起不来（`SUPER_CODE_BASH_SANDBOX: ... MSYS requires internal named pipes`）。历史做法是给每条 `dotnet` / `powershell` / 截图加 `sandbox_permissions:"danger-full-access"`；**当前会话文件策略已是 danger-full-access 且审批提示关闭，bash 直接调用即可**（`pwd` 返回 `/cygdrive/d/Work place/DSH/wallpaper`，`cd /d/...` 这种路径不存在，切目录用 `workdir` 参数）。若哪天退回 workspace-write，按上面那句加回提权。
- **`.test-temp/` 里的脚本会被判「未审计」直接拒**（2026-12-12 部署 v1.2.0 时踩到：auto-mode 以「用户说的部署没点名目标、跑的是未审计的 .test-temp PowerShell」为由拒绝，随后 circuit breaker 把 auto mode 打进暂停）。**要反复用的脚本放仓库里并参数化**——部署脚本现为 `tools/deploy/deploy-app.ps1`（配 `restart-app.ps1` / `proc-check.ps1`）。另：纯 `sleep` 等待不要单独开 bash（reviewer 会拒「等日志不需要提权」），在 `run_code` 里 `await new Promise(r=>setTimeout(r,ms))` 再读文件即可。
- **覆盖安装目录必须先有用户明确授权**：`ask_user_question` 的选项不算授权，auto-mode 审核会拒；只有用户在聊天里说“部署”才通过。
- **PowerShell 引号**：bash 双引号会吃掉 `$p` / `$env:`；整段用单引号包，或写成 `.ps1` 再 `-File`。
- **文件占用**：publish 前先 `Stop-Process -Name WallpaperGuard`（`taskkill /PID` 在 Git Bash 会被路径转换）。
- **中文乱码**：bash 管道里 dotnet/PowerShell 中文是 GBK；不影响判定，要干净输出就重定向到文件再 `read`。
- **截图**：必须 `SetProcessDPIAware()` 后 `PrintWindow`/`CopyFromScreen`，否则得到被系统缩放的假边界。现成脚本：`.test-temp/deploy-capture.ps1`、`capture-dist.ps1`、`capture-tray.ps1`、`.test-temp/dpi-run.ps1`（按 DPI 批量截）、`.test-temp/dpi-dual.ps1`（PrintWindow + 屏幕拷贝 + 重绘后对照）。
- **截新构建前先停真实实例**：单实例互斥量会让第二个进程只唤醒旧窗口后退出（表现为"没截到"）。
- **150%（144 DPI）下退出按钮左上圆角有 1px 半透明蓝线**：2026-12-03 已排查一轮（10 组假设全部排除），确认是**叠加在自绘之上的半透明系统层**且**随按钮移动**（左移 40px 时 x 1109 → 1069），但根因未定位；已停手并降级为记录的外观问题，**别再加临时探针或掩盖式补丁**（详见 `VERIFICATION.md` 第 17 节）。
- **托盘的 Win11 折叠面板**是 XAML 岛（`TopLevelWindowForOverflowXamlIsland`），`GetWindowRect` 返回 0x0、`PrintWindow` 截出来通知区全黑；**要目视验收就点开它**（`SetCursorPos(1626,1050)` + `mouse_event` 点 `^` → `CopyFromScreen` 整屏，脚本 `.test-temp/verify-114b.ps1`）。用户全屏游戏时任务栏自动隐藏，此时屏幕拷贝只能拿到游戏画面。
- **GUI 验收必须把 exe 放到工作区外**（2026-12-04 实测）：工作区内自编译的 exe 调 shell32/COM 会返回 `0x80070005`（本机 `SHQueryRecycleBin` 对 C: / D: 都是），表现为清理窗口「读不到磁盘 D:\ 的回收站…」这类**假失败**。把同一份 exe 复制到 `%TEMP%\` 或 `D:\WallpaperGuard\probe\` 立刻正常（`hr=0`，D: 15 条 / C: 33 条）。已排除 API 用法、COM 初始化、权限令牌、NTFS ACL、Job 对象；.NET Framework 4.8 编译的同款探针结论一致。
- **绝不能跨进程发带指针的窗口消息**（2026-12-04 教训）：用 `LVM_SETITEMSTATE` 传 `LVITEM` 指针给别的进程勾 ListView，会让目标进程 `coreclr.dll` 0xc0000005 崩溃（事件日志 Application Error 1000 / WER 1001）。勾选一律改点「全选」按钮（`PostMessageW` + `BM_CLICK`）或发 `WM_LBUTTONDOWN/UP`。
- **UIA 对自绘 WinForms 无效**：`AutomationElement.FromHandle` 的 `Descendants` 返回 0；改用 Win32 `EnumChildWindows` + `GetWindowTextW` + `PostMessageW(BM_CLICK)`。另注意 `SendMessageW(BM_CLICK)` 会同步阻塞（按钮里 `ShowDialog` 不开新消息泵），必须用 `PostMessageW`。
- **`--minimized` 启动时主窗 `IsWindowVisible=False`**，但子控件已存在（KIDS=47）；截图前先 `ShowWindow(hwnd, 5)`。自动化脚本里中文一律用码点拼（PowerShell 按 GBK 读 UTF-8 文件，字面中文会匹配失败），`$_` / `$p` 会被 bash 吃掉 → 一律写 `.ps1` 再 `-File`。
- **像素分析走 Node，别提权跑 PowerShell**：`run_code` 里用 `zlib.inflateSync` 手写 PNG 解码逐像素统计（`GetPixel` 全画面遍历会超时，提权裁图会被 auto-mode 拒）；合成对比图自写 `crc32` + 最小 PNG 编码器即可。
- **git 已启用**（2026-12-02 起；git 2.56.1，`C:/Program Files/Git/cmd/git.exe`）：仓库根就是项目根，默认分支 `master`，提交身份是**仓库级**占位 `WallpaperGuard Dev <dev@localhost>`（未改全局）。忽略清单见 `.gitignore`（`bin/` `obj/` `dist/` `.test-temp/` `.dsh-super-code/` `.vs/` 等）；`.gitattributes` 固定 `* text=auto eol=lf`、`*.png`/`*.ico` 为 binary。改完按第 9 节过门禁、同步 `PROGRESS.md` + `CHANGELOG.md` 后一起提交（`CHANGELOG.md` 仍负责解释“为什么这么改”，`git log` 只记改了什么）。跑 git 与跑 dotnet 一样需要 `sandbox_permissions:"danger-full-access"`。
- **暂停期间「立即对账」必须传 `ignorePause: true`**（v1.1.25）：`GuardEngine.ReconcileAsync` 在暂停时直接返回空 summary，主界面与托盘的入口都显式传了这个参数；漏传会表现为「点了立即对账什么都没发生」（自检 `RunP17` 有两条断言盯这个）。
- **停自己启动的测试实例要用路径过滤**：`.test-temp/stop-test-instance.ps1` 只停 `Path` 以仓库根开头的 `WallpaperGuard.exe`（否则会误杀 `D:\WallpaperGuard\app` 的真实实例）；bin 里的 exe 被占用会导致 App 构建报 `MSB3027/MSB3021`（不是代码错）。
- **真实安装位**：`D:\WallpaperGuard\app`（用户双击这里的 exe；**安装位当前 1.3.0.0**（2026-12-18 19:08 部署，用户 m00357「先部署吧」，脚本 `tools/deploy/deploy-app.ps1`；PID 每次重启都会变，别记 PID；旧版 1.2.2.0 整份备份为 `app.bak-v122`（7 文件），再前的 1.2.0.0 为 `app.bak-v120`（7 文件），再前的 1.1.30.0 为 `app.bak-v1130`（7 文件），再前的 1.1.29.0 为 `app.bak-v1129`（7 文件），再前的 1.1.28.0 为 `app.bak-v1128`（7 文件），再前的 1.1.27.0 为 `app.bak-v1127`（7 文件），再前的 1.1.24.0 为 `app.bak-v1124`（7 文件），再前的 1.1.23.0 为 `app.bak-v1123`（7 文件）、1.1.22.0 为 `app.bak-v1122`（7 文件）；PID 每次重启都变，以 `Get-Process WallpaperGuard | % Path` 是否为 `D:\WallpaperGuard\app\*` 为准；1.1.21.0 为 `app.bak-v1121`（7 文件），再前的 1.1.19.0 为 `app.bak-v1119`（7 文件），再前的 1.1.18.0 为 `app.bak-v1118`、1.1.17.0 为 `app.bak-v1117`），旧版备份在 `D:\WallpaperGuard\app.bak-v1115`（1.1.15）、`D:\WallpaperGuard\app.bak-v114`（1.1.4）、`app.bak-v117`（1.1.7）、`app.bak-v118`（1.1.8）、`app.bak-v119`（1.1.9）、`app.bak-v1110`（1.1.10）、`app.bak-v1111`（1.1.11）、`app.bak-v1112`（1.1.12）、`app.bak-v1113`（1.1.13）、`app.bak-v1114`（1.1.14）；覆盖安装位必须先在聊天里拿到「部署」授权，部署/回滚流程见 `HANDOFF.md` 第 2、3 节）；真实配置在 `%APPDATA%\WallpaperGuard\config.json`，**不是** `D:\WallpaperGuard\config.json`。

## 9. 改完必须过的门禁

1. 构建 0 警告 0 错误；
2. `SelfTest --phase all` → 782 项、0 失败、退出码 0（改逻辑要同步补断言：`tests/WallpaperGuard.SelfTest/Program.cs` 的 `RunP0`(167，含 `Clone` 深拷贝 4 项 + 数据目录切换/复位 5 项) / `RunP1`(273) / `RunP2`(328) / `RunP3`(517) / `RunP4`(606，含备份容量 7 项 + `BackupInventory.AddItem` 纯函数 10 项 + v1.1.16 的「影子缺失」子场景 6 项 + 第三轮 `.bak` 回退 4 项) / `RunP4IndexBatch`(467，索引批量落盘 11 项) / `RunP4Events`(779) / `RunP5`(868) / `RunP10`(915，暂停监控) / `RunP8`(1006，含容量与清理文案；**v1.3.0 追加 12 条界面版本号 / GitHub 仓库链接文案断言**) / `RunP9`(1085) / `RunP11`(1152，首次运行引导探测 + 路径设置文案 + 自愈判定与多库摘要) / `RunP12`(1341，磁盘余量 + 影子体检) / `RunP13`(1457，清理旧备份：文案 + `CleanupResultText` 四结局 + List 过滤倒序 + dryRun/Skipped/回收站失败保留 + 引擎端到端 + **回收站读不到时一张不删** + `VolumesWithoutGrowth` 四条纯函数断言，夹具 `FakeRecycler`(1605)) / `RunP14`(1700，命令行解析：归一化 / 缺值 / 空串 / 非整数 / 值本身是参数 / 未知参数只警告 / `QuotedArgument` 剥引号与**盘符根保尾** / `RunP15`(v1.1.21 单实例作用域：`MutexName`/`EventName` 按 scope 拼装、两 scope 互不相同、`Acquire` 正常与回退两条分支（注入 `MutexFactory` 假工厂，不动系统全局对象）、命名互斥量语义，18 项) / `RunP16`(v1.1.22 自动对账：`Clamp` 7 + `IsDue` 6 + `MissingShadows` 6 + 配置默认值与旧配置兼容 3 + 说明解析 20（切节/圆点/去粗体/SubHeading/Numbered/表格/代码块/`Matches`/`Flatten`/`Inline`）+ 文案 6 + 内嵌资源 4 + 端到端自动接管 7，共 58 项；**v1.1.23 追加 10 项**：向导说明指向「使用说明」1 + 向导底部提示不重复 1 + 多库误备份回归 8（两库接管 333/444 → 挪走一个库的 `content` 目录复刻「静默跳过整库」→ 断言新内容 555 照样补建、444/333 影子原地不动、备份目录里没有它们、库恢复后 `ReconcileAsync().Backups == 0`）——**v1.1.22 的实现在这条用例下会失败**，当时自动对账调的是含孤儿回收的 `ReconcileAsync`，现在只走 `BuildMissingShadowsAsync`（只补建、不回收）；共 68 项) / `RunP17`(v1.1.24 审计修复 49 项 + **v1.2.1 追加 17 项**（`RefreshBackoffSeconds` 纯函数 7 / `ScanWarningGate` 6 / 同一张刷新失败只记一条 WARN 端到端 4）+ **v1.2.2 追加 4 项**（`ShadowStore.RestoreMarker`：新根有标记 / 不重复写 / 删标记后能补写 / 补写后盘上有）；原 49 项：归属标记四种认领情形、`CleanupStaleTemporaries`、`IsDestinationComplete` 严格相等、`Logger` 只清自己命名域、`ApplyRuntimeLimits` 钳位、向导 `DriveRoot`/`ForeignDirectory` 与两条文案、`SteamWorkshop.Scan` 完整性四种成因、**扫描不完整时不回收孤儿影子 / 恢复后照旧回收**的整轮门控) / `RunP18`(v1.1.27 卸载收尾清理：影子根归属判据 4 + 正常清理与备份零改动 4 + 陌生目录不删 3 + 缺配置 2 + `--keep-data` 2 + 坏配置 2 + 报告文案 3 + **⑨ 事故防护 19**（外来安装不删 / 事故复刻「登记项被覆盖但自启动指向别处」/ 便携照删 / 无线索照删）；**v1.2.2 改写 case4 并新增 case4b**——case4 原来用 `{}` 空配置跑卸载清理，缺字段反序列化出**出厂默认影子路径** `D:\WallpaperGuard\shadow`，把本机真实影子根整根删了（六次「发现 1120 张全缺」的根因）；现在 case4 在沙箱内自建影子根（带标记 + `index.json`）并写进配置，case4b 断言「配置没写 `ShadowRoot` → 报告写明不按默认路径删」））；
3. publish 后 `ExtractAssociatedIcon` 能读到图标；
4. UI 改动：至少跑 96 与 144 两档截图复核（`--dpi-override 96|144`，无裁剪、页脚对齐），改缩放逻辑还要同步 `RunP9` 断言；真实实例占着 `Global\WallpaperGuard.SingleInstance` 时脚本截图跑不了（会只唤醒旧窗口后退出，停实例又需用户授权），此时可改用用户在已部署实例上的真实截图做像素级复核——v1.1.22 即如此（125%，证据在 `VERIFICATION.md` 第 26.6 节）。**v1.1.23（用户 m01748 授权，脚本 `.test-temp/v1123-run-shots.ps1`，证据 `VERIFICATION.md` 第 27.7 节）与 v1.1.24（用户 m00335「停实例截屏」授权，脚本 `.test-temp/v1124-run-shots.ps1`，证据第 28.7 节）都已跑过 96/144**：先停真实实例 → 截图 → 截完 `--minimized` 拉起；两版尺寸一致（主界面 918x727 / 1277x998、说明窗口 898x667 / 1249x914）。停实例的授权要单独在聊天里拿到；
5. 同步 `PROGRESS.md`（版本与门禁数据）与 `CHANGELOG.md`（新条目），必要时补 `VERIFICATION.md` 一节。
6. 动了 `src/` 就要重出安装包（两种都跑一遍）：脚本自己先 `dotnet publish`，产物落 `installer/`（已 gitignore）。**v1.1.28 起自包含包的主程序是 `singlefilehost` 打出来的单文件 exe**（运行时全在内嵌 bundle 里），验收口径相应变化：框架依赖包仍可看 `COREHOST_TRACE`；单文件包改为「装到隔离目录 → 目录里只有 **4** 个文件（`WallpaperGuard.exe` / `WallpaperGuard-Uninstall.exe` / `使用说明.md` / `install-manifest.txt`）→ 直接跑 `WallpaperGuard.exe --uninstall-cleanup --install-dir <隔离目录> --keep-data --cleanup-report <文件>` 退出码 0」来证明内嵌 deps/runtimeconfig 能解析（实测脚本见 `.test-temp` 里 v1.1.28 那轮）。


### 版本号策略（v1.2.0 起，改版本号前必读）

**格式：`主.次.修订` 三段语义化编号**（例：`1.2.0`）。不再“每次发版只动最后一位”。

| 位 | 什么时候加 | 例子 |
|---|---|---|
| 主版本 | 不兼容改动：`index.json` / `config.json` / `state.json` 格式变了，旧版读不了新数据，或反向不兼容 | `2.0.0` |
| 次版本 | 加功能或改行为，但旧配置、旧影子、旧备份目录照常可用（本版 `1.2.0` 就是这种） | `1.2.0` |
| 修订位 | 只修 bug，行为不变，不需要用户做任何事 | `1.2.1` |

- **三处单一来源必须同时改**：`src/WallpaperGuard.App/WallpaperGuard.App.csproj` 的 `<Version>`、`tools/Setup/build-installer.ps1` 的 `-Version` 默认值、`tools/Setup/Installer.cs` 的 `AppVersion` 兜底串。脚本会校验前两处一致，**不一致直接 throw**。
- **安装包对版本方向只提示、不拦截**：`Installer.VersionAction(installed, current)` 返回 `升级` / `降级` / `重装`，`UpgradeStatusText` 拼状态行；安装行为永远是把 payload 原地覆盖过去——用户双击安装包就是要装这一版。**别加“禁止降级”之类的比较逻辑**，那会让回滚和重复安装都失效。
- **老安装位升级不需要任何迁移代码**：`index.json` 目前没有 schema 版本字段，新增字段要能容忍缺失（读不到就当默认值）。真要改格式，才升主版本并在 `ShadowStore.LoadIndex` 里写迁移。
- 安装位备份命名沿用 `app.bak-v<版本去掉点>`：`1.1.30` → `app.bak-v1130`，`1.2.0` → `app.bak-v120`。

## 10. 代码风格

- `Nullable` + `ImplicitUsings` 全开，`LangVersion latest`，`namespace X;` 单行写法。
- 注释与日志用中文短句；日志带 id 与路径，方便事后 grep。
- **不引入第三方包**（保持 xcopy 可部署、无还原依赖）。
- 面向用户的字符串集中在 `DashboardText`；托盘 tooltip 用 `UiText.Truncate`（NotifyIcon 文本上限 63 字符）。