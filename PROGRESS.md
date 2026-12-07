# PROGRESS.md — 当前进度

> 回答三件事：**现在什么状态**、**改 X 去哪**、**还差什么**。命令与规矩见 `AGENTS.md`，历史见 `CHANGELOG.md`。
> 最后更新：2026-12-07 18:25（**v1.1.27 + ⑨ 事故防护已过门禁、已部署**：构建 **0 警告 0 错误**（App / SelfTest / `.test-temp/compilecheck` net48 三条）、`SelfTest --phase all` **725 项 / 0 失败 / 退出码 0**、`.test-temp/setuptest.ps1` **37 项 / 0 失败 / 退出码 0**、**端到端卸载演练 16 项 / 0 失败 / 退出码 0（含 Round C 事故复刻：真实影子根 before=1090 / after=1090）**、**两种安装包已用最终代码重出**（4,298,752 B `/` 72,367,616 B，FileVersion 均 1.1.27.0）。⑨ 的由来：**一次演练安装的卸载把真实影子根 `D:\WallpaperGuard\shadow`（1090 张）整根删过**，12:25:02 自动对账发现、12:25:30 重建 1090 张 0 失败，**数据没丢**；已加三道防护（`--install-dir` 传参、`OwnsDataDir` 归属核对、`RunCleanupViaApp` 提前到删登记项之前）。**已部署**（2026-12-07 18:25，PID 2156，旧版备份 `app.bak-v1125`）；**6 个 `e2e-*` 演练目录已送回收站**（`LEFT=0`，可恢复）。)

> 上一版最后更新：2026-12-06 19:32（**v1.1.25 第二轮审计修复（19 条）已过门禁：构建 0 警告 0 错误、`SelfTest --phase all` **673 项 / 0 失败 / 退出码 0**（用户 m00046「按优先级把能做的都做了」）；**已 publish（dist = 1.1.25.0）、已出两种安装包（4,274,688 B / 72,349,184 B，自包含包 COREHOST_TRACE 实证）、96/144 截图已于 19:20 跑完、已部署（19:32，安装位 1.1.25.0 / PID 45328，旧版备份 `app.bak-v1124`）**）**：这一版同样不新增功能，只修 2026-12-06 第二轮审计报告里判定的 19 条（3 条数据安全 + 16 条静默失效/边界），逐条见 `CHANGELOG.md` 1.1.25 条。上一版 2026-12-06 18:16（**v1.1.24 审计修复 + 收尾两条 P1（老影子根判据统一、删掉没人读的备份根标记）已过门禁：构建 0 警告 0 错误、`SelfTest --phase all` **642 项 / 0 失败 / 退出码 0**（用户 m00192「授权提权跑门禁」）；**已 publish（18:05 最终版，dist = 1.1.24.0，dll `D5C6A7F26330F31A` / Core `5BA700D80ACC327A`）、已出两种安装包（4,265,984 B / 72,345,088 B，自包含包 COREHOST_TRACE 实证）、已跑 96/144 截图验收（918x727 / 1277x998、898x667 / 1249x914）、改动已提交 git（`60b0bd0` → `441e60d` → `23ec6f1` → `e070030`）、已部署（18:14，PID 37972，旧版备份 `app.bak-v1123`）**）：按用户 m00496「把能修的都修了」修掉 2026-12-06 审计报告里能修的 20 项（2 个 P0 + 6 个 P1 + 12 个 P2），核心是「不再把还在的壁纸影子误搬进备份」与「影子根/备份根的归属校验」两件事，详见下面第 1 节第一段与 `CHANGELOG.md`；**未完成的 5 件事（publish / 安装包 / 96-144 截图 / 部署 / git 提交）写在 `HANDOFF.md` 第 7 节开头的「v1.1.25 交接补记」**）

## 0. v1.1.27（已过门禁，已部署 2026-12-07 18:25；⑨ 事故防护见 0.1）

**用户 m00520「卸载后软件的相关目录都还在、软件依旧能打开」+ m00547「影子文件夹也该清除，但备份过的文件不能动」**。构建 0 警告 0 错误（App / SelfTest / 新增的 `.test-temp/compilecheck` net48 编译检查三个都过）；自检 **725 项 / 0 失败**、安装器逻辑测试 **37 项 / 0 失败**、端到端卸载演练 **16 项 / 0 失败**（三者均在 ⑨ 的最终代码 + 最终安装包上实测，e2e 含 Round C 事故复刻）；两种安装包都已用本轮代码重建（**最终版见 0.1 的 ⑨ 门禁段**：4,298,752 B / 72,367,616 B，FileVersion 均 1.1.27.0、图标 32x32）；dist 同步为 1.1.27.0（exe `511BE86D73AD4E1A` / dll `68DF79641793BB6C` / Core `DBB959E8EAE87146`，均 SHA256 前 16 位）。

**端到端演练（`.test-temp/e2e-uninstall.ps1`，用户 m01812 授权）揪出两条逻辑测试覆盖不到的 bug，均已修：**
- **静默卸载没搬家**：`--from-temp` 只挂在新登记的命令上，老版本注册表里的 `--uninstall` 与用户直接双击走的 `--uninstall --silent` 都不经过它——就地跑、自己删不掉自己，目录于是留着。现在 `Main` 里补一条：要卸载 + 静默 + 自己不在 `%TEMP%` 就先搬家（新抽 `IsTempLocation` 判重，不套娃）。
- **删除判据太宽（数据安全）**：`UninstallCleanup.IsOwnShadowRoot` 原样复用 `ShadowStore.LooksLikeLegacyShadowRoot`，后者**看到任意一个 uint 名子目录就认领**——演练 B 段把 ShadowRoot 指到含 `user-notes.txt` 与 `999999\scene.pkg` 的陌生目录，被整目录删掉。现在只认归属标记或 `index.json` / `.bak`，`RunP18` 加了「只有 `2024\` 子文件夹的用户目录不认领」这条回归断言（旧判据下必 FAIL）。

**已做（2026-12-07 18:25，用户 m03785「部署 v1.1.27并清理 6 个」）**：① 部署到 `D:\WallpaperGuard\app`（1.1.25.0 → 1.1.27.0，旧版整份备份为 `app.bak-v1125`，重启后 PID 2156，启动日志「WallpaperGuard 启动」+ 对账正常，配置 SHA 前后一致 `22B4BDD7D5E0996B`，影子 1090 子目录前后一致）；② 6 个 `D:\WallpaperGuard\e2e-*` 演练目录全部**送进回收站**（可恢复，非永久删除），`LEFT=0`。

### 0.1 事故 + 防护（⑨，2026-12-07 18:05 记录，**已过门禁**）

一次演练安装的卸载把**真实**影子根整根删过：2026-12-07 12:23–12:25 之间 `D:\WallpaperGuard\shadow`（1090 张影子）被删，
12:25:02 引擎自动对账发现「1090 张新壁纸还没建影子」，12:25:30 补建完成（日志「自动对账完成：建 1090，失败 0」）——
**数据没有丢**，但这是本程序第一次真的删掉用户的影子目录。机制：演练装到 `D:\WallpaperGuard\e2e-*\app`，
那里没有 `data` 子目录 → `Installer.RunCleanupViaApp` 不追加 `--portable` → 主程序 `AppConfig.DataDir` 退回
`%APPDATA%\WallpaperGuard` → 那份**真实**配置的 `ShadowRoot` 有归属标记 → `IsOwnShadowRoot` 为真 → 整根删。
安装目录本身因为被运行中的 1.1.25 实例锁住而活下来。

防护（三道）：① `Installer.RunCleanupViaApp` 追加 `--install-dir "<安装目录>"`；② `UninstallCleanup.Run` 新增第 4 个参数
`installDirOrNull` + `OwnsDataDir` —— 数据目录在安装目录下（便携）→ 归它；没有线索（正常启动链）→ 按旧行为；否则要求
**开机自启动指向的安装目录**与**「应用和功能」登记的 InstallLocation** 都等于这次要卸载的目录，任一指向别处就只记一行说明、
一个影子都不碰（认自启动项是因为登记项会被后装安装包覆盖，这次就是）；③ `Installer.Uninstall` 把 `RunCleanupViaApp` 提到
`DeleteUninstallEntry` **之前**（判归属要读登记项，先删就自断线索）。

> **状态（2026-12-07 18:05，用户 m03545「允许提权跑 dotnet build」之后实测）**：
> 构建 **0 警告 0 错误** ×3（App / SelfTest / `.test-temp/compilecheck` net48）；`SelfTest --phase all` → **725 项 / 0 失败 / 退出码 0**
> （700 → 725 = `RunP18` +19 + `RunP14` +6）；`.test-temp/setuptest.ps1` → **37 项 / 0 失败 / 退出码 0**（沙箱 `sandbox-180518`）；
> 两种安装包已用 ⑨ 的代码重出（**4,298,752 B** / **72,367,616 B**，FileVersion 均 1.1.27.0）。
> **端到端演练 18:22 已跑，16 项 / 0 失败 / 退出码 0**（`e2e-uninstall.ps1 -WithSharedRoundC`，演练根 `D:\WallpaperGuard\e2e-182211`）：
> Round A 7 条 + Round B 5 条复跑全 PASS；**Round C（事故复刻）3 条全 PASS** —— 装到没有 `data` 子目录的目录 → 卸载 →
> 真实 `D:\WallpaperGuard\shadow` **before=1090 / after=1090**（`C shared shadow root untouched`），即防护真的拦住了上次那条路径。
> 复核（Node 只读）：`shadow` 下 1090 个子目录 + `index.json` 完好，mtime 仍停在 18:06:43（没被碰），`app` 仍 7 个文件。

| 文件 | 改了什么 |
|---|---|
| `src/WallpaperGuard.Core/UninstallCleanup.cs`（新增 257 行） | `Run(dataDir, configPath, keepData)` 只读配置 → 删影子根（`IsOwnShadowRoot`）→ 删配置日志目录（`IsDangerousRoot` 挡卷根/用户目录）→ **备份根只有一行「保留未动」，无任何删除分支**。<br>**`IsOwnShadowRoot` 的删除判据比 `ShadowStore.LooksLikeLegacyShadowRoot` 更严**（端到端演练揪出）：只认归属标记 `.wallpaperguard-shadow` 或 `index.json` / `index.json.bak`；不再认「任意 uint 名子目录」——那会把用户目录里一个叫 `2024` 的普通文件夹当影子根整目录删掉 |
| `src/WallpaperGuard.App/Program.cs` | `--uninstall-cleanup` 入口放在**单实例锁之前**（否则刚被杀掉的实例占着互斥量会静默返回）；`RunUninstallCleanup` 把结果写 `--cleanup-report` 指定的文件 |
| `src/WallpaperGuard.App/CommandLineOptions.cs` | 新增 `--uninstall-cleanup` / `--keep-data` / `--cleanup-report`，record 追加三个默认参数 |
| `tools/Setup/Installer.cs` | `Uninstall(target, keepData)` 重写：调主程序做影子/配置清理 → 删程序文件 → 删子目录 → 删自身临时副本 → **安装目录空了就删目录**；`WriteUninstallEntry` 的卸载命令改为带 `--from-temp`；`ApplyFiles` 登记不上「重启后替换」时**整批回滚**；`CanScheduleOnReboot` 预判 HKLM 可写 |
| `tools/Setup/Program.cs` | **卸载目标不再靠猜**：新增 `ResolveTarget(opts)`——给了 `--dir` 就用它，否则用**卸载器自己所在的目录**（那里真有 `WallpaperGuard.exe` 才算），最后才回落旧的 `DefaultTargetDir`；`--from-temp` 把自己复制到 `%TEMP%\Wallguard-Uninstall-*.exe` 再跑（`RelaunchSelfFromTemp` + `StripFromTemp` 防套娃 + `CleanupStaleTempCopies` 清 1 天前的孤儿），**只有真的拉起副本才 exit**（失败回落就地卸载）；手工双击卸载器时非静默分支确认后改由带 `--confirmed` 的临时副本干活（原进程占着目录里的 exe，自己删不掉自己）。<br>**再加一条（端到端演练揪出）**：`Main` 里 `--from-temp` 之后补「要卸载 + `--silent` + 自己不在 `%TEMP%` → `RelaunchSelfFromTemp`」。老版本（≤1.1.26）注册表里的命令没有 `--from-temp`、用户也可能直接双击跑 `--uninstall --silent`，那条路原本既不搬家也不确认，就地运行必然「自己删不掉自己」→ 目录留着。判重用新抽的 `IsTempLocation(path)` |
| `tools/Setup/InstallerForm.cs` | 安装向导那句「卸载时也不会被删除」改成新行为 |
| `使用说明.md` 第八节 | 重写：会删程序文件/安装目录/影子目录/配置日志，**备份目录永不删**，`--keep-data` 可保留配置日志 |
| `.test-temp/SetupTests.cs` | `SeedOld` 改不带 BOM 的字节写入（E 用例假失败根因）；A/B/C 的 stage 断言改对；D 拆成「登记不上→回滚」与「登记成功→等重启」两个用例；新增 G 目录判断 7 项 |
| 版本号 | `WallpaperGuard.App.csproj` / `build-installer.ps1` 默认 `-Version` / `setuptest.ps1` 的 version.g.cs / `Installer.AppVersion` 兜底串 → **1.1.27** |

## 1. 一句话状态

**v1.1.25（第二轮审计修复 19 条：影子不完整不再算成功 / 备份根与影子根重合保护 / 清理被中断仍逐目录实测 等）已过门禁、已 publish、已出两种安装包、已部署（2026-12-06 19:32，安装位 1.1.25.0 / PID 45328，用户 m00046「按优先级把能做的都做了」+ m01568「授权 publish + 出两种安装包」）**：三条数据安全性质——①`ShadowStore.Build` 在「有文件链接不上」或「一个文件都没链接上」时不再返回成功（旧行为：只 WARN 就把残缺目录 Move 进位，等内容消失再搬进备份并报「壁纸已备份」，而备份根「绝不覆盖已存在目录」，这张壁纸只剩残缺副本）；②`AppConfig.Validate` 在建目录前判定 `BackupRoot` 与 `ShadowRoot` 重合或互相包含，并把备份根挪到影子根的父目录下 `WallpaperGuardBackup`（旧行为：dest 就是源目录，`IsDestinationComplete` 自比必然相等 → 删掉唯一副本）；③`BackupCleaner.Recycle` 被用户中断时不再直接返回「已取消」，而是逐个实测 attempted 目录（旧行为：已经进回收站的备份被报成「没有清理任何备份」）。其余 16 条：对账/清理脱 UI 线程、刷新失败不丢待办、取消时保留日志偏移、孤儿清理先删后清历史、日志积压读完、建影子失败去抖、自动对账错误态可清、暂停不再动影子、卷离线不再当日志轮转、备份根拒收卷根、`StripLongPrefix` 修长路径「看得到删不掉」、配置损坏兜底与 `InvalidDataException`、运行参数钳上限、CLI `--smoke-ms`/`--dpi-override`/`--portable` 冲突报错、唤醒监听器提前注册 + 退出 finally、`StartupManager` 不覆盖别人的自启指向、安装器卸载安全闸 + 保留便携 `data`、清理窗口取消按钮禁用、`IsDue` 时钟回拨。设计取舍与逐条理由见 `CHANGELOG.md` 1.1.25 条。上一版 v1.1.24（审计修复：不再误搬还在的壁纸影子 / 影子根加归属标记 / 加载链钳位 / 全局异常钩子等 20 项）已过门禁、已 publish（18:05）、已出两种安装包、已部署（18:14，安装位 1.1.24.0 / PID 37972，旧版备份 `app.bak-v1123`）、已提交（2026-12-06 17:20 起，用户 m00496「把能修的都修了」）**：这一版**不新增功能**，只修 2026-12-06 审计报告里能修的问题，其中两个 P0 是数据安全性质——①自动对账/整轮对账在「工坊库读不到」时会把其实还在的壁纸影子当成孤儿 `Directory.Move` 进备份，现在 `SteamWorkshop.Scan` 会回报 `Complete/SkippedLibraries`，扫描不完整时整轮对账**跳过孤儿回收**（只补建不回收），`libraryfolders.vdf` 解析失败、声明的库目录不存在、`content` 目录不存在都算不完整；②工坊日志里的「下架/未知删除」历史原本只读不消费、且 `ChangedCached` 不清，同一张壁纸以后被别的路径触发回收时会借用几小时前的旧证据决定「不备份直接删」——现在改为一次性消费（`ClearRemoval`/`ClearRemovalHistory`，`_lastUnsubscribeLine` 也改 `Remove` 取出即清）。③影子根写归属标记 `.wallpaperguard-shadow`（备份根的那个常量实现后确认无人写、也无用途，收尾时已删除），向导新增「磁盘根目录」「目录里已有其他内容且没有本程序的标记」两类拒绝，影子根被判陌生时整轮对账**禁用孤儿回收**（否则会把用户自己的文件搬进备份）。④`IsDestinationComplete` 由 `>=` 改 `==`（多出文件的目录不再算完整备份）、`Build` 换影子改成先改名 `.old-` 再删（中途崩不会两边都没）、启动清理 `.building-*`/`.copying-*` 残留、`EnumerateFilesSafe` 不再静默跳过不可读子目录（计数 + WARN）。⑤加载链 `ApplyRuntimeLimits`（`PollSeconds` 手改成 0 不再让轮询循环静默停摆）、配置读取失败不再当损坏改名、`Logger` 只清理自己命名域的日志、`QuotedArgument` 保住盘符根、`Program` 补 `AppDomain.UnhandledException` 与 `TaskScheduler.UnobservedTaskException`、三个模态窗口加单飞标记。**门禁：构建 0 警告 0 错误、自检 `--phase all` 639 项 / 0 失败 / 退出码 0**（v1.1.23 基线 588 + `RunP17` 49 项 + `RunP14` 盘符根 2 项），**未 publish、未出安装包、未部署**（等用户授权）。**不修的 3 项与理由见第 7 节「v1.1.24 审计修复 · 未修项」。**

**上一版 v1.1.23（自动对账只补建不回收 + 新手指路）已过门禁、已 publish、已出两种安装包、已部署（2026-12-06 11:59，PID 26140）**：回查 v1.1.22 发现数据安全缺口——`GuardEngine.AutoReconcileIfDueAsync` 发现缺影子后调的是 `ReconcileAsync`（整轮对账，含 `ProcessOrphanShadowLocked` → `BackupShadowLocked` → `ShadowStore.Backup` 的同卷 `Directory.Move`），而 `SteamWorkshop.ScanItems` 对读不了的库只 `log.Warn` 后跳过、`FindContentDir` 返回 null 时连 WARN 都没有；多库少读一个库就会把「其实还在」的壁纸影子搬进备份，影子一搬走这张壁纸永久失去保护。现在新增 `BuildMissingShadowsAsync`（抢 `_reconcileGate`、`BeginIndexBatch`、逐 id `lock (GetItemLock(id))` 内再查 `HasShadow`、DryRun 只记日志、末尾 `RefreshEnvironment(includeHealth:false)`），**只补建、绝不回收**；删除侧仍由工坊日志事件与整轮对账负责（它们不靠这一轮枚举的完整性）。另补新手指路：`DashboardText.SetupIntro` 末尾与安装器完成页日志区都点名「主界面右上角的使用说明」。`使用说明.md` 升到 v1.1.23 并加一行「取消订阅 → 影子跟着清理，下架或误删才进备份」。构建 **0 警告 0 错误**，自检 **588 项 / 0 失败 / 退出码 0**（578 + 文案 2 + 多库误备份回归 8），安装包 **4,254,208 B** / **72,339,968 B**（FileVersion 1.1.23.0）。**已部署**（用户 m01713「部署」授权）：`.test-temp/deploy-v1123.ps1` 记录 `STOP PID=21396` → `BACKUP_OK 7 files`（`BAK_VERSION=1.1.22.0`）→ `COPIED 7 files` → 新文件 `1.1.23.0` / 533,504 B / 图标 32x32 / dll `59AE2A1D1ADEA0FC` / Core `CF7CBB00572D52B7` → `--minimized` 重启 **PID 26140**，启动日志 11:59:26 走完「DPI 120 系数 1.25 客户区 1125x850 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，**WARN/ERROR 0**。

**上一版 v1.1.22（自动对账 + 内置使用说明 + 说明改新人版）已过门禁、已 publish、已出两种安装包、已部署（2026-12-05 23:20，安装位 PID 46960）**：用户 m00004 提的三条体验问题全部落地——①新增 `src/WallpaperGuard.Core/AutoReconcilePolicy.cs`（`Clamp`/`IsDue`/`MissingShadows`/`Describe` 纯函数）与 `GuardEngine.AutoReconcileIfDueAsync`，默认 **120 秒**扫一次、5 秒下限、0 关闭、暂停期间完全不扫；**只补「内容有、影子无」**，不判「全部下架」（Steam 新订阅不写工坊日志是根因，但库读不到时枚举返回空集合，误判会触发大批误备份）。②新增 `src/WallpaperGuard.Core/ManualText.cs` + `src/WallpaperGuard.App/HelpForm.cs`，`使用说明.md` 以 `EmbeddedResource`（`WallpaperGuard.App.manual.md`）嵌进程序，入口两个：主界面页头「使用说明」按钮（放在状态胶囊左边，操作栏 7 个按钮已满）与托盘「使用说明…」。③`使用说明.md` 335 → **158 行**，九节重排为「它替你做什么 → 三步就能用起来 → 日常怎么用 → 三条铁律 → 遇到问题 → 它不做什么 → 高级配置 → 卸载 → 文件都在哪」。构建 **0 警告 0 错误**，自检 **578 项 / 0 失败 / 退出码 0**（v1.1.21 基线 520 + `RunP16` 58 项，含 2026-12-06 补的端到端自动接管 7 项）。**部署**：脚本 `.test-temp/deploy-v1122.ps1`（用户双击 `deploy-1.1.22.cmd` 执行，日志 `.test-temp/deploy-v1122.log`）把安装位 1.1.21.0 整份备份为 `app.bak-v1121` 后覆盖，`NEW_VERSION=1.1.22.0` / dll `4C9A6AE1CEBFCD65` / Core `117396FC13ECAC61`，`--minimized` 重启 **PID 46960**，启动日志 WARN/ERROR 0。**UI 已验收（2026-12-06）**：96/144 两档脚本截图未跑（真实实例占着全局互斥量，停实例截图被 auto-mode 拒绝），改用用户在已部署 1.1.22 实例上的 **125% 真实截图**做像素级复核——主界面 1148x902（页头「使用说明」按钮右界 960 与状态胶囊左缘 961 相邻不重叠、圆角完整、无黑角）、说明窗口 1128x858（正文白底右界 x=1086、滚动条列 1065–1085、无裁剪无横向滚动），零回归；证据见 `VERIFICATION.md` 第 26.6 节。

**PERF 复核（2026-12-05 20:00）：资源占用 / backend 维度上一轮 4 条高危已全部消除**——只读复跑，未改任何产品代码。真实安装位 v1.1.21.0 空转 600 s CPU 增量 **0.0156 s（0.0026 % 单核，上一轮基线 0.078 %）**、`state.json` **零写入**、句柄 464→464 / 线程 11→11；对账尾关键路径 **32.95 ms**（上一轮含体检 1852.53 ms）；`SelfTest --phase all` **520 项 / 0 失败**。逐条证据与口径修正见第 7 节「PERF 复核 · 第六轮执行记录」。

**v1.1.21（PERF 第八步：单实例 `Global\`）已过门禁、已 publish、已提交、已部署（2026-12-05 19:31，HEAD `3887723`）**：把第 7 节合并计划最后一条——单实例互斥量从 `Local\` 改为 `Global\`——按用户 m00753 的明确授权做完。新增 `src/WallpaperGuard.App/SingleInstanceGuard.cs`（作用域常量 + `MutexName`/`EventName` 纯函数 + `Acquire` 带回退），`Program.cs` 不再硬编码 `Local\`、早退分支与监听事件都从同一个 `scope` 派生；**拿不到 `Global\` 时退回 `Local\` 并写 WARN**，行为与 v1.1.20 一致（宁可只覆盖单会话，也不要「双击没反应」）。构建 0 警告 0 错误，**520 项自检全绿**（v1.1.20 基线 502 + 新增 `RunP15` 18 项），单实例端到端冒烟：第二个实例退出码 0、不建日志文件。

**上一版 v1.1.20（PERF 中危收口）已提交 `afe420b`、已发布、未部署（2026-12-05 19:20）**：把第 7 节剩下的 5 条中危全部做完，**功能语义零变化**——①备份成功后不再整份重扫备份根（3.4 GB 时 33–69 ms），改用 `BackupInventory.AddItem` 增量累加，误差由下一次对账尾的整份 `Scan` 纠正；②判断"这张是否已备份"由逐文件 `MeasureDirectory` 改成 `ShadowStore.HasAnyFile`（first-file-wins，O(文件数)→O(1)）；③清理窗口的列表统计从构造函数/刷新按钮的 UI 线程同步调用改成 `await Task.Run(() => _engine.ListBackups())`，统计期间状态栏显示「正在统计备份…」；④主界面 `UpdateStatus` 的 20 余处无条件赋值（3 个 Label、2 处行高、6 次 `SetToolTip`、`PathRow.Caption`、`RowStyles[2].Height`）全部改成"值没变就不动"的脏检查；⑤`Logger` 实现 `IDisposable`，`Program.cs` 三处构造改 `using var`。**中危 2 的常驻写句柄实测后回退**（详见第 7 节执行记录与 `CHANGELOG.md`）：句柄常驻会让 `File.ReadAllText` 等 `FileShare.Read` 读取方拿到共享冲突，运行期间读不到日志，代价远大于每行 0.171 ms。构建 0 警告 0 错误，**502 项自检全绿**（v1.1.19 基线 483 + 新增 19：`HasAnyFile` 4 + `AddItem` 纯函数 10 + 引擎端到端增量累加 5）。

**上一版 v1.1.19（PERF 阶段二 · 第三轮）已提交 `c5f49b0`、已发布、已部署（2026-12-05 18:27）**：把 `index.json` 从「每建一张影子重写一次」改成批量落盘（`BeginIndexBatch`/`EndIndexBatch` + 脏标记 + `File.Replace` 留 `.bak`），目录枚举一次就拿到 `FileInfo`（不再对同一文件 stat 两次），`Build` 只在父目录变化时建目录；实测 300 张连续建影子 **2433.1 → 907.9 ms**、索引写入 **200 → 2 次**，真实备份根 `BackupInventory.Scan` **33.5 → 19.3 ms**，真实影子根体检 **1345.63 → 中位 ≈1100 ms**；**483 项自检全绿**。安装位 18:27 已覆盖为 1.1.19.0（旧版备份 `app.bak-v1118`，新 PID 36248），部署后 60 秒空转 CPU 增量 **0 秒**、`state.json` 零写入、句柄 325→323、工作集 86.4 MB。

**上一版 v1.1.18（PERF 阶段二 · 高危优化）已提交 `01bce51`、已发布、已部署（2026-12-05 18:13）**：按 `PERF.md` 阶段的优化报告做掉 4 条高危，**功能语义零变化、468 项自检全绿**，四条改动的实测收益是①空转 CPU 0.078 % → **0.000 %**；②`state.json` 每 2 秒重写 → **零写入**；③启动对账关键路径 1852.53 ms → **45.27 ms**（体检 1345.63 ms 移到后台）；④`UpdateStatus` 里枚举 1085 个影子目录（0.4961 ms）→ 读索引计数（0.00005 ms）。安装位 18:13 已覆盖为 1.1.18.0（旧版备份 `app.bak-v1117`，新 PID 35076），部署后 60 秒空转 CPU 增量 **0 秒**、句柄 327→320、工作集 87.2 MB。**下一步**：`index.json` 批量化落盘（见第 7 节合并计划第三步）。**上一版 v1.1.17（审计阶段二修复）已提交、已发布、已部署（2026-12-05 12:20）**：按 `AUDIT.md` 阶段二只修 5 条 Medium，每条独立可提交。①**#1 配置被误判损坏**——`AppConfig.LoadOrCreateAt`(61) 原本把 `config.Normalize()` 放在同一个 try 里，`ShadowRoot` 写成空白就抛 `ArgumentException`，被当成“JSON 坏了”而把整份配置改名 `config.invalid-*.json` 再用硬编码 `D:\steam` 重写，`IgnoreItemIds`/`AppId`/`BackupRoot` 一并丢；现在 `NormalizePaths()`(130) 逐项退回默认值 + 记 ERROR + 回写，`Normalize()`(116) 保留“显式调用才抛”的旧语义。②**#2/#3 命令行**——`CommandLineOptions.Parse(args, out errors, out warnings)`(38) 把缺值、空串、非法路径、非整数记成错误，`Program` 直接弹「命令行参数有误，程序未启动」并退出（`--smoke-ms abc` 以前会静默跳过整条 case，冒烟不开、脚本永远等不到退出）；未知参数仍只记 WARN。③**#4 日志整块读入**——`WorkshopLogReader.ReadFrom`(94) 不再 `new byte[length - offset]`，单次上限 `MaxReadBytes`=8 MB(86)，超出下一轮续读，无换行的超长行跳过并计数（`GuardEngine` 补一次读 + WARN）。④**#6 命令行引号注入**——`PathUtil.QuotedArgument`(46) 统一给 `ShellLauncher`/`TrayContext`/`StartupManager` 拼 explorer 参数与 HKCU Run。同类点（`index.json`、`libraryfolders.vdf`、`appworkshop_*.acf`、`project.json`、`state.json`）一并换成 `ReadAllTextLimited`。**测试**：SelfTest 以 `<Compile Include>` 链接 App 的 `CommandLineOptions.cs`，新增 `RunP14`(29 项) + `RunP0`(8 项) + `RunP3`(9 项) + `RunP1`(1 项)，基线 421 → **实测 468 项 / 0 失败**（29 + 8 + 9 + 1）；三个 csproj 构建 0 警告 0 错误。**#5、#7 不修**，登记在下面第 7 节技术债。

**v1.1.16 已提交 `447f31c`、已部署（2026-12-04 21:26）**：**补上唯一一处「备份失败却不吭声」的分支**。`GuardEngine.BackupShadowLocked` 里五条备份结局——成功、目标已存在（完整/不完整）、空间不足、备份失败——本来都会弹气泡，唯独 `BackupOutcome.ShadowMissing`（影子目录在两次检查之间消失，TOCTOU 兜底）只往状态行写「影子缺失：{id}」并 `_log.Warn`，用户不看主界面就完全不知道这张壁纸连最后的影子也没了。现在该分支补一条 `Notify(NotificationLevel.Warning, "影子缺失，无法备份", …)`，文案带上 `DashboardText.BackupTrigger(missing)`（触发事件 + 工坊日志行号），与「壁纸已备份」同一口径。测试侧没有引入 `InternalsVisibleTo`/反射/可测性钩子：在影子根下建一个名为 `000999` 的目录，`ShadowIds()` 用 `uint.TryParse` 解析出 999 而 `ShadowItemPath(999)` 指向不存在的 `999` 目录，于是 `Backup(999, …)` 稳定返回 `ShadowMissing`；`RunP4` 尾部新增 6 项断言。构建 **0 警告 0 错误**，**421 项自检全通过**（v1.1.15 为 415 项），`dist` 已 publish 为 **1.1.16.0**（533,504 B，dll `EBFAFE337EC7A92C` / Core `5AD509415220924E`，图标 32x32）。只改通知调用与断言、**未动 UI**，因此没跑 96/144 截图。**21:22 已部署到安装位**（用户 m00359「部署」授权，脚本 `.test-temp/deploy-v1116.ps1`：旧版 1.1.15.0 整份备份为 `app.bak-v1115`（7 文件），覆盖后 `FileVersion=1.1.16.0`、dll `EBFAFE337EC7A92C` / Core `5AD509415220924E` 与 dist 逐位相同、图标 32x32，重启 **PID 38288**；日志 WARN/ERROR **0**，真实配置哈希前后同为 `22B4BDD7D5E0996B`）。

**上一版（v1.1.15）已 publish、已提交 `57b2ec1`、已部署（2026-12-04 20:36）**：**通用性改造（范围 1）**，让程序换台电脑 / 换账号也能简单配置后直接跑。①**启动自愈**——`Program.RunRepairIfNeeded`(170) 在 `LoadOrCreateAt` 之后、`Validate` 之前用 `SetupProbe.Inspect` 体检配置里的三条路径，不成立就写 WARN 日志、用本机注册表探测结果覆盖 `config.Clone()` 副本、弹 `SetupWizardForm` 的 `WizardMode.Repair`（标题「WallpaperGuard 路径修复」、说明行逐条列出「Steam 根目录：目录不存在；影子目录：与 Steam 不在同一磁盘卷」），保存后重新读配置再启动保护。②**便携数据目录**——新增 `--data-dir <path>` 与 `--portable`（exe 同级 `data`），`AppConfig.DataDir` 改为 `_dataDirOverride ?? %APPDATA%\WallpaperGuard`(`AppConfig.cs:29`)、`ConfigPath` 自动跟随，配置/状态/日志一起搬；`StartupManager.BuildCommand(string?)`(48) 把 `--data-dir` 一并写进 HKCU Run，否则开机自启动会退回 `%APPDATA%` 读另一份配置。③**向导多库展示**——`SetupProbe.ListLibraries`(68) 列出本机所有 Steam 库，逐条标「N 张壁纸 · 可建影子 / 不在影子目录所在卷，建不了影子」，多库且有库建不了影子时整行标红（硬链接必须同卷这条约束此前完全不可见）。构建 **0 警告 0 错误**，**415 项自检全通过**（v1.1.14 为 386 项：`RunP0` +5、`RunP11` +24），向导 96/144 两档复核（798x627 / 1109x858，含自愈与首次运行两种形态），便携冒烟与自愈端到端各跑通一轮；`dist` 已 publish 为 **1.1.15.0**（533,504 B，dll `B512C0C66D123052` / Core `4A3DDA769E83E92C`，图标 32x32）。**20:36 已部署到安装位**（用户 m01920「部署」授权，脚本 `.test-temp/deploy-v1115.ps1`：旧版 1.1.14.0 整份备份为 `app.bak-v1114`（7 文件），覆盖后 `FileVersion=1.1.15.0`、ProductVersion `1.1.15+76b81340f0b13388…`、dll/Core 哈希与 dist 逐位相同、图标 32x32，重启 **PID 33356**；日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**；`%APPDATA%\WallpaperGuard\config.json` 的 SHA256 前后都是 `22B4BDD7D5E0996B`，**真实配置未被改动**）。

**上一版（v1.1.14）已 publish、已提交 `91d682b`、已部署（2026-12-04 18:30）**：两处外观修复。①**按钮“黑底”**——主界面每颗圆角按钮的左下/右下角曾出现纯黑楔形，根因是自绘控件只把圆角**内部**填成父容器色，圆角外侧那圈像素指望系统擦除，首次显示或局部无效区偏短时会残留未初始化内存（反锯齿再把它混成灰黑渐变，与用户截图实测的 (0,0,0) 吻合）。改法：新增 `UiTheme.BackdropOf`(UiControls.cs:111) / `UiTheme.FillBackdrop`(:121)，把 `RoundedPanel`(:147) / `RoundedButton`(:195) / `StatusPill`(:326) / `GlyphBadge`(:412) / `PathRow`(:524) 的 `OnPaintBackground` 与 `OnPaint` 开头都改成**整块矩形铺父容器实色**（父级半透明色也退回 fallback），并在 `DashboardForm` 新增 `RepaintAll()`（`Invalidate(true); Update();`）于再次显示与 `OnShown` 各调一次。②**托盘图标放大**——`tools/IconPack/Program.cs` 的托盘素材由 `Crop(tray, 8)` 改为 `Crop(tray, 0)`（墨迹紧裁，去掉 8px 透明边）、托盘帧改 `fill=1.0` 撑满高度（源图墨迹 908x1172 的细高盾牌，正方形画布等比缩放后横向必然剩 25% 空白），并新增 `BoostAlpha` 对小尺寸补 alpha（≤24px ×1.35、≤48px ×1.15）。实测 20px 帧 meanAlpha 由 161 → **185**、fillH 0.75 → **1.0**。构建 0 警告 0 错误，**386 项自检全通过**，96/144 两档截图复核（918x727 / 1277x998）按钮区**纯黑像素 0**，`dist` 已 publish 为 **1.1.14.0**（533,504 B，dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA`）。**已提交 `91d682b`（14 文件 / +142 −34）、18:30 已部署到安装位**（旧版 1.1.13.0 整份备份 `app.bak-v1113`，重启 **PID 31200**，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**）。**部署后验证（18:36）已完成**：安装位实例主界面 `PrintWindow` 1143x897，按钮带 y355..405 与整个客户区、页脚带**纯黑像素全为 0**；真实托盘点了 `^` 打开 Win11 溢出面板后截图，连通域实测**我方 P 盾 16x20**（绿色像素 120 个 → 用的是 `tray-running.ico`），邻居 8 个 18x20 / 20x20 / 16x20 / 20x20 / 20x20 / 15x20 / 19x20 / 20x20——高度全部 20px（125% 托盘格子高度），**已顶满**。证据见 `VERIFICATION.md` 第 21 节。**上一版（v1.1.13）已发布并部署**（2026-12-03 22:28，安装位 1.1.13.0，旧版备份 `app.bak-v1112`）：给清理旧备份加了**双层实测保险**——删除前先用 `SHQueryRecycleBin` 确认目标卷的回收站可查，读不到就**一张都不删**；删除后再查一次，条目数没严格增加就判失败并如实告知"可能已被永久删除、请立刻检查回收站"。起因是沙箱内实测到"`SHFileOperation` 返回 0、目录消失，但回收站里查不到痕迹"的组合，证明只信返回值不能对用户承诺"可还原"。构建 0 警告 0 错误，**386 项自检全通过**（v1.1.12 为 378 项），96/144 两档截图复核无裁剪，`dist` 已 publish 为 **1.1.13.0**（533,504 B，dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169`），已提交 `78460f9`。**22:28 已部署到安装位**（用户 m01125「部署」授权，旧版 1.1.12.0 整份备份为 `app.bak-v1112`，重启 **PID 38660**，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**）。另：**真实回收站端到端已由用户在自机会话验证通过**（`.test-temp\verify-recycle.cmd` 把 `2503271373` 移入回收站、确认可见后还原，备份根仍是 42 目录 / 41 张 / 350 文件 / 3,554,770,888 B，与基线逐项相同），证实先前沙箱内"返回 0 却没进回收站"是沙箱拦 `$Recycle.Bin` 所致，见 `VERIFICATION.md` 20.5。

**上一版（v1.1.12）已完成并部署（2026-12-03 21:48）**：新增**程序内清理旧备份**——主界面「备份目录」行多一个「清理」按钮、托盘菜单多一项「清理旧备份…」，打开同一个清理窗口：按修改时间倒序列出备份根下每个以作品 id 命名的目录（文件数 / 占用 / 最后修改），勾选后「移入回收站」（二次确认，默认按钮是「否」）。删除**只走 `SHFileOperationW` + `FOF_ALLOWUNDO`**，一律进 Windows 回收站、随时可还原；**绝不降级为永久删除**——无论回收站调用失败还是路径校验不过，都只报错、一个字节不删。路径三重校验（`Directory.Exists` + 目录名 == id + 父目录 == 备份根）挡住误删。构建 0 警告 0 错误，**378 项自检全通过**（v1.1.11 为 333 项，新增 `RunP13` 45 项），96/144 两档截图复核无裁剪，`dist` 已 publish 为 **1.1.12.0**（533,504 B，图标 32x32）；**已提交 `f5158af`**（16 文件 / +1272 −38）；**21:48 已部署到安装位**（用户 m00687「部署」授权，旧版 1.1.11.0 整份备份为 `app.bak-v1111`，重启 PID 36132，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**）。

**上一版（v1.1.11）回顾**：备份**跨卷复制前**按实测字节数预检目标卷剩余空间（复制后必须仍留 2 GB），不足就返回 `BackupOutcome.NotEnoughSpace`、**影子原样保留、一个字节都不写**，界面/托盘/气泡同时报出来；新增**影子体检**——把 `index.json` 记的文件数与字节数跟目录实测值对一遍，得出「与索引不符 / 目录缺失 / 索引无记录」，挂在「已保护壁纸」卡片的详情行上（正常时不占行）。主界面为空间不足提供**琥珀色告警条**（与红色错误条共用同一格）。构建 0 警告 0 错误，**333 项自检全通过**（v1.1.10 为 280 项，新增 `RunP12` 53 项），96/144 两档截图复核无裁剪，`dist` 已 publish 为 **1.1.11.0**（533,504 B，图标 32x32）；**20:52 已部署到安装位**（旧版 1.1.10.0 整份备份为 `app.bak-v1110`，重启 PID 18012，日志 `20:51:59` 走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**）。

**上一版（v1.1.10）回顾（2026-12-03 20:02 部署）**：在 v1.1.9 首次运行引导之上加了**「路径设置」入口**——主界面操作栏第 7 个按钮「路径设置」与托盘菜单「路径设置…」都能随时重新打开同一个向导改 Steam 根目录 / 影子目录 / 备份目录；改动落在 `AppConfig.Clone()` 副本上，保存只写 `config.json`，界面提示「重启 WallpaperGuard 后生效」（刻意不做进程内热重载）。构建 0 警告 0 错误，**280 项自检全通过**（v1.1.9 为 264 项：`RunP0` 加 4 项 `Clone` 深拷贝、`RunP11` 加 12 项路径设置文案），96/144 两档截图复核无裁剪，`dist` 已 publish 为 **1.1.10.0**（533,504 B，图标 32x32）；**20:02 已部署到安装位**（旧版 1.1.9.0 整份备份为 `app.bak-v119`，重启 PID 20256，日志 WARN/ERROR 0）。144 DPI 那 1px 蓝线仍只有取证、未修。

**上一版（v1.1.9）回顾**：新增**首次运行引导**（App 的 `SetupWizardForm` + Core 的 `SetupProbe`）——首次启动时用注册表探测到的 Steam 位置预填「Steam 根目录 / 影子目录 / 备份目录」，三项都通过校验才亮起「保存并启动」，保存后直接进入保护；「稍后再说」按检测结果写一份初始配置。这替代了此前“手改 `%APPDATA%\WallpaperGuard\config.json`”的第一步，**其余配置项仍只走 config.json**。构建 0 警告 0 错误，**264 项自检全通过**（v1.1.8 为 229 项，新增 `RunP11` 首次运行引导探测 35 项）。**`dist` 已 publish 为 1.1.9.0**（2026-12-03 19:09，533,504 B，图标 32x32），并已按用户授权**部署到 `D:\WallpaperGuard\app`**（19:25，旧版备份 `app.bak-v118`，重启后日志走完「对账中 → 监控中」，无 WARN/ERROR）。144 DPI 那 1px 蓝线仍只有取证、未修。

## 2. 版本与落点

| 项 | 值 |
|---|---|
| 版本 | **v1.1.27**（唯一来源：`src/WallpaperGuard.App/WallpaperGuard.App.csproj` 的 `<Version>`；**已 publish、已出两种安装包、已部署**）；安装位现役 **v1.1.27.0**（2026-12-07 18:25 部署，用户 m03785「部署 v1.1.27并清理 6 个」授权，脚本 `.test-temp/deploy-v1127.ps1`，重启后 PID 2156；旧版 1.1.25.0 整份备份在 `D:\WallpaperGuard\app.bak-v1125`，7 文件） |
| exe | `dist\WallpaperGuard.exe` = **v1.1.27.0**（533,504 B，2026-12-06 22:33 publish；`WallpaperGuard.dll` 3,171,328 B / `WallpaperGuard.Core.dll` 156,672 B），图标 32x32（`ExtractAssociatedIcon` 实测）；`bin/Release/net8.0-windows` 与 dist 的 exe 逐位相同；安装包 `installer\WallpaperGuard-Setup-1.1.27.exe` **4,298,752 B** / `-selfcontained.exe` **72,367,616 B**（2026-12-07 18:0x 用 ⑨ 的代码重出，FileVersion 均 1.1.27.0） |
| 校验 | **v1.1.27（dist 与安装位一致，安装位已 1.1.27.0）**：`WallpaperGuard.exe` **`511BE86D73AD4E1A`**、`WallpaperGuard.dll` **`68DF79641793BB6C`**、`WallpaperGuard.Core.dll` **`DBB959E8EAE87146`**（SHA256 前 16 位；⑨ 事故防护后的最终值，**与已部署的安装位逐位相同**，安装包 4,298,752 B / `332C30E3561F38F7`，自包含 72,367,616 B / `20091406798ABA80`）。v1.1.25（安装位现役）的 `WallpaperGuard.dll` **`04666C2A27E53AFC`**、`WallpaperGuard.Core.dll` **`6F805104AB384A34`**、`WallpaperGuard.exe` `665DCF82AE003611`（框架依赖安装包解出的三个文件哈希与 dist 逐位相同；自包含包解出的 dll 内嵌说明也是 v1.1.25）。v1.1.24 为 `D5C6A7F26330F31A` / `5BA700D80ACC327A` / `4B107CB45BF19F82`（旧的 `0865C83960C0E42F` 等首版哈希已作废）；历史：v1.1.23 为 `59AE2A1D1ADEA0FC` / `CF7CBB00572D52B7`；v1.1.22 为 `4C9A6AE1CEBFCD65` / `117396FC13ECAC61`；v1.1.21 为 `46A10EEF88CFA32E` / `05D6B9CE6C4C90A6`；v1.1.20 为 `02AD3C25879241A5` / `4B3F222A2BF95191`（未部署，已被跳过）；v1.1.19 为 `421D106C2C162261` / `4D0D7B7B1A0A5226`；v1.1.18 为 `A9E5494D3037C32B` / `04FCEDF86DD3C48D`；v1.1.17 为 `83DFDD426DDE8C3A` / `58829663F26BF736`，v1.1.16 为 `EBFAFE337EC7A92C` / `5AD509415220924E` |
| 提交 | **v1.1.25 已提交 `b70db31`（2026-12-06 19:28，用户选项确认「提交 git」）**：19 条修复 + `tools/Setup` 版本号 + 发布链实测 + 章节文档；**v1.1.24 审计修复：`60b0bd0`（24 文件，含 6 份文档与 `tools/Setup` 的版本号）→ `441e60d`（回填门禁与发布实测）→ `23ec6f1`（使用说明版本号 + 96/144 截图证据）**；v1.1.17 审计修复：`4b65bc4`(#1) → `563aa98`(#4) → `03a595a`(#6) → `1520f37`(#2/#3) → `5acb16a`(断言+版本) → `3293a46`(文档) → `6f93650`(回填门禁) → `cddfbdf`(AGENTS 同步) → `e37d6c4`(VERIFICATION 第 25 节 + 发布部署记录)**；v1.1.15 功能 + 文档 `57b2ec1`（15 文件 / +627 −60）→ 进度记录 `7f9a829` → 部署记录 `6b0423d` → 交接文件同步（v1.1.15 快照）；v1.1.14 系列 功能 `91d682b`（14 文件 / +142 −34）→ 部署记录 `eb65bec` → 验证收尾 `b9eef8e` → 交接文件更新 `880bd5c` → 清理 GUI 验证 `76b8134`；v1.1.13 基线 `eed5529` |
| 开发/发布 | `D:\Work place\DSH\wallpaper` → `dist\` |
| **安装位** | `D:\WallpaperGuard\app`（用户双击这里的 exe；**当前 v1.1.27.0**，2026-12-07 18:25 部署（用户 m03785「部署 v1.1.27并清理 6 个」授权，脚本 `.test-temp/deploy-v1127.ps1`），重启后 PID 2156；旧版 1.1.25.0 整份备份为 `app.bak-v1125`（7 文件），再前的 1.1.24.0 为 `app.bak-v1124`（7 文件）旧版 1.1.24.0 整份备份为 `app.bak-v1124`（7 文件）、1.1.23.0 为 `app.bak-v1123`（7 文件）、1.1.22.0 为 `app.bak-v1122`，再前的 1.1.21.0 为 `app.bak-v1121`（7 文件）、1.1.19.0 为 `app.bak-v1119`（7 文件）、1.1.18.0 为 `app.bak-v1118`、1.1.17.0 为 `app.bak-v1117`；PID 每次重启都变，以 `Get-Process WallpaperGuard` 的 `Path` 是否为 `D:\WallpaperGuard\app\*` 为准） |
| **运行时配置** | `%APPDATA%\WallpaperGuard\config.json`（**不是** `D:\WallpaperGuard\config.json`） |
| 影子 | `D:\WallpaperGuard\shadow`（须与工坊内容同卷） |
| 备份 | `D:\steam\steamapps\common\wallpaper_engine\projects\myprojects` |
| 日志 | `%APPDATA%\WallpaperGuard\logs\guard-yyyyMMdd.log` |

## 3. 门禁现状（最近一次实测，2026-12-07 v1.1.27）

| 门禁 | 结果 |
|---|---|
| 构建（App + SelfTest + net48 编译检查，v1.1.27 第二轮） | **0 警告 0 错误**（2026-12-06 22:41-22:43）：`dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`、`dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release`、`dotnet build .test-temp/compilecheck/compilecheck.csproj -c Release`（**新增**：net48 + WinExe，用 `<Compile Include>` 链 `tools/Setup/{AssemblyInfo,Installer,InstallerForm,Program}.cs` + 生成的 `version.g.cs`，直接在默认沙箱里编，不需要 PowerShell 提权）三条退出码均 0 |
| 自检 `--phase all`（v1.1.27 + ⑨） | **725 项 / 失败 0 / 退出码 0**（2026-12-07 18:03 实测，用户 m03545「允许提权跑 dotnet build」授权；700 + ⑨ 新增 25 = `RunP18` 事故防护 19 + `RunP14` 的 `--install-dir` 6）。P18 的 20 条全绿：归属判据 4（含新增的「只有数字命名子文件夹的用户目录不认领」回归）、影子/配置删除与备份零改动 4、陌生目录 3、缺配置 2、`--keep-data` 2、坏配置 2、报告文案 3。注意用 `dotnet exec <绝对 dll 路径> --phase all` 而不是 `dotnet <dll>`——工作目录为 `C:\Windows\Temp` 时 dotnet 会把它当项目目录去枚举，报 `UnauthorizedAccessException: C:\Windows\Temp` |
| 安装器逻辑测试 `.test-temp/setuptest.ps1`（v1.1.27） | **37 项 / 失败 0 / 退出码 0**（2026-12-06 22:53，用户 m01687「允许提权跑 setuptest.ps1」授权，**本轮新代码实测**）：A 6 / B 6 / C 6 / D 5 / E 5 / F 2 / G 7；sandbox `.test-temp/setuplogic/sandbox-225357`。关键行：D 用例打印「有 1 个被占用的文件没能登记为「下次重启时替换」（这类登记需要管理员权限），已整批回滚到安装前的状态。」且 `D exe rolled back` / `D core still old` / `D no pending` 全 PASS —— 就是本版要修的那条。脚本已改成每次用 `sandbox-HHmmss` 新目录，避免旧残留影响计数断言；脚本内注释也改成纯 ASCII（PowerShell 按 GBK 读带 BOM 之外的编码时，中文注释会把后一行语句吞掉，曾导致 `New-Item -Path $sbx` 参数变空的假失败） |
| 发布（v1.1.27 + ⑨） | **已 publish（2026-12-07 18:0x，build-installer.ps1 自己 publish）**：`dist\WallpaperGuard.exe` = **1.1.27.0**、533,504 B；dll `68DF79641793BB6C` / Core `DBB959E8EAE87146` / exe `511BE86D73AD4E1A` |
| 安装包（v1.1.27 + ⑨） | **两种都已用 ⑨ 的代码重出**：框架依赖 `installer\WallpaperGuard-Setup-1.1.27.exe` **4,298,752 B**、自包含 `-selfcontained.exe` **72,367,616 B**；FileVersion 均 **1.1.27.0**、`ExtractAssociatedIcon` 均 32x32（`.test-temp/verify-pkgs.ps1` 实测）。二进制里按 UTF-16LE 搜到 `--from-temp` / `--uninstall-cleanup` / `--confirmed` / `卸载完成。`，说明新命令行开关确实进了包 |
| **端到端卸载演练 `.test-temp/e2e-uninstall.ps1`（v1.1.27 + ⑨）** | **16 项 / 失败 0 / 退出码 0**（2026-12-07 18:22，用户本轮「重跑端到端 12 项（含 -WithSharedRoundC）」授权，**最终安装包实测**，演练根 `D:\WallpaperGuard\e2e-182211`）。**Round C 已跑并证明防护生效**：装到没有 `data` 子目录的目录 → 卸载 → 真实 `D:\WallpaperGuard\shadow` **before=1090 / after=1090**（`C shared shadow root untouched` PASS），另外两条 `C install dir removed` / `C registry entry removed` 也 PASS。Round A 7 条、Round B 5 条复跑全 PASS，与上一轮一致。<br>**这是 ①–⑧ 那轮的续跑**：两轮完整「静默安装 → 静默卸载」，演练根 `D:\WallpaperGuard\e2e-122539`：<br>A 段（影子根带归属标记）7 条全 PASS：`A setup exit 0` / `A installed exe` / `A registry entry written` / `A install dir removed` / `A shadow root removed` / `A backup intact` / `A registry entry removed`。<br>B 段（ShadowRoot 指向陌生目录）5 条全 PASS：`B setup exit 0` / `B install dir removed` / `B foreign dir survived`（`user-notes.txt` 与 `999999\scene.pkg` 都还在）/ `B backup intact` / `B registry entry removed`。<br>**第一轮跑出两条真 bug**（静默卸载不搬家 → 目录留着；`IsOwnShadowRoot` 太宽 → 陌生目录被删），修完重出安装包再跑才 12/12。演练只碰 `D:\WallpaperGuard\e2e-<时间戳>\**` 与会前不存在的 `HKCU\...\Uninstall\WallpaperGuard`；`%APPDATA%\WallpaperGuard`、`D:\WallpaperGuard\app` 与 PID 45328 全程未动。<br>**但这次演练并不是完全无害**：其中一轮装到没有 `data` 子目录的目录，卸载时的 `RunCleanupViaApp` 落到 `%APPDATA%` 的真实配置上，把**真实**影子根 `D:\WallpaperGuard\shadow`（1090 张）整根删了（12:25:02 自动对账发现、12:25:30 补建 1090 张 0 失败，数据没丢）——这就是 ⑨ 事故防护的由来，见 0.1。⑨ 之后 e2e 未重跑 |
| 部署（v1.1.27） | **已部署（2026-12-07 18:25，用户 m03785 授权，脚本 `.test-temp/deploy-v1127.ps1`）**：停旧实例 PID 21256 → 整份备份为 `app.bak-v1125`（7 文件，1.1.25.0）→ copy dist → 校验 `1.1.27.0` / 533,504 B / 图标 32x32 / 三个哈希与 dist 逐位相同 → `--minimized` 重启（PID 2156，`RUN_VERSION=1.1.27.0`）。配置哈希前后一致，影子 1090 前后一致，日志尾只有长期存在的 `E:\SteamLibrary` 扫描不完整 WARN |
| 构建（Core + App + SelfTest，v1.1.25） | **0 警告 0 错误**（2026-12-06 19:00：`dotnet build` App 与 SelfTest 两个 csproj，输出 `.test-temp/build-app-v1125f.out` / `build-test-v1125g.out`，退出码均 0） |
| 自检 `--phase all`（v1.1.25） | **673 项 / 失败 0 / 退出码 0**（2026-12-06 19:00；v1.1.24 基线 642 + 31 项：命令行 7、日志行偏移 4、`RunP17` 引擎侧 9、扫描完整性 / ACF 合并 / 运行参数钳位 / 目录重合等 11）；输出 `.test-temp/all-v1125g.out` |
| 发布（v1.1.25） | **已 publish（2026-12-06 19:21）**：`dist\WallpaperGuard.exe` = **1.1.25.0**、533,504 B、图标 32x32；dll `04666C2A27E53AFC` / Core `6F805104AB384A34` / exe `665DCF82AE003611`；dll 内嵌说明已确认 `适用版本：v1.1.25` |
| 安装包（v1.1.25） | **已出两种（2026-12-06 19:22）**：`installer\WallpaperGuard-Setup-1.1.25.exe` **4,274,688 B**、`-selfcontained.exe` **72,349,184 B**（68.99 MB），FileVersion 均 1.1.25.0、图标 32x32。自包含包静默解到 `.test-temp\sc1125\app` = **245 文件 / 217.2 MB**，安装退出码 0、冒烟退出码 0，`COREHOST_TRACE` = `Executing as a self-contained app` ×1 / framework-dependent **0** / `dotnet\shared` **0**；框架依赖包解到 `.test-temp\fd1125\app` = 7 文件，dll/core/exe 与 dist 逐位相同，含 `WallpaperGuard-Uninstall.exe`（与框架包哈希相同）与 `使用说明.md` 7879 B |
| 部署（v1.1.25） | **已部署（2026-12-06 19:32，用户 m01676「部署」授权，脚本 `.test-temp/deploy-v1125.ps1` → `.test-temp/deploy-v1125.log`，退出码 0）**：`DIST_VERSION=1.1.25.0` / `APP_VERSION_BEFORE=1.1.24.0` → 停 **PID 45004** → 旧版整份备份 `D:\WallpaperGuard\app.bak-v1124`（`BACKUP_OK 7 files` / `BAK_VERSION=1.1.24.0`）→ 覆盖 7 文件 → `NEW_VERSION=1.1.25.0`、533,504 B、图标 32x32、dll `04666C2A27E53AFC` 与 Core `6F805104AB384A34` 与 dist 逐位相同 → `--minimized` 重启 **PID 45328**（`RUN_VERSION=1.1.25.0`）；配置文件哈希前后同为 `22B4BDD7D5E0996B`（未被改）；启动日志当日 114 行 / **ERROR 0** / WARN 49（45 条「工坊扫描不完整：E:\SteamLibrary 目录不存在或不可访问」+ 4 条「跳过孤儿影子回收」，均为 v1.1.25 预期保护告警），链条走完「DPI 120 系数 1.25 客户区 1125x850 → 对账中 黑色 → 监控中 绿色（运行中）」 |
| UI 截图（v1.1.25） | **已跑 96 / 144（2026-12-06 19:20，用户 m01467「停实例截屏」授权）**：停真实实例（PID 44720）→ `.test-temp/v1125-run-shots.ps1` 用 `bin/Release` 产物（`.test-temp/app1125/`）以 `--dpi-override 96|144` 起隔离实例 → 截完 `--minimized` 拉起（PID 45004）。主界面 **918x727 / 1277x998**、说明窗口 **898x667 / 1249x914**，与 v1.1.24 基线逐项一致。证据 `VERIFICATION.md` 第 29.6 节 |
| 构建（Core + App + SelfTest，v1.1.24） | **0 警告 0 错误**（2026-12-06 17:53 复跑，收尾改动之后：`dotnet build` App 与 SelfTest 两个 csproj，输出 `.test-temp/build-app-v1124b.out` / `build-test-v1124b.out`，退出码均 0） |
| 自检 `--phase all`（v1.1.24） | **642 项 / 失败 0 / 退出码 0**（2026-12-06 17:53；v1.1.23 基线 588 + `RunP17` 49 + `RunP14` 盘符根 2 + 收尾新增 3 条老影子根向导断言）；输出 `.test-temp/all6.out` |
| 发布（v1.1.24） | **已 publish**（2026-12-06 18:05 最终版，用户 m00211 授权、m00401 二次确认后重出）：`dist\WallpaperGuard.exe` = **1.1.24.0**、533,504 B、图标 32x32；dll **`D5C6A7F26330F31A`** / Core **`5BA700D80ACC327A`**（改 `使用说明.md` 的「适用版本」后重新 publish 的最终产物） |
| 安装包（v1.1.24） | **两种都已重出**（2026-12-06 17:56）：`installer\WallpaperGuard-Setup-1.1.24.exe` **4,265,984 B**、`-selfcontained.exe` **72,345,088 B**（68.99 MB），FileVersion 均 1.1.24.0、图标 32x32。**实证**：自包含包静默解到 `.test-temp\sc1124\app`（245 文件 / 217.2 MB）→ 冒烟退出码 0，`COREHOST_TRACE` = `Executing as a self-contained app` ×1、framework-dependent 0、`dotnet\shared` 0；框架依赖包解出 7 文件，dll/Core/exe 哈希与 dist 逐位相同 |
| 部署（v1.1.24） | **已部署 2026-12-06 18:14**（用户 m00484「部署」授权，脚本 `.test-temp/deploy-v1124.ps1` → `.test-temp/deploy-v1124.log`）：停 PID 39756 → 旧版 1.1.23.0 整份备份为 `app.bak-v1123`（7 文件）→ 覆盖 7 文件 → `NEW_VERSION=1.1.24.0`、533,504 B、图标 32x32、dll `D5C6A7F26330F31A` / Core `5BA700D80ACC327A` 与 dist **逐位相同** → `--minimized` 重启 **PID 37972**；启动日志 18:14:31 走完「DPI 120 系数 1.25 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，**ERROR 0**；3 条 WARN 都是 v1.1.24 新增的预期告警（`E:\SteamLibrary` 在 libraryfolders.vdf 里声明但目录不存在 → 本轮只补建、不回收孤儿）；真实配置哈希前后同为 `22B4BDD7D5E0996B` |
| UI 截图（v1.1.24） | **已跑 96 / 144（2026-12-06 18:09，用户 m00335「停实例截屏」授权）**：先停真实实例（PID 34356）→ `.test-temp/v1124-run-shots.ps1` / `v1124-shot.ps1` → 截完 `--minimized` 拉起（PID 39756）。主界面 **918x727 / 1277x998**、说明窗口 **898x667 / 1249x914**，与 v1.1.23 基准一致；说明窗口引言显示 `适用版本：v1.1.24（2026-12-06）`。证据见 `VERIFICATION.md` 第 28.7 节 |
| 构建（Core + App + SelfTest，v1.1.23） | **0 警告 0 错误**（2026-12-06 11:55，三个 csproj 逐个 build） |
| 自检 `--phase all`（v1.1.23） | **588 项 / 失败 0 / 退出码 0**（v1.1.22 基线 578 + 新增 10：向导说明指向「使用说明」1 + 向导底部提示不重复 1 + 多库误备份回归 8）；日志 `.test-temp/gate-1123.log` |
| 发布（v1.1.23） | **已 publish**（2026-12-06 11:55）：`dist\WallpaperGuard.exe` = **1.1.23.0**（533,504 B） |
| 安装包（v1.1.23，分发用） | **两种都已重出**（2026-12-06 11:55）：`installer\WallpaperGuard-Setup-1.1.23.exe` **4,254,208 B**、`installer\WallpaperGuard-Setup-1.1.23-selfcontained.exe` **72,339,968 B**（68.99 MB，自带 .NET 8.0.23 运行时），FileVersion 均 1.1.23.0（脚本编译后校验） |
| 部署（v1.1.23） | **已部署 2026-12-06 11:59**（用户 m01713「部署」授权）：旧版 1.1.22.0 整份备份为 `app.bak-v1122`（7 文件）、覆盖 7 文件、`--minimized` 重启 PID 26140、启动日志 WARN/ERROR 0 |
| UI 截图（v1.1.23） | **已跑 96 / 144（2026-12-06 12:11）**：先停真实实例再按 `--dpi-override 96|144` 起隔离实例截图（`.test-temp/v1123-run-shots.ps1` / `v1123-shot.ps1`，截完 `--minimized` 拉起真实实例，新 PID 17532）。主界面 **918x727 / 1277x998**（与既有基准一致）；「使用说明」按钮与状态胶囊 96 档间距 12 px、144 档 17 px，**不重叠**；说明窗口 **898x667 / 1249x914**，章节 9 项 + 正文 + 页脚三件，无裁剪、无横向滚动；操作栏 7 按钮仍单行、页脚对齐。截图 `.test-temp/shot-v1123-main-96.png` / `-144.png` / `shot-v1123-help-96.png` / `-144.png`，证据见 `VERIFICATION.md` 第 27.7 节 |
| 构建（Core + App + SelfTest，v1.1.22） | **0 警告 0 错误** |
| 自检 `--phase all`（v1.1.22） | **578 项 / 失败 0 / 退出码 0**（v1.1.21 基线 520 + `RunP16` 58 项：`Clamp` 7 + `IsDue` 6 + `MissingShadows` 6 + 配置默认值与旧配置兼容 3 + 说明解析 20 + 文案 6 + 内嵌资源 4 + 端到端自动接管 7） |
| 发布（v1.1.22） | **已 publish**（2026-12-05 22:45）：`dist\WallpaperGuard.exe` = **1.1.22.0**（533,504 B、图标 32x32、dll `4C9A6AE1CEBFCD65` / Core `117396FC13ECAC61`） |
| 安装包（v1.1.22，分发用） | **两种都已重出**：`installer\WallpaperGuard-Setup-1.1.22.exe` **4,252,672 B**、`installer\WallpaperGuard-Setup-1.1.22-selfcontained.exe` **72,338,944 B**，FileVersion 均 **1.1.22.0**（字节扫描确认无 1.1.21.0 残余）。脚本 `tools/Setup/build-installer.ps1` 已改为按 `-Version` 生成 `version.g.cs` 并在编译后校验元数据 |
| 部署（v1.1.22） | **已部署**（2026-12-05 23:20）：`D:\WallpaperGuard\app` 覆盖为 1.1.22.0，旧版整份备份 `app.bak-v1121`（7 文件，1.1.21.0）；重启 **PID 46960**，启动日志走完「未启动 → 启动对账 → 对账中 → 监控中」，WARN/ERROR **0**；记录 `.test-temp/deploy-v1122.log` |
| UI 截图（v1.1.22） | **已确认（用户 125% 真实截图，2026-12-06）**：96/144 两档脚本截图未跑（真实实例持有 `Global\WallpaperGuard.SingleInstance`，测试实例只唤醒旧窗口就退出，停实例截图被 auto-mode 拒），改用用户在已部署 1.1.22 实例上截的两张图做像素级复核。主界面 **1148x902**（DPI 120 / 系数 1.25）：页头「使用说明」按钮竖边框列 838/839、944、960-962，状态胶囊填充 bbox x 961–1070 / y 112–153，**按钮右边界 960 与胶囊左缘 961 相邻但不重叠**，两者圆角完整、无越界无黑角；操作栏 7 按钮同行、「清理」仍在备份目录行、页脚对齐（零回归）。说明窗口 **1128x858**：左章节 9 项、正文白底右界 x=1086、滚动条列 1065–1085，**正文无裁剪、无横向滚动**，页脚三件同行不重叠。放大裁剪 `.test-temp/v1122-main-header.png` / `-help-footer.png` / `-help-body.png` 目视复核通过；证据见 `VERIFICATION.md` 第 26.6 节 |
| 构建（Core + App + SelfTest，v1.1.20） | **0 警告 0 错误**（2026-12-05 19:15 实测，三个 csproj 逐个 build） |
| 自检 `--phase all`（v1.1.20） | **502 项 / 失败 0 / 退出码 0**（v1.1.19 基线 483 + 新增 19：`RunP2` 的 `HasAnyFile` 4 项、`RunP4` 的 `BackupInventory.AddItem` 纯函数 10 项、`RunP4Events` 的引擎端到端增量累加 5 项；日志 `.test-temp/selftest-1120.log`） |
| 发布（v1.1.20） | **已完成**（2026-12-05 19:20）：`dist\WallpaperGuard.exe` FileVersion **1.1.20.0**、533,504 B、图标 32x32；dll `02AD3C25879241A5` / Core `4B3F222A2BF95191`；校验脚本 `.test-temp/verify-1120.ps1` |
| 部署（v1.1.20） | **未部署**：覆盖 `D:\WallpaperGuard\app` 需要用户在聊天里说「部署」；安装位仍是 1.1.19.0 |
| 安装包（分发用，2026-12-05 20:22） | **已生成** `installer\WallpaperGuard-Setup-1.1.21.exe`（4,238,336 B / 4.04 MB，FileVersion 1.1.21.0，图标 32x32；`powershell -File tools/Setup/build-installer.ps1` 可复现）。net48 WinForms 安装器 + Roslyn 直编（离线环境零 NuGet）；内嵌 dist 5 个文件 + `使用说明.md`（16,362 B，含安装包章节）。纯解压自测通过（`--silent --no-register --no-desktop --no-startmenu --no-launch` → 7 个文件，字节数与 dist 一致）；**运行时检测已改以磁盘 sharedfx 目录为准**（初版读注册表，用户截图实测误报「未检测到 .NET 8 桌面运行时」；现扫 `%ProgramFiles%\dotnet\shared\Microsoft.WindowsDesktop.App\8.*` 且要求有 `System.Windows.Forms.dll`，只认 x64，兜底 `dotnet --list-runtimes`）；**写入注册表/快捷方式/真实安装位的安装与卸载未在本机实测**（auto-mode 审核要求用户本人确认后才允许装到系统） |
| 自包含安装包（分发用，2026-12-05 21:35） | **已生成** `installer\WallpaperGuard-Setup-1.1.21-selfcontained.exe`（**72,338,432 B / 68.99 MB**，FileVersion 1.1.21.0，图标 32x32；`powershell -File tools/Setup/build-installer.ps1 -SelfContained` 可复现）。负载 **464 个文件**（dist 5 + NETCore 181 + WDE 279 + hostfxr 1 − 重叠 3 + 生成的 deps/runtimeconfig 2），zip 68.58 MB 内嵌为单资源 `payload.bundle`。**离线拼装**：本机无 `Microsoft.NETCore.App.Runtime.win-x64` / `WindowsDesktop.App.Runtime.win-x64` 包、无 NuGet 缓存、nuget.org 被拦（NU1301），故直接用 `C:\Program Files\dotnet\shared\…\8.0.23` 两个目录平铺，deps.json 由两份 sharedfx deps 合并生成，runtimeconfig 用 `includedFrameworks` 且不带 `framework(s)`。**实证**：静默安装 `--silent --no-register --no-desktop --no-startmenu --no-launch --dir .test-temp\scfinal\app` → `已写入 465 个文件，共 163.8 MB`；`COREHOST_TRACE` 显示 `Executing as a self-contained app` ×1、`as framework dependent=0`、`Checking if CoreCLR path exists=[…\.test-temp\scfinal\app\coreclr.dll]`、**`dotnet..shared` 引用 0 次**、退出码 0；自包含版静默卸载删净全部文件与 13 个语言子目录、退出码 0；**用装出来的负载跑完整自检：520 项 / 0 失败 / 退出码 0**。未做：真机无 .NET 环境的净机安装（本机只有一台且已装运行时） |
| 构建（Core + App + SelfTest，v1.1.21） | **0 警告 0 错误**（2026-12-05 19:25 实测） |
| 自检 `--phase all`（v1.1.21） | **520 项 / 失败 0 / 退出码 0**（v1.1.20 基线 502 + 新增 `RunP15` 18 项；2026-12-05 21:33 复跑仍 520/0，日志 `.test-temp/p15-all.log`）。同日把 `Program.cs:291-294` / `:304-306` 的真实库条数断言由写死 `Equal(1085, …)` 改为 `Check(… >= 1000, …)`——真实 Steam 库已从 1085 涨到 **1090**，原断言必然失败且与代码无关；下限断言仍能抓住「解析成片失败」 |
| 单实例冒烟（v1.1.21） | **通过**：同一份新构建连起两次，第一个实例走完「启动 → 对账中 → 监控中 → 退出」（19:26:44.651 → 19:26:53.801），第二个实例**退出码 0 且 `logsB` 目录为空**（被 `Global\` 互斥量挡下，只做了一次 `RequestShow`）。路径 `.test-temp/p15smoke` |
| 发布（v1.1.21） | **已 publish**（2026-12-05 19:29）：`dist\WallpaperGuard.exe` = **1.1.21.0**（533,504 B、图标 32x32、dll `46A10EEF88CFA32E` / Core `05D6B9CE6C4C90A6`） |
| 部署（v1.1.21） | **已部署**（2026-12-05 19:31，用户 m00961 授权）：旧实例 PID 11836 停止 → `app` 整份备份为 `app.bak-v1119`（7 文件，FileVersion 1.1.19.0）→ dist 拷入 7 文件 → 新实例 PID 14728（`--minimized`），安装位 FileVersion **1.1.21.0**、533,504 B、图标 32x32、dll/Core 哈希与 dist 一致；启动日志 19:32:08.717 → 19:32:09.012 走完「启动 → 对账中 → 监控中」，**无单实例回退 WARN**（即 `Global\` 锁拿到了）；再起第二个实例 `SECOND_EXIT=0`、进程数仍 1 → 单实例锁在真实安装位生效 |
| UI 截图（v1.1.20） | **已跑 96 / 144**：主界面 918x727 / 1277x998（与既有基准一致）；清理窗口 778x587 / 1081x802，列表 41 张 · 3.31 GB，列头与页脚按钮完整、无裁剪、无蓝线。脚本 `.test-temp/shot-v1120.ps1` / `shot-cleanup2.ps1` / `shot-cleanup144.ps1` |
| 构建（Core + App + SelfTest，v1.1.17） | **0 警告 0 错误**（2026-12-05 实测，三个 csproj 逐个 build） |
| 自检 `--phase all`（v1.1.17） | **468 项 / 失败 0 / 退出码 0**（v1.1.16 为 421 项：`RunP14` 29 项 #2/#3/#6、`RunP0` 8 项 #1、`RunP3` 9 项 #4、`RunP1` 1 项；日志 `.test-temp/selftest-468.log`） |
| 构建（Core + App + SelfTest，v1.1.18） | **0 警告 0 错误**（2026-12-05 18:12 实测；只改了 Core 三个文件与版本号，接口零变化） |
| 自检 `--phase all`（v1.1.18） | **468 项 / 失败 0 / 退出码 0**（与 v1.1.17 同基线，本版未新增断言——4 条高危都是等价改造，行为契约不变） |
| 构建 + 自检（PERF 第三轮，2026-12-05 19:0x） | App + SelfTest **0 警告 0 错误**；`--phase all` **483 项 / 失败 0 / 退出码 0**（v1.1.18 基线 468 + 新增 15：`.bak` 回退 4 + `RunP4IndexBatch` 11） |
| 发布 / 部署（PERF 第三轮） | **已完成**（2026-12-05 18:27 publish + 部署）：`dist\WallpaperGuard.exe` FileVersion **1.1.19.0**、533,504 B、ProductVersion `1.1.19+c5f49b09f4b8da84…`、图标 32x32；dll `421D106C2C162261` / Core `4D0D7B7B1A0A5226`（dist 与安装位逐位相同）；停 PID 35076 → 1.1.18.0 备份 `app.bak-v1118`（7 文件）→ 覆盖 7 文件 → 重启 PID **36248**，日志 WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B`；脚本 `.test-temp/deploy-v1119.ps1` → `.test-temp/deploy-v1119.log` |
| 部署后实测 v1.1.19（空转 60 秒） | CPU 增量 **0 秒 / 0.000 %**；`state.json` mtime **未变化**；句柄 325→**323**、工作集 **86.4 MB**、私有 **42.3 MB**（内联只读采样，未落脚本） |
| 发布 / 部署（v1.1.18） | **已完成**（2026-12-05 18:13 publish + 部署）：`dist\WallpaperGuard.exe` FileVersion **1.1.18.0**、533,504 B、图标 32x32；dll `A9E5494D3037C32B` / Core `04FCEDF86DD3C48D`（dist 与安装位逐位相同）；停 PID 12624 → 1.1.17.0 备份 `app.bak-v1117`（7 文件）→ 覆盖 7 文件 → 重启 PID **35076**，日志 WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B`；脚本 `.test-temp/deploy-v1118.ps1` → `.test-temp/deploy-v1118.log` |
| 部署后实测（空转 60 秒） | CPU 增量 **0 秒 / 0.000 %**（优化前 0.0469 秒 / 60 秒 ≈ 0.078 %）；`state.json` mtime **未变化**（优化前每 ~2.0 秒重写一次）；句柄 327→**320**、工作集 **87.2 MB**、私有 **43 MB**。脚本 `.test-temp/probe-v1118.ps1` |
| 发布 / 部署（v1.1.17） | **已完成**（2026-12-05 12:19 publish / 12:20 部署）：`dist\WallpaperGuard.exe` FileVersion **1.1.17.0**、533,504 B、图标 32x32；dll `83DFDD426DDE8C3A` / Core `58829663F26BF736`；停 PID 20524 → 1.1.16.0 备份 `app.bak-v1116` → 覆盖 7 文件 → 重启 PID **12624**，日志 14 行、WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B`；脚本 `.test-temp/publish-v1117.ps1` + `deploy-v1117.ps1`，记录同名 `.log` |
| 构建（Core + App + SelfTest，v1.1.16） | 0 警告 0 错误（2026-12-04 21:14 实测，App 与 SelfTest 两个 csproj 各一行「0 个警告 / 0 个错误」，日志 `.test-temp/build-116-app.log` / `.test-temp/build-116-test.log`） |
| 自检 `--phase all`（v1.1.16） | **421 项 / 失败 0 / 退出码 0**（v1.1.15 为 415 项：`RunP4` 尾部 +6 项「影子缺失（TOCTOU 兜底）」子场景——`Failed == 1`、`Backups == 0`、备份目录不出现 999、通知以 `Warning: 影子缺失，无法备份` 开头且含 999、`LastBackupDetail` 是 999 的失败详情、`LastError` 含「影子缺失：999」；日志 `.test-temp/selftest-116.log`，grep '  OK' 计数 421） |
| 发布（v1.1.16） | **已完成**（2026-12-04 21:15）：`dist\WallpaperGuard.exe` FileVersion **1.1.16.0**、533,504 B、`ExtractAssociatedIcon` 32x32；dll `EBFAFE337EC7A92C` / Core `5AD509415220924E`（校验脚本 `.test-temp/verify-116.ps1` → `.test-temp/verify-116.log`） |
| 部署（v1.1.16） | **已完成**（2026-12-04 21:22，用户 m00359「部署」授权，脚本 `.test-temp/deploy-v1116.ps1`）：停 PID 33356 → 1.1.15.0 备份为 `app.bak-v1115`（7 文件）→ 覆盖 7 文件 → `FileVersion=1.1.16.0`、dll `EBFAFE337EC7A92C` / Core `5AD509415220924E`（与 dist 相同）、图标 32x32 → 重启 PID **38288**；日志 WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B`；记录 `.test-temp/deploy-v1116.log` |
| UI 截图（v1.1.16） | **未跑**：只改了一条 `Notify` 调用与自检断言，没动任何布局/文案函数，96/144 两档不需要重截 |
| 构建（Core + App + SelfTest，v1.1.15） | 0 警告 0 错误（2026-12-04 20:26 实测，App 1.02s / SelfTest 0.76s） |
| 自检 `--phase all`（v1.1.15） | **415 项 / 失败 0 / 退出码 0**（v1.1.14 为 386 项：`RunP0` +5 项数据目录切换/复位、`RunP11` +24 项 `NeedsRepair` 与 `RepairReason` 文案、三种窗口标题与按钮互不相同、`ListLibraries` 双库与 `CanHostShadow`、`LibrarySummary` 三种说法、`DataDirSummary`） |
| 自愈向导 96/144 DPI（v1.1.15） | 外框 **798x627** / **1109x858**；标题「WallpaperGuard 路径修复」、页头「路径需要重新确认 / 换机器 · 换盘符 · 目录被移动」、说明**两行完整无裁剪**（行高改 `AutoSize` 后修复，见 CHANGELOG）、多库行「检测到的 Steam 库：d:\steam（1085 张壁纸 · 可建影子）」、状态行「已检测到工坊内容 1085 个作品」、按钮「重新检测 / 先不修 / 保存并继续」（`.test-temp/cleanup-gui/wiz-repair-96.png` / `-144.png`） |
| 首次运行向导 96/144 DPI（v1.1.15） | 外框 798x627 / 1109x858；页头「首次运行设置 / 硬链接影子 · 自动备份 · 状态监控」，说明单行，按钮「重新检测 / 稍后再说 / 保存并启动」，与自愈态布局一致无回归（`wiz-firstrun-96.png` / `-144.png`） |
| 便携数据目录冒烟（v1.1.15） | **已跑通**：`WallpaperGuard.exe --data-dir .test-temp/portable-smoke-1796386710032 --smoke-ms 4000 --skip-startup --minimized` → 退出码 0，该目录同时出现 `config.json` + `state.json` + `logs/guard-20261204.log`，日志「已创建默认配置 → 启动对账 → 对账中 → 监控中 → 退出」 |
| 换机自愈端到端（v1.1.15） | **已跑通**（脚本 `.test-temp/repair-115.ps1`，隔离配置 `SteamPath=Q:\no-such-steam`）：启动即弹修复窗口 798x627 → 点「保存并继续」→ 配置被写回 `Steam=d:\steam` / `Shadow=d:\WallpaperGuard\shadow` / `Backup=d:\steam\…\myprojects`；日志记「配置路径不可用：…」→「路径已修复：…」→「路径修复结果：…工坊内 1085 个作品，清单 有」→ 进入「监控中」 |
| 发布（v1.1.15） | **已完成**（2026-12-04 20:27）：`dist\WallpaperGuard.exe` FileVersion **1.1.15.0**、533,504 B、`ExtractAssociatedIcon` 32x32；dll `B512C0C66D123052` / Core `4A3DDA769E83E92C` |
| 部署（v1.1.15） | **已完成**（2026-12-04 20:36，用户 m01920「部署」授权，脚本 `.test-temp/deploy-v1115.ps1`）：停 PID 22568 → 1.1.14.0 备份为 `app.bak-v1114`（7 文件）→ 覆盖 7 文件 → `FileVersion=1.1.15.0`、dll `B512C0C66D123052` / Core `4A3DDA769E83E92C`（与 dist 相同）、图标 32x32 → 重启 PID **33356**；日志 WARN/ERROR **0**，配置哈希前后同为 `22B4BDD7D5E0996B` |
| 部署后界面复核（v1.1.15） | **已通过**（2026-12-04 20:39，脚本 `.test-temp/verify-115-post2.ps1`）：安装位 PID 33356 `PrintWindow` **1143x897**（125%），四角干净、7 按钮同行、「清理」仍在备份目录行（`备份目录 · 备份 41 张 · 3.31 GB`）、页脚「☑ 开机自启动 · 就绪 · 退出程序」对齐，无裁剪（`.test-temp/v115-main-print.png`） |
| 构建（Core + App + SelfTest，v1.1.14） | 0 警告 0 错误（2026-12-04 18:10 实测） |
| 自检 `--phase all`（v1.1.14） | **386 项 / 失败 0 / 退出码 0**（本次只改外观与图标，未动断言） |
| 主界面 96/144 DPI（v1.1.14） | 外框 **918x727** / **1277x998**；目视四角干净、7 按钮同行、「清理」仍在备份目录行、页脚对齐无裁剪（`.test-temp/dpi-96.png` / `.test-temp/dpi-144.png`） |
| 黑底量化验证（v1.1.14） | 用 Node 解码 PNG 逐像素统计：96 档按钮带 x50..870 y292..350 **纯黑(≤8,8,8) 0 个**；144 档 x70..1210 y400..470 **0 个**；96 档整个客户区 x45..875 y45..685 **0 个**；**部署实例**（1143x897，125%）按钮带 y355..405 与整个客户区、页脚带 y815..870 **全 0**（`.test-temp/v114-main.png`） |
| 托盘图标帧（v1.1.14） | 重生成后 `assets/tray-running.ico` 8 帧：16px 12x16 fillH **1.0** meanAlpha **181**（旧 148 / 0.75）、20px 15x20 fillH 1.0 meanAlpha **185**（旧 161）、24px 19x24 198、32px 25x32 199（旧 186） |
| 发布（v1.1.14） | **已完成**（2026-12-04 18:12）：FileVersion **1.1.14.0**、533,504 B、`ExtractAssociatedIcon` 32x32；dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA`；嵌入资源用 Node 直接在 dll 里搜到新 `tray-running.ico`(313,398 B) 等 4 个文件的完整字节 |
| 部署（v1.1.14） | **已完成**（2026-12-04 18:30，用户 m01217「部署」授权）：`app.bak-v1113` 备份 1.1.13.0（7 文件）→ 覆盖为 1.1.14.0 → 以 `--minimized` 重启 **PID 31200**，日志 `18:30:33` 起走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**（脚本 `.test-temp/deploy-v1114.ps1`、记录 `.test-temp/deploy-v1114.log`） |
| 部署后界面复核（v1.1.14） | **已通过**（2026-12-04 18:36）：安装位 PID 31200 主界面 `PrintWindow` **1143x897**（125%），按钮带、客户区、页脚**纯黑像素 0**；7 按钮同行、「清理」仍在备份目录行、页脚对齐无裁剪 |
| 托盘目视（v1.1.14） | **已拿到**（2026-12-04 18:36，用户退出全屏后）：点托盘 `^` 打开 Win11 溢出面板 → 整屏截图 `.test-temp/v114-overflow-full.png`，连通域实测**我方 P 盾 16x20**，邻居 8 个图标 18x20 / 20x20 / 16x20 / 20x20 / 20x20 / 15x20 / 19x20 / 20x20——高度全部 20px（125% 下托盘格子高度），已顶满；绿色像素 120 个，确认用的是 `tray-running.ico` |
| 构建（Core + App + SelfTest，v1.1.13） | 0 警告 0 错误（2026-12-03 22:20 实测） |
| 自检 `--phase all`（v1.1.13） | **386 项 / 失败 0 / 退出码 0**（v1.1.12 为 378 项：`RunP13` 加 7 项——回收站读不到时一张不删且报错含「回收站」，`VolumesWithoutGrowth` 四条纯函数断言（增加→通过 / 只点名没增加的卷 / 变少算失败 / 读不到算失败）；`RunP8` 加 1 项——清理说明含「实测」） |
| 清理窗口 96 DPI（v1.1.13） | 外框 **778x587**；说明行两行完整（x=55 w=710，新增"删除前后都会实测回收站"未溢出），按钮 `全选 372 / 刷新列表 466 / 取消 567 / 移入回收站 661`，未勾选时「移入回收站」禁用（`.test-temp/v1113-clean-96.png`） |
| 清理窗口 144 DPI（v1.1.13） | 外框 **1081x802**（系数 1.399）；说明行两行（x=66 w=992），按钮 `525 / 656 / 790 / 921`，同步放大无裁剪（`.test-temp/v1113-clean-144.png`） |
| 清理窗口**成功路径** GUI（2026-12-04 补验） | **已跑通两轮**（`.test-temp/cb4-temp.ps1` 在 `%TEMP%\wg-gui115`、`.test-temp/cb13-dprobe-gui.ps1` 在 `D:\WallpaperGuard\probe`，后者与真实备份同卷）：点「清理」→ 968x722、ROWS=3 → 「全选」后状态行「共 3 张 · 1.51 KB｜已选 3 张 · 1.51 KB」→ 确认框 568x222（文案与 `DashboardText.CleanupConfirm` 逐字一致、默认「否」）→ 点「是」→ **回收站 15 → 18 条、备份目录清空、结果行「已把 3 张备份（1.51 KB）移入回收站。」**（`.test-temp/cleanup-gui/C1..C4`、`DC1..DC4`） |
| 回收站还原（2026-12-04 补验） | 两轮均成功：`Shell.Application` `NameSpace(10)` 找同名项 + `Verbs()` 含「还原」的 `DoIt()`（`InvokeVerb` 不生效）→ 三个目录回到原位，文件/字节与删除前逐项相同（3/75 B、2/503 B、2/968 B），回收站 53 → 50、残留 0（`.test-temp/cb7-restore2.ps1` / `cb14-restore3.ps1`） |
| 清理窗口读真实库（2026-12-04，只读） | 安装位实例点「清理」→ **968x722、ROWS=41、状态行「共 41 张 · 3.31 GB｜未选择任何备份」**，点「取消」正常关闭（`DLG_CLOSED=True`）；只打开不勾选（`.test-temp/cb9-real-open2.ps1`、`C5-real-main.png` 1143x897、`C6-real-dialog.png`） |
| 真实备份库未被动过（2026-12-04 补验） | 本轮首尾实测一致：**42 目录 / 359 文件 / 3,567,262,318 B**，日志 WARN+ERROR 0；与 12-03 基线（42 目录 / 350 文件 / 3,554,770,888 B）差的 9 文件 / 12,491,430 B 是这两天程序按设计新产生的备份 |
| 主界面 96/144 DPI（v1.1.13） | 外框 918x727 / 1277x998；7 按钮同行未变，「清理」仍在备份目录行 x=707（144 档 x=979），布局无回归 |
| 发布（v1.1.13） | **已完成**（2026-12-03 22:20）：`dist\WallpaperGuard.exe` FileVersion **1.1.13.0**、533,504 B、`ExtractAssociatedIcon` 32x32；dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169` |
| 部署（v1.1.13） | **已完成**（2026-12-03 22:28，用户 m01125「部署」授权）：`app.bak-v1112` 备份 1.1.12.0（7 文件）→ 覆盖为 1.1.13.0（533,504 B，dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169`，图标 32x32）→ 以 `--minimized` 重启 **PID 38660**，日志 `22:28:23` 起走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**（脚本 `.test-temp/deploy-v1113.ps1`、记录 `.test-temp/deploy-v1113.log`） |
| 构建（Core + App + SelfTest，v1.1.12） | 0 警告 0 错误（2026-12-03 实测） |
| 自检 `--phase all`（v1.1.12） | **378 项 / 失败 0 / 退出码 0**（v1.1.11 为 333 项：新增 `RunP13` 45 项——清理窗口 9 条文案、`CleanupResultText` 四种结局（成功 / 部分失败 / 取消 / 演练）、`BackupCleaner.List` 只认数字目录并按修改时间倒序、`Recycle` 的 dryRun / Skipped / 回收站失败原样保留、`GuardEngine.ListBackups` 与 `CleanupBackupsAsync` 端到端、清理后 `BackupUsage.Items` 归零） |
| 主界面 96 DPI（v1.1.12） | 外框 **918x727**；操作栏仍是 7 个按钮同一行（x 55…**739**，未加第 8 个）；「备份目录」行新增次级按钮「清理」x=707 w=84，与「打开」x=799 同行不换行，路径文本仍单行省略（`.test-temp/v1112-main-96.png`） |
| 主界面 144 DPI（v1.1.12） | 外框 **1277x998**；7 按钮 x 65…**971**；「清理」x=979 w=117、「打开」x=1107，四行路径 + 页脚对齐无裁剪（`.test-temp/v1112-main-144.png`） |
| 清理窗口 96 DPI（v1.1.12） | 外框 **778x587**（客户区 760x540）；列表两行（701 / 700，各 2 文件 33 B）；底部 `全选 x=462 / 刷新列表 x=556 / 取消 x=657 / 移入回收站 x=751`，未勾选时「移入回收站」为禁用；说明文字两行完整不裁剪（`.test-temp/v1112-clean-96.png`） |
| 清理窗口 144 DPI（v1.1.12） | 外框 **1081x802**（系数 1.399）；按钮 `全选 643 / 刷新列表 774 / 取消 908 / 移入回收站 1039`，同步放大、无裁剪（`.test-temp/v1112-clean-144.png`） |
| 发布（v1.1.12） | **已完成**（2026-12-03 21:38）：`dist\WallpaperGuard.exe` FileVersion **1.1.12.0**、533,504 B、`ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` `7FC9F88FE4E7EDF2`、Core `62CE11C16C9C6A7B`（`.test-temp/v1112-verify-dist.ps1`） |
| 部署（v1.1.12） | **已完成**（2026-12-03 21:48，用户 m00687「部署」授权）：`app.bak-v1111` 备份 1.1.11.0（7 文件）→ 覆盖为 1.1.12.0（533,504 B，dll `7FC9F88FE4E7EDF2` / Core `62CE11C16C9C6A7B`，图标 32x32）→ 以 `--minimized` 重启 PID 36132，日志 `21:48:37` 起走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**（脚本 `.test-temp/deploy-v1112.ps1`，记录 `.test-temp/deploy-v1112.log`） |
| 部署后界面复核（v1.1.14） | **已通过**（2026-12-04 18:36）：安装位实例（PID 31200，125% 缩放）主界面 `PrintWindow` 1143x897，按钮带 y355..405 与整个客户区、页脚带 **纯黑像素 0**；7 按钮同行、「清理」仍在备份目录行、页脚对齐无裁剪（`.test-temp/v114-main.png`） |
| 部署后界面复核（v1.1.12） | **已通过**（2026-12-03 21:50，UIA 只读列按钮，隔离配置）：安装位外框 918x727；`清理` rect=1188,619 84x36 与 `打开` 1280,619 84x36 相差 92（=84+8 间隔），与 96 DPI 设计值吻合；操作栏仍 7 按钮同行；`HAS_CLEAN_BUTTON=True`，日志 WARN/ERROR 0（`.test-temp/v1112-deploy-verify.ps1`、`.test-temp/v1112-deploy-verify.log`） |
| 构建（App + SelfTest，v1.1.11） | 0 警告 0 错误（2026-12-03 实测） |
| 自检 `--phase all`（v1.1.11） | **333 项 / 失败 0 / 退出码 0**（v1.1.10 为 280 项：新增 `RunP12` 53 项——阈值边界、`HasRoom` 四种边界、`Check` 空路径、体检三态、空间不足不写盘不删影子、探测为 null 时降级复制、全部新文案） |
| 主界面 96 DPI（v1.1.11） | 外框 **918x727**；7 按钮仍在同一行（x 55…**739**）；数据位置仍 4 行，备份目录行标题为 `备份目录 · 尚无备份`，第 5 行没有新增（`.test-temp/v1111-main-96.png`） |
| 主界面 144 DPI（v1.1.11） | 外框 **1277x998**；7 按钮 x 65…**971**，四行路径 + 页脚对齐无裁剪（`.test-temp/v1111-main-144.png`） |
| 影子体检异常态（v1.1.11） | 外框 918x727：索引记 2 张、磁盘上 2 张里 1 张少文件 → 「已保护壁纸」卡片第二行红字 **影子 2 张，2 张对不上索引**，说明文字仍在（`.test-temp/v1111-health-96.png`） |
| 发布（v1.1.11） | **已完成**（2026-12-03 20:43）：`dist\WallpaperGuard.exe` FileVersion **1.1.11.0**、533,504 B、`ExtractAssociatedIcon` 32x32、dll `2322003689A076E2` / Core `FE8A1CAE6D553A7E` |
| 部署（v1.1.11） | **已完成**（2026-12-03 20:52，用户 m01947 授权）：`app.bak-v1110` 备份 1.1.10.0（7 文件）→ 覆盖为 1.1.11.0（533,504 B，dll `2322003689A076E2` / Core `FE8A1CAE6D553A7E`，图标 32x32）→ 重启 PID **18012**，日志 `20:51:59` 走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**（`.test-temp/deploy-v1111.log`） |
| 构建（App + SelfTest，v1.1.10） | 0 警告 0 错误（2026-12-03 实测） |
| 自检 `--phase all`（v1.1.10） | **280 项 / 失败 0 / 退出码 0**（v1.1.9 为 264 项：`RunP0` +4 项 `AppConfig.Clone` 深拷贝、`RunP11` +12 项路径设置文案） |
| 主界面 7 按钮 96 DPI | 外框 **918x727**；「立即对账/暂停监控/打开备份目录/打开影子目录/打开日志/打开配置文件/路径设置」同一行不换行、无裁剪（x 55…**739**，右边界 830 < 900），`.test-temp/v1110-main-96.png` |
| 主界面 7 按钮 144 DPI | 外框 **1277x998**；7 按钮 x 65…**971**（w=120，右边界 1091），页脚仍右对齐，`.test-temp/v1110-main-144.png` |
| 路径设置窗体 96 DPI | 外框 **798x587**，标题 `WallpaperGuard 路径设置`，头部「路径设置 / 硬链接影子 · 自动备份 · 状态监控」，底部 `重新检测 / 取消 / 保存`（保存为主色），`.test-temp/v1110-wizard-96.png` |
| 路径设置窗体 144 DPI | 外框 **1109x802**（系数 1.399），三字段与按钮同步放大、右对齐，`.test-temp/v1110-wizard-144.png` |
| 发布（v1.1.10） | **已完成**（2026-12-03 19:57）：`dist\WallpaperGuard.exe` FileVersion **1.1.10.0**、533,504 B、`ExtractAssociatedIcon` 32x32 |
| 真实安装位复核（v1.1.10） | **已完成**（2026-12-03 20:05，PID 20256 实机）：主界面 1143x897、7 按钮同行（含「路径设置」，x=907 中心）；点开「路径设置」→ 窗体 993x722、标题 `WallpaperGuard 路径设置`、三路径按真实 `config.json` 预填（`D:\steam` / `D:\WallpaperGuard\shadow` / `...\myprojects`）、底部提示「已检测到工坊内容 1085 个作品」；点「取消」后日志记 `已取消路径设置，配置未改动。`，`config.json` 修改时间仍为 2026-12-01 21:17:15（未被改写）。截图 `.test-temp/v1110-real-main2.png`、`.test-temp/v1110-real-settings.png` |
| 部署（v1.1.10） | **已完成**（2026-12-03 20:02，用户授权 m01140）：`app.bak-v119` 备份 1.1.9.0（7 文件）→ 覆盖为 1.1.10.0（533,504 B，dll `AA01B3AA0E1F9E01` / Core `D2E5609FF9A5A9F6`，图标 32x32）→ 重启 PID **20256**，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**（`.test-temp/deploy-v1110.log`） |
| 构建（App + SelfTest，v1.1.9） | 0 警告 0 错误（2026-12-03 实测，App 2.89s、SelfTest 1.66s） |
| 自检 `--phase all`（v1.1.9） | **264 项 / 失败 0 / 退出码 0**（v1.1.8 为 229 项；新增 `RunP11` 首次运行引导探测 35 项，覆盖三路径校验码、推荐路径、文案纯函数） |
| 引导向导 96 DPI | 客户区 780x540、外框 798x587；三个字段 + 提示行 + 底部按钮全部在框内、无裁剪（`.test-temp/wizard-96.print.png`） |
| 引导向导 144 DPI | 外框 1109x802（系数 1.399，工作区放不下 1.5 倍）；字号/输入框/按钮同步放大，页脚三按钮右对齐（`.test-temp/wizard-144.print.png`） |
| 发布（v1.1.9） | **已完成**（2026-12-03 19:09）：`dist\WallpaperGuard.exe` FileVersion **1.1.9.0**、533,504 B、`ExtractAssociatedIcon` 32x32 |
| 部署（v1.1.9） | **已完成**（2026-12-03 19:25，用户授权）：`app.bak-v118` 备份 1.1.8.0 → 覆盖为 1.1.9.0（533,504 B，dll `807243C9BC1244D4` / Core `4259E93422E00F8E`，图标 32x32）→ 重启后日志 `19:25:50` 走完「对账中 → 监控中 → 绿色（运行中）」，无 WARN/ERROR |
| 自检 `--phase all`（v1.1.8 基线） | **229 项 / 失败 0 / 退出码 0**（v1.1.7 为 217 项；新增 `RunP4` 备份容量 7 项 + `RunP8` 容量文案 5 项，日志 `.test-temp/selftest-v118.log`） |
| 发布 | **已完成**（用户 m01266「明确授权」）：`dist\WallpaperGuard.exe` FileVersion **1.1.8.0**，`ExtractAssociatedIcon` 32x32，日志 `.test-temp/publish-v118.log` |
| exe 图标 | `ExtractAssociatedIcon` → 32x32 |
| 主界面 96 DPI | 客户区 900x680，外框 918x727，无裁剪（`.test-temp/dual-96.print.png`） |
| 主界面 125% DPI（系统实际） | 日志 `DPI 120（覆盖 无），系数 1.25，客户区 1125x850`；外框 1143x897，无裁剪、无蓝线（`.test-temp/dpi-125.png`） |
| 备份详情卡 | 96 档 `.test-temp/v116demo-96.png`（918x727）、144 档 `.test-temp/v116demo-144.png`（1277x998）：卡片值 `777`，下一行 `备份成功｜触发：下架/未知删除 …`（单行省略），说明文字未被裁 |
| 操作栏新增“暂停监控”（v1.1.7） | 96 档 `.test-temp/dpi-96.png`（918x727）、144 档 `.test-temp/dpi-144.png`（1277x998）：新按钮在“立即对账”右侧，五个按钮同一行不换行、无裁剪，页脚仍对齐 |
| 备份容量行（v1.1.8） | **未截图**：只改了“备份目录”行的标题文案（`备份目录 · 备份 3 张 · 1.5 KB`）与悬停提示，行高与布局未动；captions 单行 `EndEllipsis`，超长自动省略 |
| 暂停态外观 | **未取得截图**：自动点击桌面控件的 harness 提权被 auto-mode 审核拒绝，改由 `RunP10` 断言状态机 + 日志覆盖（`未启动→已暂停→监控中`）；如需看图请用户手动点一次按钮再截图 |
| 主界面 150% DPI | 本机工作区高 1020 放不下 1089，自动收缩到系数 1.399（客户区 1259x951、外框 1277x998），无裁剪（`.test-temp/dual-144.print.png`） |
| 托盘三态 | 绿 `(94,231,137)→(9,194,97)`、灰 `(148,155,165)`、黑 `(0,0,0)`（本轮未改） |
| 部署 | **已覆盖安装位**（用户 m01300「部署」授权，脚本 `.test-temp/deploy-v118.ps1`）：安装位现为 **1.1.8.0**（exe `88EECF8E8EDF74FC` / dll `0AA485C93AAE28D4`），部署时 PID **25208**，启动日志 155 行、WARN/ERROR **0**；旧版备份 `app.bak-v117` |
| 12-03 蓝线排查回滚后复测 | 构建 0 警告 0 错误；`--phase all` **229 项 / 0 失败 / 退出码 0**；`grep -rn "WG_DEBUG" src/` 无命中、`git diff` 为空（记录于 `CHANGELOG.md` 的 `## [未发布] — 2026-12-03`；本轮只做文档同步，未重跑） |
| 安装位进程 | **正在运行 v1.1.16.0**（PID **38288**，2026-12-04 21:22 部署后以 `--minimized` 拉起，托盘常驻；PID 每次重启都会变，以 `Get-Process` 的 `Path` 是否为 `D:\WallpaperGuard\app\*` 为准） |

## 4. 快速定位表（想改 X → 去哪）

> 行号在 v1.1.24（2026-12-06）重新核对过一遍；改动代码后若偏移，以符号名为准，行号只是加速定位。

| 我想… | 改这里 |
|---|---|
| 改 DPI 换算规则（系数/最小缩放/行高） | `src/WallpaperGuard.Core/DpiLayout.cs`（`Plan` 55、`FontPx` 36、`LineBox` 45、`RowHeight` 51） |
| 改界面缩放取数（检测 DPI、覆盖值） | `src/WallpaperGuard.App/UiControls.cs`（`UiScale` 13、`Initialize` 27、`DetectSystemDpi` 37） |
| 改影子建立 / 备份 | `src/WallpaperGuard.Core/ShadowStore.cs`（**v1.1.24 新增**：`ShadowMarkerName` 59、`RootOwned` 87、`ShadowMarkerPath` 93、`LooksLikeLegacyShadowRoot` 137（**静态，向导共用**）、`EnsureOwnership` 108、`LooksLikeShadowRoot` 164、`WriteMarkerFile` 190、`CleanupStaleTemporaries` 279-315；既有：`ShadowIds` 317、`Build` 333（**先改名 `.old-<guid>` 再删**）、`Backup` 480、`IsDestinationComplete` 573（**严格 `==`**）、`InspectHealth` 597、`HasAnyFile` 648（first-file-wins）、`MeasureTree` 663、`EnumerateFilesSafe` 709（**带 `onSkip` 回调，不再静默跳子树**）） |
| 改对账 / 事件处理 | `src/WallpaperGuard.Core/GuardEngine.cs`（`BuildMissingShadowsAsync` 452、`ProcessOrphanShadowLocked` 903（**返回 bool：本张是否按「取消订阅」清理掉**，供 `ReconcileCore` 的 `unsubscribedCleaned` 用）、`BackupShadowLocked` 932、`RefreshIndex` 1147（返回 `WorkshopScan`，含完整性）、`ScheduleHealthScan` 1304、`RefreshEnvironment` 1350（可传 `addedBackupId` 只累加一张）、`UpdateStatus` 1381、`Notify` 1430；**孤儿回收总闸**在 `ReconcileCore` 的 `if (scan.Complete && _shadows.RootOwned)`） |
| 改磁盘余量预警 | `src/WallpaperGuard.Core/DiskSpace.cs`（`DiskSpaceLevel` 6、`record DiskSpace` 13、`LowThresholdBytes` 24 = 10 GB、`CriticalThresholdBytes` 27 = 2 GB、`Level` 29、`HasRoom` 39、`RootOf` 54、`Check` 76）；预检落点 `ShadowStore.Backup` 的复制分支前（`probe` 参数可注入，便于自检）；`BackupOutcome.NotEnoughSpace`；下发 `GuardEngine`（`RefreshEnvironment` 1350、`GuardStatus.Disk` 15）；界面 `DashboardForm.UpdateStatus` 的备份目录行标题 + 琥珀告警条 `ApplyBannerPalette` 732，托盘 `TrayContext.RefreshDiskItem` 147；文案 `DashboardText.DiskSummary/DiskDetail/DiskWarning` 305 起 |
| 改影子健康检查 | `src/WallpaperGuard.Core/ShadowStore.cs` 的 `record ShadowHealth` 31 与 `InspectHealth` 597（先按索引查 missing/mismatched，再按磁盘查 untracked，只读不修）；**PERF 高危 4 之后体检不在对账主路径**——`GuardEngine.RefreshEnvironment` 1350 的三个调用点（407 清理后 / 682 对账尾 / 782 备份成功）全部 `includeHealth: false`，体检由 `ScheduleHealthScan` 1304 在对账切「监控中」后后台跑一次（单飞）；展示在「已保护壁纸」卡片详情行（`DashboardForm` 字段 32-34、写入 629-640）；文案 `DashboardText.ShadowHealthSummary/ShadowHealthDetail` 282 起 |
| 改备份容量统计 | `src/WallpaperGuard.Core/BackupInventory.cs`（`record BackupInventory` 7、`Empty` 14、`AddItem` 23（增量累加一张刚备份成功的目录）、`Scan` 34；只认作品 id 子目录、跳过 `.copying-*`（**v1.1.24 不给备份目录写任何逐目录标记**：容量统计把 id 目录都算进去是保守方向——多算只让数字偏大，不会删任何东西；清理侧另有名字 + 父目录 + 非重解析点三重校验与回收站兜底。备份根级的 `.wallpaperguard-backup` 曾计划过，实现后确认无人写、也无人需要，已整体删除，见第 7 节））；扫描触发点 `GuardEngine.cs`（`_backupUsage` 133、对账尾部整份刷新 `RefreshEnvironment(includeHealth:false)`、备份成功后 `RefreshEnvironment(includeHealth:false, addedBackupId:id)` 走增量、`GuardStatus.BackupUsage` 14 与下发）；目录计量 `ShadowStore.MeasureTree` 663；文案 `DashboardText.BackupUsage` 115 / `BackupUsageDetail` 126 |
| 改清理旧备份（回收站） | `src/WallpaperGuard.Core/BackupCleaner.cs`（`BackupItem` 7、`CleanupResult` 13、`RecycleResult` 31、`IRecycler` 37、`ShellRecycler` 50（`_binProbe` 54、前置校验 67-93、`SHFileOperationW` + `FOF_ALLOWUNDO`、后置实测 132-141、`VolumesWithoutGrowth` 151，绝不永久删）、`NativeMethods.QueryRecycleBinItems` 31、`BackupCleaner.List` 175（只认作品 id 子目录、按修改时间倒序）、`BackupCleaner.Recycle` 229（三重路径校验 + dryRun + 回收站后逐目录实测））；壳层 `GuardEngine.ListBackups` 381 / `CleanupBackupsAsync` 388（抢 `_reconcileGate`，未完不删）；`NativeMethods.SHFileOperation`；窗口 `src/WallpaperGuard.App/CleanupForm.cs`（`BuildLayout` 48、`LoadItemsAsync` 236（`await Task.Run` 统计，**不要在 UI 线程直接扫**）、`UpdateSummary` 304、`OnRecycle` 361、`Changed` 43、`Result` 46）；入口 `DashboardForm.OpenCleanup` 840 与「备份目录」行的「清理」按钮（486-489），`TrayContext.CleanupRequested` 32 / 菜单 64，接线 `Program.cs:90`；文案 `DashboardText` 295-400（`CleanupSummary` 347、`CleanupSelection` 356、`CleanupConfirm` 365、`CleanupResultText` 377） |
| 改暂停监控状态机 | `src/WallpaperGuard.Core/GuardEngine.cs`（`IsPaused` 178、`PauseUntilUtc` 188、`Pause` 198、`Resume` 217、`RemainingPause` 234、`EndPauseAsync` 252、`PollOnceAsync` 596、`ProcessPendingUpdatesAsync` 703）；文案 `DashboardText.cs`（`RemainingText` 78、`PauseStatus` 95、`PauseMenuText` 106） |
| 改备份详情文案（触发/成功失败） | `src/WallpaperGuard.Core/DashboardText.cs`（`BackupTrigger` 45、`BackupStatusWord` 70、`BackupDetailText` 74） |
| 改日志解析 | `src/WallpaperGuard.Core/WorkshopLog.cs`（5 类事件；`LastRemoval` 70 / `LastRemovalEvent` 72 记录每张壁纸最近一条删除事件与行号；**v1.1.24 新增一次性消费**：`ClearRemoval` 85 / `ClearRemovalHistory` 94，`ParseLine` 229 → `ParseLineLocked` 235 内部 `_lastUnsubscribeLine.Remove` 取出即清、`ChangedCached` 清该 id 的删除历史） |
| 改配置项 / 默认值 | `src/WallpaperGuard.Core/AppConfig.cs` |
| 改 Steam 库 / ACF 读取 | `src/WallpaperGuard.Core/SteamWorkshop.cs` |
| 改长路径 / 同卷判断 | `src/WallpaperGuard.Core/PathUtil.cs` |
| 改日志格式 / 保留期 | `src/WallpaperGuard.Core/Logger.cs`（按日、30 天；**保留逐行 `File.AppendAllText`，不要改成常驻 `StreamWriter`**——见 v1.1.20 执行记录） |
| 改主界面布局 | `src/WallpaperGuard.App/DashboardForm.cs`（`RepaintAll` 104、`BuildLayout` 125、`BuildPaths` 447、`BuildFooter` 528、`LayoutFooter` 566、`UpdateStatus` 617（**全部走脏检查辅助函数** `SetText` 697 / `SetVisible` 703 / `SetFore` 709 / `SetRowHeight` 715 / `SetTip` 721）、`ApplyBannerPalette` 732、`PhasePalette` 748、`OnTogglePause` 762、`OnReconcile` 788、`OpenCleanup` 840、`OpenSetupWizard` 868；字段 `_backupPathRow` 40、`_tips` 25） |
| 改主题色 / 控件样式 | `src/WallpaperGuard.App/UiControls.cs`（`UiTheme` 68，**自绘铺底 `BackdropOf` 111 / `FillBackdrop` 121——圆角控件必须整块铺父容器色，否则四角会黑**、`Button` 127、`RoundedPanel` 147、`RoundedButton` 195、`StatusPill` 326、`GlyphBadge` 412、`PathRow` 524（`Caption` 580、`ActionRequested` 599、`SetHint` 602、`TrailingWidth` 607），自带 ToolTip） |
| 改界面文案 | `src/WallpaperGuard.Core/DashboardText.cs`（纯函数，P8 断言） |
| 改首次运行引导 / 路径设置 / 换机自愈 / 多库展示 | UI `src/WallpaperGuard.App/SetupWizardForm.cs`（`BuildFields`、`AutoFill`、`UpdateInspection` 460、`RefreshLibraries` 479、`OnSave`；`WizardMode` 8 的 FirstRun/Settings/Repair 决定标题/说明/按钮文案，`ModeName` 576）；探测/推荐/校验 `src/WallpaperGuard.Core/SetupProbe.cs`（`DetectSteamPath` 94、`SuggestShadowRoot`、`SuggestBackupRoot`、`Inspect`、`SetupIssue`、`SteamLibrary` 54、`ListLibraries` 68、`NeedsRepair` 91）；配置深拷贝 `AppConfig.cs` 的 `Clone()`；文案 `DashboardText.cs` 150-300（`SetupHeaderTitle`、`SettingsWindowTitle` 218、自愈小节 244-300 的 `RepairWindowTitle`/`RepairReason` 259/`LibrarySummary` 287/`DataDirSummary` 300）；触发条件 `CommandLineOptions.ShouldRunSetup` 24、接线 `Program.cs` 的 `RunSetupIfNeeded` 155 与 `RunRepairIfNeeded` 191；运行中入口 `DashboardForm.cs`（`OpenPathSettings`、`BuildActions` 的 `settings` 按钮、`OpenSetupWizard` 828）与 `TrayContext.cs`（`PathSettingsRequested`、菜单项） |
| 改托盘菜单 / 图标切换 | `src/WallpaperGuard.App/TrayContext.cs`（`_usageItem` 16、菜单加入 60-61、`UpdateStatus` 93、`RefreshPauseItems` 127、`RefreshUsageItem` 140、`Pause` 156、`ResumeMonitor` 171、`TrayIconColor` 185、`IconForPhase` 194） |
| 改便携数据目录 / 配置与日志落点 | `src/WallpaperGuard.Core/AppConfig.cs`（`DefaultDataDir` 19、`DataDir` 29、`UsesCustomDataDir` 32、`ConfigPath` 34、`UseDataDir` 40）；参数解析 `src/WallpaperGuard.App/CommandLineOptions.cs`（`PortableDataFolderName` 22、`--portable` 56、`--data-dir` 59、收尾 `UseDataDir` 105）；启动链 `Program.cs:49`；自启动命令 `StartupManager.cs` 的 `BuildCommand(string?)` 48 |
| 改启动 / 单实例 / 退出 | `src/WallpaperGuard.App/Program.cs`、`ShowDashboardSignal.cs`、`StartupManager.cs`、`CommandLineOptions.cs` |
| 改“打开目录/文件”行为 | `src/WallpaperGuard.App/ShellLauncher.cs` |
| 改通知气泡 | `src/WallpaperGuard.App/WinNotifier.cs`（`UiText.Truncate` 也在里面，46 行起）；**Core 侧唯一出口** `GuardEngine.Notify(NotificationLevel, title, message)` 1219（先判 `_config.Notify`，再 try/catch 调 `_notifier.Notify`，失败只 `_log.Warn("通知失败：…")`）；现有 18 处调用点见 `grep -n "Notify(NotificationLevel" src/WallpaperGuard.Core/GuardEngine.cs`——备份五结局（成功 782 / 已存在 746·791 / 目标不完整 751·796 / 空间不足 831 / 失败 848）、影子缺失 814、影子建立失败 673、影子刷新失败 946、无法恢复 886、对账失败 299·371、暂停恢复 213·230·262、取消订阅 725·871 |
| 换图标 | `assets/icon-src.png`、`assets/tray-src.png` → 跑 `tools/IconPack` → 构建 → 发布 |
| 改清理的回收站实测保险 | `src/WallpaperGuard.Core/NativeMethods.cs`（`SHQueryRecycleBin` 28、`QueryRecycleBinItems` 31、`SHQueryRecycleBinInfo` 结构 48）+ `src/WallpaperGuard.Core/BackupCleaner.cs` 的 `ShellRecycler`（`_binProbe` 54 可注入 / 前置校验 67-93 / 后置实测 132-141 / `VolumesWithoutGrowth` 151）；文案 `DashboardText.CleanupIntro`；自检 `RunP13` 的 `new ShellRecycler(_ => null)` 与四条纯函数断言 |
| 加自检断言 | `tests/WallpaperGuard.SelfTest/Program.cs`（`RunP0` 167（含 `Clone` 深拷贝 4 项与数据目录切换 5 项）/ `RunP1` 273 / `RunP2` 328 / `RunP3` 517 / `RunP4` 606（含备份容量 7 项 + `.bak` 回退 4 项）/ `RunP4IndexBatch` 467（索引批量落盘 11 项）/ `RunP4Events` 779 / `RunP5` 868 / `RunP10` 915（暂停监控）/ `RunP8` 1006（含容量文案 5 项）/ `RunP9` 1085 / `RunP11` 1152（首次运行引导 + 路径设置文案 + 自愈判定与多库摘要）/ `RunP12` 1341（磁盘余量与影子体检）/ `RunP13` 1457（清理旧备份：文案、`CleanupResultText` 四结局、List 过滤与倒序、dryRun/Skipped/回收站失败保留、引擎端到端、`VolumesWithoutGrowth` 纯函数）/ `RunP14` 1700（命令行解析 + `QuotedArgument` 盘符根）/ `RunP15` 1770（单实例作用域）/ `RunP16` 1839（自动对账 + 说明解析 + 多库误备份回归）/ `RunP17` 2145（v1.1.24 审计修复：归属标记、残留临时目录、严格完整性、日志归属、钳位、向导拒绝项、扫描完整性、整轮门控），夹具 `FakeRecycler` 1605） |

## 5. 已完成（能力清单）

- 硬链接影子：同卷逐文件 `CreateHardLinkW`，临时目录 → 原子 `Move`；`index.json` 记录 `TimeUpdated/FileCount/TotalBytes`。**v1.1.24 起换影子是"先改名 `.old-<guid>` 再删"，中途崩不会出现"旧的已删、新的没到位"**。
- 三类工坊事件：取消订阅（删影子不备份）、下架/未知删除（移动影子到备份）、更新（延迟重建）。
- 启动全量对账 + 每 2s 轮询日志 + 偏移持久化（`state.json`，损坏自动改名 `.bad-*`）。
- 备份安全：不覆盖已有备份；跨卷复制后按文件数 + 字节数实测（**v1.1.24 起要求完全相等，多出文件不再算完整**）；孤儿影子自动回收（**v1.1.24 起两道闸**：工坊扫描不完整、或影子根被判不属于本程序时，本轮直接跳过回收）。
- **目录归属标记**（v1.1.24）：只给**影子根**写 `.wallpaperguard-shadow`（备份根不写——默认备份根是 Steam 的 `myprojects`，本来就非空，写了也不参与任何判定）；老版本留下的影子根（有 id 子目录 / 有 `index.json`）自动认领，根下已有别的文件则判"陌生"并**停用孤儿回收**，绝不把用户自己的文件搬进备份；首次运行向导新增"不能用磁盘根目录"与"目录里已有其他内容且没有本程序标记"两类拒绝，其中「像不像老影子根」由 `ShadowStore.LooksLikeLegacyShadowRoot`（`ShadowStore.cs:137`）单点判定，引擎认领与向导检查共用——否则 v1.1.23 升级时会先弹一次假警报。
- **鲁棒性收口**（v1.1.24）：配置读取失败不再当"损坏"改名重写、`PollSeconds` 等运行参数加载即钳位、`Logger` 只清理自己命名域的日志、启动清理 `.building-*`/`.copying-*` 残留临时目录、建影子时不可读子目录逐条 WARN（不再静默跳过）、`Program` 补进程级与未观察任务的全局异常钩子、三个模态窗口加单飞标记（托盘菜单在模态期间仍可点）。
- 托盘常驻、单实例、第二实例唤醒主界面、开机自启动（HKCU Run + `--minimized`）、气泡通知。
- 主界面：状态胶囊 + 三张统计卡 + 错误条 + 七个操作按钮（v1.1.10 起含「路径设置」）+ 数据路径卡 + 页脚；关闭=隐藏到托盘。
- **DPI 自适应**（v1.1.5）：字号/间距/圆角/行高/客户区全部由一个缩放系数换算；屏幕放不下时整体等比收缩（下限 0.75），不再裁剪。
- **暂停监控**（v1.1.7）：托盘菜单“暂停监控 15/30/60 分钟 + 立即恢复监控”、主界面“暂停监控/恢复监控”按钮；暂停期间 `PollOnceAsync` 直接返回 0（**不读工坊日志、不推进偏移**），积压事件留到恢复后补处理；到点由 `EndPauseAsync` 自动恢复并补一次全量对账；新增阶段 `已暂停`（胶囊橙色、托盘图标转灰、菜单项显示剩余时间）。
- **备份触发详情**（v1.1.6）：备份成功/失败都记一条 `BackupDetail`（作品 id、备份路径、成功与否、原因、异常、触发事件、时间、工坊日志路径），随 `GuardStatus.LastBackupDetail` 到主界面与通知；`WorkshopLogReader.LastRemovalEvent` 保留每张壁纸最近一条删除事件（含 1 基日志行号）；界面文案由 `DashboardText.BackupTrigger / BackupStatusWord / BackupDetailText` 三个纯函数生成。
- **备份容量统计**（v1.1.8）：`BackupInventory.Scan` 扫备份根，只统计以作品 id 命名的子目录（跳过 `.copying-*` 临时目录），得出张数 / 文件数 / 总字节 / 最大一张；每次对账结束与每次备份成功后各刷新一次，随 `GuardStatus.BackupUsage` 下发。主界面「备份目录」行的标题显示 `备份目录 · 备份 3 张 · 1.5 KB`（悬停给完整明细），托盘菜单加只读项 `备份：…`，点「打开备份目录」可进目录；要删就在同一行的「清理」按钮里勾选（v1.1.12，走回收站）。
- **首次运行引导**（v1.1.9）：缺 `config.json` 时先弹「WallpaperGuard 首次运行设置」，用注册表（HKCU `Software\Valve\Steam` → HKLM `WOW6432Node`）探测 Steam 根目录并预填影子 / 备份推荐路径；三项分别校验（空 / 目录不存在 / 缺 steamapps / 影子跨卷 / 放进工坊内容目录 / 备份与影子相同），全通过才亮起「保存并启动」，保存后直接进入保护；「稍后再说」按检测结果写一份初始配置，之后可用 `--setup` 再打开。`--no-wizard` 或任何带 `--config`/`--dpi-override`/`--smoke-ms` 的自动化调用都不会弹窗。
- **路径设置入口**（v1.1.10）：向导改成双模式，主界面操作栏第 7 个按钮「路径设置」与托盘菜单「路径设置…」都能在**运行中**重新打开它；改动落在 `AppConfig.Clone()` 副本（`IgnoreItemIds` 独立，不污染正在跑的 `GuardEngine`），保存只写 `config.json`，界面与日志都提示「重启 WallpaperGuard 后生效」，**故意不做进程内热重载**——影子/备份必须按新路径重新对账，热切会把旧影子的 `index.json` 与新根目录混在一起。
- **换机自愈 + 便携 + 多库展示**（v1.1.15）：①启动时 `SetupProbe.Inspect` 体检配置三条路径，不成立就弹「WallpaperGuard 路径修复」并预填本机探测结果，说明行逐条列出哪个路径为什么不可用（`DashboardText.RepairReason`）；只在缺配置才弹的首次引导之后判定，避免叠窗。②`--data-dir <path>` / `--portable` 把配置、状态、日志一起搬到指定目录（`AppConfig.UseDataDir`，`DataDir`/`ConfigPath` 随之变化），自启动命令也会带上 `--data-dir`，整个文件夹拷到新机器即可跑。③向导多一行「检测到的 Steam 库：…（N 张壁纸 · 可建影子 / 不在影子目录所在卷，建不了影子）」，多库横跨两盘时一眼看出影子该放哪个卷。
- **磁盘空间预警**（v1.1.11）：`DiskSpaceProbe` 读目标卷剩余空间（读不到就返回 null，不阻断）；`ShadowStore.Backup` 在**跨卷复制前**按实测字节数预检，复制后必须仍留 2 GB，否则返回 `NotEnoughSpace` 并**原样保留影子**；同卷 `Directory.Move` 不预检（本就不额外占空间）。主界面备份目录行在空间不足时标题追加「· 空间不足」，悬停给 `D:\ 剩余 / 共 / 已用%`；告警条有错误时红、否则琥珀（「只剩 8 GB…」/「新的备份会被拦下」）；托盘菜单多一行 `备份盘：` 只读项，空间不足直接写在文本里。
- **影子健康检查**（v1.1.11）：`ShadowStore.InspectHealth` 先按 `index.json` 逐条实测（目录没了→缺失，文件数/字节数不等→与索引不符），再按磁盘反查索引外的目录（→索引无记录）；只读，不修不删。对账结束时跑一次并写 WARN 日志，结果显示在「已保护壁纸」卡片详情行（正常时收起不占行，异常时红字），ToolTip 给四类计数。
- **程序内清理旧备份**（v1.1.12）：`BackupCleaner.List` 按修改时间倒序列出备份根下每个以作品 id 命名的目录（文件数 / 占用 / 最后修改），`BackupCleaner.Recycle` 把它们**移入 Windows 回收站**（`SHFileOperationW` + `FOF_ALLOWUNDO`，带 `FOF_NOCONFIRMATION`/`FOF_NOERRORUI`/`FOF_SILENT`），随时可从回收站还原；**任何情况下不降级为永久删除**。删除前逐个做三重校验（目录存在 + 目录名就是 id + 父目录就是备份根）+ 拒绝重解析点，不通过只记 `Skipped`；回收站返回后仍逐目录 `Directory.Exists` 实测，还在盘上的算失败。**v1.1.13 又加了两道实测闸**：删除前逐卷 `SHQueryRecycleBin`，读不到就一张都不删；删除后条目数没严格增加就判失败并提示"可能已被永久删除"。入口：主界面「备份目录」行的次级按钮「清理」与托盘菜单「清理旧备份…」，共用 `CleanupForm`（多选列表 + 二次确认，默认按钮「否」），清理与对账抢同一个 `_reconcileGate`，做完立刻刷新备份容量。`config.json` 的 `DryRun` 打开时只演练不删。
- 图标：用户原图直出（蓝色光泽盾牌 = 应用/标题栏/exe；黑色线稿盾牌剪影 = 托盘，按状态绿/灰/黑）。

## 6. 已知边界（是设计，不是 bug，别误修）

- **影子必须与工坊内容同卷**（硬链接语义）；跨卷 `Build` 直接失败并在界面显示错误。
- **DPI 缩放上限 = 系统 DPI**：96 DPI 下不会放大窗口（最多 900x680）；屏幕放不下设计尺寸才整体收缩，下限 0.75（675x510），低于此值会挤但不裁字。本机 144 DPI 时可用工作区高 1020px（1080 屏 − 60 任务栏），而 150% 需要 1020+69=1089px，放不下 → 系数压到 1.399（客户区 1259x951），属预期行为。
- **144 DPI 下“退出程序”按钮左上圆角有 1px 半透明蓝线**（2026-12-03 排查一轮未定位根因）：覆盖在自绘之上（绿底探针下混合成 `(0,175,92)`），随按钮移动（左移 40px 时 x 由 1109 → 1069），只影响圆角那一段高度。已排除自绘描边、焦点矩形、TabStop、默认按钮、激活态、陈旧脏矩形、父面板残留、抓图工件。属已记录的外观瑕疵；96 档不出现，120 档未实测，不影响功能与布局。详见 `VERIFICATION.md` 第 17 节（第 13.5 节是首次发现记录）。
- **暂停不落盘**（v1.1.7）：暂停状态只在内存里，退出程序即恢复监控（刻意设计，避免“以为在监控其实没监控”）；系统休眠期间到点也会在下次轮询时判定为到点并恢复。
- **备份详情只占一行**（v1.1.6）：卡片内是单行 + `AutoEllipsis`，路径很长时界面会省略中段，完整文案在 ToolTip 与气泡里；改成两行会挤掉说明文字，未做。
- **每次备份结局都会弹气泡，唯一例外曾被漏掉**（v1.1.16 已补）：Core 的通知只有一个出口 `GuardEngine.Notify`(1149)，先判 `_config.Notify`(1151)；气泡本身受 Windows 限制——标题 `UiText.Truncate(title, 63)`、正文 `UiText.Truncate(message, 255)`，且 `ShowBalloonTip(5000)` 之后系统还会按"专注助手/通知设置"决定是否真显示，**程序无法确认用户看见了**。所以关键状态仍必须同时进状态行与日志（`UpdateStatus` + `_log.Warn`），气泡只是加速发现。顺带一个已修的老坑：`BackupOutcome.ShadowMissing`（影子在两次检查之间消失）此前只写状态行与 WARN 日志、**不弹气泡**，是五条备份结局里唯一没提醒的一条；v1.1.16 起补 `Notify(Warning, "影子缺失，无法备份", …)`(781-782)。
- **备份容量是按需全量扫描**（v1.1.8）：`BackupInventory.Scan` 每次都对备份根做一次目录遍历（复用 `ShadowStore.MeasureTree`，跳过重解析点），备份目录很大时对账会多花一点时间；不做缓存与增量，因为备份目录平时是静态的、扫描次数很低。
- **回收站探测在 DSH 工作区内会假失败**（2026-12-04 实测）：工作区内自编译的 exe 调 `SHQueryRecycleBin` 返回 `0x80070005`，于是清理窗口会显示「读不到磁盘 D:\ 的回收站…」并一张不删（这道闸的正确行为）。把同一份 exe 复制到工作区外（`%TEMP%` 或 `D:\WallpaperGuard\probe`）立刻正常。**这是测试环境假象，不是 bug**；真实安装位在工作区外，不受影响。
- **清理只进回收站、且只认备份根下的作品 id 目录**（v1.1.12）：`BackupCleaner.Recycle` 只接受备份根的直接子目录、目录名必须能被 `uint.TryParse` 且与传入 id 完全一致，重解析点一律跳过；真正删除交给 `SHFileOperationW` + `FOF_ALLOWUNDO`，**回收站调用失败就报错收手，绝不退回 `Directory.Delete`**（数据安全 > 整洁）。程序也不碰影子目录与工坊内容——那是唯一的原件线索。**v1.1.13 补**：`SHFileOperation` 返回 0 + 文件消失**不等于**进了回收站（沙箱内实测过），所以删除前后都查 `SHQueryRecycleBin` 的条目数，任何一端不确定就不删或如实报失败。
- **首次运行引导只覆盖三项**（v1.1.9）：Steam 根目录 / 影子目录 / 备份目录。`AppId`、`PollSeconds`、`AutoStart`、`Notify`、`DryRun`、`IgnoreItemIds` 等仍只走 `config.json`；刻意不做通用配置编辑器（见 `PRD.md` 第 3 节）。
- **引导只在缺配置时自动出现**：配置已存在就不弹（改路径可在主界面点「路径设置」、托盘「路径设置…」或命令行 `--setup`）。这是为了避免老用户升级后被拦一次；代价是“装完先手建 config”的老流程仍不弹。**v1.1.15 起补了自愈例外**：配置存在但三条路径在这台机器上不成立时，启动会弹「路径修复」（`Program.RunRepairIfNeeded` 170）。
- **自愈只在启动时判定一次，且不拦自动化**（v1.1.15）：`--no-wizard` 与 `--smoke-ms` 一律跳过（自动化不能被模态窗口卡住）；`--dpi-override` **不**跳过——路径失效时正该看见修复窗口，那类脚本要配无效路径就把 `--no-wizard` 一起传。运行中改路径不会热重载（见下条），也不会再次触发自愈。
- **便携模式不做自动探测**（v1.1.15）：数据目录只由 `--data-dir` / `--portable` 决定，不会因为 exe 旁边恰好有个 `data` 目录就自动切——否则用户把 exe 拷到别处会静默换配置。`--portable` 用 `AppContext.BaseDirectory\data`，`StartupManager` 写 Run 值时据此补 `--data-dir`。
- **多库只展示、不改影子机制**（v1.1.15）：硬链接要求同卷这条不变量没动，跨卷的库仍然建不了影子；向导只把它**说出来**（整行标红），不会替你搬影子目录。
- **路径设置改完要重启才生效**（v1.1.10）：不热重载正在运行的 `GuardEngine`，因为影子根/备份根一换，旧 `index.json` 与新目录就是两套状态；程序只写配置并提示重启。
- **磁盘余量只看备份卷、且只挡复制**（v1.1.11）：同卷 `Directory.Move` 不消耗空间，所以不做预检；真正会写满盘的是跨卷复制与用户自己往里丢文件。阈值固定 10 GB（偏低）/ 2 GB（危险）写在 `DiskSpaceProbe`，不做配置项。读不到磁盘（网络盘断开/盘符消失）时按“未知”处理，**不阻断备份**——宁可备份可能失败，也不因为探测失败而拒绝保护。
- **影子体检不在对账主路径上**（v1.1.11 引入体检，2026-12-05 PERF 高危 4 改为后台）：它要逐目录实测文件数，1,085 张影子实测 1.3–1.8 s，原先同步挡在「对账中→监控中」之间；现在对账切「监控中」之后由 `ScheduleHealthScan` 后台单飞跑一次（`Interlocked` 单飞、`Task.Run` 不传 token），结果晚几百毫秒刷到界面；每次备份成功后只刷容量与磁盘余量。手动对账走同一条路径。体检结果只用于展示与 WARN 日志，**程序不会自动修复或删除对不上的影子**（那是唯一的副本线索，交给用户判断）。
- **按钮“黑底”未能在 `PrintWindow` 下复现**（v1.1.14 修复后）：修复依据是渲染路径推断 + "所有区域纯黑像素为 0"的实测，旧基线 `v1113-main-96.png` 也是 0。若再看到黑角，**先用 `CopyFromScreen` 截图**（能截到系统层），别只用 `PrintWindow`；新增任何圆角控件都必须在 `OnPaintBackground` 与 `OnPaint` 开头调 `UiTheme.FillBackdrop`，否则会重演。
- **托盘证据来自 Win11 溢出面板的折叠区**（v1.1.14）：任务栏可见区放哪些图标由系统与用户控制；本机只有 125%，144 DPI 下走 24px 帧（墨迹 19x24 同样撑满）但未在 144 真实环境目视。
- **深色主题 / 高对比度未适配**，界面固定浅色。
- **无代码签名**，SmartScreen 可能提示未知发布者。
- **git 已启用**（2026-12-02）：仓库根即项目根、分支 `master`；`git log` 记改了什么，`CHANGELOG.md` 仍负责解释“为什么这么改”。`.gitignore` 已排除 `bin/` `obj/` `dist/` `.test-temp/` `.dsh-super-code/`（16 MB 索引缓存）`.vs/`。
- 自启动注册表写入未进自动化（冒烟统一 `--skip-startup`），由代码审查 + 自检覆盖。
- 真实 Steam 库**只读**：从未执行真实取消订阅/下架；安全证据来自 P2/P4 沙箱等价测试。

## 7. 待办候选（均未开始，按价值排序）

### v1.1.25 剩余待办（代码已全绿，只剩发布链）

> 第二轮审计的 19 条已全部修完，门禁 673 项 / 0 失败（`VERIFICATION.md` 第 29 节）。**5 件事全部完成**（publish 19:21 / 两种安装包 19:22 / 96-144 截图 19:20 / 部署 19:32 / git 提交 `b70db31`、`090953b`、`2bb02c7`）。**v1.1.25 已收尾，无遗留待办**：

| # | 事项 | 前置条件 / 命令 |
|---|---|---|
| 1 | ~~**publish 到 `dist`**~~ **已完成（2026-12-06 19:21）** | 证据：exe 1.1.25.0 / 533,504 B / 图标 32x32，dll `04666C2A27E53AFC`、Core `6F805104AB384A34`、exe `665DCF82AE003611`。原命令： `dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist`；跑完把 exe 大小 / dll+core SHA16 回填第 2 节并确认 `ExtractAssociatedIcon` 见 32x32 |
| 2 | ~~**重出两种安装包**~~ **已完成（2026-12-06 19:22）** | 4,274,688 B / 72,349,184 B，自包含包 COREHOST_TRACE 实证 + 冒烟退出码 0，框架依赖包与 dist 逐位相同（详见第 3 节门禁表）。原命令：`powershell -NoProfile -ExecutionPolicy Bypass -File tools/Setup/build-installer.ps1`（约 4 MB）与 `... -SelfContained`（约 69 MB）；脚本版本号已是 1.1.25，**BOM 已补回，用 edit 改这个 .ps1 后必须用 Node 写回 EF BB BF** |
| 3 | ~~**96 / 144 两档截图**~~ **已完成（2026-12-06 19:20，用户 m01467 授权）** | 用 `.test-temp/v1125-run-shots.ps1`（由 v1124 那对脚本改版本号与 exe 路径而来）；主界面 918x727 / 1277x998、说明窗口 898x667 / 1249x914，证据 `VERIFICATION.md` 第 29.6 节。**顺带修掉 `使用说明.md:3` 仍写 v1.1.24 的漏改**（它嵌在 dll 里） |
| 4 | ~~**部署 `D:\WallpaperGuard\app`**~~ **已完成（2026-12-06 19:32，用户 m01676「部署」授权）** | 停 PID 45004（1.1.24.0）→ 备份 `app.bak-v1124`（7 文件）→ dist（1.1.25.0）覆盖 → `--minimized` 重启 **PID 45328** → `NEW_VERSION=1.1.25.0`、533,504 B、图标 32x32、dll/Core 与 dist 逐位相同、配置哈希未变、日志 ERROR 0（WARN 49 全是预测内的 E:\SteamLibrary 扫描不完整保护告警）。脚本 `.test-temp/deploy-v1125.ps1`，日志 `.test-temp/deploy-v1125.log` |
| 5 | ~~**提交 git**~~ **已完成（2026-12-06 19:28，`b70db31`）** | 提交信息 `fix(v1.1.25): 第二轮审计修复 19 条（影子不完整不算成功 / 备份根与影子根重合保护 / 清理中断仍实测 / 脱 UI 线程 / 日志偏移与积压）`，含发布链实测与文档同步；工作区已干净 |


### v1.1.24 剩余未完成代码项（3 条，详见 `HANDOFF.md` 第 7 节「未完成代码项」）

> P0 三条已全部完成。P1/P2 原本剩 3 条，2026-12-06 收掉两条，**只剩一条经复核判定不修**：
>
> ① **备份根标记从没被写入 → 已整体删除**（选「删读者」而不是「补写者」）：`BackupMarkerName` / `BackupMarkerPath` 两个常量与 `SetupProbe.HasOwnershipMarker` 里的读取分支一并去掉；备份根本来就非空（默认指 Steam 的 `myprojects`）、清理侧另有名字 + 父目录 + 非重解析点三重校验，根级标记既不参与删除也不参与回收，补写者反而要给 `ForeignDirectory` 加两处特例。
> ② **升级路径上旧影子根被 `SetupProbe.isForeign` 误判成 `ForeignDirectory` → 已修**：抽出 `ShadowStore.LooksLikeLegacyShadowRoot(string path)`（`ShadowStore.cs:137`，判据 = 有 `index.json`/`.bak` 或有 uint 命名子目录），实例侧 `LooksLikeShadowRoot`（`:164`）与向导的 `isForeign`（`SetupProbe.cs:158-166`）**共用同一处**，老用户升级不再弹假警报。回归断言 3 项进 `RunP17`（老影子根 → `None`、只有 `index.json` → `None`、只有普通名字子目录 → 仍 `ForeignDirectory`）。
> ③ `BackupInventory.Scan` / `BackupCleaner.List` 没有逐目录标记校验：**维持现状**（真正的误搬风险已由根级 `RootOwned` 门控堵住；逐目录标记会给真实备份目录多出几百个标记文件，还会跟着进回收站）。

### v1.1.24 审计修复 · 未修项（3 项，均为「不该修」或「证据不足」）

> 2026-12-06 审计报告共列 20 项可修问题，v1.1.24 全部修完（逐条见 `CHANGELOG.md` 1.1.24 条）。剩下 3 项经复核判定**不修**，登记在此以免下一轮又当新问题挖一遍。

| 项 | 结论 | 理由 |
|---|---|---|
| `WorkshopLogReader.ReadFrom` 的 UTF-8 解码没有编码兜底 | **不修** | 工坊日志由 Steam 客户端固定写 UTF-8，不会出现 GBK/UTF-16 内容；加 `Encoding.GetEncoding` 回退要么引入 `RegisterProvider`（.NET Core 需显式注册 936，多一个全局副作用），要么靠"解码后出现大量 U+FFFD 就重试"，而这一判断本身会在正常中文标题上误触发。`ParseLine` 的正则只依赖 ASCII 结构（`[时间] [AppID n] 句子 item 数字`），个别字节坏掉最多丢一条事件，不会误判成删除事件——风险与收益不成比例，登记为已知边界。 |
| 托盘图标在 `explorer.exe` 重启后消失（`TrayContext` 没有 `TaskbarCreated` 处理） | **不必修** | 取证结论：WinForms 的 `NotifyIcon` **自身**就注册了 `TaskbarCreated` 广播并在 `NotifyIconNativeWindow.WndProc` 里重新 `Shell_NotifyIcon(NIM_ADD)`（`System.Windows.Forms.dll` 8.0.11 里可见 `NotifyIconNativeWindow`、`Shell_NotifyIconW`、`WmTaskbarCreated`/`TaskbarCreated` 常量与分支）。自己再写一遍只会重复添加图标。**唯一未做的是真机 explorer 重启实测**（要重启资源管理器，属于改动用户桌面状态，未获授权）。 |
| `DpiLayout.Plan` 在极小屏上会把系数抬回 `MinScale` 0.75（675x510），可能仍超出工作区 | **不修** | 这是刻意的下限：再往下缩字号会小于 9 px 导致不可读，`RunP9` 已断言这个夹取行为。当前最低实测环境是 125%/144%，未出现放不下的情况。若将来出现 800x600 用户，再考虑改成分档降级（而不是改 MinScale）。 |

### PERF.md 阶段一 · 优化报告：三维度只读审查（2026-12-05）

> 审查维度：① 资源占用（目标=backend）② 数据库（目标=订单相关代码）③ IO 网络（目标=整个项目）。
> 本轮 **只读诊断，未修改任何代码**（`git status` 应为干净；全部结论带 文件:行号 证据，采不到的写“未知”）。
> 基线：本机真实实例 PID 12624（`D:\WallpaperGuard\app\WallpaperGuard.exe --minimized`，1.1.17.0）+ 真实库（影子 1085 张 / 18,498 文件 / 54 GB；备份 350 文件 / 3.4 GB）。
> 合计 **确认 25 项 / 疑似 3 项 / 未知 3 项**（其中 5 条跨维度重复，去重后为 **20 条独立问题**），合并优化计划见本节末尾。

#### 0. 全局基线（只读实测，三维度共用）

- **CPU**：空转 60 s 采样 CPU 增量 0.046875 s ≈ **0.078 % 单核**（另一轮 2 分钟累计 1.031 s，量级一致）。
- **内存/句柄/线程**：WS 91,418,624 → 91,570,176 B（60 s，+151 KB，属分配抖动而非增长）；PM 46,022,656 → 46,096,384 B；handles 315–324、threads 11–14 来回抖动，**无单调增长 → 无句柄/线程泄漏**。
- **state.json**：170 B，20 s 内 mtime 变化 **10 次**（严格 ~2.0 s 一次）；8 次采样正文除 `SavedUtc` 外完全相同、`Offset` 恒为 2534974 → 纯空转重写。
- **启动对账**：「对账中→监控中」**2.29 s**，其中影子体检 **1345.63 ms**（Node 复刻 `EnumerateFilesSafe` + 逐文件 stat）/ 1745.86 ms（另一路探针）。
- **微基准**（本机 SSD 热缓存）：`stat` 单次 0.0495 ms；`开+读 Length+关` 0.1032 ms；影子根 readdir(1086 项) 0.3109 ms；270,225 B 的 index.json **写+rename 1.499 ms**；单影子目录逐文件 stat 0.0753 ms/文件；`mkdir`（目录已存在）0.0553 ms；备份根递归 walk（359 文件/3.4 GB）33.53 ms；工坊日志 25,606 行 split+scan 仅 3.41 ms。
- **结构性事实**：全项目 **0 个 Timer**（`grep 'System.Threading.Timer|new Timer|DispatcherTimer'` 无命中，唯一定时器是 `Program.cs:100-109` 的冒烟计时器，`:117` Dispose）；事件订阅仅 3 处且都配对退订（`DashboardForm.cs:56/:898`、`TrayContext.cs:84/:298`）；GDI 对象全部 `using` 释放。

#### 一、资源占用（目标=backend）

结论：**确认 11 项 / 疑似 2 项 / 未知 1 项**。空闲占用几乎全部来自“每 2 s 一次的轮询开销”，启动峰值几乎全部来自影子体检；**没有发现泄漏**。

> **复核状态（2026-12-05 第六轮）**：本维度 4 条高危**已全部消除**，逐条证据与前后数值见本节末尾「PERF 复核 · 第六轮执行记录（2026-12-05）」。中危 5 条里 4 条已完成、1 条（Logger 常驻句柄）评估后回退；低危 2 条与疑似 2 条按计划不动。

##### 高危（必做）

1. **[x] 已消除（v1.1.21 复核，2026-12-05）** [确认] `src/WallpaperGuard.Core/GuardEngine.cs:450-451` + `:1067-1089` + `src/WallpaperGuard.Core/WorkshopLog.cs:97-111` — 每 tick 3 次 stat + 1 次开句柄
   原因：`GetLogLength()` 与 `GetLogCreationTicks()` 各自 `new FileInfo(_logPath)`（2 次独立 stat），`ReadFrom` 再 `new FileStream(...)` + `stream.Length`（第 3 次），且 **`if (offset == length) return`（`WorkshopLog.cs:110-111`）在开流之后**——空转也要开一次句柄。实测 1.242 ms/轮。
   建议：一次 `FileInfo` 同时取 `Length` 与 `CreationTimeUtcTicks`；`ReadFrom` 先比 size、相等直接返回，不进 `FileStream`。
   预期收益：1.44 ms / 2 s ≈ **0.072 % 单核**，几乎就是实测空转 0.078 % 的全部；改完空转 CPU 基本归零。
   验证方式：同一探针复测 2 分钟 CPU 差值 + 句柄数。

2. **[x] 已消除（v1.1.21 复核，2026-12-05）** [确认] `src/WallpaperGuard.Core/GuardEngine.cs:501-503` + `:82-98` — 轮询每 2 s **无条件** `SaveState()`
   原因：`PollOnceAsync` 尾部不看有无事件、不看 offset 是否变化，直接 `_offset = result.NextOffset; SaveState();`；`StateStore.Save` 是 `File.WriteAllText(tmp)` + `File.Move(tmp, _path, true)`，无脏检查、无节流。
   建议：只有 `_offset`/`_logCreationTicks` 真的变了才写，再加 5–10 s 最小间隔兜底。
   预期收益：**43,200 次写/天 → 0 次**；省 43,200 × 0.833 ms ≈ **36 s CPU/天**，并消掉等量 SSD 小写。
   验证方式：连续 60 s 采 `%APPDATA%\WallpaperGuard\state.json` 的 mtime，期望无事件时 0 次变化。

3. **[x] 已消除（v1.1.21 复核，2026-12-05；调用点实测 24 个，非 22）** [确认] `src/WallpaperGuard.Core/GuardEngine.cs:1145`（`UpdateStatus` 内）+ `src/WallpaperGuard.Core/ShadowStore.cs:78-92` — 持 `_statusGate` 全量枚举影子根
   原因：每次构造 `GuardStatus` 都 `_shadows.ShadowIds().Count`，而 `ShadowIds()` 是 `Directory.EnumerateDirectories` + `uint.TryParse` + `Sort`（实测 1.04 ms 热 / 14.08 ms 冷）。**锁内做 IO**，而 `Pause`(`:197`)/`Resume`(`:216`)/`RemainingPause`(`:233`)/每 2 s 的 `IsPaused`(`:177`) 共用这把锁；对账循环 `:660` 每张失败都会触发一次。
   建议：`ProtectedCount` 取 `ShadowStore` 维护的 `_index.Count`（`ShadowStore.cs:49` 已有字典），`ShadowIds()` 移出锁；对账批量失败合并成一次刷新。
   预期收益：每次 1.04–14.08 ms 的枚举+排序消失；100 张失败省 0.1–1.4 s，并降低 UI 线程与引擎线程的锁争用。
   验证方式：隔离配置注入 100 张失败，临时计数 `ShadowIds` 调用次数与对账总时长。

4. **[x] 已消除（v1.1.21 复核，2026-12-05）** [确认] `src/WallpaperGuard.Core/ShadowStore.cs:304-347` + `:352-373` + `src/WallpaperGuard.Core/GuardEngine.cs:1106`（触发点 `:667`）— 影子体检全量逐文件 stat，占启动对账 **76 %**
   原因：`InspectHealth` 对索引里每张影子调 `MeasureTree`，后者对每个文件 `new FileInfo(file).Length`（18,498 次 stat / 54 GB）。它跑在 `RefreshEnvironment` 内、属于 `Start()→ReconcileAsync` 关键路径，期间主窗显示“对账中”、`_reconcileGate` 被占。`GuardEngine.cs:1093-1096` 的注释自认“影子多时开销明显”。
   建议：体检**退出启动关键路径**——对账结束先切“监控中”，再后台跑一次体检并单独刷状态；或分批 + 可取消、批间让出线程。
   预期收益：启动感知延迟 2.29 s → **约 0.55 s**；代价是体检结论晚几百毫秒出现（它只用于展示与 WARN，见第 6 节“不会自动修复”）。
   验证方式：日志「对账中→监控中」时间差；同时确认体检数值仍刷到主界面与托盘。

##### 中危（建议做）

1. **[x] 已完成（v1.1.20）** [确认] `src/WallpaperGuard.Core/GuardEngine.cs:782` + `RefreshEnvironment` 1155 + `src/WallpaperGuard.Core/BackupInventory.cs:23` — 每次备份成功都全量重扫备份根
   原因：`RefreshEnvironment(includeHealth: false)` 里 `BackupInventory.Scan` 遍历备份根并对每张 `MeasureTree`（实测 350 文件冷 68.73 ms / 热 33.53 ms）。
   建议：备份成功后只按增量更新容量（新增那一张的体积 + 一次顶层枚举）。
   预期收益：一次备份省 33–69 ms 同步 IO；密集备份时按张数累加。
   验证方式：连续触发两次备份，对比状态刷新耗时。

2. **[x] 已评估并回退（v1.1.20）** [确认] `src/WallpaperGuard.Core/Logger.cs:40-51` — 每行日志都开/关一次文件句柄，同步写
   原因：`lock (_gate) { File.AppendAllText(CurrentLogPath, ...) }`，无 `StreamWriter` 缓冲、无队列、无异步；`CurrentLogPath`(`:10`) 每次现拼日期。实测 0.171 ms/行，调用点分布在工作线程关键路径（对账每 10 张一条 `:654-655`、每次备份 2–3 条）。
   建议：持有一个 `StreamWriter`（`AutoFlush` 关、按行/定时 flush），或后台队列单写线程。
   预期收益：单行成本降一个量级；日志风暴（连续失败）时不再拖慢对账。当前稳态日志量很低（12-05 仅 1,201 B），属“防患”。
   验证方式：压 1000 行日志，对比总耗时与句柄数。

3. **[x] 已完成（v1.1.20）** [确认] `src/WallpaperGuard.App/CleanupForm.cs:39` + `:236` — 清理窗口在 **UI 线程同步**扫全部备份
   原因：构造函数直接 `LoadItems()` → `_engine.ListBackups()` → `BackupCleaner.List` 对每个备份目录 `MeasureTree`；`OnRecycle`(`:333-382`) 完成后又在 UI 线程重扫一次。
   建议：`await Task.Run(...)`，列表先出、体积回填（或显示“统计中”）。
   预期收益：窗口打开与删后刷新各少卡 33–69 ms；备份涨到几千文件后线性放大。
   验证方式：备份文件数 ×10 的隔离夹具，量窗口出现与刷新耗时。

4. **[x] 已完成（v1.1.20）** [确认] `src/WallpaperGuard.App/DashboardForm.cs:617` — `UpdateStatus` 无脏检查，每次全量刷控件
   原因：无条件 `_phasePill.SetStatus`、3 个 Label 文本、2 处行高、**6 次 `SetToolTip`**、`_backupPathRow.Caption`、`ApplyBannerPalette`、`_root.RowStyles[2].Height` 赋值。`ApplyBannerPalette`(`:692-706`) 有颜色短路，其余没有。
   建议：按 `GuardStatus` 字段分组做差量，`SetToolTip` 只在文本变化时调。
   预期收益：单次刷新成本下降；当前只在状态变化时触发（非周期），属顺手做。
   验证方式：对账期间 100 次状态刷新，临时 `Stopwatch` 对比总耗时。

5. **[x] 已完成（v1.1.20）** [确认] `src/WallpaperGuard.Core/GuardEngine.cs:621-634` — 判断“备份已存在”时逐文件 `MeasureDirectory`
   原因：`content` 无该 id 且无影子时，若备份目录存在就 `_shadows.MeasureDirectory(existingDest).Files > 0` 区分“已备份”与“无法恢复”（每张候选一次全量 stat）。
   建议：改用 first-file-wins（`EnumerateFiles(...).Any()`）。
   预期收益：该分支 O(文件数) → O(1)；真实库此分支几乎不命中，属边界优化。
   验证方式：造 1 万文件的备份目录，对比判定耗时。

##### 低危（可选）

1. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:115` + `:1091` — `_itemLocks`（`GetOrAdd`）只增不删
   原因：每个见过的 id 留一个 `object`，按作品数封顶、单条 40 B 量级；1085 张 ≈ 43 KB，进程级无回收。
   建议：不改；若要改，在 `Remove` 成功后 `TryRemove`。
   预期收益：< 0.1 MB；纯整洁性。
   验证方式：无需。

2. [确认] `src/WallpaperGuard.App/UiControls.cs:254-267`、`:378-390` — 每帧新建 `GraphicsPath`/`SolidBrush`/`Pen`。**均已 `using` 释放、窗口无定时器，实测无热点**，登记在此防止重复排查。

##### 疑似

1. [疑似] `src/WallpaperGuard.Core/GuardEngine.cs:538-568`（`:550`）— `ProcessPendingUpdatesAsync` 每 2 s 全表遍历 `_pendingUpdates`
   原因：`foreach` 无早退；稳态该表通常为空（实测空转无相关日志），但**夜间批量更新的峰值条目数未采到**。
   建议：维护“最早到期时刻”，未到点直接返回；或改 `PriorityQueue`。
   预期收益：稳态可忽略；上百张同时更新时省 100 次字典遍历/2 s（微秒级），价值在语义清晰。
   验证方式：隔离配置注入 200 条 `ChangedCached`，观察刷新期 tick 耗时。

2. [疑似] `src/WallpaperGuard.Core/Logger.cs:12-17` + `:42-64` — 日志 30 天保留只在**构造函数**执行一次
   原因：`Cleanup()` 仅 `Logger` 构造时调用；常驻进程跨日也不触发。按当前速率（< 0.5 MB/天）风险极低。
   建议：在 `CurrentLogPath` 跨日切换点顺带跑一次，或每日一次。
   预期收益：磁盘占用可控（当前收益近 0）。
   验证方式：改系统日期跨日，或单测触发条件。

##### 未知

1. **WS 91.2 MB 的构成未做堆快照**：沙箱下 `dotnet-dump`/`dotnet-counters` 未跑，只能说“2 分钟不增长、无泄漏”，无法区分 `.NET + WinForms` 基线与索引/日志缓存。要做内存优化需先允许提权采集。

#### 二、数据库（目标=订单相关代码）

结论：**该模块在本仓库不存在**。全仓（含 tests/tools）`grep 'SqlConnection|SqlCommand|SQLite|EntityFrameworkCore|DbConnection|OleDb|LiteDB|Dapper|IDbConnection|ConnectionString'` → **0 命中**；`grep '订单|Order|Purchase|Payment|Cart|Checkout|Invoice'` 只命中 3 处 LINQ `OrderBy(x => x.Id)`（`GuardEngine.cs:594`、`ShadowStore.cs:497`、`SteamWorkshop.cs:155`），**无订单/支付/购物车域代码**。
因此本节按**数据持久化层**审查：项目用 3 个 JSON 文件充当存储（`config.json` / `state.json` / `index.json`），**确认 4 项 / 疑似 1 项 / 未知 1 项**。

##### 高危（必做）

1. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:151-155` + `:176-180` + `:493-507` — 索引每变更一次就**全量重写**整个 `index.json`
   原因：`Build` 在 `_indexLock` 内加一条后立刻 `SaveIndexLocked()`，`Remove` 同理；`SaveIndexLocked` 是“全量序列化 + 写 .tmp + rename”（270,225 B / 1085 条，实测 1.499 ms/次）。`GuardEngine.ReconcileCore`(`:629-649`) **逐张**调 `Build` → 首次安装/大规模重建等于 N 次全量重写。
   建议：加脏标记 + 批量落盘（对账循环结束 / 每 N 条 / 1 s 节流），`Build/Remove` 只置 `_indexDirty`。
   预期收益：冷启建 1085 张时省 1084 次全量写 ≈ **1.76 s CPU + 约 146 MB 冗余写**（按索引线性增长推算）；稳态（不建不删）零影响。
   验证方式：ProcMon 数 `index.json` 写入次数，或阶段二加临时计数；对比一次全量重建总耗时。

##### 中危（建议做）

1. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:38-43` + `src/WallpaperGuard.Core/ShadowStore.cs:7-15` — 持久化格式**无 schema 版本字段**
   原因：`GuardState` 只有 `LogPath/Offset/CreationTimeUtcTicks/SavedUtc`，`ShadowEntry` 只有 6 个字段，两个文件都没有 `Version`；将来改字段语义（比如 ticks 换成别的基准）时旧文件会被**静默反序列化成默认值**，表现为“状态丢失”而非报错。`grep 'SchemaVersion|"version"'` → 0 命中。
   建议：加一个 `SchemaVersion` 字段 + 读时校验，不认识就按损坏处理（改名 `.bad-*`）。
   预期收益：避免未来升级时的静默数据错误；当前无性能收益。
   验证方式：手改 state.json 塞 `SchemaVersion: 99`，确认走损坏分支并 WARN。

2. [确认] `src/WallpaperGuard.App/Program.cs:8` + `:13` — 单实例互斥量用 `Local\WallpaperGuard.SingleInstance`
   原因：`Local\` 是**每登录会话**命名空间。同一台机器上换用户登录 / 多用户 RDP 时，两个会话各持一把锁、同时操作**同一份** `%APPDATA%\WallpaperGuard\`（state.json / index.json / 日志），互相覆盖——正是上面“无事务、无锁”的 JSON 存储最怕的场景。代码侧无文件锁、无 PID 校验。
   建议：改用 `Global\`（或 `Local\` + 数据目录上的文件锁双保险）。**注意这是行为变更**：改后同机其他用户会话将只唤醒已有实例而不是各自启动，需要用户确认这是期望行为。
   预期收益：消除多会话并发写同一份 JSON 的破坏性风险（数据安全项，非性能项）。
   验证方式：两个会话各启一份，确认第二个只唤醒第一个；再验证 `Global\` 下同一用户重复启动仍正常。

3. [确认] `src/WallpaperGuard.Core/AppConfig.cs:99-102`、`src/WallpaperGuard.Core/ShadowStore.cs:479-490`、`src/WallpaperGuard.Core/GuardEngine.cs:72` — 损坏恢复一律“改名 `.bad-*` 当空”
   原因：三处 `catch` 都只改名然后用空数据继续，无校验和、无备份副本。`index.json` 丢失后 `_index` 为空，下一次对账会把 1085 张影子全部按 `entry == null`（`GuardEngine.cs:634-636`）判为需要重建 → **又触发 1085 次全量索引重写**（与上一高危叠加）。
   建议：索引写盘时同时留一份 `.bak`；损坏时先试 `.bak`，失败再当空。
   预期收益：索引损坏后避免全量重建（小时级 IO + 全量硬链接重建）。
   验证方式：手工截断 index.json，确认从 `.bak` 恢复且不触发全量 Build。

##### 疑似

1. [疑似] `src/WallpaperGuard.Core/AppConfig.cs:168-177` + `src/WallpaperGuard.Core/GuardEngine.cs:88-92` + `src/WallpaperGuard.Core/ShadowStore.cs:493-507` — 三处写盘都是 `WriteAllText(tmp)` + `File.Move(..., true)`，**无 `Flush(true)`/`WriteThrough`**（`grep 'Flush\('` 全仓仅 `WorkshopLog.cs:100` 的读流）
   原因：`File.WriteAllText` 只保证内容进了 OS 缓存，`File.Move` 是元数据操作。正常进程崩溃安全（读者看到的是旧文件或新文件），但**掉电/硬复位**时可能得到“元数据已提交、内容未落盘”的空/截断文件。影响面：offset 丢失 = 重读日志（幂等，无数据损失）；index 丢失 = 见上一条。
   建议：不必给每次写都加 fsync（每 2 s 一次会显著伤性能）；先做“state 不空转写”，再对 index 的批量落盘加一次 `Flush(true)`。
   预期收益：把“掉电丢索引”的窗口从每次变更缩到一次落盘；成本是每批一次 fsync（< 5 ms）。
   验证方式：难以在本机复现掉电；改为代码审查 + 单测里确认 `Flush(true)` 被调用。

##### 未知

1. **真实下架/取消订阅触发备份时的写入完整性未测**：从未在真实库执行删除事件（安全约束），备份与索引更新的并发表现只能靠 P2/P4 沙箱等价测试推断。

#### 三、IO 网络（目标=整个项目）

结论：**项目零网络**。全仓 `grep 'HttpClient|WebRequest|WebClient|Socket|TcpClient|Dns\.|Uri\(|https?://|System\.Net'` → **0 命中**；唯一“外部进程”调用是 `src/WallpaperGuard.App/ShellLauncher.cs:12-16` 的 `Process.Start(explorer.exe)`。全部 IO 都是本地文件（Core 内 130 处 `File/Directory/FileInfo/FileStream` 命中），**确认 10 项 / 未知 1 项**。

##### 高危（必做）

1. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:450-451` + `src/WallpaperGuard.Core/WorkshopLog.cs:97-111` — 每 2 s 至少 3 次文件元数据查询 + 1 次句柄开关，**空转也不省**
   原因与收益同第一节高危 1（跨维度同一条）：`ReadFrom` 的提前返回在 `new FileStream` 之后，空转时白开一次句柄。
   建议：`FileInfo` 一次取长 + 建时，`ReadFrom` 先比 size 再开流。
   验证方式：ProcMon 观察空转 60 s 内对 `workshop_log.txt` 的 CreateFile 次数，期望从 30 次降到 0。

2. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:501-503` + `:82-98` — 每 2 s 一次 170 B 的“写 tmp + rename”，**43,200 次/天**（跨维度同第一节高危 2）
   原因/建议/收益同上。IO 视角补充：每次是 2 个元数据操作 + 1 次内容写，即使 170 B 也会在 SSD 上留下写放大。
   验证方式：`fsutil` 或 ProcMon 统计 24 h 内 state.json 的写入次数。

3. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:151-155` + `:493-507` — `index.json` 全量重写（跨维度同第二节高危 1）
   原因/建议/收益同上。IO 视角补充：单次 270 KB 写 + rename = 1.499 ms，冷启 1085 张 ≈ 1084 次 ≈ **1.76 s 纯 IO 与 146 MB 冗余写**。
   验证方式：同第二节。

##### 中危（建议做）

1. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:393-436`（`:418`）+ `:352-373`（`:364`）— **每个文件被 stat 两次**
   原因：`EnumerateFilesSafe` 对每个条目 `File.GetAttributes(entry)` 判目录/重解析点，`MeasureTree` 又对同一文件 `new FileInfo(file).Length`。影子 18,498 文件 → **36,996 次 stat**，实测 0.0753 ms/文件。
   建议：walker 直接返回 `(path, size)`（`FileSystemEnumerable` + `FileSystemEntry.Length`，或 `DirectoryInfo.EnumerateFiles(AllDirectories)` 用一次 `FileInfo`），`MeasureTree` 只累加。
   预期收益：体检/备份统计的 stat 次数减半（18,498 → 由两次变一次），启动体检 1345 ms 里约 **0.7 s** 属此项。
   验证方式：同一影子根对比改造前后 `InspectHealth` 耗时与 ProcMon 的 QueryBasicInformation 计数。

2. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:113-133`（`:121`）— 建影子时**每个文件都调一次 `Directory.CreateDirectory(parent)`**
   原因：`Build` 逐文件 `Path.GetRelativePath` → `Path.Combine(temp, relative)` → `Directory.CreateDirectory(parent)` → `CreateLinkWithRetry`。实测“目录已存在”的 `mkdir` 仍要 **0.0553 ms/op**；1085 张 × 平均 17 文件 ≈ 18,500 次 ≈ **1.0 s**，绝大多数是重复创建同一批目录。
   建议：只对**目录发生变化**的条目建目录（比较上一次的 `Path.GetDirectoryName`），或直接 `EnumerateFiles` 后按目录分组处理。
   预期收益：冷启建影子省 ~1 s 系统调用；稳态（不建）无影响。
   验证方式：隔离夹具建 100 张影子，对比改造前后 `Build` 总耗时与 ProcMon 的 CreateFile(dir) 计数。

3. [确认] `src/WallpaperGuard.Core/PathUtil.cs:62-70` — `ReadAllTextLimited` 先 `new FileInfo` 再 `File.ReadAllText`，**同一文件两次打开**
   原因：先 stat 判存在与长度（`:64-68`），再整读（`:69`）。调用点：`AppConfig`(`:77`，4 MB)、`StateStore`(`GuardEngine.cs:65`，4 MB)、`LoadIndex`(`ShadowStore.cs:469`，16 MB)、`ReadInstalledItems`(`SteamWorkshop.cs:69-85`，4 MB)、`ReadTitle`(`SteamWorkshop.cs:103-125`，4 MB)。
   建议：改成 `using var fs = File.OpenRead()` + 先读 `fs.Length` 判上限 + 一次读完；或对小文件直接 `File.ReadAllText` 后按 `Length` 校验。
   预期收益：每个文件少一次 open/close（≈ 0.05 ms）；对账时 ACF 有几十个、收益按数量累加，属“顺手做”。
   验证方式：ProcMon 数 `ReadAllText` 路径上的 CreateFile 次数（应减半）。

4. [确认] `src/WallpaperGuard.Core/Logger.cs:23-40` — 每行日志一次 `File.AppendAllText`（开/关句柄、无缓冲）（跨维度同第一节中危 2）；`src/WallpaperGuard.App/CleanupForm.cs:230-261` 在 UI 线程同步扫备份（同第一节中危 3）。

##### 低危（可选）

1. [确认] `src/WallpaperGuard.Core/SteamWorkshop.cs:155` — `result.Values.OrderBy(x => x.Id).ToList()` 的排序结果无人依赖（`RefreshIndex` `GuardEngine.cs:960-964` 直接塞字典）。删掉即可，1085 项约 0.1 ms。
2. [确认] `src/WallpaperGuard.Core/BackupCleaner.cs:199` + `:207` — 对每个备份目录先 `File.GetAttributes`（判重解析点）再 `MeasureTree`（内部又对每个文件 `GetAttributes`），同样是双重元数据查询；备份只有 42 目录/359 文件，当前 33.5 ms，可不动。
3. [确认] `src/WallpaperGuard.Core/KeyValues.cs:15-21` + `:59-120` — 把整份 ACF（377,828 B / 16,295 行）分词成 `List<string>` 再建树。只在 `RefreshIndex`（启动对账 + 手动对账）跑，量级 10–30 ms；不值得改，除非对账频率提高。

##### 未知

1. **冷启全量建 1085 张影子的真实耗时未测**：会写 54 GB 硬链接，真实库受“只读”约束不能执行。中危 3（index 全量重写）与中危 1（mkdir）的收益都是按微基准 × 次数**推算**，不是端到端实测。

#### 合并优化计划（按收益/成本排序）

- [x] 第一步：**state.json 脏检查**（2026-12-05 阶段二已完成：60 s 内 0 次写入）（一-高危 2 / 二 / 三 同一条，7 行以内）——`PollOnceAsync` 只在 `_offset` 或 `_logCreationTicks` 变化时 `SaveState()`；改完复测 60 s 内 mtime 变化次数（期望 0）。
- [x] 第二步：**合并日志探测的 3 次 stat 并让 `ReadFrom` 先比 size**（2026-12-05 阶段二已完成，见下方执行记录）（一-高危 1 / 三-高危 1）——`GetLogLength` 与 `GetLogCreationTicks` 合成一次 `FileInfo`；`WorkshopLogReader.ReadFrom` 在 `offset == length` 时**不开流**直接返回；改完复测空转 CPU（期望 0.078 % → ≤0.01 %）。
- [x] 第三步：**index.json 批量化落盘 + `.bak` 回退**（2026-12-05 第三轮已完成，见下方「第三轮执行记录」）（二-高危 1 / 三-高危 3）——`ShadowStore.BeginIndexBatch()` + 脏标记，`ReconcileCore` 整轮包住；`SaveIndexLocked` 用 `File.Replace` 顺手留一份 `index.json.bak`，损坏时优先回退。实测 300 张：建影子 2433.1 ms → **907.9 ms（2.68×）**，写入次数 200 → **2**。
- [x] 第四步：**`ProtectedCount` 改用索引计数、`ShadowIds()` 移出 `_statusGate`**（2026-12-05 阶段二已完成：`ShadowStore.IndexedCount`）（一-高危 3）——`GuardStatus` 构造不再做 IO；对账批量失败合并成一次刷新。
- [x] 第五步：**体检移出启动关键路径**（2026-12-05 阶段二已完成：`ScheduleHealthScan()` 后台单飞）（一-高危 4）——对账结束先切“监控中”，后台体检再刷状态；复测「对账中→监控中」。
- [x] 第六步：**`MeasureTree` 单次 stat**（三-中危 1）+ **`ReadAllTextLimited` 一次打开**（三-中危 3）（2026-12-05 第三轮已完成）——`EnumerateFilesSafe` 改为 yield `FileInfo`，一次 stat 同时拿到属性与长度；`ReadAllTextLimited` 一次开流读完。实测：真实影子根体检 1345.63 ms → **1083.5–1170.9 ms**（4 次中位 ≈1100 ms）。
- [x] 第七步：**`Build` 目录去重创建**（三-中危 2）（2026-12-05 第三轮已完成）——`Build` 只在父目录变化时 `CreateDirectory`（同目录文件共用一个父目录）。
- [x] 第八步：**单实例改 `Global\`**（2026-12-05 第五轮已完成，用户 m00753 明确授权，见下方「第五轮执行记录」）（二-中危 2）——同机换用户登录 / 同用户多会话不再各跑一份；拿不到 `Global\` 时自动退回 `Local\` 并写 WARN，行为与旧版一致。
- [x] **一-中危 1/2/3/4/5 已全部收口（2026-12-05 第四轮，v1.1.20，见下方「第四轮执行记录」）；第八步已收口（2026-12-05 第五轮，v1.1.21）**；二-中危 1、低危与 3 条未知项**仍未动**。

> 阶段二纪律（PERF.md）：只改高危文件，**每改完一个文件跑一次自检**，并记录优化前后的实测数值；阶段三走 CHECK.md 验收。

### PERF.md 阶段二 · 高危优化执行记录（2026-12-05）

> 范围：**只动三份高危文件**——`src/WallpaperGuard.Core/GuardEngine.cs`、`src/WallpaperGuard.Core/WorkshopLog.cs`、`src/WallpaperGuard.Core/ShadowStore.cs`。
> 纪律：每改完一个文件立刻 `dotnet build` + `SelfTest --phase all`，任何一次不绿就回滚该文件；**六次改动六次全绿**（0 警告 0 错误 / 468 项 / 0 失败 / 退出码 0）。最终改动范围经 mtime 复核：仓库内只有上述三个 .cs 被写过（外加本文件）。

#### 改了什么（6 处，对应报告里的 4 条高危）

| # | 报告条目 | 文件（改动后行号） | 做法 |
|---|---|---|---|
| 1 | 一/三-高危 1：每 tick 3 次 stat + 1 次开句柄 | `src/WallpaperGuard.Core/WorkshopLog.cs:94-115` | `ReadFrom` 先 `new FileInfo(path).Length`，**没有新内容就直接返回、完全不开 `FileStream`**；开流后再用 `stream.Length` 复核一次（stat 与 open 之间可能被 Steam 截断），`offset > length` 仍走原来的 reset 分支；`FileNotFoundException` 返回不带事件的 `LogReadResult`。`MaxReadBytes`(8 MB)/`LastReadTruncated`/`SkippedOversizeLines`/末行半行不推进等既有边界一律未动。 |
| 2 | 一/三-高危 1：两个独立 stat 合并 | `src/WallpaperGuard.Core/GuardEngine.cs:1078-1098` | 删掉 `GetLogLength()` 与 `GetLogCreationTicks()`，合并为 `private (long Length, long Ticks) ProbeLog()`——一次 `File.Exists` + 一次 `new FileInfo` 同时取 `info.Length` 与 `info.CreationTimeUtc.Ticks`（异常返回 `(0, 0)`）。调用点 `GuardEngine.cs:451`（`PollOnceAsync`）与 `:1013`（`EnsurePrimed`）改为 `var (length, ticks) = ProbeLog();`。 |
| 3 | 一/三-高危 2：每 2 s 无条件写 state.json | `src/WallpaperGuard.Core/GuardEngine.cs:503-508` | `PollOnceAsync` 尾部加脏检查：`var offsetChanged = result.NextOffset != _offset;` / `var ticksChanged = ticks != _logCreationTicks;`，**只有二者之一为真才 `SaveState()`**。读到事件时 offset 必然推进，所以不会漏存。 |
| 4 | 一-高危 3：`UpdateStatus` 锁内枚举影子根 | `src/WallpaperGuard.Core/ShadowStore.cs:83-90` + `src/WallpaperGuard.Core/GuardEngine.cs:1187` | `ShadowStore` 新增 `public int IndexedCount { get { lock (_indexLock) return _index.Count; } }`；`UpdateStatus` 里 `_shadows.ShadowIds().Count` 换成 `_shadows.IndexedCount`，**`_statusGate` 内不再做磁盘 IO**。`ShadowIds()` 保留（对账反查孤儿、`InspectHealth` 反查 Untracked 仍要用）。 |
| 5 | 一-高危 4：体检占启动对账 76 % | `src/WallpaperGuard.Core/GuardEngine.cs:1100-1136` + `:676` | 新增 `_healthScanning`(`:136`) 与 `ScheduleHealthScan()`：`Interlocked.Exchange` 单飞 → `Task.Run` 里 `_shadows.InspectHealth(token)` → 写 `_shadowHealth` → 不干净才 Warn → `UpdateStatus(Status.Phase)` 让 UI 下一拍看到结果。`ReconcileCore` 尾部（`:674-676`）改成 `RefreshEnvironment(includeHealth: false)` + 切「监控中」+ `ScheduleHealthScan()`，**不再同步体检**。`RefreshEnvironment(includeHealth: true)` 的同步分支保留（构造函数与手动刷新仍可用）。 |
| 6 | 第 5 条的收尾防呆 | `src/WallpaperGuard.Core/GuardEngine.cs:1133-1135` | `Task.Run(代理)` **不传 token**：任务若在开跑前就被取消，委托根本不执行，`finally` 里的 `Interlocked.Exchange(ref _healthScanning, 0)` 也就不会跑，之后所有体检会被永久挡在门外。取消交给 `InspectHealth(token)` 自己在循环里观察。 |

#### 优化前后实测（Release，探针 `.test-temp/perf-after/probe`，走真实影子/备份根，只读）

| 指标 | 优化前 | 优化后 | 说明 |
|---|---|---|---|
| 空转 `state.json` 写入（64.8 s，PollSeconds=2） | 每 ~2.0 s 一次（20 s 内 10 次，即 **43,200 次/天**） | **0 次** | 脏检查生效；同轮 `cpuSec=0.0156`、`cpuPct=0.024 %` |
| 空转单次 `ReadFrom` | 开一次 `FileStream`（0.10 ms 量级） | **0.03041 ms，不开流** | 只做一次 `FileInfo.Length` 比较 |
| 日志探测（Length + CreationTimeUtc） | 两次独立 stat = 0.02946 ms | **一次 ProbeLog = 0.01761 ms** | 单次 stat 基准 0.01473 ms |
| `GuardStatus.ProtectedCount` 取值 | `ShadowIds()` 平均 **0.4961 ms**（1085 张，`EnumerateDirectories`+`TryParse`+`Sort`） | `IndexedCount` 平均 **0.00005 ms** | **约 9,900×**；且不再占用 `_statusGate` |
| 对账尾部关键路径 | `BackupInventory.Scan` 44.09 ms + `DiskSpaceProbe.Check` 1.18 ms + `InspectHealth` **1807.26 ms** = **1852.53 ms** | 只剩 44.09 + 1.18 = **45.27 ms** | **省 1807.26 ms**；体检改后台单飞，结果晚几百毫秒到 UI |
| 体检自身耗时 | 1345.63 ms（启动当次，Node 复刻）/ 1745.86 ms（探针） | **1821.23 ms（后台跑，不占关键路径）** | 1085 张全 Healthy；耗时本身没变，只是不再挡「监控中」 |

> 结论：报告里 4 条高危（对应合并计划第二、三、四、五步）**全部命中预期**——空转 CPU 的 0.078 % 基本归零、state.json 从 43,200 次/天降到 0、`UpdateStatus` 的 1085 项目录枚举消失、启动对账关键路径从 1.85 s 降到 45 ms。

#### 门禁

- `dotnet build tests/WallpaperGuard.SelfTest/...` + `dotnet build src/WallpaperGuard.App/...`：**0 警告 0 错误**。
- `SelfTest --phase all`：**468 项 / 失败 0 项 / 退出码 0**（与改动前基线完全一致，未新增也未删断言）。
- 未改 UI、未改文案、未改配置格式 → 本轮不跑 96/144 截图。
- 未 publish、未部署：`D:\WallpaperGuard\app` 仍是 1.1.17.0（PID 12624），等阶段三验收后再决定是否发版。

#### 文档同步（CHECK 验收阻塞项修复）

- 阶段二把 `GuardEngine.cs` / `ShadowStore.cs` / `WorkshopLog.cs` 的行号整体推移，导致 `AGENTS.md`、本文件第 4 节快速定位表、`HANDOFF.md` 里 30 余处 `文件:行号` 全部过期。已按 `grep` 实测值逐条重映射（`InspectHealth`→318、`RefreshEnvironment`→1142、`PollOnceAsync`→437、`UpdateStatus`→1164、`ScheduleHealthScan`→1100、`IndexedCount`→83、`ProbeLog`→1078、`RunP13`→1343、`RunP14`→1569 等），**源码零改动**。
- 语义同步：「对账时含体检」全部改成「对账切『监控中』之后由 `ScheduleHealthScan` 后台单飞跑一次」；`ProtectedCount` 明确为 `ShadowStore.IndexedCount`，并注明不许改回 `ShadowIds().Count`。
- 改完复跑门禁：App + SelfTest **0 警告 0 错误**，`--phase all` **468 项 / 失败 0 / 退出码 0**。

#### 未做（留给后续）

- 合并计划**第一步（`index.json` 批量化落盘）**未做：改动面最大且要在`ShadowStore`里引入脏标记 + 节流，报告里也标注"收益最大、风险最大"，本轮按"只改高危文件里能独立验证的那几条"克制处理，单列为下一步。**（2026-12-05 第三轮已补做，见下节）**
- 中危 1-5、低危、3 条未知项**一律未动**。

### PERF.md 阶段二 · 第三轮执行记录（2026-12-05）

> 范围：合并计划第三步（`index.json` 批量化 + `.bak` 回退）、第六步（单次 stat）、第七步（`Build` 目录去重）。
> 纪律同前：每批改完跑 `dotnet build`（App + SelfTest）+ `SelfTest --phase all`，不绿即回滚。

#### 改了什么（4 处）

| # | 报告条目 | 文件（改动后行号） | 做法 |
|---|---|---|---|
| 1 | 二-高危 1 / 三-高危 3 | `src/WallpaperGuard.Core/ShadowStore.cs:50-155`（`BeginIndexBatch` 103 / `MarkIndexDirtyLocked` 105 / `EndIndexBatch` 116 / `IndexBatchScope` 138）、`GuardEngine.cs:583` | 新增 `BeginIndexBatch()` + `MarkIndexDirtyLocked()` / `EndIndexBatch()` / `IndexBatchScope`；`Build`/`Remove`/`RemoveIndex` 三处由 `SaveIndexLocked()` 改 `MarkIndexDirtyLocked()`；`ReconcileCore` 用 `using var indexBatch = _shadows.BeginIndexBatch();` 包住整轮对账 |
| 2 | 二-中危 3 | `ShadowStore.cs:613`（`SaveIndexLocked`）、`:553`（`LoadIndex`）/`:584`（`TryLoadBackupIndex`）/`:604`（`LoadEntries`） | 写成功时用 `File.Replace(tmp, _indexPath, _indexBackupPath)` 顺手留 `index.json.bak`（不复制内容）；`LoadIndex` 解析失败改名 `.bad-*` 后**优先从 `.bak` 回退**，`.bak` 也没有才按空索引重建 |
| 3 | 三-中危 1 | `ShadowStore.cs:483`（`EnumerateFilesSafe`）、`:437`（`MeasureTree`）、`:173`（`Build`）、`:529`（`CopyDirectory`） | 遍历器由 `IEnumerable<string>` 改为 `IEnumerable<FileInfo>`，一次 stat 同时拿到 `Attributes` 与 `Length`；`Build`/`MeasureTree`/`CopyDirectory` 全部改吃 `FileInfo` |
| 4 | 三-中危 3 + 三-中危 2 | `src/WallpaperGuard.Core/PathUtil.cs:64`（`ReadAllTextLimited`）、`ShadowStore.cs:195-225`（`Build` 父目录去重） | `ReadAllTextLimited` 由「`FileInfo` stat + `File.ReadAllText`」改为「一次开流读完（`FileShare.ReadWrite\|Delete`，短读按实际字节）；`Build` 只在父目录变化时 `CreateDirectory` |

设计取舍：批量作用域只在 `ReconcileCore` 内，**事件路径的单条增删仍立即落盘**（行为不变）；对账途中被强杀最多丢本轮未落盘条目，下次对账按磁盘反查重建（多一次硬链接，不丢内容）。

#### 实测（优化前后）

| 指标 | 优化前 | 优化后 | 说明 |
|---|---|---|---|
| 建 300 张影子总耗时 | 2433.1 ms | **907.9 ms** | 探针 `.test-temp/perf-idx`，同一目录同源文件，收益 2.68× |
| 建 100 张时 `index.json` 写入次数（FileSystemWatcher 实测） | 200 次 | **2 次** | 优化后 = 1 次 `index.json` + 1 次 `index.json.bak` |
| 真实影子根 `InspectHealth`（1085 张 / 18,498 文件） | 1345.63 ms | **1083.5 / 1091.6 / 1113.6 / 1170.9 ms** | 4 次取样，中位 ≈1100 ms（省约 20%） |
| 真实备份根 `BackupInventory.Scan`（41 张 / 350 文件 / 3.55 GB） | 33.5 ms | **19.3 / 19.7 / 24.6 ms** | 3 次取样 |
| `.bak` 回退 | 无 | 损坏后从 `.bak` 恢复，仅缺最后一条未落盘 | 新增断言覆盖 |

#### 门禁

- `dotnet build src/WallpaperGuard.App/...` + `dotnet build tests/WallpaperGuard.SelfTest/...`：**0 警告 0 错误**。
- `SelfTest --phase all`：**483 项 / 失败 0 项 / 退出码 0**（v1.1.18 基线 468，本轮新增 15 项：`.bak` 回退 4 项 + `RunP4IndexBatch` 批量作用域 11 项）。
- 未改 UI / 文案 / 配置格式 → 不跑 96 / 144 截图。
- **已 publish 为 1.1.19.0 并部署**（2026-12-05 18:27，用户 m01347「部署」授权）：`dist\WallpaperGuard.exe` 533,504 B、图标 32x32，dll `421D106C2C162261` / Core `4D0D7B7B1A0A5226`；旧版 1.1.18.0 整份备份 `app.bak-v1118`（7 文件），覆盖后重启 **PID 36248**，日志 WARN/ERROR **0**，真实配置哈希前后同为 `22B4BDD7D5E0996B`（脚本 `.test-temp/deploy-v1119.ps1` / `.log`）。
- 部署后 60 秒空转复测：CPU 增量 **0 秒**、`state.json` mtime **未变化**（第三轮没碰轮询路径，与 v1.1.18 持平）、句柄 325→323、工作集 86.4 MB、私有 42.3 MB。

#### 未做（留给后续）

- 第八步单实例改 `Global\` **需用户先确认行为**（同机多用户是否各跑一份），本轮不动。**（2026-12-05 第五轮已获用户 m00753 授权并补做，见下节）**
- 其余中危（一-中危 1/2/3/4/5、二-中危 1）、低危、3 条未知项**未动**。**（2026-12-05 第四轮已补做一-中危 1/2/3/4/5，见下节）**

### PERF 中危收口 · 第四轮执行记录（2026-12-05，v1.1.20）

> 范围：第 7 节「中危（建议做）」一-中危 1/2/3/4/5。**第八步（`Global\` 互斥量）属行为契约变更，未动**（第五轮已补做）；二-中危 1、低危、3 条未知项未动。
> 纪律同前：每批改完 `dotnet build`（Core + App + SelfTest）+ `SelfTest --phase all`，不绿即回滚。

#### 改了什么（5 条）

| # | 报告条目 | 文件（改动后行号） | 做法 |
|---|---|---|---|
| 1 | 一-中危 1：备份成功后全量重扫备份根 | `src/WallpaperGuard.Core/BackupInventory.cs:23`（新增 `AddItem`）、`src/WallpaperGuard.Core/GuardEngine.cs:1155`（`RefreshEnvironment` 新增 `uint? addedBackupId = null`）、`:782`（备份成功分支传 `addedBackupId: id`） | 备份成功后只 `MeasureTree` 这一张新目录，用 `AddItem` 累加到既有快照上；对账尾 `:682` 与清理后 `:407` 仍走整份 `Scan` 纠正误差。 |
| 2 | 一-中危 2：Logger 每行开关文件句柄 | `src/WallpaperGuard.Core/Logger.cs` 全文 | **实测后回退**：改成常驻 `StreamWriter`（`FileShare.ReadWrite \| FileShare.Delete` + 每行 Flush）后，`SelfTest --phase all` 的 `RunP0` 立刻崩在 `File.ReadAllText(logFile)`（`System.IO.IOException: The process cannot access the file ... because it is being used by another process.`）——运行期间谁都读不到日志。保留逐行 `File.AppendAllText`，只把类型改成 `IDisposable`（`Dispose` 内为空）让调用方用 `using` 表达作用域。 |
| 3 | 一-中危 3：清理窗口在 UI 线程同步扫备份 | `src/WallpaperGuard.App/CleanupForm.cs:236`（`LoadItems` → `async Task LoadItemsAsync`）、`:39`（构造函数 `_ = LoadItemsAsync()`）、`:219`/`:414`（刷新按钮与删后重扫）、`src/WallpaperGuard.Core/DashboardText.cs` 新增 `CleanupLoading = "正在统计备份…"` | 统计搬到 `await Task.Run(() => _engine.ListBackups())`，窗口立刻可见；统计期间状态栏显示「正在统计备份…」、四个按钮 `SetBusy(true)` 禁用；回 UI 线程填表后按 `_result` 回填清理结果或失败提示。`_loading` 仍挡 `ItemChecked` 重入。 |
| 4 | 一-中危 4：`UpdateStatus` 无脏检查 | `src/WallpaperGuard.App/DashboardForm.cs:617`（`UpdateStatus`）、新增 :697 `SetText` / :703 `SetVisible` / :709 `SetFore` / :715 `SetRowHeight` / :721 `SetTip`、字段 `_tips`(:25) | 所有赋值先比当前值：文本/可见性/前景色/行高逐项短路；`ToolTip` 没有廉价读取接口，用 `Dictionary<Control,string>` 记上次文案。`StatusPill.SetStatus`(:348-355) 与 `PathRow.SetHint`(:616-620) 本就有等价短路，未改。 |
| 5 | 一-中危 5：判断“备份已存在”时逐文件 `MeasureDirectory` | `src/WallpaperGuard.Core/ShadowStore.cs:440`（新增 `HasAnyFile`）、`src/WallpaperGuard.Core/GuardEngine.cs:628` | `HasAnyFile` 复用既有 `EnumerateFilesSafe` 迭代器，找到第一个文件就返回，**不再把整个备份目录 stat 完**。 |

#### 为什么（取舍）

- **增量累加的误差是有界的**：`AddItem` 只加不减，如果外部（用户手删、回收站清理之外的路径）动了备份根，张数/字节数会短暂偏高；下一次对账尾的整份 `Scan`（`:682`）会覆盖回真实值。相比每次备份都付 33–69 ms（备份根 3.4 GB / 350 文件实测），这个偏高的窗口可以接受。
- **中危 2 的收益不足以抵消代价**：单行 0.171 ms，稳态日志量 12-05 全天仅 1,201 B，属“防患”；而常驻句柄直接毁掉“运行期间可读日志”这个排障前提（自检也依赖它）。**这条以后不要再翻案**，除非改成“写入走常驻句柄 + 读取方用 `FileShare.ReadWrite`”的完整方案。
- **清理窗口的异步化不改语义**：列表数据来源、排序、列宽、勾选逻辑、三重校验与回收站实测全部未动，只是把统计挪出 UI 线程；统计期间禁用按钮，避免拿旧列表点删除。
- **脏检查只在状态变化时触发**（全项目 0 个周期 Timer），所以「最近更新 xx 前」不会自动跳秒——这是既有行为，不是本轮引入的回归。

#### 门禁

- `dotnet build` Core + App + SelfTest：**0 警告 0 错误**。
- `SelfTest --phase all`：**502 项 / 失败 0 项 / 退出码 0**（v1.1.19 基线 483，本轮新增 19 项：`RunP2` 的 `ShadowStore.HasAnyFile` 4 项、`RunP4` 的 `BackupInventory.AddItem` 纯函数 10 项、`RunP4Events` 的引擎端到端增量累加 5 项）。
- UI 改动 → 跑 96 / 144 两档：主界面 **918x727 / 1277x998**（与既有基准一致），清理窗口 **778x587 / 1081x802**（41 张 · 3.31 GB，列头与页脚按钮完整、无裁剪、无蓝线）。
- 已 publish 为 **1.1.20.0**（533,504 B、图标 32x32、dll `02AD3C25879241A5` / Core `4B3F222A2BF95191`）；**未部署**——覆盖安装位需用户在聊天里说「部署」。

### PERF 第八步 · 第五轮执行记录（2026-12-05，v1.1.21）

> 范围：合并计划第八步——**单实例互斥量 `Local\` → `Global\`**（二-中危 2）。用户 m00753 明确授权「第八步 Global\ 互斥量 做这个」，此前一直标注的「需用户先确认行为」到此解除。
> 纪律同前：改完 `dotnet build`（Core + App + SelfTest）+ `SelfTest --phase all` + 单实例端到端冒烟，不绿即回滚。

#### 改了什么（3 处 + 1 组断言）

| # | 报告条目 | 文件（改动后行号） | 做法 |
|---|---|---|---|
| 1 | 二-中危 2：单实例只在登录会话内唯一 | 新增 `src/WallpaperGuard.App/SingleInstanceGuard.cs`（57 行） | 常量 `GlobalScope`/`LocalScope`/`MutexLeaf`/`EventLeaf`；纯函数 `ComposeName`/`MutexName`/`EventName`；`Acquire(factory, out mutex, out createdNew, out fallback)` 先试 `Global\`、catch 后退回 `Local\` 并把 `FallbackWarning(...)` 交回调用方；`MutexFactory` 委托让自检注入「Global 抛异常」的分支而不去碰系统全局命名对象。 |
| 2 | 同上 | `src/WallpaperGuard.App/Program.cs:8-21`（原 `:8` 常量与 `:13` `new Mutex`）、`:59-61`（回退 WARN）、`:97`（`CreateListener(scope)`） | `var scope = SingleInstanceGuard.Acquire(out var mutex, out var createdNew, out var scopeFallback);` + `using var _mutexOwner = mutex;`；早退分支改 `ShowDashboardSignal.RequestShow(scope)`；回退告警在 `logger.Info("WallpaperGuard 启动")` 之后写一条 WARN。 |
| 3 | 同上 | `src/WallpaperGuard.App/ShowDashboardSignal.cs:12-16`、`:18-20` | `EventName` 常量改为按 scope 拼；`CreateListener(string scope)` / `RequestShow(string scope)` 跟随改签名——**事件名必须与互斥量同 scope**，否则第二个实例唤醒不到第一个。 |
| 4 | 自检 | `tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj:22`、`Program.cs` 的 `Main` 分派 + 新增 `RunP15` | `<Compile Include>` 链入 `SingleInstanceGuard.cs`；新增 `--phase p15`，18 项断言。 |

#### 为什么（取舍）

- **`Local\` 的名字空间按登录会话隔离**：同一台机器换用户登录、或同用户开多个会话时，每个会话都能拿到自己的「单实例」锁——于是两份 `GuardEngine` 同时写 `state.json`、`index.json`、同一份日志，还会争抢同一批硬链接的建立与备份。`Global\` 才是全机唯一。
- **但拿不到全局锁不能让程序起不来**：其他用户会话已持有该互斥量且默认 DACL 不允许访问时，`new Mutex(true, @"Global\...", out _)` 会抛 `UnauthorizedAccessException`；缺 `SeCreateGlobalPrivilege` 的受限环境同样如此。此时退回 `Local\` 并写 WARN，**行为与 v1.1.20 完全一致**——宁可只覆盖单会话，也不要变成「双击没反应」。
- **回退告警必须延后写**：早退分支（第二个实例）在建 logger 之前执行，所以回退文案先存在局部变量里，等 `Logger` 建好再落盘；若第二个实例就把锁拿到（例如第一个实例刚退出），它照样会写这条 WARN。
- **唤醒事件与锁同源**：两者都从同一个 `scope` 派生，杜绝「锁在 Global、事件还在 Local」导致跨会话双击静默无反应。

#### 实测

| 指标 | 结果 | 说明 |
|---|---|---|
| 构建（Core + App + SelfTest） | **0 警告 0 错误** | 2026-12-05 19:25 实测 |
| `SelfTest --phase all` | **520 项 / 失败 0 / 退出码 0** | v1.1.20 基线 502 + `RunP15` 18；日志 `.test-temp/p15-all.log` |
| 单实例端到端冒烟 | 第二个实例**退出码 0 且未建日志文件** | 同一份新构建连起两次（`--smoke-ms 9000 --minimized --skip-startup`）；第一个实例日志走完「启动 → 对账中 → 监控中 → 退出」（19:26:44.651 → 19:26:53.801），第二个实例的 `logsB` 目录里一个文件都没有 |

#### 未做 / 限制

- **跨用户会话的真实验证没做**：本机只有一个登录会话，无法目视「换用户后第二个实例被挡住」。等价证据是 `RunP15` 里对 `MutexName` 前缀的断言 + 同机单实例冒烟；`Global\` 跨会话可见性是 Windows 命名对象的内核语义，不需要程序侧额外证明。
- 二-中危 1、低危与 3 条未知项**仍未动**。

### PERF 复核 · 第六轮执行记录（2026-12-05，v1.1.21 部署位实测）

> 范围：用户 m01015「重新执行 PERF.md，**类型=资源占用，目标=backend**，只核对上一轮报告中的高危项是否已全部消除，输出对比结论」。本轮**只读**，未改任何产品代码。
> 结论：上一轮「一、资源占用（backend）」的 4 条高危 **全部消除** —— **确认 4 项已消除 / 疑似 0 / 未知 0**。
> 证据分三类：改动后源码行号（`git show 563aa98` 对照改前实现）+ 真实安装位空转采样（`D:\WallpaperGuard\app` v1.1.21.0）+ Release 探针（`.test-temp/perf-after/probe`，结论取自热缓存）。

#### 逐条对比

| # | 上一轮高危项 | 现状取证 | 前后实测 | 结论 |
|---|---|---|---|---|
| 1 | 每 tick 3 次 stat + 1 次开句柄 | `src/WallpaperGuard.Core/GuardEngine.cs:1087` `ProbeLog()` 单次 `FileInfo` 同取 Length+Ticks（旧 `GetLogLength`/`GetLogCreationTicks` 已删，`:451` 改调 `ProbeLog`）；`src/WallpaperGuard.Core/WorkshopLog.cs:119` `offset == length` 提前返回，**在 `:122` 的 `new FileStream` 之前**（旧版是开流后才判，见 `git show 563aa98:src/WallpaperGuard.Core/WorkshopLog.cs`） | 探针逐项分解（2000 次）：`FileExists 0.02679` / `FileInfoLen 0.02856` / `FileInfoTicks 0.02895` / `OpenStream 0.06885` ms；整 tick `0.12636 → 0.11285` ms（**−10.7 %**）；空转 `ReadFrom` 不再开流 | 已消除 |
| 2 | 轮询每 2 s 无条件 `SaveState()` | `GuardEngine.cs:501-508` 改为 `offsetChanged \|\| ticksChanged` 才写；`SaveState`(:1072) 本体不含脏检查，门在调用方；`EnsurePrimed`(:1068) 仍写一次（正确） | 空转 600 s：`state.json` mtime 恒为 `2026-12-05T11:32:08.9237439Z`；文件系统观察 60 s 内 0 次写入 → **43,200 次/天 → 0** | 已消除 |
| 3 | `UpdateStatus` 持 `_statusGate` 调 `ShadowIds().Count` | `GuardEngine.cs:1212` 改 `_shadows.IndexedCount`；`ShadowStore.cs:82` `lock (_indexLock) return _index.Count`（O(1)）。`ShadowIds()` 仅剩 3 处调用（`GuardEngine.cs:160` 构造、`:591` 对账、`ShadowStore.cs:424` 体检），**均不在 `_statusGate` 内** | 真实影子根 1085 张：`0.4139 → 0.00005` ms（**8252×**） | 已消除 |
| 4 | 体检全量逐文件 stat 占启动对账 76 % | 三个生产调用点全 `includeHealth: false`（`GuardEngine.cs:407`/`:682`/`:782`）；体检移到 `:1109` `ScheduleHealthScan()`（`Interlocked` 单飞 + `Task.Run` 不传 token） | 对账尾关键路径 `1171.42 → 32.95` ms（省 1138.46 ms）；体检自身 1138.46 ms 转后台；真实安装位「启动 → 监控中」**295 ms** | 已消除 |

#### 总账（真实安装位空转）

| 指标 | 上一轮基线 | 本轮（v1.1.21 部署位） |
|---|---|---|
| 空转 CPU（单核） | 60 s 增量 0.046875 s ≈ **0.078 %** | 600 s 增量 **0.0156 s ≈ 0.0026 %**；300 s 采样为 **0**（低于 `TotalProcessorTime` 15.6 ms 粒度） |
| `state.json` 写入 | 20 s 内 10 次（~2.0 s 一次） | **0 次**（600 s mtime 未变） |
| 句柄 / 线程 / 工作集 | 315–324 / 11–14 抖动，无增长 | 600 s：**464→464 / 11→11 / 101.88→98.8 MB**，无增长 |
| 启动对账关键路径 | 1852.53 ms（含体检） | **45.27 ms**（探针 `tail` 32.95 ms 量级一致） |

门禁复跑：`SelfTest --phase all` → **520 项 / 0 失败 / 退出码 0**（`.test-temp/perf-recheck-selftest.log`）。

#### 口径修正（两处，不掩盖差异）

- 上一轮写「`UpdateStatus` 共 **22** 个调用点」，实测 **24** 个。
- 上一轮「**1.242 ms/轮**」与热态探针 `0.126` ms 不同量级——那一次含首轮 JIT 与冷缓存。因此**高危 1 单独只贡献约 11 %**，空转 CPU 从 0.078 % 归零主要是**高危 2**（不再每 2 s 落盘 + rename）的功劳；两条合流才解释整段降幅。按项拆账时别把收益全记在 #1 上。

#### 复跑方式（只读）

```bash
# 真实安装位空转采样（600 s）
powershell -NoProfile -ExecutionPolicy Bypass -File .test-temp/perf-recheck4.ps1
# 探针逐项分解
TEMP='.test-temp/perf-tmp' .test-temp/perf-after/probe/bin/Release/net8.0-windows/WgPerfProbe.exe decomp
# 探针关键路径
TEMP='.test-temp/perf-tmp' .test-temp/perf-after/probe/bin/Release/net8.0-windows/WgPerfProbe.exe tail
```

---

（以下为历史记录，保留原文）
### 历史 · PERF.md 阶段一 首轮报告（全量 / 整个项目，2026-12-05）

结论：**确认 15 项 / 疑似 2 项 / 未知 3 项**。本轮只读诊断，未改任何代码；基线取自本机真实实例（PID 12624，`D:\WallpaperGuard\app\WallpaperGuard.exe --minimized`，1.1.17.0）与真实库（影子 1085 张 / 18,498 文件 / 54 GB；备份 350 文件 / 3.4 GB）。

**基线实测（只读）**：空转 2 分钟 CPU 冻结在 1.031 s（≈0.078 % 单核）、WS 91.2 MB 且缓慢回落到 91.18 MB、handles 324→315、threads 14→11（**无内存/句柄泄漏**）；`state.json` 170 B 严格每 ~2.0 s 重写一次（10.2 s 内 5 次，8 次采样正文除 `SavedUtc` 外完全相同）；启动对账「对账中→监控中」**2.29 s**。微基准：日志 FileStream 开+读 Length+关 1.242 ms；`File.AppendAllText` 单行 0.171 ms；170 B state 写+rename 0.833 ms；270 KB 索引写+rename 1.62 ms；`Directory.EnumerateDirectories(影子根)` 冷 14.08 ms / 热 1.04 ms；影子全量逐文件 stat **1745.86 ms**。

#### 高危（必做）

1. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:151-155` + `:176-180` + `:493-507` — 索引每变更一次就**全量重写**整个 `index.json`
   原因：`Build` 在 `_indexLock` 内加一条后立刻 `SaveIndexLocked()`，`Remove` 同理；`SaveIndexLocked` 是"全量序列化 + 写临时文件 + rename"（270,225 B / 1085 条）。`GuardEngine.ReconcileCore`(:629-649) 是**逐张**调 `Build`，首次安装/大规模重建时等于 N 次全量重写。
   建议：改成脏标记 + 批量落盘（对账循环结束、或每 N 条、或 1 s 节流一次），`Build/Remove` 只置 `_indexDirty`。
   预期收益：冷启建 1085 张时省掉 1084 次全量重写 ≈ **1.76 s CPU + 约 146 MB 冗余写**（按索引线性增长估算）；稳态（不建不删）零影响。
   验证方式：ProcMon 统计 `index.json` 写入次数，或阶段二加临时计数；对比一次全量重建的总耗时。

2. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:501-503` + `:82-98` — 轮询每 2 s **无条件** `SaveState()`
   原因：`PollOnceAsync` 尾部不看有没有事件、不看 offset 是否变化，直接 `_offset = ...; SaveState();`；`StateStore.Save` 是 `File.WriteAllText(tmp)` + `File.Move(tmp, _path, true)`，无脏检查、无节流。实测 8 次采样 `Offset` 恒为 2534974、`CreationTimeUtcTicks` 恒定，只有 `SavedUtc` 在变。
   建议：只有 `_offset`/`_logCreationTicks` 真的变了才写；再加 5-10 s 最小间隔兜底。
   预期收益：**43,200 次写/天 → 0 次**；省 43,200 × 0.833 ms ≈ 36 s CPU/天，并消掉等量 SSD 小写。
   验证方式：连续 60 s 采 `%APPDATA%\WallpaperGuard\state.json` 的 mtime，期望无事件时 0 次变化。

3. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:450-451` + `:1067-1089` + `src/WallpaperGuard.Core/WorkshopLog.cs:97-111` — 每 tick 3 次 stat + 1 次开句柄
   原因：`GetLogLength()` 与 `GetLogCreationTicks()` **各自** `new FileInfo(_logPath)`（2 次独立 stat），`WorkshopLogReader.ReadFrom` 再 `new FileStream(...)` + `stream.Length`（第 3 次 stat），而且 **`offset == length` 的提前返回在开流之后**——空转也要开一次句柄。
   建议：一次 `FileInfo` 同时取 `Length` 与 `CreationTimeUtcTicks`；`ReadFrom` 改成先比 size、相等就不开流。
   预期收益：稳态 1.44 ms / 2 s ≈ **0.072 % 单核**，几乎就是实测空转 0.078 % 的全部；改完空转 CPU 基本归零。
   验证方式：同一探针脚本复测 2 分钟 CPU 差值 + 跟踪句柄。

4. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:1127-1156`（`:1145`）+ `src/WallpaperGuard.Core/ShadowStore.cs:78-92` — `UpdateStatus` **持 `_statusGate`** 全量枚举影子根，共 22 个调用点
   原因：每次构造 `GuardStatus` 都 `_shadows.ShadowIds().Count`，而 `ShadowIds()` 是 `Directory.EnumerateDirectories` + `uint.TryParse` + `Sort`（实测 1.04 ms 热 / 14.08 ms 冷）。锁内做 IO，且 `Pause`(`:197`)/`Resume`(`:216`)/`RemainingPause`(`:233`)/每 2 s 的 `IsPaused`(`:177`) 全用这把锁。对账循环里 `:660` 每张失败都会触发一次。
   建议：`ProtectedCount` 直接取索引计数（`ShadowStore` 维护 `_index.Count`），把 `ShadowIds()` 移到锁外；对账批量失败时合并成一次状态刷新。
   预期收益：每次 1.04-14.08 ms 的枚举 + 排序消失；100 张失败时省约 0.1-1.4 s，并显著降低 UI 线程与引擎线程的锁争用。
   验证方式：隔离配置注入 100 张失败，数 `ShadowIds` 调用次数（临时计数）与对账总时长。

5. [确认] `src/WallpaperGuard.Core/ShadowStore.cs:304-347` + `src/WallpaperGuard.Core/GuardEngine.cs:1106`（触发点 `:667`）— 影子体检全量逐文件 stat，**1745.86 ms**，占启动对账 2.29 s 的 76 %
   原因：`InspectHealth` 对索引里每张影子调 `MeasureTree`，`MeasureTree`(`:352-373`) 又对每个文件 `new FileInfo(file).Length`（18,498 次 stat，54 GB）。它跑在 `RefreshEnvironment` 里、启动链 `Start()→ReconcileAsync` 内，期间主窗口显示"对账中"，`ReconcileCore` 还占着 `_reconcileGate`。
   建议：体检**退出启动关键路径**——对账结束先切"监控中"，再后台跑一次体检并单独刷新状态；或分批 + 可取消，给每批之间让出线程。
   预期收益：启动感知延迟 2.29 s → **约 0.55 s**；代价是体检结论晚几百毫秒到一两秒出现（它只用于展示与 WARN，不参与保护决策，见第 6 节）。
   验证方式：日志「对账中→监控中」时间差；同时确认体检数值仍能刷新到主界面与托盘。

#### 中危（建议做）

1. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:765` + `:1099` + `src/WallpaperGuard.Core/BackupInventory.cs:21-60` — 每次备份成功都全量重扫备份根
   原因：`RefreshEnvironment(includeHealth: false)` 里 `BackupInventory.Scan` 遍历备份根并对每张 `MeasureTree`（实测 350 文件冷 68.73 ms / 热 32.65 ms）。
   建议：备份成功后只按增量更新容量（本次新增的那一张的体积 + 一次顶层枚举）。
   预期收益：一次备份省 33-69 ms 的同步 IO；备份密集时按张数线性累加。
   验证方式：连续触发两次备份，对比状态刷新耗时。

2. [确认] `src/WallpaperGuard.Core/Logger.cs:23-40` — 每行日志都开/关一次文件句柄，同步写
   原因：`lock (_gate) { File.AppendAllText(CurrentLogPath, ...) }`，无 `StreamWriter` 缓冲、无队列、无异步；`CurrentLogPath`(`:10`) 每次现拼日期。实测 0.171 ms/行，日志调用点分布在工作线程的关键路径上（对账每 10 张一条、每次备份 2-3 条）。
   建议：持有一个 `StreamWriter`（`AutoFlush` 关、按行 `Flush` 或定时 flush），或改成后台队列单写线程。
   预期收益：单行成本约降一个量级；日志风暴（连续失败）时不再拖慢对账。当前稳态日志量很低（12-05 仅 1,201 B），属"防患"而非当前瓶颈。
   验证方式：压 1000 行日志，对比总耗时与文件句柄数。

3. [确认] `src/WallpaperGuard.App/CleanupForm.cs:36-37` + `:230-261` — 清理窗口在 **UI 线程同步** 扫全部备份
   原因：构造函数直接 `LoadItems()` → `_engine.ListBackups()` → `BackupCleaner.List` 对每个备份目录 `MeasureTree`（350 文件 33-69 ms）；`OnRecycle`(`:333-382`) 完成后又在 UI 线程重扫一次。
   建议：改成 `await Task.Run(...)` + 列表先出、体积回填（或显示"统计中"）。
   预期收益：窗口打开与删后刷新各少卡 33-69 ms；备份涨到几千个文件后是线性放大项。
   验证方式：备份文件数 ×10 的隔离夹具，量窗口出现与刷新耗时。

4. [确认] `src/WallpaperGuard.App/DashboardForm.cs:614-689` — `UpdateStatus` 无脏检查，每次全量刷控件
   原因：无条件 `_phasePill.SetStatus`、3 个 Label 文本、2 处行高、**6 次 `SetToolTip`**、`_backupPathRow.Caption`、`ApplyBannerPalette`、`_root.RowStyles[2].Height` 赋值。`ApplyBannerPalette`(`:692-706`) 有颜色短路，其余没有。
   建议：按 `GuardStatus` 的字段分组做差量（Phase/文案/行高各判一次），`SetToolTip` 只在文本变化时调。
   预期收益：单次刷新成本下降；当前只在状态变化时触发（非周期），属"顺手做"。
   验证方式：对账期间 100 次状态刷新，对比 `UpdateStatus` 总耗时（临时 Stopwatch）。

5. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:609-621` — 判断"备份已存在"时逐文件 `MeasureDirectory`
   原因：`content` 里没有该 id 且没有影子时，若备份目录存在就 `_shadows.MeasureDirectory(existingDest).Files > 0` 来区分"已备份"与"无法恢复"（对账每张这种候选一次全量 stat）。
   建议：改用 `first-file-wins`（`EnumerateFiles(...).Any()` 或 `EnumerateFiles` 取首个即停）。
   预期收益：该分支从 O(文件数) 降到 O(1)；当前真实库此分支几乎不命中，属边界优化。
   验证方式：造 1 万文件的备份目录，对比判定耗时。

6. [疑似] `src/WallpaperGuard.Core/GuardEngine.cs:538-568`（`:550`）— `ProcessPendingUpdatesAsync` 每 2 s 全表遍历 `_pendingUpdates`
   原因：`foreach (var pair in _pendingUpdates)` 无早退，表里只要有一条未来到期的刷新就会每 tick 扫一遍。稳态下该表通常为空（实测空转无相关日志），但**夜间批量更新的峰值条目数未采到**，故判疑似。
   建议：维护"最早到期时刻"，未到点直接返回；或改用 `PriorityQueue`。
   预期收益：稳态可忽略；若一次 Steam 更新涉及上百张，省 100 次字典遍历/2 s（仍属微秒级），价值主要在语义清晰。
   验证方式：隔离配置注入 200 条 `ChangedCached` 事件，观察刷新期间的 tick 耗时。

7. [疑似] `src/WallpaperGuard.Core/Logger.cs:12-17` + `:42-64` — 日志 30 天保留只在**构造函数**执行一次
   原因：`Cleanup()` 仅 `Logger` 构造时调用；常驻进程（实测连续运行数天）期间不清理，跨日也不会触发。日志按天分文件，长期不重启会积累超过 30 天。当前量级极小（12-01 也才 250 KB），故列疑似/低优先。
   建议：在 `CurrentLogPath` 跨日切换点顺带跑一次 `Cleanup()`，或每日一次。
   预期收益：磁盘占用可控（按当前速率 < 0.5 MB/天，收益低）。
   验证方式：改系统日期跨日，或直接单测 `Cleanup` 的触发条件。

#### 低危（可选）

1. [确认] `src/WallpaperGuard.Core/SteamWorkshop.cs:155` — `result.Values.OrderBy(x => x.Id).ToList()` 排序结果无人依赖（调用方 `RefreshIndex` 直接塞字典）。删掉即可，1085 项约 0.1 ms。
2. [确认] `src/WallpaperGuard.Core/GuardEngine.cs:338-352` — `StopAsync` 只 `Cancel()`，从不 `Dispose()` 的 `_stop`(`:117`)。进程随即退出，实际影响为 0；顺手补 `using`/`Dispose` 更干净。
3. [确认] `src/WallpaperGuard.App/UiControls.cs:254-267`、`:378-390`（`RoundedButton.OnPaint` / `StatusPill.OnPaint`）— 每帧新建 `GraphicsPath`/`SolidBrush`/`Pen`。**均已 `using` 释放，不泄漏**；窗口无定时器、只按需重绘，实测无热点。若将来加动画，应缓存路径。
4. [确认] `src/WallpaperGuard.Core/KeyValues.cs:15-21` + `:59-120` — 把整份 ACF（377,828 B / 16,295 行）分词成 `List<string>` 再建树。只在 `RefreshIndex` 时跑（启动对账 + 手动对账），Node 侧同尺寸读+split 为 1.15 ms，C# 分词估计 10-30 ms 量级；不值得改，除非对账频率提高。
5. [确认] `src/WallpaperGuard.App/DashboardForm.cs` 全文无 `Timer`（全项目唯一定时器是 `Program.cs:100-109` 的冒烟计时器）— 「最近更新 xx 前」只在状态变化时重算，界面会停在旧相对时间。这是功能缺口不是性能问题，登记在此避免重复排查。

#### 未知（需人工确认）

1. **WS 91.2 MB 的构成未做堆快照**：沙箱下 `dotnet-dump`/`dotnet-counters` 未跑，只能说"2 分钟不增长、无泄漏"，无法判断其中多少是 `.NET + WinForms` 基线、多少是索引/日志缓存。若要做内存优化，需先允许提权采集。
2. **冷启全量建 1085 张影子的真实耗时未测**：会写 54 GB 硬链接，本机真实库受"只读"约束不能执行；高危第 1 项的量级是按每张 1.62 ms 全量重写 + 索引线性增长**推算**的，不是实测。
3. **真实下架/取消订阅触发备份时的峰值 IO 未测**：从未在真实库执行过删除事件（安全约束），备份路径的磁盘争用只能靠 P2/P4 沙箱等价测试推断。

#### 优化计划（按收益/成本排序）

- [ ] 第一步：高危 1 —— `index.json` 批量化落盘（`ShadowStore` 加脏标记，对账循环尾/节流落盘）；改完跑 `--phase all`。
- [ ] 第二步：高危 2 —— `StateStore` 脏检查，offset/ticks 未变不写；复测 `state.json` mtime。
- [ ] 第三步：高危 3 —— 合并 `GetLogLength`/`GetLogCreationTicks` 为一次 `FileInfo`，`ReadFrom` 先比 size 再开流；复测空转 CPU。
- [ ] 第四步：高危 4 —— `ProtectedCount` 改用索引计数、`ShadowIds()` 移出 `_statusGate`。
- [ ] 第五步：高危 5 —— 体检移出启动关键路径（先切"监控中"，后台体检再刷状态）；复测「对账中→监控中」。
- [ ] 之后按中危 1-5 逐条评估，低危与未知项暂不动。

0. ~~**v1.1.14 收尾**~~ **已全部完成（2026-12-04 19:40）**：代码 / dist / 提交 / 部署 / 托盘目视证据均已在 18:36 前完成；**清理窗口的成功路径 GUI 端到端也已在 19:30 补完**——隔离数据两轮（`%TEMP%` 与 `D:\WallpaperGuard\probe`，后者与真实备份同卷）跑通「点清理 → 全选 → 确认 → 已把 3 张备份（1.51 KB）移入回收站。」并从回收站原样还原（文件/字节逐项相同），真实库只做打开与取消、42 目录 / 359 文件 / 3,567,262,318 B 未变。证据 `VERIFICATION.md` 第 22 节。**没有对真实备份执行删除**（那需要用户在聊天里单独授权；回收站可写性由 20.5 节用户亲手跑的 `verify-recycle.cmd` 单独证明）。
0.1 **下一步候选（未开工）**：① 若要对真实库做一次清理演练，需用户明确授权并指定具体作品 id，流程照第 22 节；② 其余见下面 2 / 5 / 6 三条。
0.15 ~~**v1.1.16 补「影子缺失」气泡**~~ **代码与门禁已完成（2026-12-04 21:19）**：`GuardEngine.BackupShadowLocked` 的 `ShadowMissing` 分支补一条 `Notify(Warning, "影子缺失，无法备份", …)`(781-782)，`RunP4` 尾部 +6 项断言（用零填充目录名 `000999` 让 `Backup(999, …)` 稳定返回 `ShadowMissing`，不引入可测性钩子），构建 0 警告、**421 项自检全通过**、`dist` 已 publish 为 1.1.16.0。**21:22 已部署**（用户 m00359「部署」，脚本 `.test-temp/deploy-v1116.ps1`：`app.bak-v1115` 备份旧版 → 覆盖 → PID 38288，WARN/ERROR 0，配置哈希未变）。只改通知与断言、未动 UI，因此没重截 96/144。
0.2 ~~**v1.1.15 通用性改造（范围 1）**~~ **已完成代码与门禁（2026-12-04 20:30）**：启动自愈 + 便携数据目录 + 向导多库展示，构建 0 警告、415 项自检全通过、向导两档截图 + 便携冒烟 + 自愈端到端均已跑通，`dist` 已 publish 为 1.1.15.0。**已提交 `57b2ec1`（15 文件 / +627 −60）、20:36 已部署**（旧版备份 `app.bak-v1114`，PID 33356，日志 WARN/ERROR 0，真实配置哈希未变）。**剩余只有第 6 条的换机真实验证**。部署后界面已复核（1143x897，无裁剪）；`HANDOFF.md` 已升到 v1.1.15（标题/状态/版本表/代码位置/已知边界/部署历史全部同步）。范围 2（多卷影子根）与范围 3（向导改 AppId）本轮明确不做：前者会动“影子必须同卷”的不变量，后者与 `PRD.md` 第 3 节冲突。
6. **换机后的真实场景尚未在“另一台机器”上验证**（v1.1.15 遗留）：自愈与便携都是在本机用隔离配置模拟的（`Q:\no-such-steam`、`--data-dir .test-temp/…`）。若将来真换机，建议照 `VERIFICATION.md` 第 23 节走一遍：拷 `dist` 或整个便携目录 → 首次启动应弹自愈 → 保存后确认影子与备份都指向新盘。

1. ~~版本控制~~（2026-12-02 已完成）：用户在 `D:\Work place\DSH\wallpaper` 执行 `git init`，首次提交 `3659d62`（53 文件 / 4.28 MB），`.gitignore` 排除构建、发布、临时产物与 `.dsh-super-code/`。之后每次改动过门禁再提交。
2. 深色模式：`UiTheme` 改为按主题取值（牵动 `RoundedPanel` / `StatusPill` / `Glyph` 自绘）。
3. ~~备份容量统计 / 清理入口~~（v1.1.8 完成统计 + 打开目录；**程序内删除已于 v1.1.12 补上**——清理窗口勾选后移入回收站）。
4. ~~首次运行引导~~（v1.1.9 已完成：Steam 根目录 / 影子目录 / 备份目录三项向导 + 注册表探测 + 逐项校验；其余配置仍编辑 `config.json`）。
4.1 ~~路径设置入口~~（v1.1.10 已完成：主界面第 7 个按钮 + 托盘菜单「路径设置…」，复用同一向导，传配置副本、保存后提示重启）。
4.2 ~~磁盘空间预警 + 影子健康检查~~（v1.1.11 已完成：跨卷复制前预检 + 琥珀告警条 + 托盘备份盘项；`InspectHealth` 三态体检挂在已保护卡片上。**程序内清理旧备份已在 v1.1.12 完成**，见 `BackupCleaner` + `CleanupForm`）。
5. 144 DPI 那 1px 蓝线（2026-12-03 排查一轮，未定位，已记录在第 17 节）：下一步只剩「给 `RoundedButton.WndProc` 记消息序列 + 在 `OnPaint` 返回后立即局部 `CopyFromScreen`」，判断叠加发生在 `base.OnPaint` 之后还是 DWM 合成阶段。继续挖的成本已高，优先级最低。

## 8. 技术债（审计阶段二登记的未修项）

来源：`AUDIT.md` 阶段一「用户模块 / 认证与授权 + 输入校验」，7 条里 5 条 Medium 已在 v1.1.17 修掉，剩下两条按阶段二规则 9 登记在此，**不是待办承诺，动手前先评估收益**。

| 编号 | 严重度 | 位置 | 问题 | 为什么不修 | 如果将来要修 |
|---|---|---|---|---|---|
| #5 | Low（置信度中） | `src/WallpaperGuard.Core/ShadowStore.cs:469` + `Build`(137-139) | `index.json` 损坏时改名 `.bad-*` 后以空索引继续，而 `Build` 无条件 `Directory.Delete(final, true)` 再 `Move`。索引丢了、磁盘上只剩影子目录时，重建可能把**唯一副本**删掉再建（若源内容已不在） | 触发条件要求“索引损坏 + 内容已消失 + 该作品正好要重建”三者同时成立；改法要动“重建前先实测内容是否还在”的主流程，属于数据安全路径上的行为变更，必须先有独立设计与回归用例，不能顺手改 | 在 `Build` 开头对目标目录做一次“是否已被索引记录/是否有 ACF 依据”的判定，无依据时改为 `BuildOutcome.Blocked` 而不是删除；同步补 `RunP2` 用例 |
| #7 | Low | `src/WallpaperGuard.App/ShowDashboardSignal.cs:10-21`、`Program.cs:13` | 命名事件 `Local\WallpaperGuard.ShowDashboard` 同会话内任何进程都能 `Set`（最坏是主界面被弹出）；单实例互斥量 `Local\WallpaperGuard.SingleInstance` 可被抢占，导致本体启动不了（DoS） | 影响面只在本机同一用户会话，且攻击者已能在该会话里运行代码；改成带 ACL 的命名对象收益极低 | 如需加固：给 mutex/event 建 `MutexSecurity`（仅当前用户 SID），并把“抢占”与“正常已运行”区分开 |

## 9. 交接时的自检清单

1. 有无残留 `WallpaperGuard.exe`？（占用互斥量与 dist 文件，会让新进程“退出码 0 但没日志”、publish 报 MSB3027）
2. 命令是否带了 `sandbox_permissions:"danger-full-access"`？（workspace-write 下 Bash 起不来）
3. 是否要动 `D:\WallpaperGuard\app`？—— 必须先有用户在聊天里的明确授权。
3.1 v1.1.17 已完成全链路：编译（三个 csproj 0 警告 0 错误）→ 门禁（`SelfTest --phase all` 468 项 / 0 失败）→ 按阶段二规则拆 9 个 commit（`4b65bc4` → `563aa98` → `03a595a` → `1520f37` → `5acb16a` → `3293a46` → `6f93650` → `cddfbdf` → `e37d6c4`）→ publish（12:19）→ 部署（12:20，PID 12624，WARN/ERROR 0）→ 部署后用 `check-installed.ps1` 复核：`FileVersion 1.1.17.0`、`PROC_COUNT=1`、当日日志 14 行 WARN/ERROR 0。下一个动作只剩「跑一段时间看真实库表现」；下一版候选见第 7 节。
4. 改完是否同步了 `PROGRESS.md`（版本+门禁）与 `CHANGELOG.md`（新条目）？
