# PROGRESS.md — 当前进度

> 回答三件事：**现在什么状态**、**改 X 去哪**、**还差什么**。其余文档各管一块、都有独有信息：命令与规矩 → `AGENTS.md`；每版为什么这么改 → `CHANGELOG.md`；证据与被排除的假设 → `VERIFICATION.md`；历史门禁数字 → `PROGRESS-ARCHIVE.md`；性能逐轮实测 → `PERF-HISTORY.md`；要不要做某功能 → `PRD.md` 第 9 节；部署 / 回滚 → `HANDOFF.md`；审计 / 收尾验收 / 性能优化三份操作手册 → `AUDIT.md`、`check.md`、`PERF.md`（完整分工见 `AGENTS.md` 第 0 节）。
> 最后更新：2026-12-18（v1.3.0 已部署）—— **v1.3.0：主界面标题显示版本号 + 页脚 GitHub 仓库链接 + 可选代码签名流程 + MIT LICENSE**。真实安装位为 **v1.3.0.0**（12-18 19:08 部署，用户 m00357「先部署吧」，旧版 1.2.2.0 整份备份 `app.bak-v122`），见第 0.1 / 0.1.1 / 0.2 节。

## 0.1 这一版：v1.3.0（版本号 + GitHub 仓库链接 + LICENSE + 可选签名；2026-12-18，已部署）

**用户要求**：在软件界面增加版本号显示，并在合适位置添加 GitHub 仓库链接 `https://github.com/exmax27/WallpaperGuard`；随后要求同时解决安装包未代码签名与仓库缺少 LICENSE 两个问题。

| 文件 | 改了什么 |
|---|---|
| `src/WallpaperGuard.Core/DashboardText.cs` | 新增 `RepositoryUrl` / `RepositoryLinkText` / `RepositoryTooltip` / `MainWindowTitle(version)` / `VersionLabel(version)` / `RepositoryOpenFailed(error)`；面向用户的字符串仍集中在 Core |
| `src/WallpaperGuard.App/AppInfo.cs`（新增） | `internal static` 版本读取：优先 `AssemblyInformationalVersionAttribute`（去掉 `+hash`），缺省回退 `Assembly.Version` |
| `src/WallpaperGuard.App/ShellLauncher.cs` | 新增 `OpenUrl(string)`，仅接受 http/https，经默认浏览器打开并返回 `(bool Ok, string Error)` |
| `src/WallpaperGuard.App/DashboardForm.cs` | 主窗口标题为 `WallpaperGuard 壁纸保护 v1.3.0`；页头标题旁显示次要色版本号（`PlacePill` 定位并监听标题尺寸变化）；页脚退出按钮左侧加「GitHub 仓库」LinkLabel，点击打开仓库，失败写 WARN 并在状态行提示；页脚重排仍按实测宽度，不写死像素 |
| `tests/WallpaperGuard.SelfTest/Program.cs` | RunP8 末尾新增 12 条文案/版本号/仓库链接断言；总额 770 → **782** 项 |
| `tools/Setup/build-installer.ps1` / `tools/Setup/Installer.cs` / `src/WallpaperGuard.App/WallpaperGuard.App.csproj` | 版本三处同改 **1.3.0**；打包脚本新增可选代码签名参数/环境变量与 `Sign-Artifact`，在 dist exe、自包含单文件 bundle、安装包（含卸载器副本）三个节点签名；本机无证书时不签名并明确打印 |
| `LICENSE`（新增） | MIT License，Copyright (c) 2026 exmax27 |
| `README.md` / `使用说明.md` | 版本号、安装包名更新为 1.3.0；说明默认未签名、维护者可用受信任 CA 证书启用签名；新增许可证链接与「看版本 / 反馈问题」入口说明 |
| `CODE_SIGNING_POLICY.md` / `PRIVACY_POLICY.md` / `.github/workflows/build.yml`（2026-12-18 新增，SignPath 申请准备） | 公开代码签名政策与隐私政策；GitHub Actions 在 windows-latest 构建 App/SelfTest、运行与环境无关的 p8/p14/p15 自检、生成两种安装包并上传未签名产物（完整 `--phase all` 的 P1 依赖本机真实 Steam 库，CI 不跑）；签名服务尚未接入（SignPath 申请本次未通过） |

**为什么升 1.3.0**：新增可见功能（版本号、仓库入口）与许可证文件，旧配置/影子/备份目录全部照常可用，按语义化版本升次版本。

**代码签名的边界**：当前机器没有受信任 CA 的代码签名证书，1.3.0 两种安装包仍为 `NotSigned`，SmartScreen 的「未知发布者」提示无法靠代码消除；脚本已支持 `-SignCertPath` / `-SignCertThumbprint` 或环境变量 `WALLPAPERGUARD_SIGN_CERT` / `WALLPAPERGUARD_SIGN_CERT_PASSWORD` / `WALLPAPERGUARD_SIGN_CERT_THUMBPRINT` 启用 SHA256 签名与时间戳。拿到受信任证书后重新出包即可，无需改代码。**SignPath Foundation 开源免费签名申请（2026-12-18）**：已补公开的 `CODE_SIGNING_POLICY.md` / `PRIVACY_POLICY.md` 与 GitHub Actions 构建工作流并推送仓库；GitHub Release v1.3.0 发布后提交了申请，SignPath Foundation 邮件回复本次未获批准，理由是项目公开影响力与社区信号不足（社区采用度、外部引用、机构支持与持续活跃度等；不代表代码质量结论），鼓励继续发展后重新申请或改用付费订阅。当前 1.3.0 仍为未签名。

**门禁（2026-12-18 实测）**：App 与 SelfTest 构建均 **0 警告 0 错误**；`SelfTest --phase all` → **782 项 / 0 失败 / 退出码 0**；两种安装包重出：`WallpaperGuard-Setup-1.3.0.exe` 4,316,672 B（`5126D3C126A7D483`）、`-1.3.0-selfcontained.exe` 70,955,008 B（`0458FC9713B1A2B0`），FileVersion 均 1.3.0.0、图标 32x32、签名均为 NotSigned；`dist\WallpaperGuard.exe` 533,504 B（`5C7FDE236CDC2D56`）、`WallpaperGuard.dll` 3,174,912 B（`35236EEBBA8B2EBA`）、`WallpaperGuard.Core.dll` 165,888 B（`CD94D31C1AC8061B`）。隔离安装验收（`.test-temp/gate130-accept.ps1`）：框架依赖 8 文件、自包含 4 文件，均 1.3.0.0、说明书 v1.3.0（2026-12-18），两包 `--uninstall-cleanup --keep-data` 退出码 0；隔离验收期间真实安装位与配置未触碰。**已部署（2026-12-18 19:08，用户 m00357「先部署吧」）**：旧版 1.2.2.0 整份备份 `app.bak-v122`（7 文件），覆盖 7 文件后实例 1.3.0.0；配置 SHA16 前后 `FF450C07FD344B31`、影子 1123 → 1123、三个二进制与 dist 逐位相同、新实例日志 8 行全 INFO 无 WARN/ERROR。**未做 96/144 DPI 截图复核**：部署前真实实例占用单实例互斥量；部署后尝试只读截图被 auto-mode 拒绝提权，未取得截图。

## 0.1.1 上一版：v1.2.2（自检不再误删真实影子根 + 影子根丢失时告警补标记；2026-12-12，已部署）

**起因：日志里隔一阵就出现一次「自动对账：发现 1120 张新壁纸还没建影子」，影子根目录的创建时间每次都被刷新。**

| 文件 | 改了什么 |
|---|---|
| `tests/WallpaperGuard.SelfTest/Program.cs`（根因） | `RunP18` case4（`--keep-data`）原来把配置写成 `"{ }"`（无字段）交给 `UninstallCleanup.Run`：反序列化 `AppConfig` 时缺字段 → `ShadowRoot` 退回生产默认值 `D:\WallpaperGuard\shadow` → `IsOwnShadowRoot` 见 `index.json` 就认领 → `TryDeleteTree` **把本机真实影子根整根删掉**（`--keep-data` 只护 dataRoot，影子照删）。现在 case4 在沙箱里自建 `case4\shadow`（带归属标记 + `index.json` + `246810` 子目录）并把 `ShadowRoot` 写进配置，另加断言「沙箱影子照删」；新增 case4b 断言「配置里没写影子目录 → 报告写明不按默认路径删」 |
| `src/WallpaperGuard.Core/UninstallCleanup.cs`（加固 1） | `ReadConfig` 加 `out bool shadowDeclared`，用新增的 `DeclaresProperty(json, name)`（`JsonDocument` 遍历顶层属性、忽略大小写）判断配置里**是否显式写了** `ShadowRoot`；没写就跳过影子清理并写进报告：「跳过影子目录清理：配置文件里没有影子目录字段（…），不按默认路径删」。理由：缺字段反序列化出来的是出厂默认值，拿它删等于按出厂设置删用户真实数据 |
| `src/WallpaperGuard.Core/ShadowStore.cs`（加固 2） | 新增 `public bool RestoreMarker()`：根不存在返回 false、标记已在返回 false（不重复写）、否则补写 `.wallpaperguard-shadow` 并记 INFO。因为 `EnsureOwnership` 只在构造函数里跑一次，根被删掉重建后归属证明会永久缺失（后果：卸载清理以「没有归属标记」为由跳过删除） |
| `src/WallpaperGuard.Core/GuardEngine.cs`（加固 2） | `AutoReconcileIfDueAsync` 里先取 `var shadowIds = _shadows.ShadowIds();`；`shadowIds.Count == 0 && _shadows.IndexedCount > 0` 时记 **ERROR**「影子目录像是被外部清空了：索引里有 N 张，磁盘上一张都没有（路径）。这一轮会把它们全部重建，请确认不是误删。」并补标记；有影子时也顺手补标记。原来 `ShadowIds()` 在根不存在时静默返回空列表，于是「全量重建」毫无痕迹 |
| `tests/WallpaperGuard.SelfTest/Program.cs` | `RunP17` 新增 4 项 `RestoreMarker` 断言（新根有标记 / 不重复写 / 删标记后能补写 / 补写后盘上有） |
| 版本号 | **1.2.2**（修订位：只修 bug，行为不变、用户不用做任何事） |

**六次「全量重建」全部由此解释**（15:06 / 15:22 / 16:33 / 16:39 / 18:43 / 18:50），此前归因于「外部进程删了影子根」是错的——删除发生在自检进程内部（`FileSystemWatcher` 逐条抓到 `Deleted D:\WallpaperGuard\shadow\…`，最后一行是 `Deleted …\shadow`）。修复后跑完整 `--phase all`，`D:\WallpaperGuard\shadow` 前后都是 `dirs=1120`。

## 0.2 上一版：v1.2.1（日志降噪：刷新失败指数退避 + 同组提示去重；2026-12-12，已出包未部署）

**用户原文「E:\SteamLibrary这个文件没用了，第 2、3 条修掉」**（第 2 条 = 库里那条失效的库登记，第 3 条 = 日志被同一条 WARN 刷屏）。

| 文件 | 改了什么 |
|---|---|
| `src/WallpaperGuard.Core/SteamWorkshop.cs` | 新增顶层类 `ScanWarningGate`（`RepeatAfter = 30 分钟`、`ShouldLog(message, nowUtc)`、`Reset()`）；`Scan(...)` 加可选第 6 参 `ScanWarningGate? warningGate = null`——**不传时行为与旧版一致**，只有引擎传闸门；`Scan` 内部**不**调 `Reset()`（兜底提示永远读不到「读全了」消息，让 Scan 复位会让闸门永远重开） |
| `src/WallpaperGuard.Core/GuardEngine.cs` | 新增 `_refreshAttempts`（`ConcurrentDictionary<uint,int>`）+ `RefreshMaxBackoffSeconds = 300` + `public static int RefreshBackoffSeconds(int baseSeconds, int attempts)`（延迟 = 基础 × 2^(n-1)，钳 1~300 秒）；`ProcessPendingUpdatesAsync` 成功时清掉失败计数与提醒标记、失败时按退避重排；`RefreshItemLocked` 的「内容目录不存在」WARN 改走 `_refreshWarned.Add(id)`（同一张只提示一次，**待办不摘**）；三个独立闸门 `_scanWarnings` / `_acfWarnings` / `_reconcileWarnings`，只在「这一轮确实读全了」时 `Reset()` |
| `tests/WallpaperGuard.SelfTest/Program.cs` | `RunP17` 尾部新增 17 条（新 Section `P17 v1.2.1 刷新失败退避与告警去重`）：退避纯函数 7 条（1 次=基础值 / ×2 / ×4 / 上限 300 / 基础值超上限也钳 300 / 0 与负数抬到 1）+ 闸门 6 条（首次放行 / 30 分钟内同消息拦 / 换消息放行 / 29 分钟拦 / 31 分钟放行 / `Reset()` 后放行）+ 端到端 4 条（内容目录删掉后连跑 3 次 `ProcessPendingUpdatesAsync(force: true)` 每次都返回 1，但日志里「工坊更新无法刷新：909」**只有 1 条**） |
| 版本号 | **1.2.1**（修订位：只修 bug，行为不变、用户不用做任何事）：`WallpaperGuard.App.csproj` 的 `<Version>`、`build-installer.ps1` 的 `-Version` 默认值、`Installer.AppVersion` 兜底串三处同改 |
| 库登记（第 2 条） | `D:\steam\steamapps\libraryfolders.vdf` 里 `"1"` 指向已不存在的 `E:\SteamLibrary`（`apps` 为空），是「每 2 分钟一条扫描不完整」的唯一来源。**Steam 运行时会用内存副本重写该文件**，所以先退出 Steam 再改：**2026-12-12 16:38 已删掉 `"1"` 整段**（607 B → 383 B，只剩 `"0"` `d:\steam`，431960 仍在），改前备份 `libraryfolders.vdf.bak-20261212-1635`（607 B，逐字节与原文一致） |

**为什么只改这两处就能降噪**：两条噪声都不是新 bug，是「失败状态没有出口」——告警没有去重、重试没有退避。当天日志 229,241 B 里，这两条占 190 条 / 35,770 B 与 71 条 / 8,094 B。

## 0.3 上一版：v1.2.0（影子体检自愈 + 版本号改语义化三段；2026-12-12，已部署）

**用户原文「还有软件的版本号，每次更新都是最后位，我需要你用更合理的版本号，而且其他用户用本次修改版本号后的安装包也能正常进行更新。」**

| 文件 | 改了什么 |
|---|---|
| `src/WallpaperGuard.Core/ShadowStore.cs` | 新增 `ShadowRepairResult(Repaired, SkippedNoContent, Failed)`；`InspectHealth(ct, mismatchedIds)` 多一个可选收集器（仍只读，缺失/无记录仍只计数）；新增 `RepairMismatchedShadows(ids, findContent, getAcfTime, ct)`——内容目录读不到就跳过并原样保留，内容在才 `Build` 重建并把实测文件数/字节数写回索引，只重建不删 |
| `src/WallpaperGuard.Core/GuardEngine.cs` | `ScheduleHealthScan` 改成 `Task.Run(async …)`：拿到不符 id 后在 `_reconcileGate` 内自愈（与对账/备份串行），`DryRun` 只打演练日志，重建成功张数直接从体检数字扣掉（不再全量重扫 1085 张 ≈ 1.3 s） |
| `tests/WallpaperGuard.SelfTest/Program.cs` | P12 追加自愈断言：不符且内容在 → 重建 1 张、`GetEntry(701).FileCount` 变成实测值、体检 0 不符；内容读不到 → `SkippedNoContent = 1`、一张不重建、影子与索引原样、仍告警；末尾复原 701 影子保证后面的备份场景不受影响 |
| 版本号 | 语义化三段 **1.2.0**：主=不兼容、次=加功能/行为变化、修订=只修 bug。三处单一来源一起改——`WallpaperGuard.App.csproj` 的 `<Version>`、`build-installer.ps1` 的 `-Version` 默认值、`Installer.AppVersion` 兜底串；脚本新增「`-Version` 必须等于 csproj `<Version>`」校验 |
| `tools/Setup/Installer.cs` / `InstallerForm.cs` | 新增 `VersionAction`（升级/降级/重装）与 `UpgradeStatusText`：安装窗口状态行与标题按真实方向提示，**安装行为不变**（仍然一律原地覆盖，不拦降级）；安装日志同步写「检测到已安装版本 X，本次升级/降级/重装到 Y」 |

**为什么 1.1.30 → 1.2.0 是老安装位能直接升的**：安装器不比较版本、也不阻止降级，`ReadInstallVersion` 读到旧号后直接覆盖；`index.json` 本版没有新增字段，旧影子/旧配置/旧备份目录全部照用。数字上 1.2.0 > 1.1.30，方向提示也会正确显示「升级」。

## 0.4 上一版：v1.1.30（删除事件统一备份；2026-12-10，已部署）

**用户原文「如果没有好的办法，那就steam发出删除指令，全都备份，我自己再去备份目录删除我主动取消的文件」。**

| 文件 | 改了什么 |
|---|---|
| `src/WallpaperGuard.Core/WorkshopLog.cs` | `removing unsubscribed item` 不再直接映射为 `RemovalUnsubscribed`；无论是否见过显式 `Unsubscribed from item`，统一返回 `RemovalUnknown`，Detail 区分「用户取消订阅（统一备份，由用户自行删除备份）」与「订阅列表移除（统一备份，由用户自行删除备份）」。 |
| `tests/WallpaperGuard.SelfTest/Program.cs` | P3 覆盖主动取消与云端列表移除都归安全分支；P4 覆盖 444 主动取消也备份、所有删除事件共备份 4 张、影子直接清理 0 张；库存/保护计数同步。 |

**门禁（2026-12-10 实测）**：App 构建 **0 警告 0 错误**；`SelfTest --phase all` → **733 项 / 0 失败 / 退出码 0**；两种安装包重出：**4,305,408 B**（`e81e65799a29e7aa`）/ **70,949,888 B**（`f6418b785e5ec775`），FileVersion 均 1.1.30.0；`dist` exe 533,504 B（`c9170c15ffeff7a5`）、图标 32x32。

## 0.5 上一版：v1.1.29（清单化卸载：只删自家文件；2026-12-07 22:12 出包，22:22 已部署）

**用户 m00866 原文「卸载是只会删除和本软件相关的内容吧，不相关的文件应该不会受影响吧，哪怕我不小心把一个不相关的文件放到了本软件的安装目录」。**

| 文件 | 改了什么 |
|---|---|
| `tools/Setup/Installer.cs`（主体） | 新增 `ManifestFileName = "install-manifest.txt"` / `WriteInstallManifest` / `ReadInstallManifest` / `DeleteManifestFile` / `IsInstalledFile` / `LooksLikeProgramFile` / `CleanupPreviousVersionFiles`；卸载的顶层文件循环改按清单删，未命中的进 `kept` 并逐条打印；子目录循环除便携 `data` 外一律「保留目录 X（不是本程序创建的）」 |
| `tools/Setup/Installer.cs`（自救删除） | `ScheduleDeleteAfterExit(string path, string dirToRemove = null)` 改成「每 2 秒试一次、最多 60 次，删掉自己后顺手 rd 掉安装目录再退出」；`TryDeleteSelfAfterExit(..., out bool pendingInPlace)` 在**就地**运行时也走这条路（以前只认 %TEMP%，就地只能登记重启删除，而写 HKLM Session Manager 要管理员权限，普通用户永远删不掉）；`TryDeleteEmptyInstallDir(target, log, pendingSelf)` 判空时忽略待删的自己 |
| `.test-temp/SetupTests.cs` | 新增 `OwnFiles(root)` 段 [H] 16 条：清单命中 / 大小写不敏感 / 子目录取末段 / 清单自身 / 拒绝用户 png 与 log；无清单时 exe、`PresentationFramework.dll`、deps、runtimeconfig、pdb 命中，`笔记.txt`/`screenshot.png`/`备份.zip` 不命中 |
| 版本号 | `App.csproj` / `build-installer.ps1` 默认 `-Version` / `setuptest.ps1` 的 version.g.cs / `Installer.AppVersion` 兜底串 → **1.1.29** |

**门禁（2026-12-07 22:11–22:15 实测）**：构建 **0 警告 0 错误**；`SelfTest --phase all` → **725 项 / 0 失败 / 退出码 0**；`.test-temp/setuptest.ps1` → **52 项 / 0 失败 / 0**（沙箱 `sandbox-221131`）；两种包重出：**4,305,408 B**（`7CA94A8BE4304A4E`）/ **70,949,888 B**（`0D7889BFBA8B0715`），FileVersion 均 1.1.29.0。
**端到端实测**（`.test-temp/e2e-v1129b.ps1`，隔离目录 `.test-temp/e2e2-v1129b-221343`，四用例全 exit 0）：干净安装→卸载后**安装目录被删掉**（框架依赖 8 文件、自包含 4 文件都是 `dir exists=False`）；投入 `user-notes.txt` / `user-shot.png` / `my-stuff\keep.bin` 后卸载 → **三样全部保留、卸载器自己消失**（`self still there=False`），两种包结果相同。

| 文件 | 改了什么 |
|---|---|
| `tools/Bundler/Program.cs` + `Bundler.csproj`（新增） | 离线单文件打包器：调用 SDK 里的 `Microsoft.NET.HostModel`，先 `HostWriter.CreateAppHost` 把 `singlefilehost.exe` 绑到 `WallpaperGuard.dll`，再 `Bundler.GenerateBundle` 收进 464 个运行时文件。**因为离线环境跑不了 `PublishSingleFile`（NU1301）**，这条路等价于 publish 的打包步骤 |
| `tools/Setup/build-installer.ps1` | 默认 `-Version 1.1.28`；自包含分支新增 3c 段：找 `singlefilehost.exe` / `HostModel.dll` → build Bundler → 打出 67.2 MB 单 exe → 只把这一个文件塞进 `payload.bundle`（zip 单条目、NoCompression） |
| `tools/Setup/app.manifest` | 新增 `<dpiAware>true</dpiAware>`——原来没有 DPI 声明，两个 net48 窗口被系统按位图拉伸，`AutoScaleMode.Dpi` 白设 |
| `tools/Setup/UninstallResultForm.cs`（新增 168 行） | 卸载结果窗口：固定 720x520、`CenterScreen`、`FixedDialog`，摘要 3 行 + 可滚动详情 + 「关闭」按钮（`AcceptButton`/`CancelButton`），`Esc` 与回车都能关。旧版是系统 MessageBox，几百行文本撑到全屏、按钮出屏 |
| `tools/Setup/Program.cs` | `RunUninstall` 交互分支改 `ShowDialog` 这个窗口（静默分支照旧只打控制台） |
| 版本号 | `App.csproj` / `build-installer.ps1` 默认 `-Version` / `setuptest.ps1` 的 version.g.cs / `Installer.AppVersion` 兜底串 → **1.1.28** |
| `README.md` | 安装包表改 1.1.28；新增「装完只有 3 个文件」段、第 10 节卸载窗口第 5 条、第 11 节三条 Q |

**门禁（2026-12-07 20:16–20:21 实测）**：构建 **0 警告 0 错误**；`SelfTest --phase all` → **725 项 / 0 失败 / 退出码 0**；`.test-temp/setuptest.ps1` → **37 项 / 0 失败 / 0**（沙箱 `sandbox-201637`）；两种包重出：**4,301,824 B**（`D05E6C3FC342C6F8`）/ **70,945,792 B**（`878DA20B22DFB965`），FileVersion 均 1.1.28.0；`dist` 同步 1.1.28.0（exe `CB997FE713355427` / dll `28018BE494DE6BE4` / Core `6E91DD613C3E3044`，图标 32x32）。20:28 因为补了说明书那一段又重出了一次包，所以哈希与 20:16 那轮不同——**哈希标识的是这一份产物快照，不是源码版本**，同版本重出字节会变。
**端到端实测**：静默安装到 `.test-temp/inst-sc-1128a/app` → 安装目录只有 3 个文件 / 138,144 KB（旧版是 465 个）；从该目录静默卸载 exit 0（只剩运行中的卸载器，预期）；单文件 exe 独立跑 `--uninstall-cleanup` exit 0，内嵌 deps/runtimeconfig 解析正常。**已部署（2026-12-07 20:51，用户说「部署 v1.1.28 到 D:\WallpaperGuard\app」）**：停 PID 2156 → 备份 `app.bak-v1127`（7 文件，1.1.27.0）→ copy dist 7 文件 → 核对 1.1.28.0 / 533,504 B / 图标 32x32 / exe `CB997FE713355427` + dll `28018BE494DE6BE4` + Core `6E91DD613C3E3044` 均与 dist 逐位相同 → `--minimized` 重启 PID 37800；配置 SHA16 前后 `22B4BDD7D5E0996B`、影子 1090 → 1090、日志走完 未启动→启动对账→对账中→监控中(绿)，WARN 仅 `E:\SteamLibrary` 噪声、ERROR 0。（`D:\WallpaperGuard\app` 仍是 1.1.27.0，等用户授权）。
**144 DPI 没截图**：本机桌面只有 96 DPI（`GetDpiForWindow` 返回 96），无法造出 144 DPI 窗口；96 DPI 的卸载窗口截图在 `.test-temp/rfprobe/shot-96.png`，dpiAware 的依据是 manifest 原先缺声明这一事实。

## 0.6 v1.1.28（自包含包单文件化 + 卸载结果窗口；2026-12-07 20:51 已部署）

**用户 m00165 原文「还有个问题，selfcontained这类安装包安装完后，软件文件夹内文件太杂乱」+ m00009/m00012 原文「卸载功能没问题，就是卸载完会出现这个弹窗，占全屏，还没关闭按钮，只能通过任务栏关闭，希望改进」。** 自包含包安装目录 465 个文件 → 3 个（离线单文件打包装在 `tools/Bundler`，因为离线环境跑不了 `PublishSingleFile`）；卸载结果改用固定 720x520 的 `UninstallResultForm`（有「关闭」按钮）；`app.manifest` 补 `<dpiAware>true</dpiAware>`。门禁 725 / 37 / 0 警告，两种包 4,301,824 B / 70,945,792 B。

## 0.7 v1.1.27（四诉求 + ⑨ 事故防护；2026-12-07 18:25 已部署）

**用户 m00520「卸载后软件的相关目录都还在、软件依旧能打开」+ m00547「影子文件夹也该清除，但备份过的文件不能动」**。构建 0 警告 0 错误（App / SelfTest / 新增的 `.test-temp/compilecheck` net48 编译检查三个都过）；自检 **725 项 / 0 失败**、安装器逻辑测试 **37 项 / 0 失败**、端到端卸载演练 **16 项 / 0 失败**（三者均在 ⑨ 的最终代码 + 最终安装包上实测，e2e 含 Round C 事故复刻）；两种安装包都已用本轮代码重建（**最终版见 0.2.1 的 ⑨ 门禁段**：4,298,752 B / 72,367,616 B，FileVersion 均 1.1.27.0、图标 32x32）；dist 同步为 1.1.27.0（exe `511BE86D73AD4E1A` / dll `68DF79641793BB6C` / Core `DBB959E8EAE87146`，均 SHA256 前 16 位）。

**端到端演练（`.test-temp/e2e-uninstall.ps1`，用户 m01812 授权）揪出两条逻辑测试覆盖不到的 bug，均已修：**
- **静默卸载没搬家**：`--from-temp` 只挂在新登记的命令上，老版本注册表里的 `--uninstall` 与用户直接双击走的 `--uninstall --silent` 都不经过它——就地跑、自己删不掉自己，目录于是留着。现在 `Main` 里补一条：要卸载 + 静默 + 自己不在 `%TEMP%` 就先搬家（新抽 `IsTempLocation` 判重，不套娃）。
- **删除判据太宽（数据安全）**：`UninstallCleanup.IsOwnShadowRoot` 原样复用 `ShadowStore.LooksLikeLegacyShadowRoot`，后者**看到任意一个 uint 名子目录就认领**——演练 B 段把 ShadowRoot 指到含 `user-notes.txt` 与 `999999\scene.pkg` 的陌生目录，被整目录删掉。现在只认归属标记或 `index.json` / `.bak`，`RunP18` 加了「只有 `2024\` 子文件夹的用户目录不认领」这条回归断言（旧判据下必 FAIL）。

**已做（2026-12-07 18:25，用户 m03785「部署 v1.1.27并清理 6 个」）**：① 部署到 `D:\WallpaperGuard\app`（1.1.25.0 → 1.1.27.0，旧版整份备份为 `app.bak-v1125`，重启后 PID 2156，启动日志「WallpaperGuard 启动」+ 对账正常，配置 SHA 前后一致 `22B4BDD7D5E0996B`，影子 1090 子目录前后一致）；② 6 个 `D:\WallpaperGuard\e2e-*` 演练目录全部**送进回收站**（可恢复，非永久删除），`LEFT=0`。

### 0.2.1 事故 + 防护（⑨，2026-12-07 18:05 记录，**已过门禁**）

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

**能用；最新版 v1.3.0 已部署（主界面版本号 + GitHub 仓库链接 + MIT LICENSE + 可选代码签名流程）；真实安装位为 v1.3.0.0（正在保护 1123 张影子）**：`D:\WallpaperGuard\app` 现为 **v1.3.0.0**（2026-12-18 19:08 部署，用户 m00357「先部署吧」，脚本 `tools/deploy/deploy-app.ps1`；旧版 1.2.2.0 整份备份为 `app.bak-v122`，7 文件）。部署后实测：配置 SHA16 前后都是 `FF450C07FD344B31`、影子 **1123 → 1123**、三个二进制与 `dist\` 逐位相同、新实例启动日志 8 行全是 INFO（无 WARN / ERROR / 自愈 / 全量重建）。**v1.2.2（12-12 出包，已部署后被 1.3.0 覆盖）修的是自检自己闯的祸**：`SelfTest` 的 `RunP18` case4 用空配置跑卸载清理，缺字段反序列化出**出厂默认影子路径**，把本机真实影子根整根删了——当天六次「自动对账：发现 1120 张全缺 → 全量重建」全是这么来的（详见第 0.1.1 节）。现在 case4 改用沙箱内自建影子根，生产侧另加两道加固：配置没显式写 `ShadowRoot` 就**不按默认路径删**；自动对账发现「索引里有、磁盘上一张都没有」时记 **ERROR** 并补写归属标记，不再静默全量重建。**v1.2.1（12-12 出包，未部署）做日志降噪**：刷新失败改指数退避（10→20→40…300 秒封顶）且同一张只提示一次；「扫描不完整 / ACF 读取失败 / 跳过孤儿回收」三条提示各走一个 `ScanWarningGate`，同一条消息 30 分钟内只写一次。两版行为都不变，配置/影子/备份目录全照用，装上就是覆盖安装。库里那条失效的 `E:\SteamLibrary` 登记（每 2 分钟一条噪声的唯一来源）已于 16:38 删掉，见第 0.2 节。

### 版本台账（一句话一版；为什么这么改看 `CHANGELOG.md` 对应小节）

| 版本 | 一句话 | 自检项数 | 部署 |
|---|---|---|---|
| 1.3.0 | 主界面标题显示版本号、页脚「GitHub 仓库」链接；新增 MIT LICENSE；安装包脚本支持可选代码签名（当前无受信任证书，仍为 NotSigned） | **782** | **已部署**（12-18 19:08，备份 `app.bak-v122`） |
| 1.2.2 | 自检不再误删真实影子根（P18 case4 用空配置反序列化出出厂默认影子路径）；生产侧加固：配置没显式写 `ShadowRoot` 就不按默认路径删、对账发现「索引有/磁盘空」记 ERROR 并补归属标记 | **770** | **已部署**（12-12 19:05，备份 `app.bak-v120`） |
| 1.2.1 | 日志降噪：工坊更新刷新失败改指数退避（10→20→40…300 秒封顶）+ 同一张只提示一次；三条「扫描不完整 / ACF 失败 / 跳过孤儿回收」提示各走一个闸门，同一条消息 30 分钟内只写一次 | **763** | 12-12 出包，**未单独部署**（被 1.2.2 直接取代，改动都在 1.2.2 里） |
| 1.2.0 | 影子体检自愈（索引与磁盘不符且内容还在就按当前内容重建，内容读不到只告警不动）+ 版本号改语义化三段（1.2.0 起，安装包对升级/降级/重装只提示不拦） | **746** | **已部署**（12-12 15:41，备份 `app.bak-v1130`） |
| 1.1.30 | Steam 所有删除指令统一备份，主动取消也不再直接删影子；备份由用户自行删除 | **733** | **已部署**（12-10 23:02，PID 17040，备份 `app.bak-v1129`） |
| 1.1.29 | 卸载清单化（`install-manifest.txt`）：只删本程序装的文件，用户放进去的文件/目录一律保留；卸载器就地也能延迟自删，安装目录随之清空 | **725** | **已部署**（12-07 22:22，PID 35392，备份 `app.bak-v1128`） |
| 1.1.28 | 自包含包收成单个 exe（安装目录 465 → 3 个文件）+ 卸载结果窗口（固定尺寸、有「关闭」）+ 安装器补 DPI 感知 | **725** | 12-07 20:51，PID 37800，备份 `app.bak-v1127` |
| 1.1.27 | 卸载真正删干净（影子跟着删、备份一个字不碰）+ ⑨ 事故防护：卸载收尾清理必须核对「这个数据目录是不是这次卸载的」 | **725** | 12-07 18:25，PID 2156，备份 `app.bak-v1125` |
| 1.1.26 | 安装包自己找到上一次装在哪（`--from-temp` 搬家）；**出过包、从未部署，文档没单列，改动并进 1.1.27** | — | 未部署 |
| 1.1.25 | 第二轮审计 19 条（3 条数据安全：影子不完整不算成功 / 备份根与影子根重合保护 / 清理中断仍实测） | 673 | 12-06 19:32，PID 45328 |
| 1.1.24 | 审计修复 20 项（不再误搬还在的壁纸影子 / 影子根归属标记 / 鲁棒性收口） | 642 | 12-06 18:14，PID 37972 |
| 1.1.23 | 自动对账只补建、不回收孤儿（多库漏读不再误备份） | 588 | 12-06 11:59，PID 26140 |
| 1.1.22 | 自动对账 120 s + 内置使用说明 + 说明改新人版 | 578 | 12-05 23:20，PID 46960 |
| 1.1.21 | 单实例改 `Global\`（拿不到退回 `Local\`） | 520 | 12-05 19:31，PID 14728 |
| 1.1.20 | PERF 中危 5 条收口（备份后增量累加 / 脱 UI 线程 / 脏检查） | 502 | **未部署** |
| 1.1.19 | `index.json` 批量落盘（建影子 2433 → 908 ms） | 483 | 12-05 18:27，PID 36248 |
| 1.1.18 | PERF 4 条高危（空转 CPU 归零 / 对账尾 1853 → 45 ms） | 468 | 12-05 18:13，PID 35076 |
| 1.1.17 | 审计 5 条 Medium（配置不误判损坏 / 命令行错误退出 / 日志 8 MB 上限 / 引号转义） | 468 | 12-05 12:20，PID 12624 |
| 1.1.16 | 补「影子缺失」气泡（五条备份结局里唯一不吭声的一条） | 421 | 12-04 21:22，PID 38288 |
| 1.1.15 | 换机自愈 + 便携数据目录 + 多库展示 | 415 | 12-04 20:36，PID 33356 |
| 1.1.14 | 按钮黑底修复 + 托盘图标放大 | 386 | 12-04 18:30，PID 31200 |
| 1.1.13 | 回收站双层实测保险（删前删后都查条目数） | 386 | 12-03 22:28，PID 38660 |
| 1.1.12 | 程序内清理旧备份（只进回收站） | 378 | 12-03 21:48，PID 36132 |
| 1.1.11 | 磁盘余量预警 + 影子体检 | 333 | 12-03 20:52，PID 18012 |
| 1.1.10 | 路径设置入口（运行中重开向导） | 280 | 12-03 20:02，PID 20256 |
| 1.1.9 | 首次运行引导 | 264 | 12-03 19:25，PID 23636 |
| 1.1.8 | 备份容量统计 | 229 | 12-02，PID 25208 |
| 1.1.7 | 暂停监控 | 217 | 12-02 22:04，备份 `app.bak-v114` |
| 1.1.0–1.1.6 | 保护核心 → 主界面 → 圆角控件 → 原图图标 → DPI 缩放 → 备份详情（v1.1.5/1.1.6 从未单独部署） | 145–190 | 12-01 起逐版覆盖 |

> 部署历史明细（每版的旧 PID、哈希、日志行数）在 **`HANDOFF.md` 第 4 节**；版本演进的技术理由在 `CHANGELOG.md`。

## 2. 版本与落点

| 项 | 值 |
|---|---|
| 版本 | **v1.3.0**（唯一来源：`src/WallpaperGuard.App/WallpaperGuard.App.csproj` 的 `<Version>`，与 `tools/Setup/build-installer.ps1` 默认值、`tools/Setup/Installer.cs` `AppVersion` 三处一致；两种 1.3.0 安装包已出，已部署到真实安装位） |
| exe | `dist\WallpaperGuard.exe` = **1.3.0.0**，533,504 B，图标 32x32（`ExtractAssociatedIcon` 实测）；`WallpaperGuard.dll` **3,174,912 B** / `WallpaperGuard.Core.dll` **165,888 B**（1.3.0 新增 `AppInfo`、`OpenUrl` 与界面版本/仓库文案） |
| 校验（SHA256 前 16 位） | exe **`5C7FDE236CDC2D56`** / dll **`35236EEBBA8B2EBA`** / Core **`CD94D31C1AC8061B`**（v1.3.0，已部署；真实安装位与 dist 逐位相同） |
| 安装包 | **1.3.0**：`installer\WallpaperGuard-Setup-1.3.0.exe` **4,316,672 B**（`5126D3C126A7D483`）/ `-1.3.0-selfcontained.exe` **70,955,008 B**（`0458FC9713B1A2B0`），FileVersion 均 1.3.0.0、未签名（NotSigned）；旧版 1.2.2 / 1.2.1 / 1.2.0 / 1.1.30 / 1.1.29 / 1.1.28 / 1.1.27 的包仍在 `installer\` 里可回退 |
| 提交 | **v1.3.0：已提交**（标题「v1.3.0：主界面版本号与 GitHub 仓库链接 + MIT LICENSE + 可选代码签名流程」，2026-12-18，源码 + 版本三处 + 两种安装包脚本 + 文档）；**v1.2.2：已提交**（标题「v1.2.2：自检不再误删真实影子根（P18 空配置回退出厂默认路径）+ 影子根丢失时记 ERROR 并补归属标记」，2026-12-12，12 文件 +220/-38，含 `UninstallCleanup` 的 `shadowDeclared` 闸 + `DeclaresProperty`、`ShadowStore.RestoreMarker`、`GuardEngine` 对账告警、P18 case4/case4b + P17 4 条断言、版本号三处 + 五份文档；精确哈希看 `git log -1 --format=%h`）；**v1.2.1：已提交**（标题「v1.2.1：日志降噪（刷新失败指数退避 + 同组提示 30 分钟去重）」，2026-12-12，11 文件 +260/-35，含 `ScanWarningGate` 与 `RefreshBackoffSeconds` 两处新代码 + `RunP17` 新增 17 条断言 + 四份文档；精确哈希看 `git log -1 --format=%h`）；**v1.2.0：已提交**（标题「v1.2.0：影子体检自愈 + 版本号改语义化三段（含 v1.1.30 未提交的改动）」，2026-12-12，14 文件 +426/-66；同一次提交带上了 12-10 已部署但一直没提交的 v1.1.30 改动——`WorkshopLog.cs` 的删除指令统一备份；精确哈希看 `git log -1 --format=%h`；部署后另有一次文档提交，把安装位状态改成「已部署」并新增 `tools/deploy/deploy-app.ps1` 等 3 个脚本）；v1.1.28：已提交（提交标题「v1.1.28：自包含安装包收成单个 exe + 卸载结果窗口」，2026-12-07 20:26，单文件打包 + 卸载窗口 + dpiAware + 文档，14 个文件 +186/-36）；v1.1.27 的 `fe77ba9` → `8869103` → `d79f651` → `30b14bd` → `da279f6` 见 `PROGRESS-ARCHIVE.md` |
| 开发/发布 | `D:\Work place\DSH\wallpaper` → `dist\` |
| **安装位** | `D:\WallpaperGuard\app` —— **当前 v1.3.0.0**（2026-12-18 19:08 部署，用户 m00357「先部署吧」，脚本 `tools/deploy/deploy-app.ps1`）；旧版 1.2.2.0 整份备份为 `app.bak-v122`（7 文件），再前的 1.2.0.0 为 `app.bak-v120`（7 文件），再前的 1.1.30.0 为 `app.bak-v1130`（7 文件），再前的 1.1.29.0 为 `app.bak-v1129`（7 文件），再前的 1.1.28.0 为 `app.bak-v1128`（7 文件），再前的 1.1.27.0 为 `app.bak-v1127`（7 文件）。PID 每次重启都变，以 `Get-Process WallpaperGuard` 的 `Path` 是否以 `D:\WallpaperGuard\app\` 开头为准（不是 PID） |
| 回滚 | 把 `D:\WallpaperGuard\app.bak-v122`（1.2.2.0）整目录复制回 `app`；再往前的 `app.bak-v120`（1.2.0.0）、`app.bak-v1130`（1.1.30.0）同理；更早的 `app.bak-v1129`(1.1.29) / `v1128`(1.1.28) / `v1127` / `v1125` / `v1124` / `v1123` / `v1122` / `v1121` / `v1119` / `v1118` / `v1117` / `v1116` / `v1115` / `v1114` / … / `v114` 同名同理 |
| **运行时配置** | `%APPDATA%\WallpaperGuard\config.json`（**不是** `D:\WallpaperGuard\config.json`）；状态 `state.json`、日志 `logs\guard-yyyyMMdd.log` 同目录 |
| 影子 | `D:\WallpaperGuard\shadow`（须与工坊内容同卷，现 1120 张） |
| 备份 | `D:\steam\steamapps\common\wallpaper_engine\projects\myprojects` |

> 历史每版的 dll/Core 哈希与提交号已移到 **`PROGRESS-ARCHIVE.md`**（只在要核对某版二进制时才需要）。

## 3. 门禁现状（最近一次实测，2026-12-18 v1.3.0）

| 项 | 结果 |
|---|---|
| 构建（v1.3.0） | **0 警告 0 错误**（2026-12-18：App 与 SelfTest 两个 csproj 都 exit 0） |
| 自检 `--phase all`（v1.3.0） | **782 项 / 失败 0 / 退出码 0**（2026-12-18）——770 → 782 共 +12：`RunP8` 新增版本号格式化、主窗口标题、仓库链接/提示、打开失败提示等文案断言 |
| 安装包（v1.3.0） | **4,316,672 B**（`5126D3C126A7D483`）/ **70,955,008 B**（`0458FC9713B1A2B0`），FileVersion 均 **1.3.0.0**、图标 32x32、签名状态 **NotSigned**；`dist\WallpaperGuard.exe` 533,504 B（`5C7FDE236CDC2D56`）、`WallpaperGuard.dll` 3,174,912 B（`35236EEBBA8B2EBA`）、`WallpaperGuard.Core.dll` 165,888 B（`CD94D31C1AC8061B`） |
| 安装包验收（v1.3.0，隔离目录 `.test-temp\gate130`，脚本 `.test-temp\gate130-accept.ps1`） | 框架依赖装完 **8 文件**（7 个程序文件 + `install-manifest.txt`）、自包含装完 **4 文件**，两边 `WallpaperGuard.exe` FileVersion 都是 **1.3.0.0**、签名 NotSigned；包内说明书第 3 行 `v1.3.0`（2026-12-18）；从各自目录跑 `--uninstall-cleanup --install-dir <隔离目录> --keep-data` **两包都 exit 0**；真实安装位、真实配置与 `D:\WallpaperGuard\shadow` 全程未触碰 |
| UI 截图复核（v1.3.0） | **未执行**：部署前真实实例占用 `Global\WallpaperGuard.SingleInstance`，停实例做 96/144 DPI 截图未获授权；部署后尝试对已运行的 1.3.0 实例做只读截图，但 auto-mode 拒绝 `danger-full-access` 提权；界面改动已通过自检文案断言，截图待获授权或后续补 |
| 部署（v1.3.0） | **已部署**（2026-12-18 19:08，用户 m00357「先部署吧」，脚本 `tools/deploy/deploy-app.ps1`）：旧版 1.2.2.0 整份备份 `app.bak-v122`（7 文件），覆盖后 `NEW_VERSION=1.3.0.0`、exe/dll/Core 与 dist 逐位相同、配置 SHA16 `FF450C07FD344B31` 前后一致、影子 1123 → 1123；新实例 PID 19128，启动日志 8 行全 INFO，无 WARN/ERROR |
| 构建（v1.2.2） | **0 警告 0 错误**（2026-12-12 18:58：App 与 SelfTest 两个 csproj 都 exit 0） |
| 自检 `--phase all`（v1.2.2） | **770 项 / 失败 0 / 退出码 0**（2026-12-12 18:58）——763 → 770 共 +7：`RunP18` case4 改写（+1「沙箱里的影子照删」）、新增 case4b（+2）、`RunP17` 新增 `RestoreMarker` 四条（+4） |
| **回归验证（v1.2.2 的核心门禁）** | 修复前后各跑一次完整 `--phase all`，并测 `D:\WallpaperGuard\shadow`：**修复前跑完根被删（dirs=0 / 根不存在）**，修复后跑完仍是 `dirs=1120 idx=true`（18:5x 首次验证，19:03 提交后再复跑一次：**before 1120 / after 1120 / EXIT=0 / 770 项**）。此前六次「发现 1120 张全缺 → 全量重建」全部由这一条复现。归属标记 `.wallpaperguard-shadow` 当时仍缺（安装位跑的 1.2.0.0 没有 `RestoreMarker`）；**19:05 部署 1.2.2 后第一轮对账已自动补写**（114 B，C/M 时间 19:05:51.887，与启动同毫秒） |
| 安装包（v1.2.2） | **4,313,600 B**（`ECD2456CE7AFCA6D`）/ **70,953,984 B**（`49343F1C86F1E923`），FileVersion 均 **1.2.2.0**；`dist\WallpaperGuard.exe` 533,504 B（`C0C7238B4B661F66`）、`WallpaperGuard.dll` 3,172,864 B（`518CEE15078DE4D9`）、`WallpaperGuard.Core.dll` 165,376 B（`64492BA24308B5AF`）；dist 与两个包的 `ExtractAssociatedIcon` 均 32x32 |
| 安装包验收（v1.2.2，隔离目录 `.test-temp\gate122c`，脚本 `.test-temp\gate122-accept.ps1`） | 框架依赖装完 **8 文件**（7 个程序文件 + `install-manifest.txt`）、自包含装完 **4 文件**，两边 `WallpaperGuard.exe` FileVersion 都是 **1.2.2.0**；包内 `使用说明.md`（**9,748 B**）第 3 行 `> 适用版本：**v1.2.2**（2026-12-12）`；从各自目录跑 `--uninstall-cleanup --install-dir <隔离目录> --keep-data` **两包都 exit 0**，报告写明「属于另一份 WallpaperGuard 安装，不是这份安装的影子目录」——真实 `D:\WallpaperGuard\shadow` 前后都是 **1120 张**、`%APPDATA%` 全程未动 |
| 部署（v1.2.2） | **已部署（2026-12-12 19:05）**：`tools/deploy/deploy-app.ps1` → `DIST_VERSION=1.2.2.0` / `APP_VERSION_BEFORE=1.2.0.0` / `CONFIG_SHA16_BEFORE=FF450C07FD344B31` / `SHADOW_DIRS_BEFORE=1120` / `STOP PID=30992` `STOPPED tries=1` / `BACKUP_OK 7 files -> app.bak-v120` / `COPIED 7 files` / `NEW_VERSION=1.2.2.0` `NEW_BYTES=533504` `NEW_ICON=32x32` / 三哈希 `same=True` / `RUN_PID=15372` `RUN_VERSION=1.2.2.0` / `CONFIG_SHA16_AFTER=FF450C07FD344B31` / `SHADOW_DIRS_AFTER=1120` / `DONE`（EXIT=0）。部署后新实例日志只有 8 行 INFO，**无 WARN / ERROR / 自愈 / 全量重建**；归属标记由 `RestoreMarker` 自动补上 |
| 库登记（v1.2.1 的第 2 条） | **已完成（2026-12-12 16:38）**：用户关掉 Steam 后删掉 `D:\steam\steamapps\libraryfolders.vdf` 的 `"1" E:\SteamLibrary` 段（607 → 383 B，只剩 `d:\steam`，431960 仍在），改前备份 `libraryfolders.vdf.bak-20261212-1635` |

以下保留 v1.2.1 的历史门禁。

| 项 | 结果 |
|---|---|
| 构建（v1.2.1） | **0 警告 0 错误**（2026-12-12 16:20：App 与 SelfTest 两个 csproj 都 exit 0） |
| 自检 `--phase all`（v1.2.1） | **763 项 / 失败 0 / 退出码 0**（2026-12-12 16:24）——746 → 763 = `RunP17` 尾部新增 17 条（退避纯函数 7 + `ScanWarningGate` 6 + 「同一张刷新失败只记一条 WARN」端到端 4）；单跑 `--phase p17` = 90 项全绿 |
| 安装包（v1.2.1） | **4,312,064 B**（`A2A06CE903644EF1`）/ **70,953,472 B**（`00AD15A07DC36C43`），FileVersion 均 **1.2.1.0**；`dist\WallpaperGuard.exe` 533,504 B（`566B7701EEA69183`）、`WallpaperGuard.dll` 3,172,864 B（`E75FD0255AD0E145`）、`WallpaperGuard.Core.dll` 163,840 B（`A64D041CF439739A`）；dist 与两个包的 `ExtractAssociatedIcon` 均 32x32 |
| 安装包验收（v1.2.1，隔离目录 `.test-temp\gate121c`，脚本 `.test-temp\gate121-accept.ps1`） | 框架依赖装完 **8 文件**（7 个程序文件 + `install-manifest.txt`）、自包含装完 **4 文件**，两边 `WallpaperGuard.exe` FileVersion 都是 **1.2.1.0**；包内 `使用说明.md`（**9,748 B**）第 3 行 `> 适用版本：**v1.2.1**（2026-12-12）`；从各自目录跑 `--uninstall-cleanup --install-dir <隔离目录> --keep-data` **两包都 exit 0**（内嵌运行时/deps 解析正常）——真实 `D:\WallpaperGuard\shadow` 与 `%APPDATA%` 全程未动 |
| 部署（v1.2.1） | **未部署**（等用户授权）；安装位上仍是 v1.2.0.0 |

以下保留 v1.2.0 的历史门禁与部署证据。

| 项 | 结果 |
|---|---|
| 构建（v1.2.0） | **0 警告 0 错误**（2026-12-12 15:00：App 与 SelfTest 两个 csproj 都 exit 0） |
| 自检 `--phase all`（v1.2.0） | **746 项 / 失败 0 / 退出码 0**（2026-12-12 15:04）——733 → 746 = `RunP12` 新增 13 条影子自愈断言（`InspectHealth` 收集 id 3 条 + 重建成功 4 条 + 内容目录读不到时跳过 4 条 + 复原收尾 2 条）；单跑 `--phase p12` = 66 项全绿 |
| 安装包（v1.2.0） | **4,311,040 B**（`72C8EADBBF32AD3C`）/ **70,952,960 B**（`5D89054D4D3594AF`），FileVersion 均 **1.2.0.0**；`dist\WallpaperGuard.exe` 533,504 B（`40FFA212F3DB550B`）、`WallpaperGuard.dll` 3,172,864 B（`4C3451475453B8C6`）、`WallpaperGuard.Core.dll` 162,816 B（`613B8C4847BECDFF`）；dist 与两个包的 `ExtractAssociatedIcon` 均 32x32 |
| 安装包验收（v1.2.0，隔离目录 `.test-temp/gate120b`） | 框架依赖装完 **8 文件**（7 个程序文件 + `install-manifest.txt`）、自包含装完 **4 文件**，两边 `WallpaperGuard.exe` FileVersion 都是 **1.2.0.0**；包内 `使用说明.md`（**9,748 B**）第 3 行 `> 适用版本：**v1.2.0**（2026-12-12）`、且含「影子体检自愈」问答；从各自目录跑 `--uninstall-cleanup --install-dir <隔离目录> --keep-data` **两包都 exit 0**（内嵌运行时/deps 解析正常），报告均写明「安装目录不是本次卸载程序所在那份，本次收尾不删影子与数据目录」——真实 `D:\WallpaperGuard\shadow` 与 `%APPDATA%` 全程未动 |
| **部署（v1.2.0）** | **已部署（2026-12-12 15:41，用户 m01237「部署」，脚本 `tools/deploy/deploy-app.ps1`，exit 0）**：`DIST_VERSION=1.2.0.0` / `APP_VERSION_BEFORE=1.1.30.0` → 停 PID 20828（tries=1）→ 旧目录整份 `Move-Item` 成 `app.bak-v1130`（7 文件）→ copy 7 文件 → `NEW_VERSION=1.2.0.0` / `NEW_BYTES=533504` / `NEW_ICON=32x32` / 三个 SHA256 与 dist `same=True` → `--minimized` 重启 → 配置 SHA16 前后均 `FF450C07FD344B31`、影子 1119 → 1119；日志走完 未启动(灰)→启动对账→对账中→监控中(绿)，WARN 只有已知 `E:\SteamLibrary` 扫描不完整噪声，ERROR 0；部署后独立复核索引 1119 条 0 不符 / 0 缺失 / 0 无记录，3665307769 影子 43 文件 / 45,886,911 B 与内容目录实测一致 |

以下保留 v1.1.30 的历史门禁与部署证据。

| 项 | 结果 |
|---|---|
| 构建（v1.1.30） | **0 警告 0 错误**（2026-12-10：`dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`） |
| 自检 `--phase all`（v1.1.30） | **733 项 / 失败 0 / 退出码 0**（2026-12-10） |
| 安装包（v1.1.30） | **4,305,408 B**（`e81e65799a29e7aa`）/ **70,949,888 B**（`f6418b785e5ec775`），FileVersion 均 1.1.30.0；dist 图标 32x32 |
| **部署（v1.1.30）** | **已部署（2026-12-10 23:02，用户 m00449「部署」，脚本 `.test-temp/deploy-v1130.ps1`，exit 0）**：`DIST_VERSION=1.1.30.0` / `APP_VERSION_BEFORE=1.1.29.0` → 停 PID 10420（tries=1）→ 整份备份 `app.bak-v1129`（7 文件，1.1.29.0）→ copy dist 7 文件 → 校验 `1.1.30.0` / 533,504 B / 图标 32x32 / exe `C9170C15FFEFF7A5` + dll `CA42E88BD784AE79` + Core `D8DFD207033542C2` 与 dist 逐位相同 → `--minimized` 重启 PID 17040（`RUN_VERSION=1.1.30.0`）；事后：配置 SHA16 前后 `FF450C07FD344B31` 一致、影子 1119 → 1119 一致、日志走完「未启动(灰)→启动对账→对账中→监控中(绿)」、WARNERR 尾 60 行 22 条（全是已知 `E:\SteamLibrary` 扫描不完整噪声与 stale 影子索引体检告警），ERROR 0；DPI 120 系数 1.25 客户区 1125x850 |

以下保留 v1.1.29 及更早版本的历史门禁与部署证据。

| 门禁 | 结果 |
|---|---|
| **部署（v1.1.29）** | **已部署（2026-12-07 22:22，用户 m01306「部署 v1.1.29 到 D:\WallpaperGuard\app」，脚本 `.test-temp/deploy-v1129.ps1`，exit 0）**：`DIST_VERSION=1.1.29.0` / `APP_VERSION_BEFORE=1.1.28.0` → 停 PID 37800（tries=1）→ 整份备份 `app.bak-v1128`（7 文件，1.1.28.0）→ copy dist 7 文件 → 校验 `1.1.29.0` / 533,504 B / 图标 32x32 / exe `F5734E452C2E7AE3` + dll `3745663103EA3949` + Core `CAF6A32910FB202F` 与 dist **逐位相同** → `--minimized` 重启 PID 35392（`RUN_VERSION=1.1.29.0`）；事后：配置 SHA16 前后 `22B4BDD7D5E0996B` 一致、影子 1090 → 1090 一致、日志走完「未启动(灰)→启动对账→对账中→监控中(绿)」、WARNERR 尾 60 行 5 条（全是已知 `E:\SteamLibrary` 噪声与一条「跳过孤儿影子回收」）、ERROR 0；界面 DPI 120 系数 1.25 客户区 1125x850 |
| 构建（v1.1.29） | **0 警告 0 错误**（2026-12-07 22:15）：`dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`；`build-installer.ps1` 连编两个包都 exit 0 |
| 自检 `--phase all`（v1.1.29） | **725 项 / 失败 0 / 退出码 0**（2026-12-07 22:15）——本版只动 `tools/Setup`，App/Core 逻辑零改动，项数与 v1.1.27/28 相同 |
| 安装器逻辑测试 `.test-temp/setuptest.ps1`（v1.1.29） | **52 项 / 失败 0 / 退出码 0**（2026-12-07 22:11，沙箱 `sandbox-221131`）；37 → 52 = 新增 [H] `OwnFiles` 16 条（清单命中/大小写/子目录取末段/清单自身/拒绝用户 png 与 log；无清单时 exe、`PresentationFramework.dll`、deps、runtimeconfig、pdb 命中，`笔记.txt`/`screenshot.png`/`备份.zip` 不命中） |
| 发布 + 两种包（v1.1.29） | `dist` = **1.1.29.0**（exe 533,504 B `F5734E452C2E7AE3` / dll 3,171,840 B `3745663103EA3949` / Core 159,232 B `CAF6A32910FB202F`）；包 `installer\WallpaperGuard-Setup-1.1.29.exe` **4,305,408 B**（`7CA94A8BE4304A4E`）/ `-1.1.29-selfcontained.exe` **70,949,888 B**（`0D7889BFBA8B0715`） |
| **端到端卸载实测（v1.1.29，四个用例）** | `.test-temp/e2e-v1129b.ps1`，隔离根 `.test-temp/e2e2-v1129b-221343`，全部 exit 0：<br>① 干净安装→卸载（框架依赖，装完 8 文件）→ `dir gone after ticks=0` / `dir exists=False`；② 同（自包含，装完 4 文件）→ `dir exists=False`；③ 投入 `user-notes.txt` + `user-shot.png` + `my-stuff\keep.bin` 后卸载（框架依赖）→ `remaining count=4`（只有这三样 + 目录）、`self still there=False`、三条 `kept=True`；④ 同（自包含，`self still there=False`） |
| 构建（v1.1.28） | **0 警告 0 错误**（2026-12-07 20:16）：`dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`；安装包构建脚本自身连编两个包都 exit 0 |
| 自检 `--phase all`（v1.1.28） | **725 项 / 失败 0 / 退出码 0**（2026-12-07 20:16）——本版只动安装器与文档，App/Core 逻辑零改动，项数与 v1.1.27 相同 |
| 安装器逻辑测试 `.test-temp/setuptest.ps1`（v1.1.28） | **37 项 / 失败 0 / 退出码 0**（2026-12-07 20:16，沙箱 `sandbox-201637`） |
| 发布 + 两种包（v1.1.28） | `dist` = **1.1.28.0**（exe 533,504 B `CB997FE713355427` / dll `28018BE494DE6BE4` / Core `6E91DD613C3E3044`，图标 32x32）；包 `installer\WallpaperGuard-Setup-1.1.28.exe` **4,301,824 B**（`D05E6C3FC342C6F8`）/ `-1.1.28-selfcontained.exe` **70,945,792 B**（`878DA20B22DFB965`），FileVersion 均 1.1.28.0 |
| **自包含包隔离实测（v1.1.28，新增）** | 静默安装到 `.test-temp/inst-sc-1128a/app` → 日志「已解出 3 个文件，共 134.9 MB」「已核对 3 个文件与安装包一致」，目录只有 `WallpaperGuard.exe`(70,498,981 B) + `WallpaperGuard-Uninstall.exe` + `使用说明.md`（共 138,144 KB）；从该目录静默卸载 exit 0（只剩运行中的卸载器，预期）；单文件 exe 单独跑 `--uninstall-cleanup` exit 0 → 内嵌 deps/runtimeconfig 解析正常。**旧版同一条路径是 465 个平铺文件 / 164.8 MB** |
| **部署（v1.1.28）** | **已部署（2026-12-07 20:51，用户原话「部署 v1.1.28 到 D:\WallpaperGuard\app」，脚本 `.test-temp/deploy-v1128.ps1`，exit 0）**：停 PID 2156（tries=1）→ 整份备份 `app.bak-v1127`（7 文件，1.1.27.0）→ copy dist 7 文件 → 校验 1.1.28.0 / 533,504 B / 图标 32x32 / exe `CB997FE713355427` + dll `28018BE494DE6BE4` + Core `6E91DD613C3E3044` 与 dist 逐位相同 → `--minimized` 重启 PID 37800（`RUN_VERSION=1.1.28.0`）；事后：配置 SHA16 前后 `22B4BDD7D5E0996B` 一致、影子 1090 → 1090 一致、日志走完「未启动→启动对账→对账中→监控中(绿)」、WARN 仅 `E:\SteamLibrary`（目录不可访问，已知噪声）、ERROR 0；界面 DPI 120 系数 1.25 客户区 1125x850 |
| 构建（App + SelfTest + net48 编译检查，v1.1.27 第二轮） | **0 警告 0 错误**（2026-12-06 22:41-22:43）：`dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`、`dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release`、`dotnet build .test-temp/compilecheck/compilecheck.csproj -c Release`（**新增**：net48 + WinExe，用 `<Compile Include>` 链 `tools/Setup/{AssemblyInfo,Installer,InstallerForm,Program}.cs` + 生成的 `version.g.cs`，直接在默认沙箱里编，不需要 PowerShell 提权）三条退出码均 0 |
| 自检 `--phase all`（v1.1.27 + ⑨） | **725 项 / 失败 0 / 退出码 0**（2026-12-07 18:03 实测，用户 m03545「允许提权跑 dotnet build」授权；700 + ⑨ 新增 25 = `RunP18` 事故防护 19 + `RunP14` 的 `--install-dir` 6）。P18 的 20 条全绿：归属判据 4（含新增的「只有数字命名子文件夹的用户目录不认领」回归）、影子/配置删除与备份零改动 4、陌生目录 3、缺配置 2、`--keep-data` 2、坏配置 2、报告文案 3。注意用 `dotnet exec <绝对 dll 路径> --phase all` 而不是 `dotnet <dll>`——工作目录为 `C:\Windows\Temp` 时 dotnet 会把它当项目目录去枚举，报 `UnauthorizedAccessException: C:\Windows\Temp` |
| 安装器逻辑测试 `.test-temp/setuptest.ps1`（v1.1.27） | **37 项 / 失败 0 / 退出码 0**（2026-12-06 22:53，用户 m01687「允许提权跑 setuptest.ps1」授权，**本轮新代码实测**）：A 6 / B 6 / C 6 / D 5 / E 5 / F 2 / G 7；sandbox `.test-temp/setuplogic/sandbox-225357`。关键行：D 用例打印「有 1 个被占用的文件没能登记为「下次重启时替换」（这类登记需要管理员权限），已整批回滚到安装前的状态。」且 `D exe rolled back` / `D core still old` / `D no pending` 全 PASS —— 就是本版要修的那条。脚本已改成每次用 `sandbox-HHmmss` 新目录，避免旧残留影响计数断言；脚本内注释也改成纯 ASCII（PowerShell 按 GBK 读带 BOM 之外的编码时，中文注释会把后一行语句吞掉，曾导致 `New-Item -Path $sbx` 参数变空的假失败） |
| 发布（v1.1.27 + ⑨） | **已 publish（2026-12-07 18:0x，build-installer.ps1 自己 publish）**：`dist\WallpaperGuard.exe` = **1.1.27.0**、533,504 B；dll `68DF79641793BB6C` / Core `DBB959E8EAE87146` / exe `511BE86D73AD4E1A` |
| 安装包（v1.1.27 + ⑨） | **两种都已用 ⑨ 的代码重出**：框架依赖 `installer\WallpaperGuard-Setup-1.1.27.exe` **4,298,752 B**、自包含 `-selfcontained.exe` **72,367,616 B**；FileVersion 均 **1.1.27.0**、`ExtractAssociatedIcon` 均 32x32（`.test-temp/verify-pkgs.ps1` 实测）。二进制里按 UTF-16LE 搜到 `--from-temp` / `--uninstall-cleanup` / `--confirmed` / `卸载完成。`，说明新命令行开关确实进了包 |
| **端到端卸载演练 `.test-temp/e2e-uninstall.ps1`（v1.1.27 + ⑨）** | **16 项 / 失败 0 / 退出码 0**（2026-12-07 18:22，用户本轮「重跑端到端 12 项（含 -WithSharedRoundC）」授权，**最终安装包实测**，演练根 `D:\WallpaperGuard\e2e-182211`）。**Round C 已跑并证明防护生效**：装到没有 `data` 子目录的目录 → 卸载 → 真实 `D:\WallpaperGuard\shadow` **before=1090 / after=1090**（`C shared shadow root untouched` PASS），另外两条 `C install dir removed` / `C registry entry removed` 也 PASS。Round A 7 条、Round B 5 条复跑全 PASS，与上一轮一致。<br>**这是 ①–⑧ 那轮的续跑**：两轮完整「静默安装 → 静默卸载」，演练根 `D:\WallpaperGuard\e2e-122539`：<br>A 段（影子根带归属标记）7 条全 PASS：`A setup exit 0` / `A installed exe` / `A registry entry written` / `A install dir removed` / `A shadow root removed` / `A backup intact` / `A registry entry removed`。<br>B 段（ShadowRoot 指向陌生目录）5 条全 PASS：`B setup exit 0` / `B install dir removed` / `B foreign dir survived`（`user-notes.txt` 与 `999999\scene.pkg` 都还在）/ `B backup intact` / `B registry entry removed`。<br>**第一轮跑出两条真 bug**（静默卸载不搬家 → 目录留着；`IsOwnShadowRoot` 太宽 → 陌生目录被删），修完重出安装包再跑才 12/12。演练只碰 `D:\WallpaperGuard\e2e-<时间戳>\**` 与会前不存在的 `HKCU\...\Uninstall\WallpaperGuard`；`%APPDATA%\WallpaperGuard`、`D:\WallpaperGuard\app` 与 PID 45328 全程未动。<br>**但这次演练并不是完全无害**：其中一轮装到没有 `data` 子目录的目录，卸载时的 `RunCleanupViaApp` 落到 `%APPDATA%` 的真实配置上，把**真实**影子根 `D:\WallpaperGuard\shadow`（1090 张）整根删了（12:25:02 自动对账发现、12:25:30 补建 1090 张 0 失败，数据没丢）——这就是 ⑨ 事故防护的由来，见 0.1。⑨ 之后 e2e 未重跑 |
| 部署（v1.1.27） | **已部署（2026-12-07 18:25，用户 m03785 授权，脚本 `.test-temp/deploy-v1127.ps1`）**：停旧实例 PID 21256 → 整份备份为 `app.bak-v1125`（7 文件，1.1.25.0）→ copy dist → 校验 `1.1.27.0` / 533,504 B / 图标 32x32 / 三个哈希与 dist 逐位相同 → `--minimized` 重启（PID 2156，`RUN_VERSION=1.1.27.0`）。配置哈希前后一致，影子 1090 前后一致，日志尾只有长期存在的 `E:\SteamLibrary` 扫描不完整 WARN |

> **历史明细**：v1.1.25 及以前每次门禁实跑（自检项数怎么涨的、每版 publish/部署/截图/冒烟的实测值）已移到 **`PROGRESS-ARCHIVE.md`**；本表只留最近一版的 7 行。
> **性能优化的逐轮实测**（PERF 阶段一到第六轮、4 高危 + 5 中危的收益数字与口径修正）在 **`PERF-HISTORY.md`**。

## 4. 快速定位表（想改 X → 去哪）

> 行号在 **v1.1.27（2026-12-07）逐文件重新核对过一遍**（用 Node 逐文件扫符号定义行，不是估的）；但行号仍会随改动漂移——**以符号名为准**，行号只用来加速。

| 我想… | 改这里 |
|---|---|
| 改 DPI 换算规则（系数/最小缩放/行高） | `src/WallpaperGuard.Core/DpiLayout.cs`（`Plan` 55、`FontPx` 36、`LineBox` 45、`RowHeight` 51） |
| 改界面缩放取数（检测 DPI、覆盖值） | `src/WallpaperGuard.App/UiControls.cs`（`UiScale` 13、`Initialize` 27、`DetectSystemDpi` 37） |
| 改影子建立 / 备份（**数据安全路径，动前先读不变量**） | `src/WallpaperGuard.Core/ShadowStore.cs`（`ShadowHealth` 35、`EnsureOwnership` 107、`LooksLikeLegacyShadowRoot` 141（**静态，向导共用**）、`LooksLikeShadowRoot` 168、`WriteMarkerFile` 194、`CleanupStaleTemporaries` 297、`ShadowIds` 335、`Build` 351（**先改名 `.old-<guid>` 再删**）、`Remove` 485、`Backup` 509、`IsDestinationComplete` 602（**严格 `==`**）、`InspectHealth` 626、`MeasureTree` 671、`HasAnyFile` 677（first-file-wins）、`EnumerateFilesSafe` 738（**带 `onSkip` 回调**）、`SaveIndexLocked` 877），常量 `ShadowMarkerName` 63 / `RootOwned` 88 / `ShadowMarkerPath` 94，`BeginIndexBatch` 238 / `EndIndexBatch` 251 |
| 改对账 / 事件处理 | `src/WallpaperGuard.Core/GuardEngine.cs`（`BuildMissingShadowsAsync` 484（**只补建不回收**）、`ReconcileAsync` 552（**暂停时 `ignorePause` 才动**）、`ReconcileCore` 837、`ProcessOrphanShadowLocked` 1006（返回 bool：本张是否按「取消订阅」清理掉）、`BackupShadowLocked` 1042、`RefreshIndex` 1261、`ScheduleHealthScan` 1500、`RefreshEnvironment` 1546、`UpdateStatus` 1577、`Notify` 1626；**孤儿回收总闸**在 `ReconcileCore` 的 `if (scan.Complete && _shadows.RootOwned)`） |
| 改磁盘余量预警 | `src/WallpaperGuard.Core/DiskSpace.cs`（`LowThresholdBytes` 26 = 10 GB、`CriticalThresholdBytes` 29 = 2 GB、`HasRoom` 46、`RootOf` 57、`Check` 76）；预检点在 `ShadowStore.Backup` 的复制分支前（`probe` 参数可注入）；`BackupOutcome.NotEnoughSpace`；界面 `DashboardForm.UpdateStatus` 640 + 告警条 `ApplyBannerPalette` 755，托盘 `TrayContext.RefreshDiskItem` 152；文案 `DashboardText.DiskSummary/DiskDetail/DiskWarning` 310 起 |
| 改影子健康检查 | `ShadowStore.InspectHealth` 626（先按索引查 missing / mismatched，再按磁盘查 untracked，只读不修）；**体检不在对账主路径**——`RefreshEnvironment` 的三个调用点全部 `includeHealth: false`，由 `ScheduleHealthScan` 1500 在对账切「监控中」后后台跑一次（单飞）；展示在「已保护壁纸」卡片详情行；文案 `DashboardText.ShadowHealthSummary/ShadowHealthDetail` 385 起 |
| 改备份容量统计 | `src/WallpaperGuard.Core/BackupInventory.cs`（`Empty` 14、`AddItem` 23（增量累加一张）、`Scan` 34；只认作品 id 子目录、跳过 `.copying-*`；**v1.1.24 起不给备份目录写任何逐目录标记**——多算只让数字偏大，不会删东西）；目录计量 `ShadowStore.MeasureTree` 671；文案 `DashboardText.BackupUsage` 115 / `BackupUsageDetail` 126 |
| 改清理旧备份（回收站） | `src/WallpaperGuard.Core/BackupCleaner.cs`（`BackupItem` 7、`CleanupResult` 13、`RecycleResult` 31、`IRecycler` 37、`ShellRecycler` 56（`_binProbe` 可注入 + 前置校验 + `SHFileOperationW` + `FOF_ALLOWUNDO` + 后置实测，**绝不永久删**）、`VolumesWithoutGrowth` 192、`List` 216（按修改时间倒序）、`Recycle` 315（三重路径校验 + dryRun + 删后逐目录实测））；壳层 `GuardEngine.ListBackups` 589 / `CleanupBackupsAsync` 596（抢 `_reconcileGate`）；窗口 `src/WallpaperGuard.App/CleanupForm.cs`（`LoadItemsAsync` 237（`await Task.Run` 统计，**别在 UI 线程直接扫**）、`UpdateSummary` 305、`OnRecycle` 362、`Changed` 44、`Result` 47）；入口 `DashboardForm.OpenCleanup` 888 与「备份目录」行的「清理」按钮、`TrayContext.CleanupRequested`；文案 `DashboardText.CleanupResultText` 483 |
| 改暂停监控状态机 | `src/WallpaperGuard.Core/GuardEngine.cs`（`Pause` 215、`Resume` 234、`RemainingPause` 251、`EndPauseAsync` 269、`PollOnceAsync` 649、`ProcessPendingUpdatesAsync` 793）；文案 `DashboardText.cs`（`RemainingText` 78、`PauseStatus` 95、`PauseMenuText` 106） |
| 改备份详情文案（触发 / 成功失败） | `src/WallpaperGuard.Core/DashboardText.cs`（`BackupTrigger` 45、`BackupStatusWord` 70、`BackupDetailText` 74） |
| 改日志解析 | `src/WallpaperGuard.Core/WorkshopLog.cs`（`class WorkshopLogReader` 37、5 类事件；`LastRemoval` 77 / `LastRemovalEvent` 86；**一次性消费** `ClearRemoval` 101 / `ClearRemovalHistory` 110、`ReadFrom` 145、`ParseLine` 261 → `ParseLineLocked` 267） |
| 改配置项 / 默认值 | `src/WallpaperGuard.Core/AppConfig.cs`（`DefaultDataDir` 27、`DataDir` 37、`UsesCustomDataDir` 40、`ConfigPath` 42、`UseDataDir` 48、`LoadOrCreateAt` 67、`Normalize` 149、`Clone` 203、`SaveAt` 212、`Validate` 243） |
| 改 Steam 库 / ACF 读取 | `src/WallpaperGuard.Core/SteamWorkshop.cs`（`Scan` 回报 `Complete/SkippedLibraries`，扫描不完整时整轮对账跳过孤儿回收） |
| 改长路径 / 同卷判断 | `src/WallpaperGuard.Core/PathUtil.cs`（`Long`、`QuotedArgument`、`ReadAllTextLimited`、`Normalize`、`IsSameVolume`） |
| 改日志格式 / 保留期 | `src/WallpaperGuard.Core/Logger.cs`（按日、30 天；**保留逐行 `File.AppendAllText`，不要改成常驻 `StreamWriter`**——见 v1.1.20 记录） |
| 改主界面布局 | `src/WallpaperGuard.App/DashboardForm.cs`（`OpenPathSettings` 81、`RepaintAll` 110、`BuildLayout` 131、`BuildHeader` 180、`BuildCards` 260、`BuildCard` 275、`BuildError` 394、`BuildActions` 422（**7 个按钮已占满 96 DPI 一行**）、`BuildPaths` 470（**RowCount 5 + 4 行 Percent 25，别加行**）、`AddPathRow` 525、`BuildFooter` 551、`LayoutFooter` 589、`UpdateStatus` 640（**全部走脏检查** `SetText` 647 / `SetVisible` 656 / `SetRowHeight` 658 / `SetFore` 659 / `SetTip` 662）、`ApplyBannerPalette` 755、`PhasePalette` 771、`OnTogglePause` 785、`OnReconcile` 811、`OpenCleanup` 888、`OpenSetupWizard` 922、`OnFormClosing` 972） |
| 改主题色 / 控件样式 | `src/WallpaperGuard.App/UiControls.cs`（`UiTheme` 68，**自绘铺底 `BackdropOf` 111 / `FillBackdrop` 121——圆角控件必须整块铺父容器色，否则四角会黑**、`RoundedButton` 127、`RoundedPanel` 147、`StatusPill` 326、`GlyphBadge` 421、`PathRow` 543（`ActionRequested` 583、`Caption` 591、`SetHint` 613、`TrailingWidth` 626）） |
| 改界面文案 | `src/WallpaperGuard.Core/DashboardText.cs`（纯函数，P8 断言；不要在 Form 里拼字符串） |
| 改首次运行引导 / 路径设置 / 换机自愈 / 多库展示 | UI `src/WallpaperGuard.App/SetupWizardForm.cs`（`BuildFields` 207、`AutoFill` 426、`UpdateInspection` 460、`RefreshLibraries` 479、`OnSave` 525、`ModeName` 576；`WizardMode` 决定标题/说明/按钮文案）；探测 `src/WallpaperGuard.Core/SetupProbe.cs`（`ListLibraries` 74、`NeedsRepair` 97、`DetectSteamPath` 100、`SuggestShadowRoot` 124、`SuggestBackupRoot` 137、`Inspect` 146、`HasOwnershipMarker` 243）；触发 `CommandLineOptions.ShouldRunSetup` 32、接线 `Program.cs` 的 `RunSetupIfNeeded` 275 与 `RunRepairIfNeeded` 311 |
| 改托盘菜单 / 图标切换 | `src/WallpaperGuard.App/TrayContext.cs`（`UpdateStatus` 98、`RefreshPauseItems` 132、`RefreshUsageItem` 145、`RefreshDiskItem` 152、`ResumeMonitor` 176、`TrayIconColor` 190、`IconForPhase` 199） |
| 改便携数据目录 / 配置与日志落点 | `src/WallpaperGuard.Core/AppConfig.cs` 的 `UseDataDir` 48；参数解析 `src/WallpaperGuard.App/CommandLineOptions.cs`（`PortableDataFolderName` 26、`ShouldRunSetup` 32、`Parse` 40）；启动链 `App/Program.cs`；自启动命令 `StartupManager.cs`（`ExtractExecutable` 85、`BuildCommand` 101） |
| 改启动 / 单实例 / 退出 | `src/WallpaperGuard.App/Program.cs`（`Main` 10）、`SingleInstanceGuard.cs`、`ShowDashboardSignal.cs`、`StartupManager.cs` |
| 改“打开目录 / 文件”行为 | `src/WallpaperGuard.App/ShellLauncher.cs` |
| 改通知气泡 | `src/WallpaperGuard.App/WinNotifier.cs`（`UiText.Truncate` 也在里面）；**Core 侧唯一出口** `GuardEngine.Notify` 1626（先判 `_config.Notify`，失败只 `_log.Warn`）；调用点 `grep -n "Notify(NotificationLevel" src/WallpaperGuard.Core/GuardEngine.cs` |
| 换图标 | `assets/icon-src.png`、`assets/tray-src.png` → 跑 `tools/IconPack` → 构建 → 发布（规则见 `AGENTS.md` 第 7 节） |
| 改清理的回收站实测保险 | `src/WallpaperGuard.Core/NativeMethods.cs`（`SHFileOperation` 17、`SHQueryRecycleBin` 28、`QueryRecycleBinItems` 31）+ `BackupCleaner.cs` 的 `ShellRecycler` 56（`_binProbe` 可注入 / `VolumesWithoutGrowth` 192）；文案 `DashboardText.CleanupIntro`；自检 `RunP13` 的 `new ShellRecycler(_ => null)` |
| 加自检断言 | `tests/WallpaperGuard.SelfTest/Program.cs`（约 3000 行，763 项；下面 `RunP*` 的行号是 v1.1.27 那轮核对的，新增断言后已下移几十行——**按符号名找，行号只用来加速**）：`RunP0` 170 / `RunP1` 276 / `RunP2` 331 / `RunP4IndexBatch` 470 / `RunP3` 520 / `RunP4` 620 / `RunP4Events` 793 / `RunP5` 882 / `RunP10` 929（暂停）/ `RunP8` 1020（文案）/ `RunP9` 1107（DPI）/ `RunP11` 1166（引导 + 自愈）/ `RunP12` 1355（磁盘 + 体检）/ `RunP13` 1471（清理）/ `RunP18` 1717（卸载收尾清理）/ `RunP14` 1942（命令行）/ `RunP15` 2058（单实例）/ `RunP16` 2127（自动对账 + 说明）/ `RunP17` 2435（v1.1.24 审计），夹具 `FakeRecycler` 1554 |
| 改卸载器（安装包的卸载行为） | `tools/Setup/Installer.cs`（`Uninstall` 429（顺序：安全闸 → `StopRunning` 553 → **`RunCleanupViaApp` 453** → 删快捷方式 → 删登记项 → 删自启 → 删文件 → 删自身 → 删空目录）、`RunCleanupViaApp` 606-674（**必须传 `--install-dir`**）、`VerifyInstalled` 745、`Rollback` 808、`ApplyFiles` 860、`LooksLikeInstallDir` 1009、`ExtractExecutablePath` 1043）；命令行与交互 `tools/Setup/Program.cs`（`Main`、`ResolveTarget`、`RunUninstall`、`RelaunchFromTemp`） |
| 改卸载收尾清理（影子 / 配置目录该不该删） | `src/WallpaperGuard.Core/UninstallCleanup.cs`（`Run(string dataDir, string? configPath, bool keepData = false, string? installDirOrNull = null)` 38、**归属核对 `OwnsDataDir` 145-192**、`IsUnder` 195、**影子根判据 `IsOwnShadowRoot` 337**、`IsDangerousRoot` 371、`TryDeleteTree` 416、测试缝 `RegisteredInstallDirProbe` 208 / `AutoStartInstallDirProbe` 211）；调用点 `src/WallpaperGuard.App/Program.cs` 的 `RunUninstallCleanup` 211-267（:216 传 `options.InstallDir`）；**改判据前先读 `CHANGELOG.md` 1.1.27 的 ⑧⑨ 两节**——这里宽一寸就是删用户数据 |

## 5. 已完成（能力清单）

> 机制细节、行号与实现约束见 `AGENTS.md` 第 4、6 节；每版为什么这么改见 `CHANGELOG.md`。本表只回答「这个东西能做什么、从哪一版起有」。

| 能力 | 版本 | 关键约束（一句话） |
|---|---|---|
| 硬链接影子 | 1.1.0 | 同卷逐文件 `CreateHardLinkW`，临时目录 → 原子 `Move`；`index.json` 记 `TimeUpdated/FileCount/TotalBytes`；换影子先改名 `.old-<guid>` 再删（1.1.24，中途崩不会旧的已删新的没到） |
| 三类工坊事件 | 1.1.0 / 1.1.30 | 所有删除指令（含取消订阅/列表移除、下架/未知删除）= 移动影子到备份，用户自行删除主动取消的备份；更新 = 延迟重建 |
| 启动全量对账 + 轮询 | 1.1.0 | 启动一次，之后每 2 s 读日志；偏移存 `state.json`（损坏自动改名 `.bad-*`） |
| 备份安全 | 1.1.0 / 1.1.24 | 绝不覆盖已有备份；跨卷复制后文件数 + 字节数**完全相等**才算成功 |
| 孤儿影子回收 | 1.1.24 | 两道闸：工坊扫描不完整、或影子根不属于本程序 → 本轮直接跳过回收 |
| 目录归属标记 | 1.1.24 | **只给影子根**写 `.wallpaperguard-shadow`；备份根不写（默认是 Steam 的 `myprojects`，本就非空） |
| 鲁棒性收口 | 1.1.24 | 配置读失败不当「损坏」改名、运行参数加载即钳位、`Logger` 只清自己命名域、启动清 `.building-*`/`.copying-*`、全局异常钩子、三个模态窗口单飞 |
| 托盘常驻 / 单实例 | 1.1.0 / 1.1.21 | 第二实例唤醒主界面后退出；互斥量与唤醒事件同 scope（`Global\` 优先） |
| 主界面 | 1.1.1 | 状态胶囊 + 3 张统计卡 + 错误条 + 7 个按钮 + 路径卡 + 页脚；关闭 = 隐藏到托盘 |
| DPI 自适应 | 1.1.5 | 所有像素过 `UiScale.Px`，放不下整体等比收缩（下限 0.75） |
| 暂停监控 | 1.1.7 | 只在内存里；暂停期间不读日志、不推进偏移；到点自动恢复并补一次对账 |
| 备份触发详情 | 1.1.6 | 每次备份记 `BackupDetail`（id / 路径 / 成功与否 / 触发事件 / 日志行号） |
| 备份容量统计 | 1.1.8 | 只认作品 id 子目录、跳过 `.copying-*`；对账尾与每次备份成功后刷新 |
| 首次运行引导 | 1.1.9 | 只覆盖 Steam 根 / 影子 / 备份三项；带 `--config`、`--dpi-override` 或 `--smoke-ms` 永不弹 |
| 路径设置 | 1.1.10 | 改 `Clone()` 副本，只写 `config.json`，**重启后生效**（刻意不热重载） |
| 换机自愈 + 便携 + 多库展示 | 1.1.15 | `--data-dir` / `--portable` 一并搬配置与日志；自愈只在启动判定一次；多库只展示不改机制 |
| 磁盘余量预警 | 1.1.11 | 只看备份卷、只挡跨卷复制；读不到按「未知」处理，**不阻断备份** |
| 影子体检 | 1.1.11 | 只读不修；PERF 高危 4 后移出对账主路径，后台单飞跑一次 |
| 程序内清理旧备份 | 1.1.12 / 1.1.13 | 只进回收站；删前删后都查 `SHQueryRecycleBin` 条目数，任一端不确定就不删 |
| 图标 | 1.1.4 / 1.1.14 | 用户原图直出（`tools/IconPack`），禁止自绘 |

## 6. 已知边界（是设计，不是 bug，别误修）

> 与 `AGENTS.md` 第 4–8 节重复的机制说明不在此重复；这里只列「第一次看到会以为是 bug」的预期行为。

| 边界 | 结论 |
|---|---|
| 影子必须与工坊内容同卷 | 硬链接语义，跨卷 `Build` 直接失败并在界面报错 |
| DPI 上限 = 系统 DPI | 96 DPI 不放大（最多 900x680）；放不下才整体收缩、下限 0.75；本机 144 DPI 被压到系数 1.399（客户区 1259x951）属预期 |
| 144 DPI 退出按钮左上角 1px 蓝线 | 已排查一轮未定位根因（`VERIFICATION.md` 第 17 节），**别再加临时探针**；96 档不出现 |
| 暂停不落盘 | 退出即恢复监控（刻意）；休眠跨过结束时刻也会在下次轮询判定并恢复 |
| 备份详情只占一行 | `AutoEllipsis` 省略中段，完整文案在 ToolTip 与气泡；改两行会挤掉说明文字 |
| 气泡可能看不见 | 受系统通知设置限制，程序无法确认用户看见 → 关键状态必须同时进状态行与日志 |
| 备份容量按需全量扫描 | 不做缓存与增量；备份目录平时静态、扫描次数很低 |
| 工作区内自编译的 exe 查回收站会假失败 | `SHQueryRecycleBin` 返回 `0x80070005` → 「读不到回收站…」一张不删（闸的正确行为）；复制到工作区外即正常 |
| 清理只认备份根下的作品 id 目录 | 三重校验 + 跳过重解析点；回收站调用失败就收手，**绝不退回 `Directory.Delete`** |
| 首次运行引导只覆盖三项 | `AppId` / `PollSeconds` / `AutoStart` / `Notify` 等仍只走 `config.json`；刻意不做通用配置编辑器（`PRD.md` 第 3 节） |
| 引导只在缺配置时自动出现 | 避免老用户升级被拦一次；配置存在但路径失效的例外见 `Program.RunRepairIfNeeded` |
| 自愈只在启动判定一次 | `--no-wizard` 与 `--smoke-ms` 跳过、`--dpi-override` 不跳过；运行中改路径不重载、也不再触发自愈 |
| 便携模式不做自动探测 | 只由 `--data-dir` / `--portable` 决定，避免把 exe 拷到别处就静默换配置 |
| 多库只展示、不改影子机制 | 硬链接同卷这条不变量没动，跨卷的库仍建不了影子 |
| 路径设置改完要重启才生效 | 旧 `index.json` 与新根目录是两套状态，热切会混在一起 |
| 磁盘余量只看备份卷 | 同卷 `Move` 不占空间；阈值固定 10 GB / 2 GB，不做配置项 |
| 影子体检不在对账主路径上 | 1,085 张实测 1.3–1.8 s，已挪到后台；结果只用于展示与 WARN，**不自动修复或删除** |
| 按钮「黑底」在 `PrintWindow` 下复现不了 | 再看到先用 `CopyFromScreen`；新增圆角控件必须在 `OnPaintBackground` 与 `OnPaint` 开头调 `UiTheme.FillBackdrop` |
| 托盘证据来自 Win11 溢出面板 | 可见区放哪些图标由系统与用户控制；144 DPI 走 24 px 帧但未在真实环境目视 |
| 深色主题 / 高对比度未适配 | 界面固定浅色；安装包脚本支持可选代码签名证书，但当前仓库/发布流程没有受信任 CA 证书，1.3.0 产物仍未签名，SmartScreen 可能提示未知发布者 |
| 真实 Steam 库只读 | 从未执行真实取消订阅/下架；安全证据来自 P2/P4 沙箱等价测试 |
| 自启动注册表写入未进自动化 | 冒烟统一 `--skip-startup`，由代码审查 + 自检覆盖 |

## 7. 待办候选（按价值排序；当前没有必须做的事）

**当前没有必须做的事**：v1.1.27 的四条用户诉求 + ⑨ 事故防护已全部实现、过门禁（725/37/16）、出包、部署（18:25，PID 2156）、提交 git。**v1.1.28**（自包含包单文件化 + 卸载结果窗口 + dpiAware）也已过门禁、出两包、提交 git、并已部署（20:51，PID 37800，备份 `app.bak-v1127`）。下面是「有空可以做的」与「已判定不修的」，不是欠账。

| 候选 | 价值 | 前置 / 说明 |
|---|---|---|
| 深色模式 | 中 | 牵动 `UiTheme` / `RoundedPanel` / `StatusPill` / `Glyph` 全部自绘；至今未做 |
| 144 DPI 退出按钮左上角 1px 蓝线 | 低 | 已排查一轮（`VERIFICATION.md` 第 17 节，10 组假设全排除），根因未定位，**别再堆临时探针** |
| 真机 explorer 重启后的托盘重建 | 低 | 取证结论是 WinForms `NotifyIcon` 自己已处理（`WmTaskbarCreated`），**唯一没做的是真机实测**，要重启资源管理器（改动用户桌面状态，需单独授权） |
| 换机真实验证 | 低 | 自愈与便携都只用隔离配置模拟过（`Q:\no-such-steam`、`--data-dir`），没在第二台机器上跑过 |
| 对真实备份执行一次清理 | — | **不建议做**：只有用户在聊天里单独授权并指定作品 id 才允许；回收站可写性已有用户亲手跑的 `verify-recycle.cmd` 证明 |

### 已判定不修的（登记以免下一轮又当新问题挖一遍）

| 项 | 结论 | 理由 |
|---|---|---|
| `WorkshopLogReader.ReadFrom` 没有 UTF-8 以外的编码兜底 | 不修 | Steam 固定写 UTF-8；回退要么 `RegisterProvider` 引入全局副作用，要么按 U+FFFD 比例猜，而正常中文标题会误触发。`ParseLine` 只依赖 ASCII 结构，个别坏字节最多丢一条事件 |
| `BackupInventory.Scan` / `BackupCleaner.List` 没有逐目录标记校验 | 不修 | 误搬风险已由根级 `RootOwned` 门控堵住；逐目录标记会给真实备份目录多出几百个标记文件，还会跟着进回收站 |
| `DpiLayout.Plan` 极小屏抬回 `MinScale` 0.75 | 不修 | 刻意下限，再缩字号小于 9 px 不可读；`RunP9` 已断言。真出现 800x600 再考虑分档降级 |
| 回收站条目增长校验按整卷条目数 | 不修 | 触顶清最旧、并发增删会判错；改造成本高于收益，现有两道实测闸已挡住真风险 |

### 历史待办（已全部收尾，仅备案）

- **v1.1.27**：四诉求 + ⑨ 事故防护 + 部署 + 回收 6 个演练目录 —— 见第 0.6 节。
- **v1.1.25 / v1.1.24 / v1.1.23 / v1.1.22**：发布链 5 件（publish / 两种安装包 / 96-144 截图 / 部署 / 提交）与审计修复全部完成，逐条见 `CHANGELOG.md` 对应小节。
- **性能优化（PERF.md 阶段一到第六轮）**：4 条高危 + 5 条中危全部收口，逐轮证据已移到 **`PERF-HISTORY.md`**（本文件不再保留 531 行的历史报告）。

## 8. 技术债（审计阶段二登记的未修项）

来源：`AUDIT.md` 阶段一「用户模块 / 认证与授权 + 输入校验」，7 条里 5 条 Medium 已在 v1.1.17 修掉，剩下两条按阶段二规则 9 登记在此，**不是待办承诺，动手前先评估收益**。

| 编号 | 严重度 | 位置 | 问题 | 为什么不修 | 如果将来要修 |
|---|---|---|---|---|---|
| #5 | Low（置信度中） | `src/WallpaperGuard.Core/ShadowStore.cs:469` + `Build`(137-139) | `index.json` 损坏时改名 `.bad-*` 后以空索引继续，而 `Build` 无条件 `Directory.Delete(final, true)` 再 `Move`。索引丢了、磁盘上只剩影子目录时，重建可能把**唯一副本**删掉再建（若源内容已不在） | 触发条件要求“索引损坏 + 内容已消失 + 该作品正好要重建”三者同时成立；改法要动“重建前先实测内容是否还在”的主流程，属于数据安全路径上的行为变更，必须先有独立设计与回归用例，不能顺手改 | 在 `Build` 开头对目标目录做一次“是否已被索引记录/是否有 ACF 依据”的判定，无依据时改为 `BuildOutcome.Blocked` 而不是删除；同步补 `RunP2` 用例 |
| #7 | Low | `src/WallpaperGuard.App/ShowDashboardSignal.cs`、`SingleInstanceGuard.cs`、`Program.cs` | 命名事件 `WallpaperGuard.ShowDashboard` 同会话内任何进程都能 `Set`（最坏是主界面被弹出）。**v1.1.21 起互斥量与唤醒事件都优先用 `Global\` 作用域，拿不到才退回 `Local\`**，所以「同会话内被抢占」的范围缩小了，但带 ACL 的命名对象仍未做 | 影响面只在本机同一用户会话，且攻击者已能在该会话里运行代码；改成带 ACL 的命名对象收益极低 | 如需加固：给 mutex/event 建 `MutexSecurity`（仅当前用户 SID），并把「抢占」与「正常已运行」区分开 |

## 9. 交接时的自检清单

1. 有无残留 `WallpaperGuard.exe`？（占用互斥量与 dist 文件，会让新进程“退出码 0 但没日志”、publish 报 MSB3027）
2. 命令是否带了 `sandbox_permissions:"danger-full-access"`？（workspace-write 下 Bash 起不来）
3. 是否要动 `D:\WallpaperGuard\app`？—— 必须先有用户在聊天里的明确授权。
4. 改完是否同步了 `PROGRESS.md`（版本+门禁）与 `CHANGELOG.md`（新条目）？
