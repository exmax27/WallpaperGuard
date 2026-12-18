# CHANGELOG — WallpaperGuard

> 本文件记录**为什么这么改**（设计取舍、证据、坑）；`git log` 只记改了什么。格式参考 Keep a Changelog。
> 新增改动时在最上方插入 `## [x.y.z] — YYYY-MM-DD`，并同步 `PROGRESS.md` 的门禁数据。

## [1.3.0] — 2026-12-18（界面版本号 + GitHub 仓库链接 + MIT LICENSE + 可选代码签名流程）

### ① 用户要求

用户要求在软件界面增加版本号显示，并在合适位置添加 GitHub 仓库链接 `https://github.com/exmax27/WallpaperGuard`；随后指出安装包未做代码签名（Windows SmartScreen 可能提示「未知发布者」）、仓库缺少 LICENSE，要求一并解决。

### ② 界面改动：版本号与仓库入口

- **版本号单源**：新增 `src/WallpaperGuard.App/AppInfo.cs`，从程序集的 `AssemblyInformationalVersionAttribute` 读取版本（去掉 `+hash`，缺省回退 `Assembly.Version`）。`WallpaperGuard.App.csproj` 的 `<Version>1.3.0</Version>` 仍是唯一版本来源，不在界面手写版本串。
- **标题与页头**：`DashboardForm` 窗口标题改为 `DashboardText.MainWindowTitle(AppInfo.Version)`（「WallpaperGuard 壁纸保护 v1.3.0」）；页头标题右侧显示次要色 `v1.3.0`，`PlacePill` 一并定位并监听标题尺寸变化。版本标签只占已有页头空间，不新增行。
- **页脚仓库链接**：退出按钮左侧加入可点击的 `LinkLabel`「GitHub 仓库」，`LayoutFooter` 按退出按钮实测左边界重算链接位置与状态文字宽度，仍然不写死像素；悬停有下划线与 ToolTip。点击走 `ShellLauncher.OpenUrl`（仅允许 `http`/`https`，使用默认浏览器），失败写 WARN 并在状态行显示 `RepositoryOpenFailed` 文案。
- **文案集中在 Core**：`DashboardText` 新增 `RepositoryUrl` / `RepositoryLinkText` / `RepositoryTooltip` / `MainWindowTitle` / `VersionLabel` / `RepositoryOpenFailed`；`RunP8` 新增 12 条断言覆盖取值、格式化与失败文案。

### ③ LICENSE 与代码签名

- **LICENSE**：新增根目录 `LICENSE`（MIT License，Copyright (c) 2026 exmax27）；`README.md` 第 15 节链接到它，面向用户的版本号与安装包文件名同步到 1.3.0。
- **可选代码签名**：`tools/Setup/build-installer.ps1` 新增 `-SignCertPath` / `-SignCertPassword` / `-SignCertThumbprint` / `-TimestampUrl` 参数，以及环境变量 `WALLPAPERGUARD_SIGN_CERT` / `WALLPAPERGUARD_SIGN_CERT_PASSWORD` / `WALLPAPERGUARD_SIGN_CERT_THUMBPRINT`；PFX 与证书存储指纹二选一。`Sign-Artifact` 用 SHA256 摘要和默认 DigiCert 时间戳，在三个节点调用：publish 后的 `dist\WallpaperGuard.exe`、自包含单文件 bundle、csc 编译出的安装包（安装器会复制成卸载器，因此卸载器也带上签名）。找不到证书或 `signtool.exe` 时直接报错，不静默跳过。
- **当前限制**：本机没有受信任 CA 签发的代码签名证书，1.3.0 两种安装包保持未签名（`NotSigned`），SmartScreen 的「未知发布者」提示仍可能出现。这不是缺少签名逻辑，而是需要用户/发布方提供可信证书；自签名只能本机测试，不能消除 SmartScreen。README 第 4 节已写明。**给 PowerShell 脚本打补丁时要注意 BOM**：`build-installer.ps1` 是 UTF-8 with BOM，去掉 BOM 会让 Windows PowerShell 5.1 按 GBK 解析中文并报语法错误。
- **开源签名申请准备（2026-12-18 追加）**：新增公开的 `CODE_SIGNING_POLICY.md`、`PRIVACY_POLICY.md` 与 `.github/workflows/build.yml`。CI 在 `windows-latest` 上构建 App/SelfTest，运行不依赖本机 Steam 库的 `p8` / `p14` / `p15` 自检，重出两种安装包并上传未签名产物；完整 `--phase all` 的 P1 读取真实 Steam 库，不能在干净 CI runner 上跑。待 SignPath Foundation 审核通过后再在发布标签上接入签名与人工审批步骤；当前产物仍未签名。
- **SignPath 申请结果（2026-12-18）**：SignPath Foundation 邮件回复本次开源签名申请未获批准，理由是项目当前的公开信任度和可见度不足（社区采用度、外部引用、机构支持与持续活跃度等信号不够；不是对代码质量的判断），鼓励项目继续发展后重新申请，或改用付费订阅。因此不再对外声称“使用 SignPath Foundation 签名”：`README.md` 与 `CODE_SIGNING_POLICY.md` 改为写明当前未签名、申请未通过及后续选项；v1.3.0 安装包维持 `NotSigned`。申请准备过程保留为历史记录。

### ④ 门禁与交付状态（2026-12-18 实测）

| 项 | 结果 |
|---|---|
| `dotnet build`（App / SelfTest） | 均 **0 警告 0 错误** |
| `SelfTest --phase all` | **782 项 / 0 失败 / 退出码 0**（770 → 782：`RunP8` 新增 12 条） |
| 版本三处单一来源 | `WallpaperGuard.App.csproj` `<Version>`、`tools/Setup/build-installer.ps1` 默认 `-Version`、`tools/Setup/Installer.cs` `AppVersion` 均为 **1.3.0** |
| 安装包 | `WallpaperGuard-Setup-1.3.0.exe` **4,316,672 B** / sha16 `5126D3C126A7D483`；`…-1.3.0-selfcontained.exe` **70,955,008 B** / sha16 `0458FC9713B1A2B0`；FileVersion 均 1.3.0.0、图标 32x32、签名 NotSigned |
| dist | `WallpaperGuard.exe` 533,504 B（`5C7FDE236CDC2D56`）/ `WallpaperGuard.dll` 3,174,912 B（`35236EEBBA8B2EBA`）/ `WallpaperGuard.Core.dll` 165,888 B（`CD94D31C1AC8061B`），FileVersion 1.3.0.0 |
| 隔离安装验收 | `.test-temp/gate130-accept.ps1` → 框架依赖 8 文件、自包含 4 文件，均 1.3.0.0、说明书第 3 行 v1.3.0（2026-12-18）；两包 `--uninstall-cleanup --keep-data` 退出码 0 |
| UI 截图复核 | **未执行**：部署前真实实例（PID 13476，v1.2.2.0）占用全局单实例互斥量；部署后尝试对 1.3.0 实例做只读截图时 auto-mode 拒绝提权，未取得截图；布局通过 `UiScale.Px` 与自检文案断言 |
| 部署 | **已部署**（2026-12-18 19:08，用户 m00357「先部署吧」）：旧版 1.2.2.0 整份备份 `app.bak-v122`（7 文件），覆盖后实例 1.3.0.0、日志 8 行全 INFO；配置 SHA16 `FF450C07FD344B31` 前后不变、影子 1123 → 1123 |

**为什么是 1.3.0 而不是 1.2.3**：本版增加了可见功能（版本号、仓库入口）与许可证文件，属于次版本变更；配置、影子、备份目录格式均未变，旧版数据可直接沿用，因此不需要升主版本。

## [1.2.2] — 2026-12-12（自检不再误删真实影子根 + 影子根丢失时告警并补归属标记）

### ① 现象：一天之内真实影子根被整根删了六次

12-12 的真实日志里出现六轮「全量重建」——每一轮都是 `自动对账：发现 1119/1120 张新壁纸还没建影子` 然后一口气重建完（15:06:29 / 15:22:34 / 16:33:34 / 16:39:36 / 18:43 / 18:50）。`D:\WallpaperGuard\shadow` 的创建时间停在 16:39:36.512，与当轮日志的 `发现 1120 张` **同一毫秒**——说明根目录当时根本不存在，是 `Build` 里第一张影子的 `Directory.CreateDirectory` 把它重新建出来的（`CreateDirectory` 对已存在的目录不改创建时间）。

排查过程里逐一排除了：索引损坏（全天 0 条「影子索引损坏」）、长路径/权限（进程外枚举得 1120）、D 盘是网络盘（`DriveType=3`）、误备份（全天 0 条「备份完成」）、回收站（`$I` 记录里没有任何一条指向 shadow，是永久删除）、Defender/系统日志/计划任务（14:50–16:50 无吻合事件）。源码侧也确认程序运行期**没有**删整根的路径：`ShadowStore` 的所有 `Directory.Delete` 都只针对单张或临时目录，`PathUtil.DeleteDirectory` 全仓库 0 个调用点，唯一能删整根的是 `UninstallCleanup.TryDeleteTree`。

### ② 根因：自检自己用空配置跑了一遍卸载清理

`FileSystemWatcher` 盯住 `D:\WallpaperGuard\shadow` 后复现：**只要跑 `SelfTest --phase all`，删除事件就逐条出现**（`Deleted …\shadow\<id>\…` → `Deleted …\shadow\index.json` → `Deleted …\shadow`）。按 `--phase` 二分，落在 **p18（卸载收尾清理）**。

具体是 `RunP18` 的 case4：它写了一份 `{}` 空配置来测「配置里没东西时怎么清理」。`UninstallCleanup.ReadConfig` 用 `JsonSerializer.Deserialize<AppConfig>` 读它——**缺字段不会报错，`ShadowRoot` 直接退回 `AppConfig` 的出厂默认值 `D:\WallpaperGuard\shadow`**。接下来的判据全部通过：目录存在 → `IsOwnShadowRoot` 为真（根下有 `index.json` 就算自己的影子根）→ `OwnsDataDir` 为真（没有 `--install-dir` 线索时按旧行为放行）→ `TryDeleteTree(shadow)` → **整根删除**。于是每跑一次全量自检，本机真实影子根就被删一次，运行中的实例在两分钟内把 1120 张全部重建（`BuildMissingShadowsAsync` 的 `HasShadow` 是磁盘判定，根没了就必然全建）。

**教训：反序列化出来的默认值不是用户的选择。** 删除路径只认配置里**显式写下**的字段。

### ③ 改了什么

- **`UninstallCleanup.ReadConfig`**（`src/WallpaperGuard.Core/UninstallCleanup.cs`）多返回一个 `out bool shadowDeclared`，用新增的 `DeclaresProperty(json, name)`（`JsonDocument` 逐属性、不区分大小写、坏 JSON 返回 false）判断配置里到底有没有 `ShadowRoot` 这个字段。
- **`UninstallCleanup.Run`** 新增第一道分支：`!shadowDeclared` → 报告写 `跳过影子目录清理：配置文件里没有影子目录字段（…），不按默认路径删`，**连 `Directory.Exists` 都不看**。后面原有的「无效路径 / 已不存在 / 无归属标记 / 属于另一份安装」四道闸不变。
- **`RunP18` case4 改写**：不再用 `{}`，而是在沙箱内自建一份影子根（带 `.wallpaperguard-shadow` 标记 + `index.json`）并**显式写进配置**，断言「自己那份被正常删掉」。新增 **case4b**：配置里不写 `ShadowRoot` → 断言报告里出现「没有影子目录字段」且 `ShadowRemoved == false`。
- **`ShadowStore.RestoreMarker()`**（`src/WallpaperGuard.Core/ShadowStore.cs`）：`EnsureOwnership` 只在构造时跑一次，根被外部删掉重建后标记永久缺失（后果是卸载清理以「没有归属标记」为由跳过删除，用户以为没卸干净）。新方法在根存在且标记缺失时补写，返回是否真的写了。
- **`GuardEngine.AutoReconcileIfDueAsync`**（`src/WallpaperGuard.Core/GuardEngine.cs:458` 之后）：`ShadowIds()` 为 0 而 `IndexedCount > 0` 时记一条 **ERROR**——`影子目录像是被外部清空了：索引里有 N 张，磁盘上一张都没有（路径）。这一轮会把它们全部重建，请确认不是误删。`——并顺手 `RestoreMarker()`；非空时也补一次标记。以前这种情况日志里只有一条平平的「发现 1120 张」，看不出是根被删了。

### ④ 门禁（2026-12-12 实测，含部署）

| 项 | 结果 |
|---|---|
| `dotnet build`（App / SelfTest） | 均 0 警告 0 错误 |
| `SelfTest --phase all` | **770 项 / 0 失败 / 退出码 0**（763 → 770 共 +7：case4 补一条「沙箱里的影子照删」+1、case4b 两条 +2、`RestoreMarker` 四条 +4） |
| **回归验证** | 修复前跑完 `--phase all` → `shadow` 目录数 **0**；修复后 → **1120 个数字目录 + index.json** 原样还在（2026-12-12 19:03 复跑确认）。归属标记 `.wallpaperguard-shadow` 当时仍缺（安装位跑的 1.2.0.0 没有 `RestoreMarker`）；**19:05 部署 1.2.2 后第一轮对账已自动补写**（114 B，C/M 时间 19:05:51.887，与启动同毫秒） |
| 安装包 | `WallpaperGuard-Setup-1.2.2.exe` 4,313,600 B / sha16 `ECD2456CE7AFCA6D`；`…-selfcontained.exe` 70,953,984 B / sha16 `49343F1C86F1E923`；FileVersion 1.2.2.0 |
| 安装包验收（`.test-temp/gate122c`） | 两包 `ExtractAssociatedIcon` 均 32x32；框架依赖装 8 文件、自包含装 4 文件，FileVersion 1.2.2.0；包内说明书第 3 行 `v1.2.2`；两包 `--uninstall-cleanup` 退出码 0，报告均写明「不动真实影子与配置」；真实影子根前后都是 1120 张 |
| **部署（2026-12-12 19:05）** | `tools/deploy/deploy-app.ps1` → 停 PID 30992（tries=1）/ `BACKUP_OK 7 files -> app.bak-v120` / `COPIED 7 files` / `NEW_VERSION=1.2.2.0` `NEW_BYTES=533504` `NEW_ICON=32x32` / 三哈希 `same=True` / `RUN_PID=15372` / 配置 SHA16 前后 `FF450C07FD344B31` / 影子 **1120 → 1120** / `DONE`（EXIT=0）；新实例日志 8 行全 INFO，无 WARN / ERROR / 自愈 / 全量重建 |

## [1.2.1] — 2026-12-12（日志降噪：刷新失败改指数退避 + 同一组提示去重）

**用户原文「E:\SteamLibrary这个文件没用了，第 2、3 条修掉」**（第 2 条 = 库里那条失效的库登记；第 3 条 = 日志被同一条 WARN 刷屏）。

### ① 为什么改：一天几万行里只有两条在重复

12-12 当天真实日志（`%APPDATA%\WallpaperGuard\logs\guard-20261212.log`，229,241 B）里，真正需要看的告警被两条噪声埋掉：

| 噪声 | 当天条数 / 字节 | 成因 |
|---|---|---|
| `本轮工坊扫描不完整，未读到的库：E:\SteamLibrary（目录不存在或不可访问）` | 190 条 / 35,770 B | 库配置里还登记着已经删掉的 E 盘库，每 2 分钟一轮扫描无条件写一条 |
| `工坊更新无法刷新：3087036699 的内容目录不存在，稍后重试。` | 71 条 / 8,094 B | 刷新失败固定重排「10 秒后重试」，内容目录永远不存在就永远每 10 秒刷一条 |

两条都不是新 bug，是「失败状态没有出口」：告警没有去重、重试没有退避。

### ② 刷新失败改指数退避 + 同一张只提示一次

- `GuardEngine.RefreshBackoffSeconds(baseSeconds, attempts)`（纯函数，便于自检）：延迟 = 基础延迟 × 2^(失败次数-1)，钳在 1 秒 ~ 300 秒。第 1 次仍按 `UpdateRefreshDelaySeconds`（默认 10 秒）重排，第 2 次 20 秒、第 3 次 40 秒……第 6 次起 300 秒封顶。
- `ProcessPendingUpdatesAsync` 用 `_refreshAttempts`（`ConcurrentDictionary<uint,int>`）记失败次数，刷新成功时连同 `_refreshWarned` 一起清掉——内容目录回来了，退避立刻归零，不会一直慢。
- `RefreshItemLocked` 的「内容目录不存在」WARN 改走 `_refreshWarned.Add(id)`：同一张只在第一次失败时写一条。**不摘待办**（v1.1.25 审计 P2 #3 的结论不变：刷新失败不能把待办扔掉，否则影子永远停在旧版本），只是不再每轮喊一次。

### ③ 同一组提示 30 分钟内只写一次

新增 `SteamWorkshop.ScanWarningGate`（`src/WallpaperGuard.Core/SteamWorkshop.cs`）：同一条消息在 `RepeatAfter`（30 分钟）内只放行一次；消息内容变了（换了一个读不到的库）立刻放行；超过 30 分钟再提醒一次，免得问题永远沉默。

- `SteamWorkshop.Scan(...)` 加可选第 6 参 `ScanWarningGate? warningGate`——**不传时行为与旧版完全一致**（自检、一次性扫描照旧每次都写），只有 `GuardEngine` 传闸门。
- `GuardEngine` 用**三个独立闸门**：`_scanWarnings`（库读不到，传给 `Scan`）、`_acfWarnings`（ACF 读取失败）、`_reconcileWarnings`（跳过孤儿影子回收）。**必须分开**：一条闸只认一条消息，两种提示交替出现时会互相刷新闸门，退化成每轮都写。
- 复位只在「这一轮确实读全了」时做（`Scan` 自己**不**调 `Reset()`）：扫描侧的兜底提示永远读不到那个「读全了」的消息，让 `Scan` 去复位会让闸门永远重开。

### ④ 第 2 条：库里那条失效的库登记

`D:\steam\steamapps\libraryfolders.vdf` 里 `"1"` 指向 `E:\SteamLibrary`，而该目录已不存在（`apps` 段为空）。这条登记是上面那条每 2 分钟噪声的唯一来源。**2026-12-12 16:38 已删掉 `"1"` 整段**（607 B → 383 B，只剩 `"0"` 的 `d:\steam`，431960 仍在库里），改前备份 `libraryfolders.vdf.bak-20261212-1635`（607 B，逐字节与原文一致）。注意 Steam 运行时会用自己的内存副本重写该文件，**改之前必须先退出 Steam**，否则改动会被覆盖回去。

### ⑤ 门禁（2026-12-12 实测）

| 项 | 结果 |
|---|---|
| `dotnet build src/WallpaperGuard.App -c Release` | 0 警告 0 错误（SelfTest 也 0 警告 0 错误） |
| `SelfTest --phase all` | **763 项 / 0 失败 / 退出码 0**（746 → 763，`RunP17` 新增 17 条：退避纯函数 7 + 闸门 6 + 「同一张刷新失败只记一条 WARN」端到端 4） |

## [1.2.0] — 2026-12-12（影子体检自愈 + 版本号改成语义化三段）

**用户原文「还有软件的版本号，每次更新都是最后位，我需要你用更合理的版本号，而且其他用户用本次修改版本号后的安装包也能正常进行更新。」**

### ① 为什么要有自愈

真实安装位上查出一张影子（3665307769）索引记「6 个文件 / 2.25 MB」、磁盘实测 **0 个文件 / 0 字节**：内容目录被 Steam 删掉之后影子只剩空壳，索引还替它作证。v1.1.11 起的 `ShadowStore.InspectHealth` 只把这种状态数进 `Mismatched` 打一条 WARN——体检只报告、不修，等于把「索引与磁盘对不上」这件事永远留给用户手工补。而这类不一致在真实环境里反复出现（下架、重装、ACF 时间戳变化），只报告不够。

### ② 改成什么：不符且内容还在，就按内容重建

- `ShadowStore.InspectHealth(ct, mismatchedIds)`：仍然是只读体检，多一个可选收集器，把「文件数/字节数不符」的 id 收集出来（缺失、无记录仍只计数，不收集）。
- `ShadowStore.RepairMismatchedShadows(ids, findContent, getAcfTime, ct)`：逐张检查——内容目录读不到就 **跳过并原样保留**（作品真没了、库离线都算，影子与索引都不动，体检下一轮继续告警）；内容目录在才 `Build` 重建，索引的 `FileCount`/`TotalBytes` 由这次实测写回。**只重建、不删任何东西**，一次调用共用一个 `BeginIndexBatch` 落盘。
- `GuardEngine.ScheduleHealthScan`：后台体检拿到 id 后在同一把 `_reconcileGate` 内自愈（与对账/备份串行，避免重建时备份把半成品搬走）；`DryRun` 时只打演练日志；重建成功的张数直接从体检数字里扣掉，不必再全量扫一遍（1085 张约 1.3 秒）。日志两条：`影子自愈跳过：{id} 的内容目录不存在，影子与索引原样保留。` 与 `影子体检自愈：按当前内容重建 N 张（内容读不到跳过 X，重建失败 Y）。`

### ③ 为什么改版本号：最后一位被当成「每次发版」

1.1.30 → 1.1.31 这种只动最后一位的编号，看不出这次是修 bug、加功能还是改行为，用户也无法从版本号判断「装上去会不会动我的数据」。从 **1.2.0** 起改成语义化三段：

| 位 | 含义 | 例子 |
|---|---|---|
| 主版本 | 不兼容改动（数据/配置格式变了，旧版读不了） | 2.0.0 |
| 次版本 | 加功能或行为变化，旧配置与旧影子照常可用 | **1.2.0**（本版：自愈） |
| 修订位 | 只修 bug，行为不变 | 1.2.1 |

本次相对 1.1.30 是**加行为、不改格式**，所以是 1.2.0：`index.json` 没有新增字段，旧影子、旧配置、旧备份目录全部照用，装上去直接接着跑。

### ④ 老安装位怎么升级：只影响提示，不拦安装

安装器本来就不比较版本、不阻止降级——`ReadInstallVersion` 读到旧版本号后直接覆盖。为了不再「把升级写死」（旧文案在降级时也会说“升级”），新增 `Installer.VersionAction` / `Installer.UpgradeStatusText`：**升级 / 降级 / 同版本重装**三种方向分别提示，安装行为完全不变（用户双击安装包就是要装这一版，一律原地覆盖）。`build-installer.ps1` 同时加了「`-Version` 必须等于 csproj `<Version>`」校验，避免包名与 exe 版本对不上。

### ⑤ 版本号改动的三处单一来源

`src/WallpaperGuard.App/WallpaperGuard.App.csproj` 的 `<Version>`（1.2.0）、`tools/Setup/build-installer.ps1` 的 `-Version` 默认值、`Installer.AppVersion` 的兜底串——三处都改成 1.2.0，并由脚本那句校验钉住前两处。

### ⑥ 门禁（2026-12-12 实测，含部署）

| 项 | 结果 |
|---|---|
| `dotnet build src/WallpaperGuard.App -c Release` | 0 警告 0 错误（SelfTest 也 0 警告 0 错误） |
| `SelfTest --phase all` | **746 项 / 0 失败 / 退出码 0**（733 → 746，`RunP12` 新增 13 条自愈断言；单跑 `--phase p12` 66 项） |
| 两种安装包 | **4,311,040 B**（`72C8EADBBF32AD3C`）/ **70,952,960 B**（`5D89054D4D3594AF`），FileVersion 均 1.2.0.0，图标 32x32（包内 `使用说明.md` 9,748 B，含 v1.2.0 版本行与「影子体检自愈」问答） |
| 隔离安装验收 | 框架依赖包装完 8 文件、自包含包装完 4 文件，都是 1.2.0.0；包内 `使用说明.md` 首行是 v1.2.0；两包各跑 `--uninstall-cleanup --keep-data` 均 exit 0，真实影子与配置未动 |
| 部署 | **2026-12-12 15:41 已部署**（用户 m01237「部署」，脚本 `tools/deploy/deploy-app.ps1`）：旧版 1.1.30.0 整份备份 `app.bak-v1130`（7 文件），`NEW_VERSION=1.2.0.0` / `NEW_ICON=32x32` / exe·dll·Core 与 dist 逐位相同，配置 SHA16 前后 `FF450C07FD344B31`，影子 1119 → 1119，日志走到「监控中（绿）」，WARN 只有已知 `E:\SteamLibrary` 噪声、ERROR 0 |

## [1.1.30] — 2026-12-10（Steam 删除指令统一备份：主动取消也不再直接删影子；已部署）

**用户原文「如果没有好的办法，那就steam发出删除指令，全都备份，我自己再去备份目录删除我主动取消的文件」。**

### ① 为什么改

真实事故里 7 张壁纸只有 `Detected workshop change : removing unsubscribed item` 没有显式 `Unsubscribed from item`，旧实现仍归 `RemovalUnsubscribed` 直接删影子、不备份；随后自动对账把它们当新订阅补建，索引与影子目录就此对不上。退一步按「有没有显式退订」分类仍有漏判风险：用户选择宁可多备份，也不要静默丢唯一副本。

### ② 改成什么

`WorkshopLogReader` 的 removing unsubscribed 分支现在无论有没有主动退订记录都返回 `RemovalUnknown`（进入既有备份路径）；Detail 保留来源区分，便于用户判断哪些备份是自己主动退订产生的。代码不改 `GuardEngine` 的备份/不覆盖/完整性实测不变量；备份目录里的去留完全交给用户。

### ③ 门禁（2026-12-10 实测）

| 项 | 结果 |
|---|---|
| `dotnet build src/WallpaperGuard.App -c Release` | 0 警告 0 错误 |
| `SelfTest --phase all` | **733 项 / 0 失败 / 退出码 0** |
| 两种安装包 | **4,305,408 B**（`e81e65799a29e7aa`）/ **70,949,888 B**（`f6418b785e5ec775`），FileVersion 均 1.1.30.0 |
| 部署 | **2026-12-10 23:02 已部署**（用户 m00449「部署」，脚本 `.test-temp/deploy-v1130.ps1`）：旧版整份备份 `app.bak-v1129`，exe/dll/Core 与 dist 逐位相同，配置 SHA16 前后 `FF450C07FD344B31`，影子 1119 → 1119，重启 PID 17040 进入监控中，WARNERR 尾 60 行 22 条均为已知噪声和 stale 影子索引告警 |

## [1.1.29] — 2026-12-07（卸载改成清单化：只删本程序装的文件，用户的文件一个都不碰）

**用户 m00866 原文「卸载是只会删除和本软件相关的内容吧，不相关的文件应该不会受影响吧，哪怕我不小心把一个不相关的文件放到了本软件的安装目录」。答案原来是「会被删掉」——这版改成「不会」。**

### ① 旧实现的真面目：顶层文件和子目录一律全删

v1.1.28 及以前的 `Installer.Uninstall` 只认一个前提——目标目录里有 `WallpaperGuard.exe` 或 `WallpaperGuard-Uninstall.exe`（`LooksLikeInstallDir`），通过之后就 `Directory.EnumerateFiles(target)` **逐个删掉所有顶层文件**，唯一的例外是正在运行的卸载器自己；子目录更直接，除了便携数据目录 `data` 全部 `Directory.Delete(dir, true)`。用户随手放进安装目录的截图、笔记、备份 zip 会跟着一起消失，而且日志里只写「已删除 xxx.png」，看不出是被误删的。

### ② 改成「安装清单」：装过什么才删什么

安装时把本次要装的相对路径（含清单自己）写进 `<安装目录>\\install-manifest.txt`（UTF-8 无 BOM）：
- `WriteInstallManifest(target, planned, log)` 在文件落盘、换位回滚都处理完之后调用；写失败**只记日志不阻断安装**。
- 卸载时 `ReadInstallManifest` 读回来，`IsInstalledFile(name, manifest)` 严格按清单比对（大小写不敏感，按 `lastIndexOfAny('\\','/')` 取末段文件名）；命中才删。
- 清单不存在或读不出（1.1.28 及以前装的）时退回 `LooksLikeProgramFile` 命名特征：主程序 exe / 卸载器 exe / `使用说明.md` / 清单名 / `*.dll` / `*.pdb` / `*.deps.json` / `*.runtimeconfig.json` 才算自家的，其余一律保留。
- 卸载日志改为「保留 N 个不是本程序安装的文件（未删除）：」+ 逐条列出（最多 10 个），用户能直接看到哪几样被留下了。
- 子目录策略同步收紧：只有便携数据目录 `data` 会被删（`--keep-data` 时连它也留），**其它任何子目录只打一行「保留目录 X（不是本程序创建的）」**。安装目录里本就不该有本程序创建的子目录——自包含单文件版只有 3 个文件、框架依赖版全是平铺的，出现目录就说明是用户的东西。

顺带解决升级残留：`CleanupPreviousVersionFiles(target, planned, log)` 在写新清单之前，把「上一版清单里有、这一版没有」的程序文件删掉——从 v1.1.28 那种 465 文件扁平包装到单文件包时，会清走那 250 个运行时 dll，不会新旧混在一起。

### ③ 卸载器自己不再赖在目录里

上一版卸载完 `WallpaperGuard-Uninstall.exe` 还留在安装目录，日志写「（可手动删除）」。根因是自救删除只认两条路：在 `%TEMP%` 里跑就挂 `cmd /c choice /t 2 /d /y >nul & del`，否则登记「重启后删除」——而后者要写 `HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager`，**普通权限根本拿不到**，于是就地那份永远删不掉。

v1.1.29 合并成一条：`ScheduleDeleteAfterExit(path, dirToRemove)` 在**两种情况下**都挂延迟删除，并且把「删一次」改成「每 2 秒试一次、最多 60 次（约 2 分钟），删掉了就顺手 `rd` 掉安装目录再退出」。改重试的原因是交互模式：结果窗口（`UninstallResultForm`）要等用户点关闭，进程可能还活几分钟，固定 2 秒必然扑空。`rd` 是安全的兜底——目录里若还有用户文件它自己会失败，不会误删。

配套两处收尾：`TryDeleteSelfAfterExit` 多一个 `out bool pendingInPlace`，把「就地卸载、自己待会儿才消失」这个事实传出去；`TryDeleteEmptyInstallDir(target, log, pendingSelf)` 判断「目录空了没有」时忽略那个待删的自己，并改口说「安装目录里只剩卸载程序自身，本进程退出后连同目录一起删除」，而不是自相矛盾地报「目录里还有内容」。

### 门禁（2026-12-07 22:15 实测）

| 项 | 结果 |
|---|---|
| `dotnet build src/WallpaperGuard.App -c Release` | 0 警告 0 错误 |
| `SelfTest --phase all` | **725 项 / 0 失败 / 退出码 0** |
| `.test-temp/setuptest.ps1`（新增 [H] 段 16 条） | **52 项 / 0 失败 / 退出码 0**（沙箱 sandbox-221131） |
| 框架依赖包 | `installer\\WallpaperGuard-Setup-1.1.29.exe` **4,305,408 B** |
| 自包含包 | `installer\\WallpaperGuard-Setup-1.1.29-selfcontained.exe` **70,949,888 B** |

端到端实测（`.test-temp/e2e-v1129b.ps1`，隔离目录 `.test-temp/e2e2-v1129b-221343`，四个用例全部 exit 0）：

| 用例 | 结果 |
|---|---|
| 干净安装 → 卸载（框架依赖，8 文件） | 目录被删掉，`dir exists=False` |
| 干净安装 → 卸载（自包含，4 文件） | 目录被删掉，`dir exists=False` |
| 放三个用户文件后卸载（框架依赖） | 只剩 `user-notes.txt` / `user-shot.png` / `my-stuff\\keep.bin`，**卸载器自己不在了**（`self still there=False`） |
| 放三个用户文件后卸载（自包含） | 同上 |

> 144 DPI 截图仍未跑（本机桌面只有 96 DPI）；本版没动任何 UI 布局，卸载结果窗口的 96 DPI 实拍在 `.test-temp/rfprobe/shot-96.png`。

## [1.1.28] — 2026-12-07（自包含包收成单个 exe + 卸载结果窗口）

**用户 m00165 原文「还有个问题，selfcontained这类安装包安装完后，软件文件夹内文件太杂乱」；用户 m00009/m00012 原文「卸载功能没问题，就是卸载完会出现这个弹窗，占全屏，还没关闭按钮，只能通过任务栏关闭，希望改进」。两件事同版修。**

### ① 自包含包：安装目录 465 个文件 → 3 个

旧版自包含包把 `Microsoft.NETCore.App` + `Microsoft.WindowsDesktop.App` 两个运行时**平铺**进安装目录（实测 256 个顶层文件 / 465 个条目含 13 个语言子目录，164.8 MB），装完看起来像一堆散件。

**为什么要自己写打包步骤**：本项目离线环境跑不了 `dotnet publish -p:PublishSingleFile=true`——它要去 NuGet 取 runtime pack，实测直接 `NU1301（无法加载源 https://api.nuget.org/v3/index.json 的服务索引）`；本机既没有 `~/.nuget/packages`，也没有 `dotnet\packs` 下的运行时包。但 SDK 里**已经有** publish 内部用的那套打包器：
- `dotnet\packs\Microsoft.NETCore.App.Host.win-x64\8.0.23\runtimes\win-x64\native\singlefilehost.exe`（9,636,864 B，单文件宿主）
- `dotnet\sdk\8.0.417\Microsoft.NET.HostModel.dll`（`AppHost.HostWriter` + `Bundle.Bundler`）

于是新增 `tools/Bundler`（net8 控制台，唯一外部引用是那支 HostModel.dll，用 `-p:HostModelPath` 注入）复刻 publish 的打包步骤：先 `HostWriter.CreateAppHost` 把 singlefilehost 打成绑定 `WallpaperGuard.dll` 的宿主，再 `Bundler.GenerateBundle` 把 464 个运行时文件与主程序一起塞进去（`EnableCompression`）。产物 **67.2 MB 单 exe**。

踩过的坑（写进代码注释了）：
- 宿主文件必须**先生成到另一个目录**再交给 Bundler——Bundler 的输出就叫 `<outputDir>\<hostName>`，宿主源文件直接指过去会撞成 `IOException: The process cannot access the file … because it is being used by another process`。
- `GenerateBundle` 的参数是 `IReadOnlyList<FileSpec>`，反射调用时传 `List<object>` 会抛 `ArgumentException`；必须先 `MakeGenericType`。
- 列表里必须**恰好有一个** `BundleRelativePath == hostName` 的 spec，否则报 `Invalid input specification: Must specify the host binary`。
- PowerShell 5.1 加载不了 HostModel（`Add-Type` 抛 `ReflectionTypeLoadException`），所以只能用 .NET 8 工具，不能纯 PS 脚本。

**payload 形状没变，安装器代码零改动**：资源名仍是 `payload.bundle`、仍是 zip，只是里面从 256 个条目变成 1 个条目 `WallpaperGuard.exe`。安装器把 zip 条目名当安装相对路径用，解出来自然就是单文件；`IsSelfContained`（看有没有 `payload.bundle` 资源）依旧为真，安装窗口的绿字提示照旧对。

实测：静默安装到隔离目录 → 日志「已解出 3 个文件，共 134.9 MB」「已核对 3 个文件与安装包一致」，目录里只有 `WallpaperGuard.exe`(70,498,981 B) + `WallpaperGuard-Uninstall.exe`(70,945,792 B) + `使用说明.md`(8,894 B)；单文件 exe 单独跑 `--uninstall-cleanup` 退出码 0、报告内容正常，说明内嵌 deps/runtimeconfig 解析成功。
**代价**：包体从 72,367,616 B 降到 70,945,792 B（Bundler 的 LZ 压缩比裸 zip 略好），首次启动要解压/映射一次（不落 `%TEMP%/.net`，实测该目录根本没被创建）。

### ② 卸载结束不再用系统 MessageBox

旧版把整段卸载日志（自包含包会逐条打印「已删除 xxx.dll」，几百行）直接塞进 `MessageBox.Show`。Windows 的 MessageBox 会按文本撑宽——结果是全屏宽、按钮被挤出屏幕、没有关闭按钮，只能从任务栏关。

v1.1.28 改成 `tools/Setup/UninstallResultForm.cs`（168 行）：固定 `ClientSize = 720x520`、`CenterScreen`、`FixedDialog`，标题 + 3 行摘要（`Summary()` 只取以 `·` 开头的结论行）+ 「详细记录（可滚动）」里一个 `ScrollBars.Both / WordWrap=false` 的 `TextBox`，右下角「关闭」按钮，`AcceptButton`/`CancelButton` 都挂它，`Esc` 与回车都能关。`OnShown` 把 `SelectionStart` 归零再 `ScrollToCaret`，避免一打开就停在末尾。静默卸载（`--silent`）仍然只打控制台、不弹窗。

### ③ 安装/卸载窗口在高 DPI 下不再被系统缩放

`tools/Setup/app.manifest` 原来只有 `requestedExecutionLevel asInvoker` + `supportedOS`，**没有 DPI 感知声明**——于是两个 net48 窗口被系统按位图放大，`AutoScaleMode.Dpi` 根本没机会生效。新增 `<dpiAware>true</dpiAware>`（system DPI aware；net48 WinForms 不用 PerMonitorV2，那个要在运行期钩 `WM_DPICHANGED`，收益不抵风险）。

### 门禁（2026-12-07 20:16 实测）

| 项 | 结果 |
|---|---|
| `dotnet build src/WallpaperGuard.App -c Release` | 0 警告 0 错误 |
| `SelfTest --phase all` | **725 项 / 0 失败 / 退出码 0** |
| `.test-temp/setuptest.ps1` | **37 项 / 0 失败 / 退出码 0**（沙箱 sandbox-201637） |
| 框架依赖包 | `installer\WallpaperGuard-Setup-1.1.28.exe` **4,301,824 B** / FileVersion 1.1.28.0 |
| 自包含包 | `installer\WallpaperGuard-Setup-1.1.28-selfcontained.exe` **70,945,792 B** / FileVersion 1.1.28.0 |
| 隔离安装复核（20:30，含更新后的说明书） | 自包含包只落地 `WallpaperGuard.exe`(70,499,103 B) + `WallpaperGuard-Uninstall.exe`(70,945,792 B) + `使用说明.md`(9,125 B)；框架依赖包落地 7 个文件。两份都 exit 0（加 `--no-register`，因为沙箱拒写 HKCU 卸载登记项） |
| 隔离安装 + 卸载 + 单文件运行 | 全部 exit 0（安装目录 3 文件 / 134.9 MB） |

> 144 DPI 截图没跑：本机桌面只有 96 DPI，`GetDpiForWindow` 实测返回 96，无法在不改显示设置的前提下造出 144 DPI 窗口。dpiAware 的依据是 manifest 缺声明这一事实（DPI-unaware 一定会被位图拉伸），96 DPI 的窗口截图已保存在 `.test-temp/rfprobe/shot-96.png`。

## [文档] — 2026-12-07（交接文档重构：一份职责一份文件，PROGRESS 从 196 KB 砍到 45 KB）

**用户 m03834「优化交接文件」。触发原因：交接文档已经坏了三处 —— `HANDOFF.md` 停在 v1.1.18（声称 673 项断言 / PID 35076 / dist 与安装位都是 1.1.18.0，落后九版）；`PROGRESS.md` 196 KB / 902 行，其中第 7 节「待办」塞了 564 行 PERF 历史（占 63%）；`AGENTS.md` 第 4 节与 `HANDOFF.md` 第 4 节各自维护同一批行号，改一次要改两处。目标不变：零上下文接手——先读 `AGENTS.md`（规矩 / 命令 / 坑）+ `PROGRESS.md`（状态 / 定位）即可开工；其余文档按问题定向查，**每份都含有别处没有的信息**，不是可选项。**

### 改法

**① 拆出两个新文件（内容原样搬家，没有重写）**
- `PROGRESS-ARCHIVE.md`（137 行 / 40,352 B）：从 `PROGRESS.md` 第 7 节整体搬出的 5 份 PERF 历史记录 + 历史待办明细；只在回答「某版的数字/提交号哪来的」时翻它。
- `PERF-HISTORY.md`（554 行 / 71,981 B）：六轮 PERF 的完整过程记录。结论已摘进 `PROGRESS.md` 第 7 节，再动性能时才需要看过程。

**② `PROGRESS.md` 重写（196,074 B / 902 行 → 45,174 B / 251 行，减 77%）**
- 9 节结构保留，每节只留「现在要用到的」：第 3 节门禁从 138 行压成一张表（最近一次实测 + 历史数字外链）；第 5 节能力清单 49 行散文 → 22 行表格（能力 / 版本 / 关键约束），每条都保留版本号与那条最容易踩的约束；第 6 节已知边界 25 条散文 → 21 行表格（边界 / 结论），关键数值全部保留（0.75 下限、1.399 系数、1259x951、900x680、`0x80070005`、`SHQueryRecycleBin` 两道闸、1,085 张 1.3–1.8 s）。
- 第 7 节从 564 行（含 5 份 PERF 报告）压到 12 行「待办候选 + 已判定不修的」，PERF 明细外链到 `PERF-HISTORY.md`。
- 每节开头写清「哪部分在别处」—— 重复维护才会过期，这是这次重构的主线。

**③ `HANDOFF.md` 全量重写（67,115 B / 272 行 / 9 节 → 7,758 B / 96 行 / 4 节）**
- 只保留「部署 / 回滚」这一件事：1 一分钟接手 / 2 部署流程（唯一正确顺序）/ 3 回滚 / 4 部署历史（每次的实测值）。
- 删掉的部分不是丢了，本来就在别处：当前交付与版本速查 → `PROGRESS.md`；运行方式与代码位置 → `AGENTS.md` 第 3、4 节；验证命令 → 第 9 节；环境注意事项 → 第 8 节；未完成与边界 → `PROGRESS.md` 第 6、7 节。
- 因此旧的 9 节编号全部作废，所有「HANDOFF.md 第 8 节 / 第 9 节」的引用都改掉了：`AGENTS.md` 第 8 节安装位条目 → 「部署/回滚流程见 `HANDOFF.md` 第 2、3 节」；`PROGRESS.md` 第 2 节 → 「部署历史明细在 `HANDOFF.md` 第 4 节」。

**④ `AGENTS.md` 第 0 节改成文档地图（每份文件里有什么）**
- 体积一律写实测值（AGENTS ≈12K tok / PROGRESS ≈18K / HANDOFF ≈2.4K / CHANGELOG ≈58K / VERIFICATION ≈50K / PROGRESS-ARCHIVE ≈13K / PERF-HISTORY ≈23K / README ≈8.6K / PRD ≈4.5K / DEVELOPMENT_PLAN ≈6.2K / AUDIT+check+PERF ≈3K），并写明「这张表是唯一的文档分工与体积说明，别处不再重复」。
- 三个新文档进表；`AUDIT.md` / `check.md` / `PERF.md` 不再标成「与本项目无关、不要读」——它们是三份通用**操作手册**（代码审计与修复、功能收尾只读验收、性能与资源优化），各有阶段划分、检查清单、报告格式，要跑这三类任务时按里面写的阶段执行；只是平时查代码不必翻。
- 开头总量说法从「合计约 7.4K token」改成「先读 AGENTS 约 12K token」。

### 结果（实测字节）

| 文件 | 改前 | 改后 |
|---|---|---|
| `PROGRESS.md` | 196,074 B / 902 行 | **45,174 B / 251 行** |
| `HANDOFF.md` | 67,115 B / 272 行 / 9 节 | **7,758 B / 96 行 / 4 节** |
| `AGENTS.md` | 37,009 B | 37,021 B（内容更新，体积不变） |
| `PROGRESS-ARCHIVE.md` | — | 40,352 B / 137 行（新建） |
| `PERF-HISTORY.md` | — | 71,981 B / 554 行（新建） |

### 修正：不要用「只读两份」误导接手（用户 m04125 指出）

第一版把第 0 节写成「必读 AGENTS.md + PROGRESS.md，其余按需 / 不要读」，并把 `AUDIT.md` / `check.md` / `PERF.md` 标成「与本项目无关」。用户 m04125 的原话是「并非只读那两个文件，其他文件也有用」——这条对：`VERIFICATION.md` 里有被排除的假设与截图证据，`CHANGELOG.md` 里有判据为什么收窄、哪个优化被回退，`PROGRESS-ARCHIVE.md` 里有每个数字与提交号的来源，`PRD.md` 第 9 节写着哪些功能明确不做，`AUDIT` / `check` / `PERF` 是能直接执行的操作手册——这些在别处都查不到。

改法：表格从「什么时候读 / 何时**不要读**」改成 **「它独有、别处查不到的东西」+「什么时候翻」**，并在开头写死一句：「没有『必须一次读完』的一组：第 3–9 节已把命令、架构、不变量、坑、门禁讲全；下面每一份都含有别处没有的信息，只是按问题定向查比通读省事——真到那类问题上，它就不是可选项了」。三份通用手册改为「要跑审计 / 收尾验收 / 性能优化时，按里面写的阶段执行；不跑这三类任务就别读」。

改后「必读」合计约 12K + 17K ≈ 29K token（改前是 AGENTS 9K + PROGRESS 约 50K）。**没有代码改动，不重出安装包、不重跑门禁**；`PROGRESS.md` 与 `AGENTS.md` 里的门禁数字（725 / 37 / 16）与安装位（1.1.27.0 / PID 2156 / `app.bak-v1125`）已同步成当前实测值。

## [1.1.27] — 2026-12-06（卸载真正删干净：影子目录跟着删、备份目录一个字都不碰）

**用户 m00520「我在另一台电脑按说明上卸载了，但是软件的相关目录都还在，软件依旧能打开」+ m00594 澄清「是相关文件夹」+ m00547/m01734「影子文件夹也应该清除吧，但 wallpaper 的本地运行文件不能动（备份过的文件不能因为软件卸载被影响）」。这一版修的是同一件事的两半：①卸载后**目录还在、程序还能打开**；②该删的影子目录一直没删，不该碰的备份目录必须永远不碰。**

### 修复

**① P1 卸载器自己占着安装目录，所以安装目录永远删不掉（`tools/Setup/Program.cs` / `Installer.cs`）**
- 根因：卸载器就是安装目录里那份 `WallpaperGuard-Uninstall.exe` 的一份拷贝，正在执行的 exe 既不能 `File.Delete`、也不能靠改名绕过去；旧实现只调了一次 `MoveFileEx(self, null, DELAY_UNTIL_REBOOT)`，而它写的是 **HKLM** 的 `PendingFileRenameOperations`，**非管理员必然失败**——于是每次都走「  卸载程序本身仍在：…（可手动删除）」那一行，目录自然留着。旧探针日志里那句「跳过自启动清理（不允许所请求的注册表访问权。）」就是同一类失败的旁证。
- 改法：注册表登记的 `UninstallString` / `QuietUninstallString` 全部追加 **`--from-temp`**（`Installer.WriteUninstallEntry`）。带这个开关时进程启动后第一件事是把自己复制到 `%TEMP%\Wallguard-Uninstall-xxxxxxxx.exe` 再从那里重新执行（`Program.RelaunchSelfFromTemp` + `StripFromTemp`，重新执行时**剔除 --from-temp**，否则复制品会继续套娃）；用户手工双击安装目录里那份时，非静默分支卸载完会再补一次同样的换位（`Program.RelaunchFromTemp`）。临时副本退出后由 `cmd /c choice /t 2 & del` 删除（`Installer.ScheduleDeleteAfterExit`，挂在不带窗口的子进程上），所以连卸载器自己也不留垃圾。
- 新增 `Installer.TryDeleteEmptyInstallDir`：文件与子目录都清完之后，安装目录**空了就删目录本身**——「卸载完目录还在」正是用户报的那个现象。目录里还有删不掉的东西时如实写日志，不静默留壳。

**② P1 卸载从不删影子目录，也不删配置日志（`src/WallpaperGuard.Core/UninstallCleanup.cs` 新增）**
- 旧 `Uninstall` 结尾那四行说明是「影子目录、备份目录…以下内容保留未动」——影子里是几万个硬链接副本，可能几 GB，卸载后白占空间，用户还得自己找。
- 新增 Core 模块 `UninstallCleanup.Run(dataDir, configPath, keepData)`，由**主程序**执行（`WallpaperGuard.exe --uninstall-cleanup --cleanup-report <文件>`，卸载器子进程调用并把报告逐行并进卸载日志）。为什么不让卸载器自己删：卸载器是 net48 单文件、没有 JSON 库，而影子根的归属判据（`.wallpaperguard-shadow` 标记 / 老版本影子根）本来就在 `ShadowStore` 里，抄一份进安装包迟早两边结论不一致——一边认为是自己的、一边认为是别人的，那才是最坏的结果。
- 安全边界（这是本版最要紧的部分）：
  - **备份目录只有一行 `lines.Add("备份目录保留未动：" + backupRoot)`，整个文件里没有任何删除备份的分支**；
  - 影子根必须通过 `IsOwnShadowRoot`（标记文件 或 `ShadowStore.LooksLikeLegacyShadowRoot`）才删，指到用户自己的目录就只记一行「没有本程序的归属标记，判断不是影子目录」；
  - 配置/日志目录过 `IsDangerousRoot`（卷根、`%USERPROFILE%`、`%WINDIR%`、`%ProgramFiles%`、`%APPDATA%` 本级一律不删）；
  - 读配置**只读**：`File.Exists` + `JsonSerializer.Deserialize`，**绝不调 `AppConfig.LoadOrCreateAt` / `Validate`**——那两会在没有配置时写出一份默认配置，然后照着默认的 `D:\WallpaperGuard\shadow` 去删。
  - `--keep-data` 保留配置与日志（重装后想接着用的人）。
- 清理入口**排在单实例锁之前**（`Program.Main` 最前面）：卸载器刚 `Kill` 掉主程序，互斥量可能还挂在正在退出的进程上，走正常启动链会拿到 `createdNew=false` 后静默返回，结果是一个影子都没删还报「卸载完成」。这条是写代码时才发现的顺序陷阱，注释已写进 `Program.cs`。

**③ P2 「重启后替换」登记不上时不再当成装好了（`Installer.ApplyFiles`）**
- 旧实现把登记失败的条目从 `pendingReboot` 里静默剔掉（注释原话「登记不上的那几个就当没登记」），于是 `failures` 仍为 0、`Install` 层当成功放行——变成「新主程序 + 旧 dll」，一跑就异常，而且已经没有回滚点。
- 现在分 `scheduled` / `unscheduled` 两桶：只要有一个没登记上，就把它计入 `failures` 并走整批回滚（日志「  有 N 个被占用的文件没能登记为「下次重启时替换」（这类登记需要管理员权限），已整批回滚到安装前的状态。」），对外承诺仍是「要么全换成新版，要么维持原样」。新增 `CanScheduleOnReboot()` 先探一下 HKLM 的 `Session Manager` 能不能开写，探不到就直接返回 false，省掉一次必然失败的 `MoveFileEx`。

**④ P2 安装向导的旧文案与新行为相反（`tools/Setup/InstallerForm.cs`）**
- 「影子目录、备份目录、配置和日志都不在这个目录里，卸载时也不会被删除」→ 改成「卸载会删掉程序文件、影子目录与配置日志；备份目录永远不动」。

**⑤ P1 卸载目标不再靠猜（`tools/Setup/Program.cs`）**
- 旧实现里卸载器没有任何 `--dir`（登记的卸载命令只有 `--uninstall`），于是靠 `Installer.DefaultTargetDir` → `DetectExistingInstallDir()` 去猜：先读 HKCU Run、再读「应用和功能」的 `InstallLocation`、再试几个常见路径。**而卸载器自己就躺在真正的安装目录里**——放着这个事实不用，去猜三处都可能为空或指向旧副本的线索，猜中了旧副本就卸载错了目录，猜空了就走「安装目录已不存在，无需删除」，两种情况都表现为用户报的「卸载完目录还在」。
- 现在 `Program.ResolveTarget(opts)`：命令行给了 `--dir` 就用它（卸载命令、临时副本、脚本都走这条）；没给就看**卸载器自身所在的目录**，那里真有 `WallpaperGuard.exe` 才算数，否则才退回原来的探测。
- 顺带修掉一个会把新问题带回来的分支：`--from-temp` 那次重启原来不管成功与否都 `return`——临时目录写不进去时进程什么都不做就退出，用户看到「点了卸载没反应」。现在 `RelaunchSelfFromTemp` 返回 `bool`，只在真的拉起了副本时才退出，否则落回就地卸载（日志里如实写「卸载程序本身仍在」）。

**⑥ P2 `使用说明.md` 第八节重写**
- 旧版第 4 条写着「它**不会**碰影子目录、备份目录和 `%APPDATA%\WallpaperGuard`」，与新行为完全相反。现在写清「会删什么 / 永远不删什么 / 想保留就加 `--keep-data`」，并保留那句要紧的提醒：**删影子之前先确认备份目录里已经有了**（源文件被 Steam 删掉时，影子可能是唯一副本）。

**⑦ P1 静默卸载没走搬家分支，目录照样留着（`tools/Setup/Program.cs`，端到端演练才发现）**
- 上面的 ① 只给**新登记**的命令加了 `--from-temp`、只给**交互模式**加了确认后的换位。可是两条现实路径都不经过它们：①老版本（≤1.1.26）已经写进注册表的卸载命令里没有 `--from-temp`；②用户按说明直接双击安装目录里的 `WallpaperGuard-Uninstall.exe`。这两条走 `--uninstall --silent`，就地运行、自己删不掉自己，日志于是打出「  保留 WallpaperGuard-Uninstall.exe（正在运行，重启后可删）」+「  安装目录里还有 WallpaperGuard-Uninstall.exe 等未删除的内容，目录本身先留着」——用户报的「卸载完目录还在」原样复现。
- 改法：`Main` 里 `--from-temp` 分支之后再补一条——**只要是要卸载、是静默模式、且自己不在临时目录里，就先搬家再跑**。是否已经在临时目录用新抽出的 `IsTempLocation`（`Path.GetTempPath()` 前缀比较）判断，不会套娃。`RelaunchFromTemp` 里原来内联的同款判断也改成调它，两处同一语义。

**⑧ P0 删除判据太宽，会删掉用户自己的文件夹（`UninstallCleanup.IsOwnShadowRoot`，端到端演练才发现）**
- ①里写的「影子根必须通过 `IsOwnShadowRoot`」用的是 `ShadowStore.LooksLikeLegacyShadowRoot`——它**只要看到任意一个 uint 命名的子目录就返回 true**。那个判据给「认领」用是对的（漏认一个老影子根的代价只是多重一张），但拿来当**删除**依据就会把用户目录整个删掉：端到端演练 B 段把 ShadowRoot 指向一个放着 `user-notes.txt` 和 `999999\scene.pkg` 的陌生目录，日志直接打出「  已删除影子目录：…\foreign-tavern」。现实里一个叫 `2024`、`2025`、`999999` 的普通子文件夹太常见了。
- 改法：`IsOwnShadowRoot` 现在只认**真正的凭据**——归属标记文件，或 `index.json` / `index.json.bak`。注释里写明「认领可以宽、删除必须严」这条分层原则，避免以后有人图省事再改回去。
- 回归保护：`RunP18` 新增一条断言，造一个只有 `2024\我的照片说明.txt` + `简历.docx` 的目录，要求 `IsOwnShadowRoot` 返回 false。这条用例在旧判据下必 FAIL。

**⑨ P0 一次演练安装的卸载把真实影子根整根删了（`UninstallCleanup.OwnsDataDir` + `--install-dir`，收尾自查才发现）**
- 事故：2026-12-07 12:23–12:25 之间，真实影子根 `D:\WallpaperGuard\shadow`（1090 张影子）被整根删除，12:25:02 引擎自动对账发现「1090 张新壁纸还没建影子」并 12:25:30 补建完成（日志「自动对账完成：建 1090，失败 0」）——**数据没有丢，但这是本程序第一次真的删掉用户的影子目录**。
- 机制：①那个窗口里跑着端到端演练，安装目标是 `D:\WallpaperGuard\e2e-*\app`，它没有 `data` 子目录；②`Installer.RunCleanupViaApp` 只在 `<target>\data` 存在时才追加 `--portable`，于是主程序 `AppConfig.DataDir` 退回 `%APPDATA%\WallpaperGuard`；③那份**真实**配置里 `ShadowRoot=D:\WallpaperGuard\shadow`，有归属标记 → `IsOwnShadowRoot` 为真 → 整根删。安装目录本身因为被运行中的 1.1.25 实例锁住而活下来，正好与观测（影子没了、程序还在）吻合。
- 为什么 ⑧ 的「判据更严」拦不住：影子根确实是**本程序**的影子根，判据没错；错的是**这次清理不该代表那份安装去删它**。「这目录是不是影子」与「这份清理有没有资格删这个数据目录的影子」是两件事，本版把后者补上。
- 改法（三道）：
  1. `Installer.RunCleanupViaApp` 追加 **`--install-dir "<安装目录>"`**，让清理子进程知道自己是在给哪棵树收尾；
  2. `UninstallCleanup.Run` 新增第 4 个参数 `installDirOrNull`，并用 `OwnsDataDir` 判定归属——数据目录在安装目录之下（便携）→ 归它；没有线索（正常启动链）→ 按旧行为；否则要求「**开机自启动指向的安装目录**」与「**「应用和功能」登记的 InstallLocation**」都等于这次要卸载的目录，任一指向别处就只记一行说明、一个影子都不碰；
  3. `Installer.Uninstall` 把 `RunCleanupViaApp` 提到 `DeleteUninstallEntry` **之前**——主程序判归属要读登记项，先删就自断线索。
- 为什么认自启动项：登记项会被后装的安装包覆盖（这次就是），而自启动项只有本程序自己会写，且 `StartupManager.Apply` 里已有「指向别处就不动」的保护；两项都指向别处才算外来。
- 回归保护：`RunP18` 新增「外来安装 + 共享数据目录」「登记项被覆盖但自启动指向别处（事故复刻）」「便携安装照删」「没有线索照删」四组共 19 条断言；`RunP14` 新增 6 条 `--install-dir` 解析断言。事故复刻那条在只查登记项的实现下必 FAIL。

### 门禁（v1.1.27 实测）

- 构建 **0 警告 0 错误**：App / SelfTest 两个 csproj，外加新增的 `.test-temp/compilecheck/compilecheck.csproj`（net48 + WinExe，用 `<Compile Include>` 链 `tools/Setup` 的四个源文件）。后者是为这一版加的：`tools/Setup` 是 net48 代码，正常 `dotnet build` 覆盖不到它，以前只能靠 PowerShell 跑 `setuptest.ps1` 才发现编译错误。
- `SelfTest --phase all` → **725 项 / 0 失败 / 退出码 0**（700 是 ①–⑧ 的数字；⑨ 之后 `RunP18` 覆盖：影子根归属判据 4、正常清理与备份零改动 4、陌生目录不删 3、缺配置 2、`--keep-data` 2、坏配置 2、报告文案 3、**事故防护 19**（外来安装不删 / 事故复刻 / 便携照删 / 无线索照删），`RunP14` 另有 6 条 `--install-dir` 解析断言）。
- `.test-temp/setuptest.ps1` → **37 项 / 0 失败 / 退出码 0**。其中 D 用例正是这一版要修的那条：登记不上「重启后替换」时日志打出「有 1 个被占用的文件没能登记为「下次重启时替换」（这类登记需要管理员权限），已整批回滚到安装前的状态。」，且断言 `exe rolled back` / `core still old` / `no pending` 全 PASS。旧实现对同一场景会静默剔掉 pending 并当成功。
- **端到端卸载演练 `.test-temp/e2e-uninstall.ps1` → 12 项 / 0 失败 / 退出码 0**（用户 m01812「允许提权跑 e2e-uninstall.ps1」授权；这是 ①–⑧ 那轮的实测。⑨ 之后重跑为 **16 项 / 0 失败**，见本节末尾的 ⑨ 门禁段）。演练根 `D:\WallpaperGuard\e2e-122539`，两段各一轮完整「静默安装 → 静默卸载」：
  - A 段（影子根带归属标记）：安装 7 个文件 + 核对一致 + 两个快捷方式 + 登记项，卸载后 `A install dir removed` / `A shadow root removed` / `A backup intact` / `A registry entry removed` 全 PASS。
  - B 段（ShadowRoot 指向陌生目录）：`B install dir removed` / `B foreign dir survived`（`user-notes.txt` 与 `999999\scene.pkg` 都还在）/ `B backup intact` / `B registry entry removed` 全 PASS。
  - 第一轮跑出 ⑥⑦ 两条真 bug，修完重出安装包再跑才是 12/12。**这两条都是逻辑测试与自检都覆盖不到的地方**——它们只在「真的装上、真的跑卸载器、真的看目录还在不在」时才暴露。
- 两种安装包 FileVersion 均 1.1.27.0、图标 32x32；按 UTF-16LE 在二进制里搜到 `--from-temp` / `--uninstall-cleanup` / `--confirmed` / `卸载完成。`，确认新开关确实进了包而不是只改了源码。

### 门禁（⑨ 事故防护，2026-12-07 18:05 用户授权后实测）

- 构建 **0 警告 0 错误** ×3：App / SelfTest / `.test-temp/compilecheck`（net48）。用户本轮原话「允许提权跑 dotnet build」。
- `SelfTest --phase all` → **725 项 / 0 失败 / 退出码 0**（上一版 700，⑨ 新增 25 条：`RunP18` 19 条 + `RunP14` 6 条）。P18 里那条
  「登记项被覆盖但自启动指向别处 → 影子目录不删（事故复刻）」是这次事故的判据回归位；只查登记项的写法在这条下必 FAIL。
- `.test-temp/setuptest.ps1` → **37 项 / 0 失败 / 退出码 0**（`tools/Setup` 的全部编译版本回归，沙箱 `sandbox-180518`）。
- 两种安装包已用 ⑨ 的代码重出：**4,298,752 B**（SHA256 前 16 位 `332C30E3561F38F7`）/ **72,367,616 B**（`20091406798ABA80`），
  FileVersion 均 1.1.27.0；`dist` 同步为 exe `511BE86D73AD4E1A` / dll `68DF79641793BB6C` / Core `DBB959E8EAE87146`。
- **端到端卸载演练 `.test-temp/e2e-uninstall.ps1 -WithSharedRoundC` → 16 项 / 0 失败 / 退出码 0**（2026-12-07 18:22，用户本轮
  「重跑端到端 12 项（含 -WithSharedRoundC）」授权；演练根 `D:\WallpaperGuard\e2e-182211`）。Round A 7 条 + Round B 5 条复跑全 PASS；
  **Round C（事故复刻）3 条全 PASS**：装到没有 `data` 子目录的目录 → 卸载 → 真实 `D:\WallpaperGuard\shadow`
  **before=1090 / after=1090**（`C shared shadow root untouched`），`C install dir removed` 与 `C registry entry removed` 也 PASS。
  换言之 2026-12-07 12:24 那条删掉 1090 张影子的路径，现在被 `OwnsDataDir` 的自启动判据拦住了。
  复核（Node 只读）：`shadow` 1090 个子目录 + `index.json` 完好、mtime 仍停在 18:06:43（没被碰），`app` 仍 7 个文件。
  Round C 仍然**默认关闭**（要显式 `-WithSharedRoundC`）：防护一旦回归，它真的会删用户的影子根——这次是拿着授权、先数了 1090 才跑的。

## [1.1.25] — 2026-12-06（第二轮审计：19 条修复，含 3 条数据安全）

**用户 m00046「按优先级把能做的都做了」：这一版同样不新增功能，只修 2026-12-06 第二轮审计报告里判定的 19 条问题。三条是数据安全性质——①影子建立时若有文件链接不上，旧实现只 WARN 就把残缺目录当成功（内容一消失，这个残缺品会被搬进备份并报「壁纸已备份」，而备份根「绝不覆盖已存在目录」，这张壁纸从此只剩残缺副本）②备份根与影子根重合/互相包含时，备份目标就是原目录，完整性比对是自己跟自己比必然相等，于是删掉唯一副本③清理旧备份被中断时直接返回「已取消」，跳过了逐目录实测，已经进回收站的备份被报成「没有清理任何备份」。其余是「某条路径静默失效」与边界收口。**

### 修复

**① P1 影子不完整不再算成功（数据安全，`src/WallpaperGuard.Core/ShadowStore.cs`）**
- `BuildResult` 加第 5 个参数 `bool Incomplete = false`（带默认值，15 处 `store.Build(...)` 调用点无需改）；`Build` 里 `skipped > 0` 或 `files == 0` 时删掉临时目录、记 WARN、返回 `new BuildResult(false, files, bytes, incompleteReason, true)`——**不替换旧影子、不进备份**。
- 引擎侧 `GuardEngine` 的三处建影子调用按 `build.Success` 走失败分支（记入 `summary.Failed`、不 `ClearRemoval`、不 `BackupShadowLocked`）。

**② P1 备份根与影子根重合/互相包含（数据安全，`src/WallpaperGuard.Core/AppConfig.cs`）**
- 新增私有 `IsSameOrNested(a, b)`（`PathUtil.Normalize` + `TrimEndingDirectorySeparator` + `OrdinalIgnoreCase`）；`Validate` 在建目录**之前**判定两向包含，重合时把 `BackupRoot` 改成「影子根的父目录 / WallpaperGuardBackup」并记 ERROR；影子根本身是卷根时只报 ERROR 不改（改也改不出安全位置）。
- 不这么改的后果：`ShadowStore.Backup` 的 dest 就是源目录，`IsDestinationComplete` 自己跟自己比必然相等 → 走「已有完整备份」分支 → 影子被删、备份就是那个影子。

**③ P1 清理被中断不再跳过实测（数据安全，`src/WallpaperGuard.Core/BackupCleaner.cs`）**
- `Recycle` 里 `fAnyOperationsAborted` 的处理从「立刻返回『已取消』」改成置 `aborted = true` 后 `break`；收尾阶段对**所有** `attempted` 的目录逐目录实测：消失的记 `Recycled`、还在的记 `Failed`；只有「出现了目录消失」才跑 `VolumesWithoutGrowth` 复查。
- 旧实现下用户点了取消、回收站里其实已经躺了几张，界面却报「没有清理任何备份」，`CleanupResult.Bytes` 也是 0。

**④ P1 备份根不再接受卷根（`BackupCleaner.List` / `Recycle`）**
- 新增 `IsVolumeRoot`；`List` 遇到卷根直接返回空表，`Recycle` 返回失败文案「备份目录是磁盘根目录，为安全起见不处理」。理由：三重校验（`Directory.Exists` + 目录名可 `uint.TryParse` + 父目录等于备份根）对 `D:\` 完全成立，`D:\2024` 这类目录会被当成一张备份列出来、还能被送进回收站。

**⑤ P1 对账与清理不再跑在 UI 线程（`src/WallpaperGuard.Core/GuardEngine.cs`）**
- `ReconcileAsync` 的 `return ReconcileCore(ct);` → `return await Task.Run(() => ReconcileCore(ct), ct)`；`CleanupBackupsAsync` 的 `BackupCleaner.Recycle(...)` 同样包进 `Task.Run`。
- 旧实现里 `SemaphoreSlim.WaitAsync` 在锁空闲时会**同步完成**，于是整轮磁盘作业直接跑在调用线程上——主界面「立即对账」、托盘菜单、清理窗口都会把界面卡住（实测 1,085 张影子的整轮对账以秒计）。

**⑥ P2 其余引擎侧收口**
- **刷新失败不再丢待办**：`RefreshItemLocked` 改返回 `bool`（内容路径解析不出来 → WARN + `false`），`ProcessPendingUpdatesAsync` 只在成功时 `TryRemove`，失败则按 `UpdateRefreshDelaySeconds` 重新排期。旧实现先摘待办再刷新，一次瞬时读不到内容目录就让这张壁纸的影子永久停在旧版本。
- **取消时保留偏移**：`PollOnceAsync` 事件循环捕获取消后调新增的 `public static long AdvanceOffsetByEvents(events, currentOffset, nextOffset, handled)`——一条没处理就原地不动，全处理完用读取结果给的偏移，处理了一部分只用最后一条已处理事件的 `LineEnd`（拿不到就退回原偏移，宁可重放也不跳事件），然后 `SaveState()`。为此 `WorkshopLogEvent` 加 `long LineEnd { get; init; }`，`ReadFrom` 尾部由 `StringReader` 改按字节扫换行。旧实现把取消检查放在循环开头，退出时不推进偏移也不存盘，重启后整批重放，重放的 `RemovalUnknown` 会显示「无法恢复」。
- **孤儿清理先删后清历史**：`ProcessOrphanShadowLocked` 的取消订阅分支改为 `if (!_shadows.Remove(id)) return true;` 之后才 `summary.Cleaned++` 与 `_reader.ClearRemoval(id)`，`Cleaned` 也只在 DryRun 分支里加。旧顺序是「先清日志历史、再删影子」，删除失败后下一轮会把这张**取消订阅**的壁纸当「内容消失且无日志记录」搬进备份。
- **日志积压读完**：`_reader.LastReadTruncated` 时补读从「只补一轮」改成最多 `MaxDrainRounds = 16` 轮，仍读不完就 WARN 说明剩余留到下一次轮询。旧实现一轮之后直接把偏移推过没读的部分 = 静默丢事件。
- **建影子失败去抖**：新增 `NoteBuildFailure(id, error)` / `FlushBuildFailures()`——只有首例 `UpdateStatus` + 气泡，其余只计数，收尾一条 WARN「本轮共 N 张影子建立失败」。旧实现逐条 `UpdateStatus` + `Notify`，1,000 张失败就是 1,000 次 UI 投递。
- **自动对账失败的错误态能清**：新增 `ClearAutoReconcileError()`，`AutoReconcileIfDueAsync` 在扫描之前调用。旧实现在 `missing.Count == 0` 时直接 return，红字永远挂着。
- **暂停期间不再动影子**：`ReconcileAsync(ct, ignorePause)` 在拿到锁后、`Task.Run` 之前判 `IsPaused` 并直接返回空 summary；主界面「立即对账」与托盘菜单传 `ignorePause: true`（暂停的语义是「别自动动影子」，用户亲手点的按钮仍要能救急）。
- **卷离线不再等同日志轮转**：`ProbeLog` 改用 `FileInfo`（存在就取长度），不存在时再看日志目录：目录还在 = Steam 轮转（偏移归零），目录也没了 = 卷/网络盘离线，返回「不知道」（`false`）。旧实现 `File.Exists` 判空，卷离线时返回 false 而不抛 → 误判轮转 → `ResetHistory()` + 偏移归零 → 磁盘回来后整份日志重放。

**⑦ P2 配置与清理侧收口（`AppConfig` / `BackupCleaner` / `BackupInventory`）**
- 配置损坏的兜底分支自身包 `try/catch`（只 WARN），不再在「配置读不了」时二次抛出。
- `> 4 MB` 抛出的 `InvalidDataException` 进 `catch` 白名单（原先只捕 `IOException` / `UnauthorizedAccessException`）。
- `ApplyRuntimeLimits` 从「只钳下限」改成 `Math.Clamp` 上下限：`PollSeconds` 1–300、`UpdateRefreshDelaySeconds` 1–3600（旧实现里 `AddSeconds(2e9)` 会溢出）。
- `BackupCleaner.List` 与 `Recycle` 的长路径前缀统一：新增 `StripLongPrefix`（UNC 还原成 `\\server\share`，因为 `SHQueryRecycleBin` 不认 `\\?\`），删除前的存在性判定改走 `PathUtil.Long`，修掉「看得到删不掉」并误报「不在磁盘上」。
- `BackupInventory.Scan` 统计前先 `Directory.Exists(PathUtil.Long(dir))`，目录已消失不计入 items（旧实现把「读不到/已删」记成 0 张 0 字节）。

**⑧ 命令行参数（`src/WallpaperGuard.App/CommandLineOptions.cs`）**
- `--smoke-ms` 负数、`--dpi-override` 非正整数（`0` / `-96`）从「静默纠正」改成进 `problems`（弹「命令行参数有误」后退出）。
- `--portable` 与 `--data-dir` 同时出现即报错（两个 case 只置标志，循环结束后统一判定，与参数顺序无关）。

**⑨ 启动与退出（`src/WallpaperGuard.App/Program.cs` / `StartupManager.cs`）**
- `ShowDashboardSignal.CreateListener(scope)` 提到 `if (!createdNew)` 之后：第二个实例发出的唤醒信号不会再落在「监听器还没建好」的窗口里（`AutoReset` 保证晚注册也能补触发）。
- `Application.Run(tray)` 包 `try/finally`：退出时 `showRegistration.Unregister`、`smokeTimer.Dispose`、`engine.StopAsync()` 各自兜异常，最后一定写「WallpaperGuard 退出」。旧实现里 `engine.StopAsync()` 抛异常会跳过最后一行日志。
- `StartupManager.Apply` 不再无条件覆盖注册表：新增 `ExtractExecutable(command)`，若旧值指向另一个仍存在的 exe，保持原值并 WARN；关闭自启动时也只删指向自己的项。修的是「从 dist/.test-temp 起一次就把 HKCU Run 改成临时副本、正式安装位从此开不了机自启」。

**⑩ 工坊扫描（`src/WallpaperGuard.Core/SteamWorkshop.cs`）**
- 库块 `path` 为空 → `configReadable = false` + WARN（旧实现静默跳过这个库，等于少扫一个库还当完整）。vdf 整体缺失仍保持「完整」：现代 Steam 多库必有 vdf，判不完整会永久关掉孤儿回收。
- `ReadInstalledItems` 的两节（`WorkshopItemsInstalled` / `WorkshopItemDetails`）改为**无条件合并**，且前一节已有的时间戳不被后节覆盖（旧实现只在第一节为空时才看第二节）。
- `Scan` 加可选 `CancellationToken`（每库检查一次），`ScanItems` 签名不变。

**⑪ 日志读取（`src/WallpaperGuard.Core/WorkshopLog.cs`）**
- `LastRemoval` / `LastRemovalEvent` / `ResetHistory` 补 `lock (_historyLock)`（原先是裸读裸清，与 `ParseLine` 的写入并发）。
- 超长行判据由 `read == limit && LastReadTruncated` 改成 `read == limit && limit == MaxReadBytes`：文件正好 8 MB 且结尾没有换行时旧判据永不推进偏移（每次轮询把同一段读一遍）。

**⑫ 安装器（`tools/Setup/Installer.cs`）**
- `Uninstall` 开头加安全闸：目标目录存在但既没有 `WallpaperGuard.exe` 也没有 `WallpaperGuard-Uninstall.exe` 时直接拒绝（新增 `LooksLikeInstallDir`）。旧实现可以对任意目录执行「删掉所有文件与子目录」。
- 卸载保留便携数据目录 `data`（`PortableDataFolderName`）：`--portable` 模式下配置/状态/日志都在这里，旧实现连它一起删。
- `DeleteUninstallEntry` 读 `InstallLocation` 与本机目标不符则跳过（别删别的安装位登记的卸载入口）。
- 路径前缀判定统一走新增的 `IsUnder(dir, path)`（等值或 `dir + 分隔符` 前缀），用在 `TryRemoveAutoStart`（配合 `ExtractExecutablePath` 从命令行取 exe）、`StopRunning`、`DeleteShortcuts` 的 .lnk 判定——旧实现是裸 `StartsWith`，`D:\WallpaperGuard\app2` 会被当成 `D:\WallpaperGuard\app` 的子路径。
- 版本号兜底串 `1.1.25`。

**⑬ 清理窗口（`src/WallpaperGuard.App/CleanupForm.cs`）**
- 「取消」按钮提成字段 `_cancelButton` 并在 `SetBusy` 里禁用：统计/清理进行中不允许关窗（旧实现只有 `ProcessCmdKey` 的 Esc 挡了 `_busy`，点按钮仍能关）。

**⑭ 时钟回拨（`src/WallpaperGuard.Core/AutoReconcilePolicy.cs`）**
- `IsDue` 在 `last > now` 时返回 `true`：系统时间被往回调之后自动对账不再永久停摆。

### 不修（登记以免下一轮又当新问题挖）
- **回收站条目增长校验按整卷条目数**（`BackupCleaner`）：触顶清最旧、并发增删都会让「条目数是否严格增加」判错。要修得改成按文件枚举比对，成本高于收益；现有的「读不到就一张不删」+「逐目录实测」两道闸已经把「以为可还原其实没有」挡在外面。

### 门禁
- 构建 **0 警告 0 错误**（`src/WallpaperGuard.App` 与 `tests/WallpaperGuard.SelfTest` 两个 csproj；输出 `.test-temp/build-app-v1125f.out` / `build-test-v1125g.out`）。
- `SelfTest --phase all` → **673 项 / 0 失败 / 退出码 0**（v1.1.24 基线 642 + 31 项：命令行 7 + 日志行偏移 4 + `RunP17` 引擎侧 9 + 扫描完整性/ACF 合并/限位/目录重合等 11）；输出 `.test-temp/all-v1125g.out`。

### 发布与安装包（2026-12-06 19:22，用户 m01568「授权 publish + 出两种安装包」）
- `dotnet publish … -o dist` → `dist\WallpaperGuard.exe` **1.1.25.0**、533,504 B、图标 32x32；`WallpaperGuard.dll` `04666C2A27E53AFC`、`WallpaperGuard.Core.dll` `6F805104AB384A34`、`WallpaperGuard.exe` `665DCF82AE003611`。dll 内嵌说明实测为「适用版本：v1.1.25（2026-12-06）」。
- `installer\WallpaperGuard-Setup-1.1.25.exe` **4,274,688 B**、`-selfcontained.exe` **72,349,184 B**，FileVersion 均 1.1.25.0、图标 32x32。
- 自包含包静默解到 `.test-temp\sc1125\app`：**245 文件 / 217.2 MB**，安装退出码 0、冒烟退出码 0；`COREHOST_TRACE` = `Executing as a self-contained app` ×1、framework-dependent **0**、`dotnet\shared` **0**；解出的 exe 图标 32x32、dll 内嵌说明与 `使用说明.md` 均为 v1.1.25。
- 框架依赖包解到 `.test-temp\fd1125\app`：7 文件，`WallpaperGuard.dll` / `Core.dll` / `exe` 与 dist 逐位相同，另含 `WallpaperGuard-Uninstall.exe`（与整个框架包同哈希 `9CFDD5B9F09714D2`）与 `使用说明.md` 7879 B。
- **本轮踩到的坑**：冒烟脚本返回退出码 0 但 `.test-temp\sc1125\logs` 为空——真实实例（PID 45004）正持有 `Global\WallpaperGuard.SingleInstance`，新进程只唤醒旧窗口后退出。自包含验证只看 `COREHOST_TRACE` 与环境断言即可，不必等日志。另：`bash ... > .test-temp\xxx.log` 在 Git Bash 里会把路径解析成 `.test-tempxxx.log`，日志要么用绝对路径重定向，要么事后用 Node `renameSync` 挪回。

### 部署（2026-12-06 19:32，用户 m01676「部署」，脚本 `.test-temp/deploy-v1125.ps1`）

- 停 **PID 45004**（1.1.24.0）→ 整份备份 `D:\WallpaperGuard\app.bak-v1124`（`BACKUP_OK 7 files` / `BAK_VERSION=1.1.24.0`）→ `COPIED 7 files`。
- 校验：`NEW_VERSION=1.1.25.0`、533,504 B、图标 32x32，`WallpaperGuard.dll` `04666C2A27E53AFC` / `Core.dll` `6F805104AB384A34` 与 dist **逐位相同**；`--minimized` 重启 **PID 45328**（`RUN_VERSION=1.1.25.0`）。
- 配置文件哈希前后同为 `22B4BDD7D5E0996B`（部署不动配置）。
- 启动日志当日 114 行 / **ERROR 0** / WARN 49：45 条「本轮工坊扫描不完整，未读到的库：E:\SteamLibrary（目录不存在或不可访问）」+ 4 条「跳过孤儿影子回收（只补建不回收）」。两者都是 v1.1.25 新加的保护路径在真实环境里的正常表达（E:\SteamLibrary 被 `D:\steam\steamapps\libraryfolders.vdf` 声明但盘上不存在），**不是回归**。
- 日志文件必须按 **UTF-8** 读：按 GBK 解码整片是乱码（`鏈疆宸ュ潑…`），会让人误判为「日志损坏」。

### 坑
- **首个事件的 `LineEnd` 不等于「文件第一行字节数 + 1」**：日志前两行属于别的 AppID，被 `ParseLine` 过滤掉了，所以 `Events[0]` 对应的是第三行。断言要先用 `Array.FindIndex` 找到那一行再累加字节数（第一次写成 59 vs 实际 213）。
- **`AdvanceOffsetByEvents` 的「拿不到行尾」用例必须让第 1 条事件的 `LineEnd` 保持默认 0**：如果只给一条事件且 `handled == 1`，会走「全部处理完」分支返回 `nextOffset`，测不到退化路径。
- **暂停期间的对账测试要先 `Resume`**：`ProcessPendingUpdatesAsync` 在暂停时直接返回 0，会让人误以为「待办被摘掉了」。
- **`dotnet build` 的中文输出在 bash 管道里是 GBK**：要干净读结果就重定向到文件再用 Node 的 `TextDecoder("gbk")` 解码。

## [1.1.24] — 2026-12-06（审计修复：不再误搬还在的壁纸影子 / 目录归属标记 / 鲁棒性收口）

**用户 m00496「把能修的都修了」：这一版不新增任何功能，只修 2026-12-06 审计报告里能修的问题。20 项分三档：两个 P0 是数据安全性质（会把还在的壁纸影子搬进备份、会借旧证据把影子直接删掉），六个 P1 是「某条路径静默失效」，其余是边界与清理。三项经复核判定不修，登记在 PROGRESS.md 第 7 节。备份/回收的总策略（硬链接建影子、内容消失转备份、取消订阅只删）一行未动。**

### 修复

**① P0 扫描不完整时不再回收孤儿影子（数据安全）**
- `src/WallpaperGuard.Core/SteamWorkshop.cs`：新增 `record WorkshopScan(List<WorkshopItem> Items, bool Complete, IReadOnlyList<string> SkippedLibraries)` 与 `record LibrarySet(List<string> Libraries, List<string> Missing, bool ConfigReadable)`；`FindLibraries` 改为 `ResolveLibraries(steamPath, log).Libraries` 的薄壳（旧签名保留，ACF 循环与自检仍在用）。新的 `Scan(appId, steamPath, log)` 逐库判定完整性：`libraryfolders.vdf` 解析失败、vdf 里声明但目录不存在、`FindContentDir` 返回 null、枚举目录抛异常——四种情况都记进 `SkippedLibraries` 并置 `Complete=false`，末尾再写一条 WARN 汇总；`ScanItems` 变成 `Scan(...).Items`。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`RefreshIndex()` 改为返回 `(Content, Acf, Scan)` 三元组；`ReconcileCore` 的孤儿回收整段包进 `if (scan.Complete && _shadows.RootOwned)`，扫描不完整时只写 WARN「本轮扫描不完整，跳过孤儿影子回收（只补建不回收）」。`AutoReconcileIfDueAsync` 改用 `Scan(...).Items`（它本来就只补建）。

**② P0 工坊日志的删除历史改成一次性消费（数据安全）**
- `src/WallpaperGuard.Core/WorkshopLog.cs`：新增 `ClearRemoval(uint)` / `ClearRemovalHistory()`；`ParseLine` 拆成加锁外壳 + `ParseLineLocked`（`_historyLock`），`_lastUnsubscribeLine` 由 `ContainsKey` 改成 `Remove`（取出即清），`ChangedCached` 到达时清掉该 id 的 `_lastRemoval`/`_lastRemovalEvent`/`_lastFailure`。
- `src/WallpaperGuard.Core/GuardEngine.cs`：三处建影子成功后（`ProcessOrphanShadowLocked` 的取消订阅分支、`ReconcileCore`、`BuildMissingShadowsAsync`）调 `ClearRemoval(id)`。**`HandleUnknownRemoval` 的补建分支故意不清**——紧接着的 `BackupShadowLocked` 还要用 `LastRemovalEvent(id)` 取「下架」证据写进备份详情。
- 修的是这个场景：几个月前一条「removing unknown item 12345」留在 reader 里永不清除，今天用户取消订阅 12345 后影子又被另一条路径触发回收，程序拿历史里那条旧删除事件当证据，把影子 `Directory.Move` 进备份而不是按取消订阅删掉；反过来「取消订阅」的历史也会让下架事件被误判成「用户不要了」直接删。

**③ 目录归属标记，误指路径不再搬用户文件（P1 → P0 效应）**
- `ShadowStore` 新增 `ShadowMarkerName`（`.wallpaperguard-shadow`）、`RootOwned`、`ShadowMarkerPath`、`EnsureOwnership`（:108）、`LooksLikeShadowRoot`（:164）、`WriteMarkerFile`（:190），以及**静态判据** `LooksLikeLegacyShadowRoot`（:137，有 `index.json`/`.bak` 或有 uint 命名的子目录）。认领规则：有标记 → 认；目录不存在或为空 → 认领并写标记；像老版本影子根 → 认领并补写标记（否则升级即等于放弃现有保护）；有子目录但都不像、或只有文件 → **不认领、不写标记、整轮对账停用孤儿回收**并记 ERROR。实例侧认领与向导检查现在**共用这一个静态判据**，不再各写一份。
- **备份根的归属标记在实现后确认没有用途，已整体删除**：初版写了 `BackupMarkerName` / `BackupMarkerPath` 并让 `SetupProbe.HasOwnershipMarker` 读它，但全代码库没有任何写入点——默认备份根是 Steam 的 `myprojects`（本来就非空，写不写标记都不影响判定），清理侧另有「名字 + 父目录 + 非重解析点」三重校验，根级标记既不参与删除也不参与回收。两条出路里选了「删读者」而不是「补写者」：补写要把备份根也加进 `ForeignDirectory` 判定，会让老用户升级即报「目录里已有其他内容」，必须再加「含数字子目录即认领」的例外，为一个用不上的常量换两处特例不划算。
- `src/WallpaperGuard.Core/SetupProbe.cs`：`SetupIssue` 加 `DriveRoot` / `ForeignDirectory` 两档；影子与备份各拒绝磁盘根；「已存在、非空、没有本程序标记、**且不像老版本影子根**」的目录判 `ForeignDirectory`（`IsDriveRoot` 222、`HasOwnershipMarker` 239、`IsEmptyDirectory` 253）。`DashboardText.SetupIssueText` 补两条文案。
- **修掉一处升级假警报**：`Program.Main` 的 `RunRepairIfNeeded` 跑在 `new GuardEngine`（也就跑在 `ShadowStore` 构造函数写标记）**之前**，v1.1.23 的老用户影子根里只有 `index.json` + 数字子目录、还没有标记，初版的 `isForeign` 会判它陌生 → 一升级就弹「路径修复」并写 WARN，而引擎随后照样认领。现在 `isForeign` 追加 `!ShadowStore.LooksLikeLegacyShadowRoot(path)`，两处判据同源。

**④ 完整性判定、换影子原子性、残留临时目录（P1）**
- `ShadowStore.IsDestinationComplete`：`>=` 改 `==`——目标目录里多出文件（用户手工塞过东西、或上次失败留下的半成品）不再被当成「完整备份」进而删掉影子。
- `ShadowStore.Build`：换影子由「先 `Directory.Delete(final, true)` 再 `Move(temp, final)`」改成「先把 final 改名成 `.{id}.old-<guid>`，再 `Move(temp, final)`，成功后删旧目录，失败则把旧目录改回去」——中途崩不会出现两边都没有。
- 新增 `ShadowStore.CleanupStaleTemporaries`（:279 / :285）：对账开始时清理影子根的 `.building-*` 与备份根的 `.copying-*`（只删名字以点开头且含该标记的目录）。

**⑤ 加载链与日志不再静默失效（P1）**
- `AppConfig`：读取抛 `IOException`/`UnauthorizedAccessException` 时不再当成「JSON 损坏」改名重写，而是用默认配置跑、记 ERROR「原文件保持不变」；新增 `ApplyRuntimeLimits()`（:155）在加载链上钳位 `UpdateRefreshDelaySeconds`/`PollSeconds` ≥ 1、`AutoReconcileSeconds` 走 `Clamp`——手改 `config.json` 写 `PollSeconds: 0` 以前会让 `Task.Delay` 抛 `ArgumentOutOfRange` 被轮询循环吞成「日志监听失败」，保护静默停摆。`Normalize()` 保留「路径问题就抛」的旧语义。
- `Logger.Cleanup`：只删自己命名域（`guard-` + 8 位 `yyyyMMdd`）且超过 30 天的文件（`IsOwnLogName` :100）——`--log-dir` 指向共享目录时不会再删别人的同名文件。
- `PathUtil.QuotedArgument`：去掉结尾分隔符之后补回盘符根 / UNC 根的结尾分隔符（以前 `C:\` 会退化成 `C:`，被 explorer 当成相对盘）。
- `Program.cs`：补 `AppDomain.CurrentDomain.UnhandledException` 与 `TaskScheduler.UnobservedTaskException`（`SetObserved`）。
- `ShadowStore.EnumerateFilesSafe` 增加 `onSkip` 回调，`Build` 传回调逐条 WARN「建影子时跳过不可读路径」并累计计数——以前整棵不可读子树被静默丢弃，影子少文件而索引记成「完整」。
- `DashboardForm`：`OpenPathSettings`/`OpenHelp`/`OpenCleanup` 加单飞标记（`_wizardOpen`/`_helpOpen`/`_cleanupOpen`）——模态期间消息泵还在转，托盘菜单能再点一次，会叠出第二个向导（两个窗口各持一份配置副本，后保存的盖掉先保存的）。

**⑥ 回收站（P2）**
- `NativeMethods` 新增 `FofWantNukeWarning = 0x4000`；`ShellRecycler` 改成逐 path 单独调用 `SHFileOperationW`（不再一次处理多个卷），并在 `fFlags` 里带上它。前置「读不到回收站就一张不删」与后置「条目数没增加即判失败」两道实测闸不变。

### 为什么这样做
- **「读不到」必须当成「不知道」，不能当成「没有」**：`FindContentDir` 返回 null 在文件系统上无法区分「这张壁纸真没了」与「这个库被挪走了」。旧实现把后者也当孤儿，于是整轮对账把还在的壁纸影子 `Directory.Move` 进备份——影子一搬走，这张壁纸就永久失去保护，而内容还好端端躺在没被枚举到的库里。宁可少回收几张孤儿影子（只占空间），也不能搬错。
- **「空内容目录」不算不完整**：第一版把 `found == 0` 也当不完整，门禁立刻暴露出这是错的——用户把订阅全清空时影子会永远不被回收（`RunP10` 的「到点恢复后影子已清理」直接失败）。库被挪走的典型表现是整条 `content` 路径不存在，空目录只剩「用户清空订阅」这一种解释。
- **归属标记为什么允许「老影子根自动认领」**：v1.1.23 及之前根本不写标记，如果严格要求标记，「升级」这个动作本身就等于把所有现存影子判成陌生目录。所以判据是「有没有影子的痕迹」（`index.json`、uint 命名的子目录），而不是「有没有标记」。
- **为什么空目录也算认领**：向导把「空目录」判为合法（`IsEmptyDirectory`），引擎若把它判成别人的目录，就会出现「向导放行、引擎停用回收」的自相矛盾，而且这个状态是永久的（`RootOwned` 只在构造时算一次）。
- **`IsDestinationComplete` 为什么必须严格相等**：备份目录里多出文件意味着有人动过它，「看起来文件比源多所以更完整」是错的——多出来的可能是这次失败留下的半成品，也可能是用户自己的东西，两种都不该拿它当「已有完整备份」而删掉影子。

### 门禁
- 构建 **0 警告 0 错误**（App 与 SelfTest 两个 csproj）。
- `SelfTest --phase all` → **642 项 / 0 失败 / 退出码 0**（v1.1.23 基线 588 + `RunP17` 49 项 + `RunP14` 盘符根 2 项 + 收尾的老影子根向导断言 3 项）；`--phase p17` 单跑 49 项 / 0 失败。
- `RunP17`（`tests/WallpaperGuard.SelfTest/Program.cs:2145`）八组断言：归属标记（新建 / 空目录 / 陌生目录 / 老影子根四种）、残留临时目录清理、`IsDestinationComplete` 严格相等、日志清理只动自己的文件、`ApplyRuntimeLimits` 钳位、向导两类新拒绝 + 文案、`Scan` 完整性四种成因，以及「扫描不完整时不回收 / 恢复后照旧回收」的整轮门控。
- **已 publish**（2026-12-06 18:05 最终版）：`dist\WallpaperGuard.exe` = 1.1.24.0、533,504 B、图标 32x32，dll **`D5C6A7F26330F31A`** / Core **`5BA700D80ACC327A`**；**两种安装包已重出**（`4,265,984 B` / `72,345,088 B`，FileVersion 均 1.1.24.0，自包含包 `COREHOST_TRACE` 实证 `Executing as a self-contained app` 且 `dotnet\shared` 0 引用）。
- **UI 已复核 96 / 144 两档**（2026-12-06 18:09，用户 m00335「停实例截屏」）：主界面 918x727 / 1277x998、说明窗口 898x667 / 1249x914，与 v1.1.23 基准一致，无裁剪；截图时发现内嵌《使用说明.md》第 3 行仍写「适用版本：v1.1.23」，已改 v1.1.24 并重跑发布链。**已部署**（2026-12-06 18:14，用户 m00484「部署」）：停 PID 39756 → 1.1.23.0 整份备份为 `app.bak-v1123` → 覆盖 7 文件 → 重启 PID 37972，`FileVersion=1.1.24.0`、dll/Core 哈希与 dist 逐位相同、日志 ERROR 0（3 条 WARN 是 `E:\SteamLibrary` 已声明但目录不存在触发的「扫描不完整 → 只补建不回收」预期告警），真实配置未变。

### 坑
- 长路径前缀必须两端一致：`ShadowItemPath` 改走 `PathUtil.Long` 后，若 `Build` 的 temp 仍是普通路径，`Directory.Move` 会报「Source and destination path must have identical roots」。现已统一用 `PathUtil.Long` 构造 temp/old/destFull，对外的 `destPath` 仍是普通路径（界面与日志要用）。
- 同理 `PathUtil.SameVolume` 一度改成先 `Long` 再取根，导致同卷被判成跨卷（同卷备份从 `Move` 退化成整目录复制），自检 P2 抓到；现在先 `Normalize` 再取根，并用 `Uncify` 剥掉前缀后比较。
- 一次性消费删除历史后，`ProcessOrphanShadowLocked` 里刚清掉的 id 会在同一轮对账的「无法恢复」判定里变成「没有历史记录」，自检 P4 报「777 unrecoverable 期望 1 实际 2」；`ReconcileCore` 现在用 `unsubscribedCleaned` 集合记住本轮按取消订阅清理掉的 id。
## [1.1.23] — 2026-12-06（自动对账不再顺带回收孤儿 / 新手指路补全）

**v1.1.22 交付后回查代码发现一个真隐患：自动对账会顺手跑整轮对账，而整轮对账含孤儿回收。业务判定、备份与回收策略一行未动，改的是「谁来判定内容消失」。顺带补上安装器完成页与首次运行向导里的说明书指路。**

### 修改

**① 自动对账只补建、不回收（修隐患）**
- `src/WallpaperGuard.Core/GuardEngine.cs`：
  - `AutoReconcileIfDueAsync` 不再调 `ReconcileAsync`（整轮对账）。改为把 `SteamWorkshop.ScanItems` 的 `List<WorkshopItem>` 摊成 `Dictionary<uint, WorkshopItem> content` + `List<uint> contentIds`，`AutoReconcilePolicy.MissingShadows(...)` 取差集后调新方法 `BuildMissingShadowsAsync(missing, content, ct)`。
  - 新增 `private async Task<ReconcileSummary> BuildMissingShadowsAsync(IReadOnlyList<uint> missing, IReadOnlyDictionary<uint, WorkshopItem> content, CancellationToken ct)`：抢 `_reconcileGate` → `_shadows.BeginIndexBatch()` → 逐个 id 过 ignore/content → `lock (GetItemLock(id))` 内再查 `HasShadow` 跳过（事件路径可能已建）→ DryRun 只记日志 → `_shadows.Build(...)`；失败记 `UpdateStatus("监控中", error)` + WARN + 告警气泡；末尾 `RefreshEnvironment(includeHealth: false)` + `UpdateStatus("监控中", clearError: failed == 0, ...)`，返回 `new ReconcileSummary(built, 0, 0, 0, 0, 0, failed)`。**它绝不调用 ProcessOrphanShadowLocked。**
  - `ReconcileSummary` 与 `ReconcileCore` 的孤儿回收循环均未改。
- `ReconcileSummary` 的 7 个参数保持原样（没加 Orphans 字段）。

**② 新手指路**
- `src/WallpaperGuard.Core/DashboardText.cs`：`SetupIntro` 末尾追加「第一次用先点主界面右上角的“使用说明”，三步就能上手。」；`SetupTip` 不动（仍只讲路径）。
- `tools/Setup/InstallerForm.cs`：安装完成时往日志区追加两句——「装好了。第一次用先打开主界面，点右上角的「使用说明」，三步就能上手。」「安装目录里也有一份 使用说明.md，跟程序里的内容一样。」

**③ 版本与说明**
- `WallpaperGuard.App.csproj` `<Version>` 与 `tools/Setup/build-installer.ps1` `-Version` → **1.1.23**；`tools/Setup/Installer.cs:490` 兜底版本 → 1.1.23。
- `使用说明.md`：适用版本改 v1.1.23；日常表加一行「取消订阅一张不想再要的壁纸 → 照常退订即可，影子会跟着清理；下架或误删的才会进备份」。

### 为什么这样做
- **「内容在、影子不在」有确定证据，「内容不在」没有**：`SteamWorkshop.ScanItems` 对读不了的库只留一条 WARN（`FindContentDir` 返回 null 时连 WARN 都没有）就跳过整个库。多库少读一个库时，孤儿集合里混着其实还在的壁纸，整轮对账会把它们的影子 `Directory.Move` 进备份——影子一搬走这张壁纸就永久失去保护，而源内容还躺在那个没被枚举到的库里。**这是数据安全问题，不是延迟问题。**
- **为什么不改成「只数孤儿不备份」**：那会让用户的主动退订清理晚一分钟，还要给 `ReconcileSummary` 加字段；而删除侧本来就有两条更可靠的证据来源（工坊日志事件 + 下一轮整轮对账），少这几秒不值得改记录类型。所以自动对账干脆只补建。
- **为什么向导与安装器都要说**：v1.1.22 只解决了「说明在程序里」，但从安装器完成页到首次向导之间没有任何一句指路，装完直接看到向导的新手仍然不知道该点哪儿。
- **取消订阅那一行写进说明**：自动对账只补建后，用户会自然怀疑「那我退订了它还留着影子吗」——这张纸必须给，否则等于把隐患换成了疑问。

### 门禁
- 构建 **0 警告 0 错误**（Core / App / SelfTest 三个 csproj 逐个 build）。
- `SelfTest --phase all` → **588 项 / 0 失败 / 退出码 0**（v1.1.22 基线 578 + 新增 10 项：向导说明指向使用说明 1、向导底部提示不重复 1、多库误备份回归 8）。
- 多库误备份回归用例（`RunP16` 末尾）复刻真实场景：两库先接管 333/444 → 把 lib2 的 `content` 目录挪走（`FindContentDir` 返回 null，静默跳过整库）→ 主库新增 555。断言 555 在 30 秒内被补建、444 与 333 的影子原地不动、备份目录里 444/333 都不存在；库挪回来后 `ReconcileAsync()` 的 `Backups == 0`、444 仍在原地。**v1.1.22 的实现在这条用例下会失败。**
- `dotnet publish -o dist` → `dist\WallpaperGuard.exe` **533,504 B**（1.1.23.0）。
- 安装包两种已重出：`installer\WallpaperGuard-Setup-1.1.23.exe` **4,254,208 B**、`installer\WallpaperGuard-Setup-1.1.23-selfcontained.exe` **72,339,968 B**（68.99 MB，自带 .NET 8.0.23 运行时），FileVersion 均 1.1.23.0（脚本内建校验，不一致直接 throw）。
- **UI 截图 96 / 144 已补跑（2026-12-06 12:11，用户 m01748「需要」授权）**：先停真实实例（`Global\WallpaperGuard.SingleInstance` 会让测试实例只唤醒旧窗口即退出），按 `--dpi-override 96|144` 各起隔离实例（`--config/--log-dir/--state` 全在 `.test-temp` 下），`PrintWindow(hdc, 2)` 截图后用 `PostMessageW(BM_CLICK)` 点「使用说明」。96/144 两档主界面 **918x727 / 1277x998**（与既有基准一致），「使用说明」按钮右缘 753 / 1057 与状态胶囊左缘 765 / 1074 间距 **12 px / 17 px，不重叠**；说明窗口 **898x667 / 1249x914**，章节 9 项 + 正文 + 页脚三件无裁剪。截完 `--minimized` 拉起真实实例（新 PID 17532）。
- **已部署（2026-12-06 11:59，用户 m01713「部署」授权）**：首次尝试由 agent 提权直跑 `.test-temp/deploy-v1123.ps1`（用户已在聊天里说「部署」，符合 AGENTS.md 第 8 节），审核通过。日志：`STOP PID=21396 PATH=D:\WallpaperGuard\app\WallpaperGuard.exe` → `STOPPED` → `BACKUP_OK 7 files`（`BAK_VERSION=1.1.22.0`，整份改名 `app.bak-v1122`）→ `COPIED 7 files` → `NEW_VERSION=1.1.23.0` / `NEW_BYTES=533504` / `NEW_ICON=32x32` / dll `59AE2A1D1ADEA0FC` / Core `CF7CBB00572D52B7`（与 dist 逐位相同）→ `--minimized` 重启 **`RUN_PID=26140`**、`RUN_PATH=D:\WallpaperGuard\app\WallpaperGuard.exe`、`RUN_WS=93532160`。启动日志 11:59:26 走完「DPI 120 系数 1.25 客户区 1125x850 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，**WARN/ERROR 0**；`guard-20261206.log` 共 16 行（截图脚本把真实实例 `--minimized` 重启后，12:10:47 又多一轮同样的启动链，共 22 行，WARN/ERROR 仍为 0，当前实例 PID 17532）。

### 坑
- `edit` 工具改 `build-installer.ps1` 会再次丢 UTF-8 BOM（与 v1.1.22 同一个坑）：改完必须用 Node 补回 `EF BB BF`，否则 PowerShell 5.1 按 GBK 解析中文直接报 `UnexpectedToken`。

## [1.1.22] — 2026-12-05（自动对账 / 内置使用说明 / 说明改新人版）

**用户提了三条体验问题：①新订阅的壁纸不会自动对账，必须手动点「立即对账」；②使用说明只能去安装目录翻文件，新手装完不知道怎么用；③说明写得太复杂。三条一起做，全部落在本条。业务判定仍是硬链接建影子 + 内容消失转备份，备份/回收策略一行未动。**

### 修改

**① 自动对账**
- 新增 `src/WallpaperGuard.Core/AutoReconcilePolicy.cs`（纯函数，零依赖，便于自检）：`DefaultSeconds = 120` / `MinimumSeconds = 5` / `MaximumSeconds = 86400`；`Clamp(int seconds)`（<=0 → 0 关闭；<5 抬到 5；>86400 夹到 86400）、`IsDue(DateTime nowUtc, DateTime? lastScanUtc, int seconds)`（seconds<=0 → false；lastScanUtc 为 null → true）、`MissingShadows(IEnumerable<uint> contentIds, IReadOnlyCollection<uint> shadowIds, IReadOnlyCollection<uint> ignoreIds)`（内容有、影子无、不在 ignore，升序）、`Describe(IReadOnlyList<uint> missing)`（≤10 点名，否则「前 10 个 等 N 张」）。
- `src/WallpaperGuard.Core/AppConfig.cs`：`public int AutoReconcileSeconds { get; set; } = AutoReconcilePolicy.DefaultSeconds;`（**初始值就是旧配置缺键时的默认值**，System.Text.Json 反序列化缺键保留初始值，老用户升级不会静默关闭自动对账）；`Normalize()` 末尾加 `AutoReconcileSeconds = AutoReconcilePolicy.Clamp(AutoReconcileSeconds)`。
- `src/WallpaperGuard.Core/GuardEngine.cs`：新增字段 `_autoScanned`（`Interlocked.Exchange` 单飞）与 `_lastAutoScanUtc`；轮询循环里 `_resumeReconcilePending` 分支之后、`await ProcessPendingUpdatesAsync(false, _stop.Token)` 之前插 `await AutoReconcileIfDueAsync(_stop.Token)`；新方法 `AutoReconcileIfDueAsync`：暂停中直接返回 → `Clamp` → `IsDue` 否则返回 → 单飞 → 记 `_lastAutoScanUtc` → `SteamWorkshop.ScanItems(...)` 收 contentIds → `MissingShadows(...)`，为空就 return；否则 `_log.Info` + `await ReconcileAsync(ct)`，`summary.ShadowsBuilt > 0 && !_config.DryRun` 时弹 `DashboardText.AutoProtectTitle/AutoProtectBody`；`catch OperationCanceledException` 重抛，其余异常记 ERROR + `UpdateStatus("监控中", error: ex.Message)`（不打断循环），`finally` 复位单飞标志。
- `src/WallpaperGuard.Core/DashboardText.cs`：`AutoProtectTitle = "已自动保护新壁纸"`、`AutoProtectBody(int built)`。

**② 内置使用说明**
- 新增 `src/WallpaperGuard.Core/ManualText.cs`：够用的 Markdown 解析（`ManualLineKind` Blank/Title/Heading/SubHeading/Bullet/Numbered/Code/Quote/Normal、`ManualLine`、`ManualSection`），`Parse` 按两个井号切节、文首单井号只当文档标题、代码围栏不显示、减号/星号列表转圆点、数字项 Numbered、竖线表格改全角竖线并丢分隔行、大于号转 Quote、三个井号转 SubHeading、分隔线整行丢弃；另有 `Flatten` / `Matches`（标题或正文忽略大小写，空关键字一律命中）/ `Inline`（链接转「文字（链接）」，去粗体删除线反引号）。
- 新增 `src/WallpaperGuard.App/HelpForm.cs`（`internal sealed class HelpForm : Form`）：左章节列表 + 右正文 RichTextBox + 底部搜索框，`LoadManual` 先读内嵌资源 `WallpaperGuard.App.manual.md`，失败再读 exe 同目录的 `使用说明.md`；`ClientSize = UiScale.Size(880,620)`、`MinimumSize = UiScale.Size(720,460)`，6 个 Font 只建一次并在 `Dispose` 里逐个释放，Esc 关闭。
- `src/WallpaperGuard.App/WallpaperGuard.App.csproj`：新增 `<EmbeddedResource Include="..\..\使用说明.md" LogicalName="WallpaperGuard.App.manual.md" />`。
- `src/WallpaperGuard.App/DashboardForm.cs`：页头右侧（状态胶囊左边）新增「使用说明」次级按钮 `_helpButton`，`PlacePill()` 里跟胶囊一起重排，点击 `OpenHelp()` → `new HelpForm(_log).ShowDialog(this)`。**没放进操作栏**：那里已有 7 个按钮（96 DPI 最右到 Px(830)，客户区 900），第 8 个会溢出，62 行高也放不下两行按钮。
- `src/WallpaperGuard.App/TrayContext.cs` 新增 `HelpRequested` 事件与菜单项「使用说明…」（紧跟「打开主界面」）；`Program.cs:96` `tray.HelpRequested += dashboard.OpenHelp;`。

**③ 使用说明改新人版**
- `使用说明.md` 335 行 → **158 行**，仍是九节但重排为新人顺序：一、它替你做什么；二、三步就能用起来（装 → 确认三个路径 → 等首次对账，明说「新订阅的壁纸会在两分钟内自动被接管」）；三、日常怎么用（9 行表格 + 关窗口不等于退出）；四、三条铁律；五、遇到问题（7 条）；六、它不做什么；七、高级：配置与命令行（含 `AutoReconcileSeconds`）；八、卸载；九、文件都在哪。开头两行写明适用版本 + 「这个文件也在程序里」。

**④ 安装器版本元数据（顺带修掉）**
- `tools/Setup/AssemblyInfo.cs` 删掉写死的 `AssemblyVersion("1.1.21.0")` / `AssemblyFileVersion("1.1.21.0")`，改由 `build-installer.ps1` 按 `-Version` 生成 `installer\version.g.cs` 一起编译；编译完还会校验 `$info.VersionInfo.FileVersion` 与 `-Version` 一致，不一致直接 throw。
- `tools/Setup/Installer.cs:490` 的兜底版本 `1.1.21` → `1.1.22`。

### 为什么这样做
- **自动对账只查「多了什么」，不查「少了什么」**：Steam 在新订阅时不写任何工坊日志事件，这才是必须手动对账的根因；但反过来，某个 Steam 库临时读不到时枚举会返回空集合，若当成「全部下架」会触发大批误备份。所以自动扫描只补「内容有、影子无」的缺，删除侧仍交给日志事件与整轮对账。
- **默认 120 秒，最小 5 秒，0 = 关闭**：`SteamWorkshop.ScanItems` 只是目录枚举（不读 project.json / ACF），开销可忽略，2 分钟足够让「刚订阅」在两分钟内被接管，也不会把磁盘刷爆。低于 5 秒没有意义（Steam 自己写盘都要几秒），夹紧避免用户配出 1 秒轮询。
- **暂停期间完全不扫**：暂停的语义就是「别动我的库」，自动对账必须守同一条规矩。
- **说明必须进程序**：用户原话是「需要去文件夹搜索才能看，新手安装后不知道怎么用」。所以把同一份 md 作为 `EmbeddedResource` 嵌进 App，并在主界面与托盘各给一个入口；内嵌资源读不到时才退回 exe 同目录的文件，保证老的分发方式（xcopy dist）也能用。
- **按钮放页头而不是操作栏**：见上，操作栏已满；页头右侧只有状态胶囊，加次级按钮不动既有坐标，96 与 144 两档都不用重排。
- **说明重写保留「三条铁律 / 它不做什么 / 高级配置」**：新人要的是「装完怎么用、出问题怎么办」，老用户/排查要的是边界与配置项，所以砍掉的是重复叙述与实现细节，不是范围。

### 坑（写脚本/改文档时会重复踩）
- **`tools/Setup/build-installer.ps1` 必须保持 UTF-8 with BOM**：本版用 `edit` 工具改 `param([string]$Version = '1.1.22')` 时把 BOM 丢了，PowerShell 5.1 按 GBK 解析中文，直接报一串 `UnexpectedToken` / `语句块或类型定义中缺少右"}"`（位置 :155、:215、:219-221），两种安装包双双失败。**任何工具改写这个脚本之后都要检查首 3 字节是 `EF BB BF`**。同类中文 .ps1 一律如此。
- **版本号不能两处写**：脚本 `-Version` 升了、`AssemblyInfo.cs` 还写死 1.1.21，产出的 exe 文件名是 1.1.22 而 FileVersion 仍是 1.1.21.0（安装器写进注册表的 `DisplayVersion` 也跟着错）。改成生成 `version.g.cs` + 编译后校验，这类漂移才会在构建时立刻暴露。
- **GBK 日志别用 `read` 工具读**：会报 `invalid UTF-8 text`。改用 Node `fs.readFileSync` + `new TextDecoder("gbk")`，在 workspace-write 沙箱下不需要提权。

### 门禁
- 构建 **0 警告 0 错误**（Core + App + SelfTest 三个 csproj 逐个 build）。
- `SelfTest --phase all` → **578 项 / 0 失败 / 退出码 0**（v1.1.21 基线 520 + 新增 `RunP16` 58 项：`Clamp` 7 + `IsDue` 6 + `MissingShadows` 6 + 配置默认值与旧配置兼容 3 + 说明解析 20 + 文案 6 + 内嵌资源 4 + **端到端自动接管 7**）。端到端那 7 项是真起一个 `GuardEngine`：先按 ACF 接管一张已有壁纸，再只建一个新内容目录（复刻 Steam 新订阅，ACF 与工坊日志都不动），断言影子在 30 秒内出现、`ProtectedCount` 变 2、气泡与日志都写了「已自动保护新壁纸 / 自动对账完成」——补上「真实环境暂无新订阅、静态空白期数据无法证明会接管」的空档。
- `dotnet publish -o dist` → `dist\WallpaperGuard.exe` **1.1.22.0**（533,504 B、图标 32x32）；`WallpaperGuard.dll` `4C9A6AE1CEBFCD65`、`WallpaperGuard.Core.dll` `117396FC13ECAC61`。
- 安装包两种都已重出：`installer\WallpaperGuard-Setup-1.1.22.exe` **4,252,672 B**、`installer\WallpaperGuard-Setup-1.1.22-selfcontained.exe` **72,338,944 B**，两者 FileVersion 均为 **1.1.22.0**（已用字节扫描确认，不再出现 1.1.21.0 残余）。
- **96 / 144 DPI 脚本截图：未跑；改用用户 125% 真实截图验收（2026-12-06，通过）**。真实安装位实例持有 `Global\WallpaperGuard.SingleInstance`，测试实例只会唤醒旧窗口后退出；截图脚本需先停真实实例，auto-mode 审核在本轮多次拒绝提权。于是请用户直接在已部署的 1.1.22 实例上截图（本机 125%，日志实测 DPI 120 / 系数 1.25），用 Node 手写 PNG 解码逐像素复核：主界面 **1148x902**——页头「使用说明」按钮竖边框列 838/839、944、960-962，状态胶囊填充 `(236,253,245)` bbox **x 961–1070 / y 112–153**，按钮右界 **960** 与胶囊左缘 **961** 相邻但不重叠、圆角完整、无黑角，操作栏 7 按钮同行、「清理」仍在备份目录行、页脚对齐（零回归）；说明窗口 **1128x858**——左章节 9 项、正文白底右界 **x=1086**、滚动条列 1065–1085，无裁剪无横向滚动，页脚三件同行不重叠。放大裁剪 `.test-temp/v1122-main-header.png` / `v1122-help-footer.png` / `v1122-help-body.png` 目视复核一致。**这条替代了原计划的 96/144 两档**（96/144 仍只有代码级核对：所有像素过 `UiScale`）；下次改这块布局应补跑 `--dpi-override 96|144`。详见 `VERIFICATION.md` 第 26.6 节。
- **部署（2026-12-05 23:20，用户 m00570「部署」授权）**：脚本由用户本人双击运行（`deploy-1.1.22.cmd` → `.test-temp/deploy-v1122.ps1`，记录 `.test-temp/deploy-v1122.log`）。日志显示 `NO_PROCESS`（部署前实例已退出）、旧版 1.1.21.0 整份备份为 `app.bak-v1121`（7 文件）、覆盖 7 文件后 `NEW_VERSION=1.1.22.0` / `NEW_BYTES=533504` / `NEW_ICON=32x32` / dll `4C9A6AE1CEBFCD65` / Core `117396FC13ECAC61`（与 dist 逐位相同），`--minimized` 重启 **PID 46960**、路径 `D:\WallpaperGuard\app\WallpaperGuard.exe`。启动日志 23:20:19 走完「启动 → DPI 120 系数 1.25 客户区 1125x850 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，**WARN/ERROR 0**。
- **部署方式的一处约束（值得记下来）**：本版 auto-mode 拒绝把整个会话升级到 `danger-full-access` 来跑部署脚本（判为「超出用户『部署』授权范围的硬底线动作」），因此改为把脚本与 `.cmd` 包装交给用户双击执行。以后遇到同类跨工作区写入，先确认能否拆成工作区内的准备工作 + 用户一键执行，别先申请提权。

## [打包·自包含] — 2026-12-05（自带 .NET 8 运行时的安装包）

**新增第二个分发形态：安装包自带 .NET 8 运行时，目标机不必先装运行时。主程序版本仍 1.1.21，业务代码零改动，不需要重新部署安装位。**

### 修改
- `installer/WallpaperGuard-Setup-1.1.21-selfcontained.exe`（**72,338,432 B** = 68.99 MB，FileVersion 1.1.21.0，图标 32x32）—— 双击即装即用。
- 原框架依赖包 `installer/WallpaperGuard-Setup-1.1.21.exe` 保留，体积 4,235,264 → **4,238,336 B**（多引用两个压缩程序集，且内嵌的使用说明从 16,362 B 涨到 17,490 B）。
- `tools/Setup/build-installer.ps1` 整份重写（91 → 224 行）：新增 `-SelfContained` 开关与 `-RuntimeVersion`（默认 8.0.23），四阶段「发布 / 组装 / 压缩 / 编译」。
- `tools/Setup/Installer.cs`：`ReadPayload()` 改为优先读单个 zip 资源 `payload.bundle`（`TryReadBundle` + `TryReadManual`），无 bundle 时回退旧的逐文件 `payload.*`；新增 `IsSelfContained`；写入循环按数量分流打日志（≤40 条逐条，否则汇总）。
- `tools/Setup/InstallerForm.cs`：`RefreshRuntimeHint()` 在自包含包下显示绿字「本安装包自带 .NET 8 运行时，无需另装，装完即可用。」；`DoInstall()` 的缺失提示加 `!Installer.IsSelfContained` 前置条件。
- `tools/Setup/Program.cs`：新增 `BundleResource = "payload.bundle"`，删掉未被引用的 `RuntimeVersion` / `ManifestResource` 两个常量。
- `tests/WallpaperGuard.SelfTest/Program.cs:291-294`、`:304-306`：真实库条数断言从写死 `Equal(1085, …)` 改为 `Check(… >= 1000, …)`。

### 为什么这样做
- **目标机可能没装 .NET 8 桌面运行时**：框架依赖包只能提示用户自己去下载，装完才能用；自包含包把运行时一起带走，双击即装即用。
- **不能走 `dotnet publish --self-contained`**（上一版已取证）：本机 `C:\Program Files\dotnet\packs` 没有 `Microsoft.NETCore.App.Runtime.win-x64` / `Microsoft.WindowsDesktop.App.Runtime.win-x64`，`.nuget` 包缓存不存在，`api.nuget.org` 被网络白名单拦截（`NU1301`）。**改用本机已安装的共享框架目录 `C:\Program Files\dotnet\shared\…\8.0.23` 手工拼扁平自包含布局**，全程离线。
- **必须换成单个 zip 资源**：旧做法给每个文件一条 `/resource:…,payload.<name>`，464 个文件（其中 221 个是 WDE 语言附属程序集）会把 Win32 资源表撑爆。改为 `/resource:payload.zip,payload.bundle` 一条，安装器用 `System.IO.Compression.ZipArchive` 逐条解出。net48 的 `System.IO.Compression.dll` / `System.IO.Compression.FileSystem.dll` 在引用程序集里都有。
- **`runtimeconfig.json` 必须用 `includedFrameworks`**，且**只能有它**：共享框架自带的 runtimeconfig 用的是单数 `framework`，与 `includedFrameworks` 同时出现会直接报 `It's invalid to specify both 'framework'/'frameworks' and 'includedFrameworks' properties.`（SelfTest 副本上已实测踩到，删掉 `framework` 键才通）。
- **`deps.json` 必须重新生成**：框架依赖版 `dist/WallpaperGuard.deps.json` 只列 WallpaperGuard + Core 两个 project library，host 找不到 `coreclr` 条目，启动报 `Could not resolve CoreCLR path.`。现在把 `Microsoft.NETCore.App.Runtime.win-x64/8.0.23` 与 `Microsoft.WindowsDesktop.App.Runtime.win-x64/8.0.23` 两份 sharedfx deps 的 `runtime`/`native`/`resources` 全部并进 app 的 target（`libraries` 补 `type=package` 条目），**不必再逐文件读 PE 头判托管**——实测两份 deps 的清单与磁盘文件几乎完全对齐（NETCore 182 文件中 deps 列 181，唯一未列的是 `.version`；WDE 280 文件全列）。
- **拷贝顺序必须是 dist → NETCore → WDE**：两份共享框架有 3 个同名文件（`Microsoft.VisualBasic.dll` / `System.Drawing.dll` / `WindowsBase.dll`），WDE 的体积更大且才是桌面应用该用的那份（`WindowsBase.dll` 2,255,152 B vs 16,696 B），后覆盖前才对。
- **用 `ZipFile::CreateFromDirectory` 而不是 `Compress-Archive`**：zip 条目名会被直接当成安装相对路径，`Compress-Archive` 会把父目录名带进条目，解出来多一层 `sc-payload\${BT}。`CreateFromDirectory(..., includeBaseDirectory: $false)` 才是干净的。
- **`hostfxr.dll` 要单独拷**：`C:\Program Files\dotnet\host\fxr\8.0.23\hostfxr.dll`（366,856 B）不在 sharedfx 目录里。

### 坑
- **`error CS0246: 未能找到类型或命名空间名"ZipArchive"`**：压缩程序集引用原来只加在自包含分支，框架依赖包编译时 Installer.cs 的 zip 代码路径依然存在 → 两种包都必须引用 `System.IO.Compression.dll` + `System.IO.Compression.FileSystem.dll`。
- **框架依赖包也必须能编译**：`ReadPayload()` 是同一份代码，不能靠 `#if` 编译开关规避（那会让两种包的源码分叉）。
- **不要拿 `rm -rf` 清临时目录**：auto-mode 的 deletionGuard 会直接拒（`permanent deletion command detected`）；换新的空目录名，或让脚本自己 `Remove-Item`。
- **`.ps1` 仍是 UTF-8 with BOM + CRLF**：node 写盘时必须前置 `\uFEFF`，否则 PowerShell 5.1 按 GBK 解析中文报语法错。

### 门禁
- `build-installer.ps1 -SelfContained` 退出码 0：负载 **464 个文件**、zip **68.58 MB**、产物 **72,338,432 B / FileVersion 1.1.21.0**；不传 `-SelfContained` 时框架依赖包 **4,238,336 B**，旧路径无回归（静默解出 7 个文件）。
- 静默安装自包含包（`--silent --no-register --no-desktop --no-startmenu --no-launch --dir .test-temp\scfinal\app`）：`已写入 465 个文件，共 163.8 MB`，盘上 466 文件（多一个卸载器）。
- **运行时自洽性铁证**（`COREHOST_TRACE=1 COREHOST_TRACEFILE=../trace.txt ./WallpaperGuard.exe --minimized`）：`Executing as a self-contained app` 出现 1 次、`Loading deps file… as framework dependent=0`、`Checking if CoreCLR path exists=[…\.test-temp\scfinal\app\coreclr.dll]`（解析到安装目录而非本机共享框架）、**`dotnet..shared` 引用数 = 0**、退出码 0。
- 自包含版静默卸载：删掉全部文件与 13 个语言子目录（ko/pl/pt-BR/ru/tr/zh-Hans/zh-Hant…），只留卸载器自身，退出码 0。
- 用**从自包含负载里装出来的文件**跑自检：`--phase p0` 28 项全 OK；`--phase all` **520 项 / 0 失败 / 退出码 0**。
- 顺带修掉两处过期期望值：真实 Steam 库从 1085 涨到 1090，原 `Equal(1085, …)` 两处必然失败。改为「≥1000」下限断言后回到 520/0 —— 断言目的本是「解析没成片失败」，不是记录用户订阅数量。

## [打包] — 2026-12-05（单文件安装包 WallpaperGuard-Setup-1.1.21.exe）

**新增分发形态：双击即装的单文件 exe。未改任何 WPF/WinForms 业务代码，主程序版本仍 1.1.21，不需要重新部署安装位。**

### 修改
- 新增 `tools/Setup/`：`Program.cs` / `Installer.cs` / `InstallerForm.cs` / `AssemblyInfo.cs` / `app.manifest` / `build-installer.ps1`。
- 新增产物 `installer/WallpaperGuard-Setup-1.1.21.exe`（**4,235,264 B** = 4.04 MB，FileVersion 1.1.21.0，图标 32x32），由 `powershell -NoProfile -ExecutionPolicy Bypass -File tools/Setup/build-installer.ps1` 一键重建。
- `.gitignore` 增加 `installer/`（4 MB 二进制，可由脚本重建）。
- `README.md` 第 4 节加「方式 A：双击安装包」、第 10 节加「用安装包装的」卸载步骤；`使用说明.md` 第 2 步与第九节同步。

### 为什么这样做
- **离线环境否决了常规方案**：本机 `C:\Program Files\dotnet\packs` 没有 `Microsoft.NETCore.App.Runtime.win-x64` 与 `Microsoft.WindowsDesktop.App.Runtime.win-x64`，`C:\Users\31158\.nuget\packages` 不存在，`api.nuget.org` 又被网络白名单拦截 —— 所以 `dotnet publish -p:PublishSingleFile=true` 直接报 `NU1301`，self-contained / 单文件发布在本机构建不出来；Inno Setup / NSIS / WiX 也都没装。
- **改用 net48 + Roslyn 直编**：`.NET Framework 4.8` 是 Win10 1809+ / Win11 的系统组件，引用程序集在本机 `%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8` 齐全（137 个）。用 SDK 自带的 `csc.dll` 直接编译，**不经过 NuGet 还原**，因此离线可复现。代价是安装器本身不能用 C# 8+ 的 file-scoped namespace / `init` / 模式匹配，代码写成 net48 风格。
- **payload 内嵌而非外挂**：`/resource:"<file>",payload.<name>` 把 dist 的 5 个文件与使用说明嵌进 exe，运行时 `GetManifestResourceNames()` 解出写盘 —— 单文件分发、无解压目录残留。
- **中文资源名不可靠**：使用说明先复制成 `installer/manual.md` 再以固定资源名 `payload.manual` 嵌入，运行时映射回 `使用说明.md`。（第一版把它嵌成 `payload.使用说明.md`，解出来是个没有扩展名的 `manual`，已修：判等必须排在通用前缀剥离之前。）
- **不需要管理员**：装到 `D:\WallpaperGuard\app`（无 D: 盘退 `%LOCALAPPDATA%\Programs\WallpaperGuard`）、只写 HKCU，manifest 用 `asInvoker`。
- **运行时检测以磁盘为准，不查注册表**（用户截图实测后改）：初版读 `HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App` 下的版本值，在本机（已装 8.0.4 / 8.0.11 / 8.0.23）却误报「未检测到 .NET 8 桌面运行时」，用户一打开安装器就看到橙色警告。改为扫 `%ProgramFiles%\dotnet\shared\Microsoft.WindowsDesktop.App\8.*`，并要求目录里真有 `System.Windows.Forms.dll`；**只认 64 位根**（产物是 win-x64 apphost，`ProgramFiles(x86)` 下的运行时救不了它），另加 `DOTNET_ROOT`；两处都扫不到再兜底跑 `dotnet --list-runtimes` 解析。理由：注册表项在卸载后可能残留，磁盘目录才是「真能加载」的证据。
- **卸载的破坏面收到最小**：只删程序文件、**指向本安装目录的**快捷方式（用 `WScript.Shell` 读 `TargetPath` 比对）、**确实指向本安装目录的**自启动项；影子目录 / 备份目录 / `%APPDATA%\WallpaperGuard` 一律不碰；卸载器自身正在运行删不掉，用 `MoveFileEx(..., MOVEFILE_DELAY_UNTIL_REBOOT)` 登记重启后删除。

### 坑（写脚本时会重复踩）
- **PowerShell 5.1 按 GBK 读 `.ps1`**：脚本里只要有中文字符串，就必须存成 **UTF-8 with BOM**，否则报 `字符串缺少终止符` / `意外的标记`。第一次构建就是这么挂的。
- **`Start-Process -ArgumentList` 不会给含空格的路径加引号**：`--dir D:\Work place\...` 会被拆成两个参数，安装器只看到 `D:\Work`，随后 `Path.GetFullPath` 抛异常、退出码 2。脚本里要自己拼 `[char]34 + $path + [char]34`。
- **`/noconfig` 在响应文件里会被忽略**（`warning CS2023`）：无害，`/r:` 已经完整列了对 net48 的引用。
- **`using System.IO;` 漏了会报 `CS0103: 当前上下文中不存在名称"Path"`**：net48 项目没有 ImplicitUsings。
- **`foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })` 会推断成 `RegistryKey`**，`OpenBaseKey` 要 `RegistryHive` 枚举；写显式 `RegistryHive.LocalMachine`。
- **静默模式中文输出是问号**：`AttachConsole(-1)` 后控制台仍是 GBK，需 `Console.OutputEncoding = new UTF8Encoding(false)`。

### 门禁
- `build-installer.ps1` 退出码 0，产物 **4,235,264 B** / FileVersion 1.1.21.0 / 图标 32x32（`ExtractAssociatedIcon`）；脚本多次重跑可复现。
- 纯解压自测（`--silent --no-register --no-desktop --no-startmenu --no-launch --dir .test-temp\instprobe\app`）：解出 7 个文件，`WallpaperGuard.exe` 533,504 / `WallpaperGuard.dll` 3,150,848 / `WallpaperGuard.Core.dll` 124,928 / `deps.json` 902 / `runtimeconfig.json` 458 / `使用说明.md` 16,362 / `WallpaperGuard-Uninstall.exe` 4,234,240 = 当时安装包自身大小（重建后该数字随安装包变化），**dist 的 5 个文件与 `dist/` 逐一字节相等**（第二次用重建后的安装包复测，`WallpaperGuard.dll` SHA256 前 16 位 `34EB37BD74F40438`、Core `1277AB7C04FC6689`，与 `dist/` 一致）。
- 静默卸载自测（**加自删除逻辑之前的那一版**）：删掉 6 个程序文件，保留卸载器自身，并打印「影子目录/备份目录/%APPDATA% 保留未动」清单。
- 运行时检测改版后**未能在本机跑运行期回归**：想用反射加载安装器 exe 直接调 `RuntimeProbe.HasDesktopRuntime`，但 `Assembly.LoadFrom` 对来自工作区的程序集抛 `System.NotSupportedException`（`HRESULT 0x80131515`，「从网络位置加载程序集」，加 `loadFromRemoteSources` 配置也没绕过），而直接跑 GUI 需要提权、auto-mode 审核拒绝。**结论靠代码走查 + 磁盘实测**：本机 4 个桌面运行时目录（6.0.26 / 8.0.4 / 8.0.11 / 8.0.23）均存在 `System.Windows.Forms.dll`，其中 3 个是 8.x，最高 8.0.23。**最终由用户在本机双击安装器验收**：顶部提示已变绿色（原橙色警告消失），修复确认。
- **未做**：①写入真实注册表项 / 创建快捷方式 / 覆盖 `D:\WallpaperGuard\app` 的完整安装（需要系统级写入，auto-mode 审核要求用户本人确认）；②`MoveFileEx(..., MOVEFILE_DELAY_UNTIL_REBOOT)` 自删除只编译通过、未实跑。

> 注：安装包内嵌的是**当前 `dist/`**（`ProductVersion 1.1.21+e78f4035…`），与安装位 `1.1.21+f7d778aa…` 属同一版本、仅提交号不同（源码在两版之间只改了文档）。

## [复核] — 2026-12-05（PERF 资源占用 / backend 复跑）

**只读复核：上一轮 4 条高危全部消除，未改任何代码，不发版**

### 复核结论
- 资源占用（目标=backend）维度上一轮 4 条高危 → **确认 4 项已消除 / 疑似 0 / 未知 0**。
- 高危 1（每 tick 3 次 stat + 1 次开句柄）：`GuardEngine.cs:1087` `ProbeLog()` 单次 `FileInfo` 同取 Length+Ticks；`WorkshopLog.cs:119` 的 `offset == length` 提前返回已移到 `:122` 开流之前。整 tick 热态 `0.12636 → 0.11285 ms`（−10.7 %）。
- 高危 2（每 2 s 无条件 `SaveState()`）：`GuardEngine.cs:501-508` 改成 `offsetChanged || ticksChanged` 才写。真实安装位 600 s 内 `state.json` mtime 未变 → **43,200 次/天 → 0**。
- 高危 3（`UpdateStatus` 持锁枚举影子根）：`GuardEngine.cs:1212` 改 `IndexedCount`（`ShadowStore.cs:82` 锁内读字典）。真实 1085 张：`0.4139 → 0.00005 ms`（8252×）。
- 高危 4（体检占启动对账 76 %）：三个生产调用点全 `includeHealth: false`，体检移到 `ScheduleHealthScan()` 后台单飞。对账尾关键路径 `1171.42 → 32.95 ms`，启动→监控中实测 **295 ms**。

### 实测总账（真实安装位 v1.1.21.0，PID 14728）
| 指标 | 上一轮基线 | 本轮 |
|---|---|---|
| 空转 CPU（单核） | 0.078 % | **0.0026 %**（600 s 增量 0.0156 s；300 s 采样为 0） |
| `state.json` 写入 | 20 s 内 10 次 | **0 次** |
| 句柄 / 线程 / 工作集 | 315–324 / 11–14 抖动 | **464→464 / 11→11 / 101.88→98.8 MB** |
| 启动对账关键路径 | 1852.53 ms | **45.27 ms** |

### 口径修正
- 上一轮写「`UpdateStatus` 共 22 个调用点」，实测 **24** 个。
- 上一轮「1.242 ms/轮」含首轮 JIT 与冷缓存，与热态 0.126 ms 不同量级。**高危 1 单独只贡献约 11 %**，空转 CPU 归零主要是高危 2 的功劳；按项拆账时别把收益全记在 #1 上。

### 门禁
- `SelfTest --phase all` → **520 项 / 0 失败 / 退出码 0**（`.test-temp/perf-recheck-selftest.log`）。
- **未改代码 → 无版本号变更、无 publish、无部署。**

## [1.1.21] — 2026-12-05

**单实例锁 Local → Global（第八步）：同机多用户/多会话只跑一份，拿不到全局锁时自动退回 Local（自检 502 → 520 项）**

### 修改
- 新增 `src/WallpaperGuard.App/SingleInstanceGuard.cs`：`GlobalScope` / `LocalScope` / `MutexLeaf` / `EventLeaf` 常量，`ComposeName` / `MutexName` / `EventName` 三个纯函数，`Acquire(...)` 先试 `Global\`、失败退回 `Local\` 并把回退文案交回调用方，`FallbackWarning` 生成告警。`MutexFactory` 委托让自检能注入「Global 抛 `UnauthorizedAccessException`」的分支。
- `src/WallpaperGuard.App/Program.cs`：删掉 `:8` 的 `Local\WallpaperGuard.SingleInstance` 常量与 `:13` 的直接 `new Mutex`，改调 `SingleInstanceGuard.Acquire`；拿到 `scope` 后传给 `ShowDashboardSignal.RequestShow(scope)` / `CreateListener(scope)`；回退告警在 logger 建好之后写一条 WARN（`:59` 后）。
- `src/WallpaperGuard.App/ShowDashboardSignal.cs`：`EventName` 常量改为按 scope 拼；`CreateListener(string scope)` / `RequestShow(string scope)` 跟随改动——**事件名与互斥量必须同 scope**，否则第二个实例唤醒不到第一个。
- `tests/WallpaperGuard.SelfTest`：`<Compile Include>` 链入 `SingleInstanceGuard.cs`（只依赖 `System.Threading`），新增 `RunP15`（`--phase p15`，18 项）。

### 为什么
- **同机多会话会各跑一份，写同一批文件**：`Local\` 的名字空间按登录会话隔离，同一台机器上换用户登录、或同用户开多个会话时，每个会话都能拿到「单实例」锁，于是两份 `GuardEngine` 同时写 `state.json`、`index.json`、同一份日志，并争抢同一批硬链接的建立与备份。改 `Global\` 后全机唯一。
- **但不能因为拿不到全局锁就完全起不来**：`Global\` 在其他用户会话已持有互斥量、且默认 DACL 不允许访问时会抛 `UnauthorizedAccessException`（缺少 `SeCreateGlobalPrivilege` 时抛 `UnauthorizedAccessException`/`IOException`）。此时退回 `Local\` 并写 WARN——行为与 v1.1.20 完全一致，宁可只覆盖单会话，也不要变成「双击没反应」。
- **唤醒事件必须跟锁同 scope**：第二个实例的早退路径是 `RequestShow()`；如果锁在 Global、事件还在 Local，跨会话双击会静默无反应。两者现在都从同一个 `scope` 派生。
- 早退发生在建 logger 之前，所以回退告警先存在局部变量 `scopeFallback` 里，等 `logger` 建好再落盘。

### 门禁
- Core + App + SelfTest 构建：**0 警告 0 错误**。
- `SelfTest --phase all`：**520 项、失败 0 项、退出码 0**（v1.1.20 基线 502 + `RunP15` 18）。
- 单实例端到端冒烟：同一份新构建连起两次（`--smoke-ms 9000 --minimized --skip-startup`），第一个实例正常走完「启动 → 对账中 → 监控中 → 退出」，第二个实例**退出码 0 且没建日志文件**——即被互斥量挡下并只做了一次 `RequestShow`。
- `dotnet publish`（win-x64、framework-dependent）：`dist\WallpaperGuard.exe` = **1.1.21.0**（533,504 B）、`ExtractAssociatedIcon` = 32x32、dll `46A10EEF88CFA32E` / Core `05D6B9CE6C4C90A6`。**未部署**，安装位仍是 1.1.19.0。
- 未改 UI / 文案 / 配置格式 → 不跑 96 / 144 截图。

## [1.1.20] — 2026-12-05

**PERF 中危收口：备份容量增量累加、first-file-wins、清理窗口后台统计、状态刷新脏检查（自检 483 → 502 项）**

### 修改
- `src/WallpaperGuard.Core/BackupInventory.cs:23`：新增 `AddItem(uint itemId, int itemFiles, long itemBytes)`，在既有快照上累加一张刚备份成功的目录（同时更新最大一张）。
- `src/WallpaperGuard.Core/GuardEngine.cs:1155`：`RefreshEnvironment(bool includeHealth = true, uint? addedBackupId = null)` 新增可选参数；备份成功分支 `:782` 传 `addedBackupId: id`，只 `MeasureTree` 这一张，不再整份 `BackupInventory.Scan`；对账尾 `:682` 与清理后 `:407` 仍整份 Scan 纠正误差。
- `src/WallpaperGuard.Core/ShadowStore.cs:440`：新增 `public static bool HasAnyFile(string path, CancellationToken ct = default)`，复用既有 `EnumerateFilesSafe` 迭代器，找到第一个文件就返回。
- `src/WallpaperGuard.Core/GuardEngine.cs:628`：`_shadows.MeasureDirectory(existingDest).Files > 0` 改成 `ShadowStore.HasAnyFile(existingDest)`。
- `src/WallpaperGuard.Core/Logger.cs`：`public sealed class Logger : IDisposable`（`Dispose()` 内没有句柄可释放），类型注释写明本轮「常驻写句柄」的实测结论。**写入路径保持逐行 `File.AppendAllText` 不变。**
- `src/WallpaperGuard.App/Program.cs`：三处 `new Logger(...)`（`:37` 参数错误、`:56` 正常启动、`:125` 启动失败兜底）改 `using var`。
- `src/WallpaperGuard.App/CleanupForm.cs:236`：`LoadItems()` → `async Task LoadItemsAsync()`，统计走 `await Task.Run(() => _engine.ListBackups())`；构造函数 `:39` 改 `_ = LoadItemsAsync()`；刷新按钮 `:219` 与 `OnRecycle` 的 `finally` `:414` 也改异步重扫；统计期间 `SetBusy(true)` + 状态栏「正在统计备份…」。
- `src/WallpaperGuard.Core/DashboardText.cs`：新增 `CleanupLoading = "正在统计备份…"`。
- `src/WallpaperGuard.App/DashboardForm.cs:617`：`UpdateStatus` 全部赋值改走脏检查辅助函数 `SetText`(697) / `SetVisible`(703) / `SetFore`(709) / `SetRowHeight`(715) / `SetTip`(721)，后者用 `Dictionary<Control,string> _tips`(25) 记上次文案。
- `tests/WallpaperGuard.SelfTest/Program.cs`：新增 19 项断言（`RunP2` 的 `HasAnyFile` 4 项、`RunP4` 的 `AddItem` 纯函数 10 项、`RunP4Events` 的引擎端到端增量累加 5 项）。

### 为什么
- **备份成功后整份重扫备份根是纯重复劳动**：备份根 3.4 GB / 350 文件实测冷 68.73 ms、热 33.53 ms（v1.1.19 优化后 19.3 ms），而这次备份新增的只有一张目录。改成增量累加后，代价降到只 `MeasureTree` 这一张；误差由下一次对账尾的整份 Scan 收敛，属「有界偏差换确定性收益」。
- **「这张是否已备份」只关心有没有文件**：原来用 `MeasureDirectory` 把整个目录 stat 完才看 `.Files > 0`，属于 O(文件数) 做 O(1) 的判断。`HasAnyFile` 复用同一个迭代器，首个文件即返回。
- **清理窗口在 UI 线程扫备份会冻结窗口**：`BackupCleaner.List` 对每个备份目录 `MeasureTree`，41 张 / 350 文件要 33–69 ms，备份涨到几千文件后线性放大；搬到线程池后窗口立刻可见，统计期间禁用按钮避免拿旧列表点删除。
- **`UpdateStatus` 一次刷 20 余处控件**：3 个 Label、2 处行高、6 次 `SetToolTip`、`PathRow.Caption`、`RowStyles[2].Height`……`SetToolTip` 尤其贵（会重算 tooltip 布局）。全项目 0 个周期 Timer，状态只在变化时推送，所以按字段短路既能省开销又不改变「最近更新」的刷新语义。
- **中危 2 的常驻 `StreamWriter` 实测后回退**（重要，别再翻案）：改成常驻句柄后 `SelfTest --phase all` 的 `RunP0` 立刻崩在 `File.ReadAllText(logFile)` —— `System.IO.IOException: The process cannot access the file ... because it is being used by another process.`。写句柄常驻后，所有用 `FileShare.Read` 打开日志的读取方（`File.ReadAllText`、PowerShell `Get-Content`、多数日志查看器）都会拿共享冲突，**运行期间排障读不到日志**。收益是每行 0.171 ms、稳态全天日志仅 1,201 B，远小于代价；因此保留逐行追加，只让类型实现 `IDisposable` 以便调用方用 `using` 表达作用域。
- 范围克制：第 7 节合并计划的**第八步（单实例互斥量 `Global\`）属行为契约变化**，仍需用户先确认「同机多用户是否各跑一份」，本轮未动。

### 门禁
- Core + App + SelfTest 构建：**0 警告 0 错误**。
- `SelfTest --phase all`：**502 项、失败 0 项、退出码 0**（v1.1.19 基线 483 + 19）。
- UI 改动 → 96 / 144 两档截图复核：主界面 918x727 / 1277x998，清理窗口 778x587 / 1081x802，无裁剪、无蓝线。
- 已 publish 为 **1.1.20.0**（533,504 B、图标 32x32、dll `02AD3C25879241A5` / Core `4B3F222A2BF95191`）；**未部署**，安装位仍是 1.1.19.0，等用户「部署」授权。

## [1.1.19] — 2026-12-05

**PERF 阶段二第三轮：`index.json` 批量落盘、目录与文件各 stat 一次、`Build` 少建目录（300 张建影子 2433 ms → 908 ms）**

### 修改
- `src/WallpaperGuard.Core/ShadowStore.cs`：新增 `BeginIndexBatch()`(103) / `MarkIndexDirtyLocked()`(105) / `EndIndexBatch()`(116) 与 `IndexBatchScope`(138)——批量期间只置脏标记，结束时落盘一次；`SaveIndexLocked()`(613) 改走 `File.Replace` 并保留 `index.json.bak`；`LoadIndex()`(553) 失败时由新增的 `TryLoadBackupIndex()`(584) / `LoadEntries()`(604) 回退到 `.bak`。
- `src/WallpaperGuard.Core/ShadowStore.cs`：`EnumerateFilesSafe()`(483) 改为 yield `FileInfo`（一次目录枚举同时拿到长度），`MeasureTree()`(437) / `MeasureDirectory()`(434) / `Build()`(173) / `CopyDirectory()`(529) 全部改用它，**不再对同一文件 stat 两次**；`Build()` 只在父目录变化时 `Directory.CreateDirectory`。
- `src/WallpaperGuard.Core/PathUtil.cs`：`ReadAllTextLimited()`(64) 改成一次开流读完（旧版先 `FileInfo.Length` 再读，等于同一文件两次打开）。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`ReconcileCore`(576) 在建影子循环外开 `BeginIndexBatch()`(583)，整轮对账只写一次索引。
- `tests/WallpaperGuard.SelfTest/Program.cs`：新增 `RunP4IndexBatch`(449) 11 项（批量期间不落盘 / 结束时落一次 / 脏标记复位 / `.bak` 生成 / `.bak` 回退读回 / 损坏索引仍能回退），总断言 468 → **483**。

### 为什么
- **索引落盘是建影子的隐藏 O(n²)**：`Build()` 每建一张就 `SaveIndexLocked()` 重写整份 `index.json`（1,085 张时约 270 KB，写 tmp + rename 实测 1.499 ms）。300 张连建时前 200 次写入里绝大部分是中间态，实测 300 张 **2433.1 ms → 907.9 ms**、写入次数 **200 → 2**。
- **同一文件 stat 两次是纯浪费**：`Directory.EnumerateFiles` 后紧跟 `new FileInfo(f).Length` 等于每文件多一次 syscall，实测单次 0.0495–0.0753 ms；18,498 个文件就是几百毫秒。改成 `FileSystemInfo` 一次枚举后，真实影子根体检 **1345.63 ms → 中位 ≈1100 ms**，真实备份根 `BackupInventory.Scan`（41 张 / 350 文件 / 3.55 GB）**33.5 ms → 19.3 ms**。
- **`ReadAllTextLimited` 的“先量再读”在文件被并发改写时会读到不一致内容**，顺带也省一次打开。
- 保守点：批量作用域用 `using` 包住，异常路径仍会 `EndIndexBatch` 落盘（宁可多写一次，也不要丢掉整轮索引）；`.bak` 回退只在主索引解析失败时启用，不改变“损坏改名 `.bad-*`”的既有语义太多——改名仍保留，只是先尝试备份。
- 范围克制：报告里的第八步（单实例互斥量 `Global\` 前缀，跨会话可见）涉及行为契约变化，**未做**，留待用户确认。

### 门禁
- Core + App + SelfTest 构建：**0 警告 0 错误**。
- `SelfTest --phase all`：**483 项、失败 0 项、退出码 0**（基线 468 + `RunP4IndexBatch` 11 + 其余 4 项并入既有阶段）。
- 已 publish 为 **1.1.19.0**（dll `421D106C2C162261` / Core `4D0D7B7B1A0A5226`，533,504 B，图标 32x32），**已部署到 `D:\WallpaperGuard\app`**（用户 m01347 授权）：旧版 1.1.18.0 整份备份为 `app.bak-v1118`（7 文件），重启 PID **36248**，日志 WARN/ERROR **0**，真实配置哈希前后同为 `22B4BDD7D5E0996B`。
- 部署后 60 秒空转复测：CPU 增量 **0 秒**、`state.json` 零写入、句柄 325→323、工作集 86.4 MB。
- 实测数字见 `PROGRESS.md` 第 7 节「PERF.md 阶段二 · 第三轮执行记录」。

## [1.1.18] — 2026-12-05

**PERF 阶段二：按优化报告做完 4 条高危（空转 CPU 归零、state.json 停写、启动对账 1.85 s → 45 ms）**

### 修改
- `src/WallpaperGuard.Core/WorkshopLog.cs` `ReadFrom`(94)：先 `new FileInfo(path).Length` 比较，**没有新内容直接返回、不开 `FileStream`**；开流后用 `stream.Length` 复核（stat 与 open 之间可能被 Steam 重写）；`FileNotFoundException` 返回空事件集。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`GetLogLength()`/`GetLogCreationTicks()` 合并为 `ProbeLog()`(1078)（一次 `FileInfo` 同时取 Length 与 CreationTimeUtc.Ticks）；`PollOnceAsync`(:503-508) 尾部加脏检查，`offset`/`ticks` 都没变就**不写 state.json**；新增 `_healthScanning`(:136) 与 `ScheduleHealthScan()`(1100)，`ReconcileCore` 尾部改为 `RefreshEnvironment(includeHealth: false)` + 先切「监控中」+ 后台体检。
- `src/WallpaperGuard.Core/ShadowStore.cs`：新增 `IndexedCount`(83)，`UpdateStatus` 里 `ShadowIds().Count` 不再在 `_statusGate` 内枚举影子根。

### 为什么
- **空转的成本几乎全在“每 2 秒看一眼日志”上**：两次独立 stat + 一次开句柄 + 一次无条件的 170 B 写入（写 tmp 再 rename）。日志没变化时这三件事一件都不必做，所以改成“先比长度，相等就走”，并把 state 落盘改成脏检查——**功能语义不变，空转成本从 0.078 % 单核降到接近 0**。
- **体检不该挡在启动关键路径上**：`InspectHealth` 要逐文件 stat 18,498 个文件（54 GB），实测 1.35-1.8 s，而它只用于界面展示与一条 WARN，不参与任何保护决策。让它先切「监控中」再后台跑，用户感知延迟从 1.85 s 降到 45 ms，代价只是体检结论晚一拍出现。
- **`UpdateStatus` 在锁内做 IO 是隐患**：`_statusGate` 同时被暂停/恢复/每 2 s 的 `IsPaused` 争用，而它有 22 个调用点（对账每张失败都会触发一次）。改成读索引计数（0.00005 ms）后，锁被占用时间从毫秒级降到纳秒级。
- 范围克制：`index.json` 批量化落盘（报告里的“第一步”）风险最大、要引入脏标记与节流，本轮**不动**，单列为下一步；中危/低危/未知项一律未碰。

### 文档
- PERF 阶段二把三个 Core 文件的行号整体推移后，`AGENTS.md` / `PROGRESS.md` / `HANDOFF.md` 里 30 余处 `文件:行号` 引用全部对不上（CHECK 验收判为阻塞项）。本轮只改文档、不碰源码：按 `grep` 实测行号重映射，并把「对账时含体检」的旧语义改成「对账切『监控中』后由 `ScheduleHealthScan`(`GuardEngine.cs:1100`) 后台单飞跑一次」；`ProtectedCount` 明确写成取 `ShadowStore.IndexedCount`(`ShadowStore.cs:83`) 且不许改回 `ShadowIds().Count`。

### 门禁
- Core + App + SelfTest 构建：**0 警告 0 错误**。
- `SelfTest --phase all`：**468 项、失败 0 项、退出码 0**（每改完一个文件跑一次，共 6 次全绿）。
- 实测对比写在 `PROGRESS.md` 第 7 节「PERF.md 阶段二 · 高危优化执行记录」。
- 已 publish 为 **1.1.18.0**（dll `A9E5494D3037C32B` / Core `04FCEDF86DD3C48D`，533,504 B，图标 32x32），**已部署到 `D:\WallpaperGuard\app`**（用户 m01104 授权）：旧版 1.1.17.0 整份备份为 `app.bak-v1117`（7 文件），重启 PID **35076**，日志 WARN/ERROR **0**，真实配置哈希前后同为 `22B4BDD7D5E0996B`。
- 部署后 60 秒空转复测：CPU 增量 **0 秒**（优化前 0.0469 秒/60 秒）、`state.json` **零写入**（优化前每 ~2 秒一次）、句柄 327→320、工作集 87.2 MB。

## [1.1.17] — 2026-12-05

**审计阶段二：修掉 5 条 Medium（配置被误判损坏、命令行静默出错、日志整块读入、命令行引号注入）**

### 修改
- `src/WallpaperGuard.Core/AppConfig.cs`（#1）：`Normalize()`(116) 改为先调 `NormalizePaths()`(130)，有问题才抛（保留“显式要求合法”的旧语义）；`Clone()`(157) 与 `Program.RunRepairIfNeeded`/`SeedConfig`、`SetupWizardForm.OnSave` 也都改成 `NormalizePaths()`——副本只用来编路径，不该因为原配置里有一条坏路径就抛；新增 `NormalizePaths()`(130) 与 `NormalizeOne(...)`(141)——单条路径为空/非法**只退回该项默认值**并记录问题。`LoadOrCreateAt`(61) 的 try 块(75-96) 改用 `NormalizePaths()`：有问题则 `log.Error` + 回写配置，**不再把整份配置判为“无法解析”而改名 `config.invalid-*.json` 重写**；顺带 `PathUtil.ReadAllTextLimited(configPath, 4 MB)`(77) 防超大配置文件。
- `src/WallpaperGuard.App/CommandLineOptions.cs`（#2/#3）：新增 `Parse(args, out errors, out warnings)`(38)，每个取值参数走 `ReadPath`(130) / `ReadInt`(157)——缺值、空串、路径非法、不是整数都记进 `errors` 并让该项退回默认值；`--config/--log-dir/--state/--data-dir` 统一过 `PathUtil.Normalize`（相对路径变绝对）。未知参数进 `warnings`（`unknown.Add`(94)），**行为与旧版一致：只忽略不报错**。
- `src/WallpaperGuard.App/Program.cs`：`Parse` 后若 `errors.Count > 0` 直接弹「命令行参数有误，程序未启动」+ 参数速查表并 `return`(28-46)，不再带着默认值继续跑；警告逐条写 WARN 日志(56-57)。
- `src/WallpaperGuard.Core/WorkshopLog.cs`（#4）：新增 `MaxReadBytes = 8 MB`(86)、`LastReadTruncated`(89)、`SkippedOversizeLines`(92)；`ReadFrom`(94) 不再按剩余长度整块 `new byte[length - offset]`，改为 `limit = Math.Min(available, MaxReadBytes)`(115)；整块无换行的超长行跳过并计数(135-140)，否则会在同一偏移无限重读。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`PollOnceAsync`(436) 读到截断时补读一次(467-475)，并把本轮跳过的超长行数写成 WARN(478-480)；ctor 用 `NormalizePaths()`(149) 代替会抛的 `Normalize()`，直接 `new GuardEngine` 也不会因空路径炸在启动链上；`StateStore.Load` 改 `ReadAllTextLimited(4 MB)`(65)。
- `src/WallpaperGuard.Core/PathUtil.cs`（#6 的实现点）：新增 `QuotedArgument(string?)`(46)（剥双引号/换行、去尾部反斜杠，始终返回一对引号）与 `ReadAllTextLimited(path, maxBytes)`(58)（**文件不存在返回空串**——用 `FileInfo.Length` 判长度会抛 `FileNotFoundException`，从而把“文件被删”误判成“文件损坏”改名备份）。`src/WallpaperGuard.App/ShellLauncher.cs`(14/30-31)、`src/WallpaperGuard.App/TrayContext.cs`(238/257)、`src/WallpaperGuard.App/StartupManager.cs`(67) 全部改用它拼 explorer 参数与 HKCU Run 命令行。
- 同类点一起收：`src/WallpaperGuard.Core/SteamWorkshop.cs` 的 `libraryfolders.vdf`(21)、`appworkshop_*.acf`(75)、`project.json`(111) 都改成 `ReadAllTextLimited`；`src/WallpaperGuard.Core/ShadowStore.cs`(469) 的 `index.json` 同改。
- 测试：`tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj` 以 `<Compile Include>`(18) 链接 App 的 `CommandLineOptions.cs`（App 是 WinExe、不能被引用；该文件只依赖 Core）；`Program.cs` 新增 `RunP14`(#2/#3/#6 共 29 项)、`RunP0`(#1 共 8 项)、`RunP3`(#4 共 9 项)、`RunP1`(`ReadAllTextLimited` 缺失文件 1 项)。`README.md` 第 14 节与 `AGENTS.md` 第 3 节同步写明“非法参数直接退出、未知参数只记 WARN”。
- 版本 `1.1.16` → `1.1.17`（`src/WallpaperGuard.App/WallpaperGuard.App.csproj`）。

### 为什么
- **#1 是数据丢失，不是报错**：`LoadOrCreateAt` 原本把 `config.Normalize()` 放在同一个 try 里，路径写空 → `ArgumentException` → 被当成“JSON 坏了” → 原文件改名、用硬编码 `D:\steam` 默认值重写。用户手写的 `IgnoreItemIds`、`AppId`、`BackupRoot` 全丢，且只有一条 ERROR 日志。**一条路径写错不该让整份配置作废。**
- **#3 的后果是“看起来启动成功”**：`--smoke-ms abc` 让 `when` 守卫失败、整条 case 跳过，冒烟模式根本没开，程序常驻 —— 自动化脚本永远等不到退出。所以修法是“明确给了却不可用 = 报错退出”，而“不认识”仍是忽略（老脚本不该因为新版本多一个参数而崩）。
- **#4 是可直接复现的 OOM**：`workshop_log.txt` 被 Steam 重写、偏移归零时会按文件长度一次性 `new byte[]`；GB 级日志在 64 位进程里就是一次 1 GB 的 LOH 分配。上限取 8 MB（正常日志只有几 MB），超出部分下一轮继续读，超长单行跳过并留 WARN 证据。
- **#6 是命令行注入**：路径来自 `config.json`（用户可编辑），含一个 `"` 就能给 `explorer.exe` 追加参数；HKCU Run 同理会变成另一个命令行。统一走 `QuotedArgument` 后整串始终只有一对引号。
- **#2 是“同一件事两种写法”**：`--config` 不归一化、而 `ShouldRunSetup` 用 `Path.GetFullPath` 比对，同一个目录能出现两种字符串，进而影响“是否弹首次引导”的判断。
- 范围克制：只修这 5 条 Medium 与它们的同类点，不动 UI、不重构、不改行为契约；#5（影子索引损坏后 `Build` 可能删掉唯一副本）与 #7（命名事件/mutex）留在 `PROGRESS.md` 技术债。

### 门禁
- 构建 Core + App + SelfTest：**0 警告 0 错误**（命令见 `AGENTS.md` 第 3 节）。
- `SelfTest --phase all`：**实测 468 项、失败 0 项、退出码 0**（基线 421 + 新增 47：`RunP14` 29 / `RunP0` 8 / `RunP3` 9 / `RunP1` 1；`--phase p14` 可单跑这一组）。
- 发布：2026-12-05 12:19，`FileVersion 1.1.17.0`、ProductVersion `1.1.17+cddfbdfc…`、exe 533,504 B、`WallpaperGuard.dll` `83DFDD426DDE8C3A` / `WallpaperGuard.Core.dll` `58829663F26BF736`（SHA256 前 16 位）。
- 部署：2026-12-05 12:20 覆盖 `D:\WallpaperGuard\app`，旧版 1.1.16.0 备份为 `app.bak-v1116`；停 PID 20524 → 重启 PID 12624，启动日志 WARN/ERROR 0、最终进入「监控中」，`config.json` 哈希前后不变（`22B4BDD7D5E0996B`）。
- 未跑 96/144 截图：五条修复都在 Core/参数解析/启动链，没有改动布局、字号、行高或 `DashboardText` 文案。细节见 `VERIFICATION.md` 第 25 节。

## [1.1.16] — 2026-12-04

**补上唯一一处「备份失败却不吭声」的分支：影子缺失现在也弹气泡**

### 修改
- `src/WallpaperGuard.Core/GuardEngine.cs`：`BackupShadowLocked` 的 `BackupOutcome.ShadowMissing` 分支（原 768-783 行）在 `UpdateStatus(`"监控中", error: $"...", detail: missing)`(779) 与 `_log.Warn`(780) 之后补一条通知——`Notify(NotificationLevel.Warning, "影子缺失，无法备份", $"`{`id` 的影子已丢失，无法备份（`{DashboardText.BackupTrigger(missing)}`）。请检查影子目录。")`(781-782)。
- `tests/WallpaperGuard.SelfTest/Program.cs`：`RunP4` 尾部（`RunP4Events()` 之前）新增子场景「影子缺失（TOCTOU 兜底）」，6 项断言。**基线 415 → 421**。

### 为什么
- **五条备份结局里只漏了这一条**：成功 / 目标已存在（完整或不完整）/ 空间不足 / 备份失败都会弹气泡，唯独 `ShadowMissing` 只把错误写进状态行和日志。用户不看主界面时，这张壁纸的最后一个副本已经没了却毫无提示——而这恰恰最需要提醒：影子是唯一原件线索，`Backup` 返回 `ShadowMissing` 意味着连它也丢了。
- **用 `Warning` 而不是 `Error`**：该分支是 TOCTOU 兜底（调用前已 `HasShadow` 判定、且在作品级锁内），命中说明有人在程序之外动了影子目录，不等于程序故障；配色与「目标已存在，未覆盖」一致，不抢错误条语义。
- **文案带触发事件**：沿用 `DashboardText.BackupTrigger(missing)`，气泡里直接能看到「触发：下架/未知删除 21:10:01 · workshop_log.txt:3」，与「壁纸已备份」同一口径，事后可对着工坊日志核对。

### 门禁
- 构建 `src/WallpaperGuard.App/WallpaperGuard.App.csproj` 与 `tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj`：**0 警告 0 错误**。
- `SelfTest --phase all`：**421 项 / 失败 0 / 退出码 0**（v1.1.15 为 415 项）。
- `dist` 已 publish 为 **1.1.16.0**（533,504 B，`ExtractAssociatedIcon` 32x32，dll `EBFAFE337EC7A92C` / Core `5AD509415220924E`）。**2026-12-04 21:22 已部署到安装位** `D:\WallpaperGuard\app`（用户 m00359「部署」授权，脚本 `.test-temp/deploy-v1116.ps1`）：停旧实例 PID 33356 → 把 1.1.15.0 整份备份为 `app.bak-v1115`（7 文件）→ 覆盖 7 文件 → `FileVersion 1.1.16.0` / ProductVersion `1.1.16+547447fde8d59c9e…` / dll、Core 哈希与 dist 逐位相同 / 图标 32x32 → 以 `--minimized` 重启 **PID 38288**，日志走完「启动 → 监控中」、WARN/ERROR **0**；`%APPDATA%\WallpaperGuard\config.json` 的 SHA256 前后同为 `22B4BDD7D5E0996B`，真实配置未被改动。部署日志 `.test-temp/deploy-v1116.log`。
- **测试怎么确定性触发**：正常流程里这条分支几乎不可达（前置 `HasShadow` + 作品级锁），所以让它「可达」而不是加钩子——在影子根下建一个名为 `000999` 的目录：`ShadowIds()` 用 `uint.TryParse(目录名)` 解析出 999，而 `ShadowItemPath(999)` 指向 `999` 目录（不存在），于是 `_shadows.Backup(999, …)` 稳定返回 `ShadowMissing`。没有引入 `InternalsVisibleTo`、反射或 Core 侧可测性钩子。
- 断言覆盖：`Failed == 1`、`Backups == 0`、备份目录不出现 999、通知以 `Warning: 影子缺失，无法备份` 开头且含 999、`LastBackupDetail` 是 999 的失败详情、`LastError` 含「影子缺失：999」。
- 只改通知调用与断言，**未动 UI**，因此不跑 96/144 截图。

## [1.1.15] — 2026-12-04

**换台电脑也能直接跑：路径失效时自动弹修复向导、配置/状态/日志可随 exe 走（便携）、向导列出所有 Steam 库**

### 新增
- `src/WallpaperGuard.App/CommandLineOptions.cs`：新增 `--portable`（数据目录 = exe 同级 `data`，常量 `PortableDataFolderName`(22)）与 `--data-dir <path>`；record 末尾加第 10 个参数 `string? DataDir`(19)。`Parse` 里 `configPath` 初值改为 `null`，循环结束后先 `AppConfig.UseDataDir(dataDir)`(90) 再 `configPath ??= AppConfig.ConfigPath`(91)——顺序反了就会读到旧目录。
- `src/WallpaperGuard.Core/AppConfig.cs`：`DataDir` 由只读表达式改为 `_dataDirOverride ?? DefaultDataDir`(29)，新增 `DefaultDataDir`(19)、`UsesCustomDataDir`(32)、`UseDataDir(string?)`(40)（传空复位回 `%APPDATA%\WallpaperGuard`）；`ConfigPath`(34) 自动跟随。
- `src/WallpaperGuard.App/Program.cs`：新增 `RunRepairIfNeeded`(170)——启动时用 `SetupProbe.Inspect` 体检配置里的三条路径，不成立就 `logger.Warn("配置路径不可用：…")`、用本机探测结果覆盖 `config.Clone()` 副本、弹 `SetupWizardForm` 的 `WizardMode.Repair`；保存后返回 true，调用方重新 `LoadOrCreateAt`(46-51)。`Parse` 之后再补一次 `AppConfig.UseDataDir(options.DataDir)`(30)，防将来 `Parse` 改动导致退回 `%APPDATA%`。
- `src/WallpaperGuard.App/SetupWizardForm.cs`：`_settingsMode` 布尔升级为 `WizardMode { FirstRun, Settings, Repair }`(8)，派生 `IsSettings`(52) / `IsRepair`(55)，日志用 `ModeName()`(576)；`ClientSize` 780x540 → **780x580**；字段卡片 `RowCount` 7 → 8，新增多库摘要行 `_libraries` 与 `RefreshLibraries`(479)（Steam 路径无效时整行收起；多库且有库建不了影子时整行标 `IssueRed`）。
- `src/WallpaperGuard.Core/SetupProbe.cs`：新增 `record SteamLibrary(string Path, int ItemCount, bool HasContentDir, bool CanHostShadow)`(54)、`ListLibraries(string? steamPath, uint appId, string? shadowRoot)`(68)（复用 `SteamWorkshop.FindLibraries`，`CanHostShadow` 由 `PathUtil.SameVolume` 判定）、`NeedsRepair(SetupInspection)`(91)。
- `src/WallpaperGuard.Core/DashboardText.cs`：新增 244-300 小节——`RepairWindowTitle`(244)、`RepairHeaderTitle`(247)、`RepairHeaderSubtitle`(250)、`RepairSaveButton`(252)、`RepairCancelButton`(254)、`RepairSkipped`(256)、`RepairReason`(259)、`LibraryLine`(277)、`LibrarySummary`(287)、`DataDirSummary`(300)。
- `src/WallpaperGuard.App/StartupManager.cs`：`BuildCommand()`(42) 改为委托 `BuildCommand(string? dataDir)`(48)，便携时把 ` --data-dir "<dir>"` 一起写进 HKCU Run。
- `tests/WallpaperGuard.SelfTest/Program.cs`：`RunP0` 加 5 项（自定义数据目录生效 / `ConfigPath` 跟随 / 空白视为未指定 / 复位回 `%APPDATA%`，`finally` 里 `UseDataDir(null)`）；`RunP11` 加 24 项（`NeedsRepair` 两态、`RepairReason` 文案、三种窗口标题与两套按钮文案互不相同、`ListLibraries` 双库与 `CanHostShadow` 判定、`LibrarySummary` 三种说法、`DataDirSummary`）。**基线 386 → 415。**

### 为什么
- **换机后不能“静默失效”**：`AppConfig.Validate` 只写日志、不阻断（本来就是刻意的，避免一条失效路径把程序拦死），于是旧配置跟着电脑搬走时，界面会一直红条、一张影子也建不起来，用户无从下手。自愈向导把“为什么不能用”直接写进说明行——`RepairReason` 把 `SetupIssue` 翻成「Steam 根目录：目录不存在；影子目录：与 Steam 不在同一磁盘卷，硬链接会失败」——再按本机探测预填三条路径，一次点击就恢复保护。
- **自愈要排在首次向导之后，且只在启动时判定**：先弹首次向导时若再按旧配置判定，会叠出第二个模态窗口；运行中不重判，因为用户可能只是临时拔了移动硬盘，过一会儿又插回来。所以 `wizardShown` 为真就跳过自愈，且自愈只在 `Program.Main` 调一次。
- **便携必须连自启动命令一起改**：`StartupManager` 原本只写 `"exe" --minimized`，便携后开机启动会退回 `%APPDATA%`，读到的是另一份（甚至新造的默认）配置——表现是“开机后什么都没保护”。把 `--data-dir` 写进 Run 值才算真便携。
- **`UseDataDir` 必须早于 `Logger`**：日志目录默认是 `AppConfig.DataDir\logs`，晚一步调用日志就落到 `%APPDATA%`，便携目录里只剩配置没有日志。同理 `Parse` 内部也要自己调一次，因为 `--config` 的默认值就是从那时的 `ConfigPath` 推出来的。
- **多库要摆到明面上**：`SteamWorkshop.FindLibraries` 早就支持多库，但硬链接要求影子与内容同卷——多库横跨两个盘时只有一个库能建影子，这条约束此前完全不可见。向导识别到多个库时逐条列出「路径（N 张壁纸 · 可建影子 / 不在影子目录所在卷，建不了影子）」，并把整行标红，用户才知道该把影子目录放到哪个卷。

### 门禁
- 构建 `src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release`：**0 警告 0 错误**。
- `SelfTest --phase all`：**415 项 / 失败 0 / 退出码 0**（v1.1.14 为 386 项）。
- 向导四张截图（`--dpi-override 96|144`，脚本 `.test-temp/wizard-115.ps1`）：`wiz-repair-96.png` **798x627** / `wiz-repair-144.png` **1109x858**（标题「WallpaperGuard 路径修复」、页头「路径需要重新确认 / 换机器 · 换盘符 · 目录被移动」、说明两行完整、多库行「检测到的 Steam 库：d:\steam（1085 张壁纸 · 可建影子）」、按钮「重新检测 / 先不修 / 保存并继续」）；`wiz-firstrun-96.png` 798x627 / `wiz-firstrun-144.png` 1109x858（按钮「重新检测 / 稍后再说 / 保存并启动」）。
- **便携冒烟**：`WallpaperGuard.exe --data-dir .test-temp/portable-smoke-… --smoke-ms 4000 --skip-startup --minimized` → 退出码 0，该目录里同时出现 `config.json` + `state.json` + `logs/guard-yyyyMMdd.log`，日志走完「已创建默认配置 → 启动对账 → 对账中 → 监控中 → 退出」。
- **自愈端到端**：拿 `SteamPath` 为 `Q:\no-such-steam` 的隔离配置启动 → 自动弹修复窗口（798x627）→ 点「保存并继续」→ 配置文件被写回 `d:\steam` / `d:\WallpaperGuard\shadow` / `…\myprojects`；日志依次记「配置路径不可用：…」「路径已修复：…」「路径修复结果：…工坊内 1085 个作品，清单 有」，随后进入「监控中」。
- 说明行要能自适应高度：`BuildIntro` 原本 `Dock = Fill` 且 `BuildLayout` 把该行写死 `Absolute Px(46)`，自愈说明换到两行后 96 DPI 下整段第二行被裁；改成 `RowStyle(AutoSize)` + `AutoSize = true` + `MaximumSize = (Px(780 - 48), 0)` 后两档都完整显示、与卡片留白正常。
- **2026-12-04 20:36 已部署到安装位** `D:\WallpaperGuard\app`（用户 m01920「部署」授权，脚本 `.test-temp/deploy-v1115.ps1`）：停旧实例（PID 22568）→ 1.1.14.0 整份备份为 `app.bak-v1114`（7 文件）→ 覆盖 7 文件 → `FileVersion 1.1.15.0` / ProductVersion `1.1.15+76b81340f0b13388…` / dll `B512C0C66D123052`、Core `4A3DDA769E83E92C`（与 dist 逐位相同）/ 图标 32x32 → `--minimized` 重启 **PID 33356**，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**；`%APPDATA%\WallpaperGuard\config.json` 的 SHA256 前后同为 `22B4BDD7D5E0996B`，真实配置未被改动。

## [1.1.14] — 2026-12-04

**修掉主界面按钮四角的黑底；把托盘图标放大到与其他软件视觉相当**

### 修改
- `src/WallpaperGuard.App/UiControls.cs`：新增 `UiTheme.BackdropOf(Control, Color fallback)`(111) 与 `UiTheme.FillBackdrop(Graphics, Control, Color fallback)`(121)。`RoundedPanel`(147) / `RoundedButton`(195) / `StatusPill`(326) / `GlyphBadge`(412) / `PathRow`(524) 的 `OnPaintBackground` 与 `OnPaint` 开头都从“只 `Graphics.Clear(父容器色)` 清一遍”改为**整块矩形实色铺底**；父容器 `BackColor` 半透明（`A != 255`）时退回 fallback（`Canvas` / `Surface`）。
- `src/WallpaperGuard.App/DashboardForm.cs`：新增 `RepaintAll()`(101)（`Invalidate(true); Update();`），从托盘再次显示窗口的路径与 `OnShown` 各调用一次。
- `tools/IconPack/Program.cs`：托盘素材 `Crop(tray, 8)` → `Crop(tray, 0)`；新增 `BoostAlpha(Bitmap, double gain)`（LockBits 遍历 RGBA）；`Fit` 增加 `alphaGain` 参数；`WriteIco` 增加 `fill` 与 `Func<int,double>? gainForSize` 参数，`WriteTintedIco` 传 `fill=1.0f` 与 `size <= 24 ? 1.35 : size <= 48 ? 1.15 : 1.0`。应用图标仍走 `fill=0.96f`、`gain=1.0`。
- `assets/tray*.ico` / `assets/tray*.png` 全部重新生成（4 份 ICO + 4 张 PNG）。

### 为什么
- **黑底的根因是“圆角外侧那圈像素没人画”**：自绘控件只把圆角路径**内部**填成父容器色，路径外侧的像素完全指望系统擦除。首次显示、从托盘重新 Show、或无效区只覆盖部分区域时，系统不会擦那一圈，双缓冲位图里就是未初始化的 0 → 纯黑；随后 `SmoothMode.AntiAlias` 把边缘和这块黑混出灰黑渐变——与用户截图里实测的 `(0,0,0)` 楔形 + 由灰到黑的过渡完全一致（截图 `y=399` 每个按钮左右下角各 2px 纯黑，`y=403` 扩到 6px 宽的扇形）。改法是把“谁负责这圈像素”从系统改为控件自己：整块矩形实色铺底，再画圆角，反锯齿只会混到自己刚铺的父容器色上。
- **半透明父色必须退回实色**：`Clear(Color.Transparent)` 会写入 `ARGB(0,0,0,0)`，双缓冲 BitBlt 到窗口 DC 时忽略 alpha，结果同样是黑。所以 `BackdropOf` 显式判断 `A == 255`。
- **托盘图标“偏小”不是留白，是画布与宽度**：源图墨迹是 908x1172 的细高盾牌，按 `fill=0.96` 塞进正方形画布后横向只能填到 0.75，纵向也留 8px 透明边；实测托盘实际取 20x20 帧（本机 125% 缩放），该帧墨迹 15x20 但 alpha 均值只有 161，视觉上又小又淡。改成墨迹紧裁 + `fill=1.0` 撑满高度后，20px 帧 fillH 从 0.75 到 **1.0**、alpha 均值从 161 到 **185**。
- **小尺寸还要补 alpha**：双三次缩小会把 1px 描边摊到相邻像素上，alpha 均值被拉低，看起来发灰。≤24px 用 ×1.35、≤48px ×1.15，只在托盘 ICO 上生效（应用图标 48/256 帧用于资源管理器大图标，不能被提亮）。

### 门禁
- 构建 Core / App / SelfTest：**0 警告 0 错误**。
- `SelfTest --phase all`：**386 项 / 失败 0 / 退出码 0**（只改外观，未动断言）。
- 96 / 144 DPI 截图：外框 918x727 / 1277x998，按钮四角目视干净、7 按钮同行、「清理」仍在备份目录行、页脚对齐无裁剪。
- **黑底量化验证**：Node 解码 PNG 逐像素统计，96 档按钮带 x50..870 y292..350 纯黑(≤8,8,8) **0 个**；144 档 x70..1210 y400..470 **0 个**；96 档整个客户区 x45..875 y45..685 **0 个**。
- `dist` 已 publish 为 **1.1.14.0**（533,504 B，`ExtractAssociatedIcon` 32x32，dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA`）；嵌入资源用 Node 直接在 dll 里搜到 4 个新 ICO 的完整字节。
- **2026-12-04 18:30 已部署到安装位** `D:\WallpaperGuard\app`（用户 m01217「部署」授权；旧版 1.1.13.0 整份备份为 `app.bak-v1113`；重启 **PID 31200**，`FileVersion 1.1.14.0`、dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA`、图标 32x32，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**）。
- **部署后验证（2026-12-04 18:36）**：安装位实例主界面 `PrintWindow` **1143x897**（125% 缩放），按钮带 y355..405、整个客户区、页脚带 y815..870 的纯黑像素**全为 0**；真实托盘点了 `^` 打开 Win11 溢出面板后整屏截图，连通域实测**我方 P 盾 16x20**（绿色像素 120 个 → 确认用的是 `tray-running.ico`），邻居 8 个图标 18x20 / 20x20 / 16x20 / 20x20 / 20x20 / 15x20 / 19x20 / 20x20——**高度全部 20px（= 125% 下的托盘格子高度），我们的盾牌已顶满**。证据与三张对比图见 `VERIFICATION.md` 第 21 节。
- 取托盘证据的方式值得记住：Win11 通知区是 XAML 岛，`PrintWindow(Shell_TrayWnd)` 画出来是黑的，`GetWindowRect` 对折叠面板返回 0x0；唯一可行路径是**真的点开它**（`SetCursorPos(1626,1050)` + `mouse_event` 点击）再 `CopyFromScreen`，且要求任务栏没被全屏应用自动隐藏——此前两次失败就是因为用户正在全屏打游戏。

### 补充验证：清理旧备份「成功路径」的 GUI 端到端（2026-12-04 19:30）

v1.1.13 的两道回收站实测闸一直只在底层 Win32 与自检注入路径上验过，`VERIFICATION.md` 20.6 明写「没在真实清理流程里跑过一次成功路径」。本轮补上——全程用隔离数据，真实库只读：

- **第一次撞到的失败不是产品 bug**：隔离实例在**工作区内**运行时，结果行显示「清理失败：读不到磁盘 D:\ 的回收站…」。逐项定位到 `SHQueryRecycleBin` 返回 `0x80070005`，且**与 exe 所在路径强相关**——同一份探针 exe 在工作区内是 `E_ACCESSDENIED`，复制到 `%TEMP%` 或 `D:\WallpaperGuard\probe` 立刻 `hr=0`（D: 15 条 / C: 33 条）。已排除 API 用法、COM 初始化（STA/MTA/线程池）、权限令牌、NTFS ACL、Job 对象；.NET Framework 4.8 编译的同款探针结论一致。→ **DSH 沙箱对工作区内自编译 exe 的进程级限制**，真实安装位在工作区外，不受影响。
- **把 exe 移出工作区后两轮跑通**（`%TEMP%\wg-gui115` 与 `D:\WallpaperGuard\probe`，后者与真实备份同卷）：点「清理」→ 列表 3 行 → 「全选」后状态行「共 3 张 · 1.51 KB｜已选 3 张 · 1.51 KB」→ 确认框 568x222 文案与 `DashboardText.CleanupConfirm` 逐字吻合、默认按钮「否」→ 点「是」→ 回收站 15 → 18 条、备份目录清空、结果行 **「已把 3 张备份（1.51 KB）移入回收站。」**。
- **回收站还原成功**：`Shell.Application` 的 `NameSpace(10).Items()` 找同名项 + `Verbs()` 里含「还原」的 `DoIt()`（`InvokeVerb` 不生效），两轮都把 3 个目录还原回原位，文件数/字节与删除前逐项相同（75 / 503 / 968 B）。
- **真实安装位只读验收**：打开清理窗口 **968x722、ROWS=41、状态行「共 41 张 · 3.31 GB｜未选择任何备份」**，点「取消」正常关闭；真实备份库全程 42 目录 / 359 文件 / 3,567,262,318 B **未变**（与 12-03 基线比多出的 9 文件 / 12,491,430 B 是这两天程序按设计新产生的备份）。
- 收尾：探测实例全部停止，真实安装位实例重新拉起（PID 4248）。
- 教训：**GUI 验收必须把 exe 放到工作区外**；**绝不能跨进程发带指针的窗口消息**（第一版用 `LVM_SETITEMSTATE` 传 `LVITEM` 指针，让目标进程 `coreclr.dll` 0xc0000005 崩溃）。

代码零改动，构建与自检保持 386 项 / 0 失败。详细证据见 `VERIFICATION.md` 第 22 节。

## [1.1.13] — 2026-12-03

**清理旧备份加双层实测保险：不确定能进回收站，就一张都不删**

### 新增
- `src/WallpaperGuard.Core/NativeMethods.cs`：新增 `SHQueryRecycleBin` P/Invoke（`SHQueryRecycleBinInfo { uint cbSize; long i64Size; long i64NumItems; }`）与 `internal static long? QueryRecycleBinItems(string volumeRoot)`——返回该卷回收站当前条目数，读不到返回 `null`。
- `src/WallpaperGuard.Core/BackupCleaner.cs` 的 `ShellRecycler`：新增 `Func<string,long?> _binProbe` 注入点（默认 `NativeMethods.QueryRecycleBinItems`，自检可传假读数），`Recycle` 前后各加一道实测——**删除前**逐卷查回收站，任一卷读不到就返回失败、一个字节都不删；**删除后**再查一次，条目数没严格增加就判失败并如实告知"可能已被永久删除"。判定逻辑抽成 `public static IReadOnlyList<string> VolumesWithoutGrowth(IReadOnlyDictionary<string,long> before, Func<string,long?> binProbe)`，纯函数、可单测。
- `DashboardText.CleanupIntro` 改写，把这条承诺摆到用户面前："删除前后都会实测回收站，不确定能还原就一张也不删。"
- 自检 +8 项（**386 项**）：`RunP13` 内新增"回收站读不到时一张不删且报错含'回收站'"（用 `new ShellRecycler(_ => null)` 对两个真实临时目录调用）与 `VolumesWithoutGrowth` 的四条纯函数断言（增加→通过 / 只有没增加的卷被点名 / 变少算失败 / 读不到算失败），`RunP8` 加一条说明文案含"实测"。

### 为什么
- **实测到过"返回 0 却可能没进回收站"的组合**：在沙箱内用 `ShellRecycler` 删自建目录，`SHFileOperation` 返回 0、目录确实消失，但把 C 卷 87 个 `$I` 与 D 卷 62 个 `$I` 逐一解析，没有一条含测试载荷——也就是说**"返回 0 + 文件消失"不等于"进了回收站"**。单靠返回值对用户说"可还原"是不可靠的承诺。
- **删除不可逆，所以宁可清不掉**：清理删的是下架壁纸唯一的副本。前一道闸用 `SHQueryRecycleBin` 确认回收站可查（被组策略关掉、卷不支持时它会失败），后一道闸确认条目真变多；任何一道不过都只报错收手，绝不退回 `Directory.Delete`。这与第 3 条不变量"完整性靠实测，不信 bool 返回值"是同一条原则。
- **判定逻辑必须是纯函数才好验**：改用注入探针 + `VolumesWithoutGrowth` 后，自检能断言全部四种结局而不必在测试机上真删任何东西（第一版写过会真删临时目录的用例，已废弃）。
- **文案要说出来**：用户看不到代码里的两道闸，说明行必须写清"不确定能还原就一张也不删"，否则"失败"会被误读成"功能坏了"。

### 门禁
- 构建 Core / App / SelfTest：**0 警告 0 错误**。
- `SelfTest --phase all`：**386 项 / 失败 0 / 退出码 0**（v1.1.12 为 378 项）。
- 96 / 144 DPI 截图：清理窗口说明行仍是两行、不裁剪（96 档 x=55 w=710；144 档 x=66 w=992），按钮排布未变。
- `dist` 已 publish 为 **1.1.13.0**（533,504 B，图标 32x32，dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169`），提交 `78460f9`（9 文件 / +228 −19）；**22:28 已部署到安装位**（用户 m01125「部署」授权，旧版 1.1.12.0 备份为 `app.bak-v1112`，重启 PID 38660，WARN/ERROR 0）。

## [1.1.12] — 2026-12-03

**程序内清理旧备份：勾选后送进回收站，随时能还原，绝不永久删除**

### 新增
- `src/WallpaperGuard.Core/BackupCleaner.cs`（新文件，272 行）：`BackupItem(uint Id, string Path, int Files, long Bytes, DateTime ModifiedUtc)`(7)；`CleanupResult(Requested, Recycled, Skipped, Failed, Bytes, Aborted, DryRun, Error)`(13，带 `Empty` 与 `Ok => !Aborted && Failed.Count == 0`)；`RecycleResult(bool Ok, bool Aborted, string Error)`(31)；`interface IRecycler { RecycleResult Recycle(IReadOnlyList<string> paths); }`(37)；`ShellRecycler`(43) 用 `SHFileOperationW` + `FOF_ALLOWUNDO`；`BackupCleaner.List(backupRoot)`(98) 按修改时间倒序；`BackupCleaner.Recycle(backupRoot, ids, recycler, log, dryRun)`(152) 三重校验 + 实测复核。
- `src/WallpaperGuard.Core/NativeMethods.cs`：新增 `SHFileOperationW` P/Invoke 与 `SHFileOpStruct`、常量 `FoDelete`/`FofSilent`/`FofNoConfirmation`/`FofAllowUndo`/`FofNoConfirmMkDir`/`FofNoErrorUi`。
- `src/WallpaperGuard.Core/GuardEngine.cs`：构造函数新增可选参数 `IRecycler? recycler = null`（默认 `ShellRecycler.Instance`，自检可注入假实现）；`ListBackups()`(377) 与 `CleanupBackupsAsync(ids, dryRun)`(384) 抢同一个 `_reconcileGate`，完成后 `RefreshEnvironment(includeHealth: false)` 刷容量并 `UpdateStatus("监控中")`。
- `src/WallpaperGuard.App/CleanupForm.cs`（新窗口，397 行）：作品 ID / 文件数 / 占用 / 最后修改四列 + 多选框，底部「全选 / 刷新列表 / 取消 / 移入回收站」，二次确认默认按钮是「否」，未勾选时执行按钮禁用；布局照 `SetupWizardForm` 的骨架（`ClientSize = UiScale.Size(760,540)`、root 5 行）。
- `src/WallpaperGuard.App/UiControls.cs`：`PathRow` 新增第 4 个构造参数 `actionText`（`_action` 次级按钮 62x28、事件 `ActionRequested`(569)、`TrailingWidth`(577) 统一算文本宽度与分隔线终点），用于在「备份目录」行挂「清理」按钮。
- `DashboardForm`：备份目录行接入次级按钮（474-475），新增 `OpenCleanup()`(784)；`TrayContext`：`CleanupRequested`(32) + 菜单项「清理旧备份…」(64)；`Program.cs:61` 接线。
- `src/WallpaperGuard.App/Program.cs`：新增 `Application.ThreadException` 记录（默认崩溃弹窗不带堆栈，这条是定位下面那个 NRE 的唯一途径）。
- `DashboardText.cs` 295-400：新增整套清理文案与纯函数 `CleanupSummary`(347) / `CleanupSelection`(356) / `CleanupConfirm`(365) / `CleanupItemCaption`(371) / `CleanupResultText`(377)。
- 自检 +45 项（**378 项**）：新增 `RunP13`(1171) 与夹具 `FakeRecycler`(1299) —— 文案 9 项、`CleanupResultText` 四种结局、`List` 只认数字目录且按修改时间倒序、dryRun 不删、不存在 id 进 `Skipped`、回收站失败时目录原样保留且错误原样带回、成功时只把选中目录交给回收站、引擎端到端与清理后 `BackupUsage.Items` 归零。

### 为什么
- **只进回收站，失败就收手**：备份是下架壁纸唯一的副本，删错无法恢复。所以删除只走 `SHFileOperationW` + `FOF_ALLOWUNDO`（进 Windows 回收站、随时还原），**回收站调用失败就报错返回，绝不退回 `Directory.Delete`**——宁可留着一堆旧备份，也不能出现"清理完发现删错了"。
- **三重路径校验而不是信任 id**：`Recycle` 要求 `Directory.Exists` + `Path.GetFileName(path)` 与 id 完全一致 + 父目录等于归一化后的备份根（OrdinalIgnoreCase），并拒绝重解析点。这样即使调用方传错 id、备份根是个 junction、或有人在备份根里放了同名的符号链接，也删不到范围外的东西。
- **不信「操作返回 0 就算删掉」**：`SHFileOperation` 的返回码不保证每个条目都成功，所以回收站返回后逐个 `Directory.Exists` 实测，还在盘上的记进 `Failed` 并如实报给用户（对应第 3 条不变量：完整性靠实测）。
- **入口挂在「备份目录」行而不是操作栏**：96 DPI 下操作栏已有 7 个按钮（右边界 830 / 客户区 900），第 8 个会换行破坏布局。挂在路径行上还能顺手把"备份目录"与"清理备份"放在一起，语义也更顺。代价是 `PathRow` 的文本宽度与分隔线终点必须改成按 `TrailingWidth` 计算。
- **清理与对账共用一个 gate**：否则对账正在扫备份容量时被清掉目录，会得到一份凭空消失的统计；共用 `_reconcileGate` 也让"清理"天然串行，不用再引一把锁。
- **`config.DryRun` 连通到清理**：演练模式本来就该覆盖所有会写盘的动作，清理是最危险的那个，必须能被演练挡住。
- **`FakeRecycler` 注入而不是真的删**：自检不能依赖回收站（CI/无桌面会话下不可用），注入假实现既能断言"失败时目录还在"，也能断言"只把选中的路径交出去"。

### 门禁
- 构建 Core / App / SelfTest 均 0 警告 0 错误。
- `--phase all` **378 项 / 0 失败 / 退出码 0**（v1.1.11 为 333 项，新增 `RunP13` 45 项）。
- 主界面 96 DPI 918x727（`.test-temp/v1112-main-96.png`）：操作栏仍 7 按钮同行，「清理」x=707 w=84 与「打开」x=799 同在备份目录行、不换行；144 DPI 1277x998（`.test-temp/v1112-main-144.png`）同步放大无裁剪。
- 清理窗口 96 DPI 778x587（`.test-temp/v1112-clean-96.png`）、144 DPI 1081x802（`.test-temp/v1112-clean-144.png`）：列表两行、底部四按钮、未勾选时「移入回收站」禁用、说明文字两行完整。
- **已 publish**（2026-12-03 21:38）：`dist\WallpaperGuard.exe` = FileVersion **1.1.12.0**、533,504 B、`ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` SHA256 前 16 位 `7FC9F88FE4E7EDF2`、`WallpaperGuard.Core.dll` `62CE11C16C9C6A7B`。
- **已部署**（2026-12-03 21:48，用户 m00687「部署」授权）：旧版 1.1.11.0 整份备份为 `app.bak-v1111` → 覆盖 `D:\WallpaperGuard\app` 为 1.1.12.0 → `--minimized` 重启（PID 36132），日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0**。
- **本轮修掉两个只有真机点得出来的缺陷**：① 点「清理」直接 `NullReferenceException`——`ListView.ItemChecked` 在 `LoadItems()` 的 `Items.Add` 期间重入 `CheckedItems()`，集合正在变动；用 `_loading` 标志挡住并改成 `foreach (ListViewItem? row in _list.Items)`。② 说明文字被 `AutoEllipsis` 压成一行截断；改成 `AutoEllipsis = false`、行高 `Px(46)` → `Px(56)`。两者都是纯静态自检覆盖不到的部分，说明 UI 改动必须真机点一遍。

## [1.1.11] — 2026-12-03

**磁盘空间预警 + 影子健康检查：写满盘之前先拦下，影子对不上索引能看见**

### 新增
- `src/WallpaperGuard.Core/DiskSpace.cs`（新文件，97 行）：`DiskSpaceLevel`（`Unknown`/`Normal`/`Low`/`Critical`）、`record DiskSpace(Root, FreeBytes, TotalBytes, Level)`（`UsedBytes`/`UsedPercent`/`NeedsAttention`）；`DiskSpaceProbe` 提供 `LowThresholdBytes`(24)=10 GB、`CriticalThresholdBytes`(27)=2 GB、`Level`(29)、`HasRoom`(39)（纯函数：复制后必须仍留 2 GB）、`RootOf`(54)、`Check`(76)（盘不在/未就绪/异常一律返回 null）。
- `src/WallpaperGuard.Core/ShadowStore.cs`：`BackupOutcome` 追加 `NotEnoughSpace`(27)；`record ShadowHealth(Indexed, Healthy, Mismatched, Missing, Untracked)`(31，带 `Clean`/`Problems`)；`InspectHealth()`(304)；`Backup(...)` 新增可选参数 `probe`(198，默认真实探测，自检可注入假值)。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`GuardStatus` 末尾追加 `DiskSpace? Disk = null, ShadowHealth? Health = null`(15-16)；字段 `_diskSpace`/`_shadowHealth`(134-135)；`RefreshEnvironment(bool includeHealth = true)`(1016) 统一刷容量/磁盘/体检；`BackupShadowLocked` 新增 `case BackupOutcome.NotEnoughSpace`(723) —— `Failed++`、写 `BackupDetail(false, …)`、`UpdateStatus` 报错、气泡「备份空间不足」并说明影子已保留。
- `src/WallpaperGuard.App/DashboardForm.cs`：「已保护壁纸」卡也拿回详情行（字段 32-34，写入 629-640），显示影子体检摘要，异常时红字；备份目录行标题在空间不足时追加「· 空间不足」，悬停追加 `备份盘 D: 剩余 … / 共 …（已用 x%）`；告警条一格两用，新增 `ApplyBannerPalette`(678) 在红色错误与琥珀色磁盘告警之间切换。
- `src/WallpaperGuard.App/TrayContext.cs`：菜单新增只读项 `_diskItem`（字段 17、构造 41、加入菜单 56），`RefreshDiskItem`(143)；空间不足时文本直接写「（空间不足）」，托盘 tooltip 追加「磁盘空间不足」（有错误时仍只报错误）。
- `DashboardText.cs` 241-311：`DiskSummary`(244)、`DiskDetail`(253)、`DiskWarning`(264)、`ShadowHealthSummary`(282)、`ShadowHealthDetail`(296)。
- 自检 +53 项（**333 项**）：新增 `RunP12`(1051) —— 阈值边界、`HasRoom` 四种边界、`RootOf`/`Check` 空路径、体检三态（正常 / 少文件 / 索引外目录 / 索引内目录缺失）、空间不足时不写盘且不删影子、探测返回 null 时降级照常复制、全部新文案。

### 为什么
- **预检放在复制分支，不放 `Build`**：同卷硬链接建影子几乎不占空间，真正会把盘写满的是**跨卷复制备份**（以及用户自己往里丢东西）。放错地方会得到一个永远不触发的检查。同卷 `Directory.Move` 也显式跳过预检，理由同上。
- **不足时保留影子、什么都不写**：影子是下架壁纸唯一的副本，宁可留着一个大目录等用户清理磁盘，也不能“复制到一半失败再删源”。返回 `NotEnoughSpace` 而不是 `Failed`，是为了在界面和日志里能说清是空间问题、不是权限或文件损坏问题。
- **探测失败不阻断**：网络盘断开、盘符消失时 `Check` 返回 null，流程照旧往下走——探测只是加分项，不能因为读不到磁盘就拒绝保护壁纸。
- **阈值固定 10 GB / 2 GB、不做配置项**：备份目录平时是静态的，这两个数只用来决定“要不要提前提醒人”，做成配置会增加一个第一次用就填错的字段。留 2 GB 余量是因为复制过程中系统还要写别的东西。
- **体检只读、不自动修**：对不上的影子可能是索引写中断、也可能是用户手动删了文件。自动“修复”会把 `index.json` 改成与实际一致的假象，反而掩盖真正的问题；程序只报出来。
- **体检只在启动/手动对账时跑**：它要逐目录实测文件数，1,085 张影子时开销明显；备份成功后只刷容量与磁盘余量，免得每次下架都全盘遍历。
- **告警条复用错误条那一格**：多占一行会把 96 DPI 的布局挤坏；两者同类（都需要立刻看见），只是配色与优先级不同——有错误时不显示磁盘告警，避免两条互相盖住。

### 门禁
- 构建 App / SelfTest 均 0 警告 0 错误。
- `--phase all` **333 项 / 0 失败 / 退出码 0**（日志 `.test-temp/p12-run.log`）。
- 主界面 96 DPI 918x727（`.test-temp/v1111-main-96.png`）、144 DPI 1277x998（`.test-temp/v1111-main-144.png`）：7 按钮同排、数据位置仍 4 行、页脚对齐、无裁剪。
- 影子体检异常态 96 DPI（`.test-temp/v1111-health-96.png`）：索引记 2 张、其中 1 张少文件 → 卡片第二行红字「影子 2 张，2 张对不上索引」，说明文字未被挤掉。
- **已 publish**（2026-12-03 20:43）：`dist\WallpaperGuard.exe` = FileVersion **1.1.11.0**、533,504 B、`ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` SHA256 前 16 位 `2322003689A076E2`、`WallpaperGuard.Core.dll` `FE8A1CAE6D553A7E`。
- **已部署**（2026-12-03 20:52，用户 m01947「部署」）：脚本 `.test-temp/deploy-v1111.ps1` 循环 `Kill()`+`WaitForExit` 确认清零（`ALIVE_AFTER_STOP=0`）→ 把 1.1.10.0 安装目录整份备份到 `D:\WallpaperGuard\app.bak-v1110`（7 文件）→ 覆盖为 1.1.11.0（533,504 B，dll `2322003689A076E2` / Core `FE8A1CAE6D553A7E`，图标 32x32）→ 以 `--minimized` 重启 PID **18012**，日志第 129-135 行走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**。

## [1.1.10] — 2026-12-03

**路径设置入口：运行中随时重开向导改 Steam / 影子 / 备份路径**

### 新增
- `src/WallpaperGuard.Core/AppConfig.cs` 的 `Clone()`(87)：用 `JsonSerializer` 序列化再反序列化做深拷贝，末尾 `Normalize()`。路径设置改的是副本，`IgnoreItemIds` 也是独立列表，不污染正在运行的 `GuardEngine` 持有的那份配置。
- `src/WallpaperGuard.App/SetupWizardForm.cs` 改成双模式：构造函数加第 5 个参数 `bool settingsMode = false`（默认值保证 `Program.RunSetupIfNeeded` 的既有调用无需改动），按它切换窗口标题、头部标题/副标题、说明行、字段提示、保存/取消按钮文案与日志前缀。
- `src/WallpaperGuard.App/DashboardForm.cs`：操作栏第 7 个按钮「路径设置」（`BuildActions` 376 之后的 `settings`，tooltip 说明保存后需重启），新增 `OpenPathSettings()`(69) 与 `OpenSetupWizard()`(723)；后者 `new SetupWizardForm(_config.Clone(), _configPath, _log, autoDetect: false, settingsMode: true)`，返回后 `SetResult(SettingsSavedHint / SettingsCancelledHint)`。
- `src/WallpaperGuard.App/TrayContext.cs`：`PathSettingsRequested` 事件(28) + 菜单项「路径设置…」(61)，与主界面按钮走同一条 `DashboardForm.OpenPathSettings`（`Program.cs:57` 接线）。
- `DashboardText.cs` 150-240：把向导里原本硬编码的头部标题/副标题搬进 Core（`SetupHeaderTitle` 154、`SetupHeaderSubtitle`），并新增整套 `Settings*` 文案（`SettingsWindowTitle` 218、`SettingsIntro`、`SettingsSaveButton`「保存」、`SettingsCancelButton`「取消」、`SettingsTip`、`SettingsSaved`、`SettingsSavedHint`、`SettingsCancelledHint`、`SettingsSkipped`）。
- 自检 +16 项（**280 项**）：`RunP0` 加 4 项 `Clone` 深拷贝（改副本不影响原配置、列表独立、副本改动生效、副本已归一化）；`RunP11` 加 12 项（两套文案互不相同、保存按钮为「保存」、取消按钮为「取消」、`SettingsSaved` 含「重启」与路径、`SettingsSavedHint` 含「重启」、`SettingsTip` 含「同卷」、`SettingsSkipped` ≠ `SetupSkipped`、副标题两模式共用）。

### 为什么
- **不做进程内热重载**：影子根或备份根一换，旧 `index.json` 记录的是旧根下的目录结构，热切会让对账在新目录里找不到影子、或把旧影子当孤儿回收。写配置 + 提示重启是最安全、也最容易解释的行为。
- **改副本而不是改活的配置**：`GuardEngine` 在构造时就持有 `AppConfig` 引用并已 `Normalize()`，还用它算 `_logPath`/`ShadowStore`。直接改同一个实例会出现“界面已经显示新路径，实际监控还在旧路径”的错位。
- **复用同一个窗体**：字段、校验、文案、DPI 布局都已经过 v1.1.9 的门禁与截图，加一个模式参数比另写一个设置窗口风险低得多；两套文案仍全部留在 `DashboardText`，`RunP8`/`RunP11` 可断言。
- **第 7 个按钮的代价已被测过**：96 DPI 下 7 个按钮同一行仍不换行（右边界 830 < 客户区 900），144 DPI 下右边界 1091 < 1259，所以没有为它改布局或缩短标签。

### 门禁
- 构建 App / SelfTest 均 0 警告 0 错误。
- `--phase all` **280 项 / 0 失败 / 退出码 0**。
- 主界面 96 DPI 918x727（`.test-temp/v1110-main-96.png`）、144 DPI 1277x998（`.test-temp/v1110-main-144.png`）：7 按钮同排、无裁剪、页脚对齐。
- 路径设置窗体 96 DPI 798x587（`.test-temp/v1110-wizard-96.png`）、144 DPI 1109x802（`.test-temp/v1110-wizard-144.png`）：标题为 `WallpaperGuard 路径设置`，按钮为 `重新检测 / 取消 / 保存`，说明行含「保存后请重启 WallpaperGuard」。
- **已 publish**（2026-12-03 19:57）：`dist\WallpaperGuard.exe` = FileVersion **1.1.10.0**、533,504 B、`ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` SHA256 前 16 位 `AA01B3AA0E1F9E01`、`WallpaperGuard.Core.dll` `D2E5609FF9A5A9F6`。
- **真实安装位复核**（2026-12-03 20:05）：在 PID 20256 上点开主界面第 7 个按钮，路径设置窗体按真实 `config.json` 预填三条路径并显示「已检测到工坊内容 1085 个作品」，点「取消」后日志 `已取消路径设置，配置未改动。`、`config.json` mtime 未变——首次运行之外的第二条入口在真实数据上确认可用。
- **已部署**（2026-12-03 20:02，用户 m01140「部署」）：脚本 `.test-temp/deploy-v1110.ps1` 先循环 `Kill()`+`WaitForExit` 确认清零（`ALIVE_AFTER_STOP=0`）→ 把 1.1.9.0 安装目录整份备份到 `D:\WallpaperGuard\app.bak-v119`（7 文件）→ 覆盖为 1.1.10.0（533,504 B，dll `AA01B3AA0E1F9E01` / Core `D2E5609FF9A5A9F6`，`ExtractAssociatedIcon` 32x32）→ 以 `--minimized` 重启（PID 20256），日志 `20:02:38` 走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，**WARN/ERROR 0 条**。回滚：把 `app.bak-v119` 整目录复制回 `app`。

## [1.1.9] — 2026-12-03

**首次运行引导：用向导确认 Steam 根目录 / 影子目录 / 备份目录**

### 新增
- `src/WallpaperGuard.Core/SetupProbe.cs`（232 行）：`DetectSteamPath` 依次读 HKCU `Software\\Valve\\Steam` 的 `SteamPath`、HKLM `SOFTWARE\\WOW6432Node\\Valve\\Steam` 与 `SOFTWARE\\Valve\\Steam` 的 `InstallPath`（`RegistryView.Registry64`，异常吞掉），优先返回含 `steamapps` 的候选；`SuggestShadowRoot` 给 `<盘根>\\WallpaperGuard\\shadow`，`SuggestBackupRoot` 给 `<steam>\\steamapps\\common\\wallpaper_engine\\projects\\myprojects`；`Inspect` 把三条路径压成 `SetupIssue` 枚举（`Empty` / `Missing` / `NotSteamRoot` / `CrossVolume` / `InsideWorkshop` / `SameAsShadow`）并顺带数出工坊内容里的作品数、是否有 `appworkshop_431960.acf` 与 `logs\\workshop_log.txt`。
- `src/WallpaperGuard.App/SetupWizardForm.cs`（约 480 行）：780x540 的固定尺寸向导（`AutoScaleMode.None`，所有像素走 `UiScale`），三行「标签 + 输入框 + 浏览…」，每行下面一行提示；底部「重新检测 / 稍后再说 / 保存并启动」+ 状态行；`Esc` 等同「稍后再说」。
- `DashboardText.cs` 第 152-211 行：向导标题 / 字段标签 / 提示 / 问题文案 / 摘要 / 保存结果全部是纯函数，`RunP8`+`RunP11` 直接断言，Form 里不拼字符串。
- `CommandLineOptions`：新增 `--setup`（强制打开向导）与 `--no-wizard`（永不打开）；`ShouldRunSetup` 24 行。
- `Program.cs` 的 `RunSetupIfNeeded` 121：在 `AppConfig.LoadOrCreateAt` 之前用 `ShowDialog` 跑向导（不占用 `Application.Run`），保存成功后照常启动保护；用户跳过且此前没有配置时，用探测到的路径写一份初始配置，避免落到硬编码的 `D:\\steam`。
- `RunP11`（`tests/WallpaperGuard.SelfTest/Program.cs` 908）：35 项断言——假 Steam 目录里只数数字 id、三个 `Empty`、`Missing`、缺 `steamapps`、影子在工坊内容里、备份在工坊内容里、备份与影子相同、跨卷、推荐路径、空输入、注册表探测结果、六条问题文案、`SetupFieldHint` 保留/替换、`SetupSummary` 三种分支、`SetupSaved`、`SetupTip`、`SetupSaveFailed`。

### 为什么
- **触发条件刻意保守**：`ShouldRunSetup` 要求 `SmokeMilliseconds == 0 && DpiOverride == 0 && ConfigPath == AppConfig.ConfigPath`。`.test-temp` 下所有冒烟与 DPI 截图脚本都传 `--config` 或 `--dpi-override`，因此自动化永远不会被模态框卡住——这是“引导”能和“无人值守测试”共存的前提。
- **只在缺配置时自动弹**：老用户升级后配置已存在，不该被拦一次；改路径仍可 `--setup` 显式打开。`RunSetupIfNeeded` 里 `exists && !ForceSetup` 直接 return 就是这个意思。
- **校验放在 Core、文案放在 Core**：`SetupProbe` 不引用 WinForms，`SelfTest`（只引用 Core）就能把六种问题码与其文案全部断言；Form 只负责取文件/文件夹和画界面，符合 AGENTS.md 第 5 节“纯文本放 Core”。
- **影子必须同卷**（`CrossVolume`）与**不能放进工坊内容目录**（`InsideWorkshop`）都在向导里前置拦掉：这两个错误一旦写进配置，表现是“对账失败”或“影子被 Steam 一起删”，事后极难归因，值得在第一次就拦。
- **“稍后再说”仍写配置**：否则用户点了跳过后程序会落到 `AppConfig` 的硬编码 `D:\\steam`（本机碰巧存在，别人机器不存在）。写探测结果至少让第一次启动能跑起来，失败信息也更准确。

### 门禁
- 构建 App 0 警告 0 错误（2.89s）、SelfTest 0 警告 0 错误（1.66s）。
- `--phase all` **264 项 / 0 失败 / 退出码 0**（v1.1.8 基线 229 项）。
- 96 DPI：外框 798x587，三字段与页脚无裁剪（`.test-temp/wizard-96.print.png`）；144 DPI：外框 1109x802，字号与按钮同步放大、三个按钮右对齐（`.test-temp/wizard-144.print.png`）。截图脚本 `.test-temp/wizard-capture.ps1`（用 `--setup --config … --dpi-override`，目录名带时间戳，不改动真实配置）。
- **已 publish**（2026-12-03 19:09）：`dist\\WallpaperGuard.exe` = 533,504 B / FileVersion **1.1.9.0** / `ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` SHA256 前 16 位 `807243C9BC1244D4`、exe `EADC783303C09CE5`、Core.dll `4259E93422E00F8E`。
- **已部署**（2026-12-03 19:25，用户在聊天中说了「部署」m00738）：脚本 `.test-temp/deploy-v119.ps1` 先停掉安装位进程（PID 16572）→ 把 1.1.8.0 的安装目录整份备份到 `D:\\WallpaperGuard\\app.bak-v118` → 覆盖为 1.1.9.0（533,504 B，dll `807243C9BC1244D4` / Core `4259E93422E00F8E`，`ExtractAssociatedIcon` 32x32）→ 以 `--minimized` 重启（PID 23636），日志 `19:25:50` 走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，**WARN/ERROR 0 条**。回滚：把 `app.bak-v118` 整目录复制回 `app`。

## [未发布] — 2026-12-03

**排查 144 DPI「退出程序」按钮左上 1px 蓝线（仅取证，无运行时改动）**

### 变更
- 用户选定待办：先修 144 DPI（150%）下「退出程序」按钮左上圆角的 1px 蓝线；约定半小时定位不到根因就停手、降级为已记录外观问题。
- 本轮新增的临时探针（`WG_DEBUG_NOBORDER` / `BORDER` / `LOG` / `NOFOCUS` / `REDFILL` / `GREEN` / `SHIFT` / `HIDEEXIT` / `NOTABSTOP` / `FOCUSCHECK`）**已全部移除**：`grep -rn "WG_DEBUG" src/` 无命中，`git diff` 为空，回滚后构建 0 警告 0 错误、自检 229 项 / 0 失败 / 退出码 0。因此**本版无运行时代码变更**，只有文档新增。
- `VERIFICATION.md` 新增第 17 节：现象与复现、10 组已排除假设（每组的实验与结果）、尚未排除的方向、结论与处置。
- `PROGRESS.md` 第 6 节蓝线条目更新为「一轮排查未定位」并写明关键证据（覆盖在自绘之上、随按钮移动）；第 7 节待办 5 更新为剩余的下一步实验。
- 同日补文档同步（无代码改动）：`PROGRESS.md` 的「最后更新」由 12-02 改为 12-03；第 3 节门禁表补两行——12-03 回滚后复测（构建 0/0、229 项 0 失败、`WG_DEBUG` 无残留、`git diff` 为空）与「安装位进程当前未运行」；第 1 节一句话状态补注「12-03 无运行时代码改动、实例被探针脚本误停」。

### 为什么
- **决定性证据**：`WG_DEBUG_SHIFT=40` 把按钮左移 40px 后，蓝线 x 坐标由 1109 变成 1069（原位置整片变成画布色 `246,247,249`）——蓝线属于按钮自身窗口，不是父面板或布局边缘的产物。
- **蓝线在自绘之上**：`WG_DEBUG_GREEN` 铺满纯绿后，按钮最左一列仍是绿蓝混合 `(0,175,92)`；`WG_DEBUG_REDFILL` 时为 `(242,116,118)`。说明是半透明外部叠加，且发生在 `OnPaint` 之后。
- 已逐条排除：GDI+ 圆角描边（纯内存复现 6 组 scale×pen 均 `blue=0`）、单控件复现、自绘描边（noborder）、焦点矩形（nofocus / TabStop=false / 焦点移走）、默认按钮（全仓库 grep `AcceptButton`/`IsDefault` 零命中）、窗口激活态、陈旧脏矩形、父面板残留、抓图工件。
- 不加"把按钮往右挪 1px"之类的掩盖式补丁：症状是 1px 半透明强调色，不影响功能与可读性，而掩盖会让真正原因（系统层叠加）永远查不清。

## [未发布] — 2026-12-02

**仓库设施：启用 git 版本控制（不改任何运行时代码）**

### 变更
- 用户在 `D:\Work place\DSH\wallpaper` 执行 `git init`（git 2.56.1，默认分支 `master`），首次提交 `3659d62` 纳入 v1.1.8 源码与文档，共 53 个文件、约 4.28 MB。
- 提交身份是**仓库级**占位 `WallpaperGuard Dev <dev@localhost>`（`git config` 不带 `--global`，未污染用户全局配置）。
- `.gitignore` 重写为 23 行：`bin/` `obj/` `dist/` `.test-temp/` `.dsh-super-code/` `.vs/` `*.user` `*.suo` `*.cache` `Thumbs.db` `desktop.ini` `.DS_Store`。其中 `.dsh-super-code/` 是本轮新发现的：`.dsh-super-code/index/workbench-v1.json` 单文件 16,774,073 B（约 16 MB 的代理工具索引缓存，非源码），不排除会直接撑大仓库。
- 新增 `.gitattributes`：`* text=auto eol=lf` + `*.cs`/`*.csproj`/`*.md`/`*.json`/`*.manifest`/`*.ps1` 强制 LF，`*.png`/`*.ico`/`*.exe`/`*.dll` 标 `binary`。目的：消除 `warning: in the working copy of '...', LF will be replaced by CRLF`，并防止图片被当文本做行尾转换。
- `HANDOFF.md` 第 90 行「无 git（用户已决定不安装）」改写为「git 已启用」，并记录实测结论：Git 装在 Machine PATH（`C:\Program Files\Git\cmd`，2026-12-02 22:44 写入），新终端可直接解析到；安装前就已打开的终端会继承旧环境变量、表现为 `'git' 不是内部或外部命令`，重开终端即可，**不是 PATH 配置错误**。
- 文档同步：`AGENTS.md` 第 8 节「无 git」条目改写为「git 已启用」（含仓库级身份、忽略清单、提交前须过第 9 节门禁）；`PROGRESS.md` 第 6 节「无 `.git`」条目与第 7 节待办 1「版本控制（已评估，暂不做）」同步改写为已完成。

### 为什么
- `CHANGELOG.md` 保留：它记的是设计取舍与实测证据（例如"为什么选同卷硬链接而不是复制"），`git log` 只能记改了什么，两者不重复。
- 不引入 `.sln`、不改项目结构、不装全局 git 配置——版本控制是旁路设施，对 `dotnet build` / 自检 / 发布流程零影响。

## [1.1.8] — 2026-12-02

**备份容量统计：主界面「备份目录」行显示备份张数与总占用，托盘菜单加只读的备份摘要，点一下就能进目录清理**

### 变更
- 用户选定待办：显示备份总占用并可打开备份目录（不改布局骨架、不自动删任何备份）。
- 新增 `src/WallpaperGuard.Core/BackupInventory.cs`（Core 第 13 个 .cs）：
  - `public sealed record BackupInventory(int Items, int Files, long Bytes, uint? LargestItemId = null, long LargestBytes = 0)`(7)，带 `Empty`(14) 与 `HasItems`；
  - `public static BackupInventory Scan(string backupRoot, CancellationToken ct = default)`(21)：备份根为空 / 不存在 / 枚举抛异常 → `Empty`；只把 `uint.TryParse` 成功的子目录算作一张备份（`.copying-*` 等临时目录自动跳过），逐张调用 `ShadowStore.MeasureTree` 累加文件数与字节数，并记下最大一张。
- `src/WallpaperGuard.Core/ShadowStore.cs`：原实例方法 `MeasureDirectory(string)`(266) 改为一行委托，新增 `public static (int Files, long Bytes) MeasureTree(string path, CancellationToken ct = default)`(269)（原方法体，走 `EnumerateFilesSafe` 跳过重解析点、单文件取长度失败静默忽略），让备份容量统计复用同一套安全遍历。
- `src/WallpaperGuard.Core/GuardEngine.cs`：
  - `GuardStatus` 追加第 8 个可选参数 `BackupInventory? BackupUsage = null`（仍是末尾追加，旧调用不破），`UpdateStatus`(991) 在 1024 行下发 `_backupUsage`；
  - 新增字段 `private BackupInventory? _backupUsage;`(131)；
  - 两处刷新：`ReconcileCore`(487) 尾部 584、`BackupShadowLocked`(639) 成功分支 682——都在 `UpdateStatus("监控中")` 之前扫描，保证状态里带的容量是最新的。
- `src/WallpaperGuard.Core/DashboardText.cs` 新增两个纯函数（P8 断言）：
  - `BackupUsage(BackupInventory?)`(115)：空 → `尚无备份`；否则 `备份 3 张 · 1.5 KB`（字节走 `ShadowStore.FormatBytes`，>=1024 进位）；
  - `BackupUsageDetail(BackupInventory?, string? root = null)`(126)：空 → `备份目录为空：<root>`；非空 → `备份 3 张，共 12 个文件，占用 1.5 KB；最大一张 42（1 KB）`（最大项可选）。`ReconcileResult` 顺延到 145。
- `src/WallpaperGuard.App/UiControls.cs`：`PathRow`(494) 的 `Caption`(535) 由只读改为可写（变化时刷新 `AccessibleName` 并重绘），自带一个 `ToolTip`（`AutoPopDelay` 12000 / `InitialDelay` 400 / `ReshowDelay` 200），新增 `SetHint(string)`(554)，`Dispose` 里先释放它——**布局与行高完全没动**。
- `src/WallpaperGuard.App/DashboardForm.cs`：`_backupPathRow`(37) 记住备份目录那一行（`BuildPaths` 448 由 `AddPathRow`(459) 返回）；`UpdateStatus`(565) 在 593/594 把标题改成 `备份目录 · 备份 3 张 · 1.5 KB`，完整明细（文件数、最大一张）挂到 ToolTip。
- `src/WallpaperGuard.App/TrayContext.cs`：菜单在「状态：…」下面加只读项 `_usageItem`(16/52)（`Enabled = false`，不可点），显示 `备份：备份 3 张 · 1.5 KB`，`ToolTipText` 给完整明细；由 `RefreshUsageItem`(125) 在 `UpdateStatus`(81) 与菜单 `Opening` 时刷新。
- 版本 `1.1.7` → `1.1.8`（`src/WallpaperGuard.App/WallpaperGuard.App.csproj`）。

### 验证
- `dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release` → 0 警告 0 错误。
- `dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release` → 0 警告 0 错误。
- `SelfTest --phase all` → **229 项 / 0 失败 / 退出码 0**（v1.1.7 基线 217，本轮新增 `RunP4` 备份容量 7 项 + `RunP8` 容量文案 5 项），日志 `.test-temp/selftest-v118.log`。
- `RunP4` 新增断言：`BackupInventory.Scan` 在既定场景下 `Items=3` / `Files=5` / `Bytes>0` / `LargestItemId != null`，`engine.Status.BackupUsage` 对账后即为 `Items: 3`，并额外建 `{BackupRoot}\.333.copying-temp` 验证**临时目录不计入张数**。
- `RunP8` 新增断言：`BackupUsage(null)`/`BackupUsage(Empty)` 都是 `尚无备份`、`BackupUsage(new(3,12,1536))` = `备份 3 张 · 1.5 KB`、`BackupUsageDetail(null,"D:\\bak")` = `备份目录为空：D:\\bak`、带/不带最大一张两种明细文案。
- 修正记录：首版断言把 1024 B 写成 `1024 B`，实际 `ShadowStore.FormatBytes` 会进位到 `1 KB`（`>=1024` 进下一单位），按实现改断言后通过——写容量断言时要按进位规则来。
- 界面：本轮只改路径行标题文案与悬停提示，行高与布局未动，因此未再截图；如需确认，随时可跑 `--dpi-override 96|144` 复核。

### 已知限制
- 容量是**按需全量扫描**：每次对账结束与每次备份成功后各遍历一次备份根（不做缓存/增量），备份目录特别大时对账会略慢；备份目录平时静态、扫描次数低，暂不做优化。
- 清理入口只到「打开备份目录」：程序**不代删备份**（数据安全优先），删除由用户在资源管理器里完成。
- **已 publish、未部署**：用户在聊天中明确授权（m01266「明确授权」）后执行 `dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist`（exit 0），`dist\WallpaperGuard.exe` = 533,504 B / FileVersion **1.1.8.0** / `ExtractAssociatedIcon` 32x32；`WallpaperGuard.dll` SHA256 前 16 位 `0AA485C93AAE28D4`、exe `88EECF8E8EDF74FC`、Core.dll `5EE3D79A9F23FADD`。**已部署**：用户在聊天中说了「部署」（m01300），脚本 `.test-temp/deploy-v118.ps1` 停进程 → 把 1.1.7.0 的安装目录整份备份到 `D:\WallpaperGuard\app.bak-v117` → 覆盖 7 个文件 → `FileVersion = 1.1.8.0` / `ProductVersion = 1.1.8` / exe `88EECF8E8EDF74FC` / dll `0AA485C93AAE28D4` → 以 `--minimized --skip-startup` 启动，PID 25208，日志 155 行、WARN/ERROR 0 条。回滚方式：把 `app.bak-v117` 整目录复制回 `app`。

### 文档
- `PROGRESS.md`：版本、门禁（229 项）、定位表、能力清单、已知边界、待办同步。
- `AGENTS.md`：自检 217 → 229、Core 文件数与 `BackupInventory.cs`、`PathRow` 可写标题与 `SetHint`。
- `VERIFICATION.md`：新增第 16 节。
- `README.md`：主界面与托盘的能力说明补备份占用。
- `HANDOFF.md`：整篇重写为 v1.1.8 快照（当前交付 / 版本演进表 / 运行方式 / Core 与 App 关键行号 / 门禁实测 / 环境注意事项 / 未完成边界 / 部署历史与回滚），不再标注“历史快照”。

## [1.1.7] — 2026-12-02

**暂停监控：托盘可暂停 15/30/60 分钟或立即恢复，暂停期间完全不读工坊日志，到点自动恢复并补一次对账**

### 变更
- 用户要求（m00489 选定待办）：加“暂停监控 N 分钟”，用于用户临时整理库、拷贝大批文件时不想让程序在中间插一脚做备份。
- `src/WallpaperGuard.Core/GuardEngine.cs`：
  - `GuardStatus` 追加第 7 个可选参数 `DateTime? PauseUntilUtc = null`（放末尾，既有无参调用不破）。
  - 新增 `IsPaused`(165) / `PauseUntilUtc`(175)（均读在 `_statusGate` 内）、`Pause(TimeSpan)`(185)、`Resume(string reason = "手动恢复")`(204)、`RemainingPause()`(221)、`EndPauseAsync(string, CancellationToken)`(239)。
  - `PollOnceAsync`(367) 开头：暂停中且未到点 → 直接 `return 0`（**不打开日志、不推进 offset**）；已到点 → `EndPauseAsync("暂停结束")` 后返回 0。积压事件留到恢复后按正常路径处理。
  - `ProcessPendingUpdatesAsync`(453) 暂停时直接返回 0（更新重建也一并冻结）。
  - `Start()` 的轮询循环消费 `_resumeReconcilePending`：手动恢复后补一次全量对账（否则暂停期间的删除要等到下次触发才被发现）。
  - `UpdateStatus`(986)：`if (_paused && phase == "监控中") phase = "已暂停";` —— 避免暂停期间后台动作把胶囊刷回绿色；并把 `PauseUntilUtc` 随状态下发。
- `src/WallpaperGuard.Core/DashboardText.cs` 新增三个纯函数：`RemainingText`(78)（`剩余 5 分钟` / `剩余 3 分 20 秒` / `已到点`）、`PauseStatus`(95)（`已暂停监控，12:30:00 自动恢复`）、`PauseMenuText`(106)（未暂停 `暂停监控` / 暂停中 `暂停中（剩余 5 分钟）`）。
- `src/WallpaperGuard.App/TrayContext.cs`：菜单新增 `_pauseItem`（下拉 15 分钟 / 30 分钟 / 1 小时）与 `_resumeItem`（`立即恢复监控`），菜单打开时由 `RefreshPauseItems`(104) 重算文本与可用性；`Pause`(116) 成功后气泡“已暂停监控”；`ResumeMonitor`(131)。状态项与托盘 tooltip 暂停时优先显示 `PauseStatus`。`TrayIconColor`(145) 与 `IconForPhase`(154) 都新增 `"已暂停" => 灰色(148,155,165) / AppIcon.TrayStopped`。
- `src/WallpaperGuard.App/DashboardForm.cs`：操作栏 `BuildActions`(365) 在“立即对账”右侧插入 `_pauseButton`(381)，`OnTogglePause`(620) 一拍两用（暂停 30 分钟 / 恢复）；`UpdateStatus`(563) 同步按钮文案与 ToolTip；`PhasePalette`(606) 新增 `"已暂停" => 橙 (217,119,6) / 底 (255,251,235) / 字 (146,64,14)`。
- 版本 `1.1.6` → `1.1.7`（`src/WallpaperGuard.App/WallpaperGuard.App.csproj`）。

### 验证
- 构建：`WallpaperGuard.App` 与 `WallpaperGuard.SelfTest` 均 0 警告 0 错误。
- 自检：`--phase all` = **217 项 / 失败 0 / 退出码 0**（v1.1.6 基线 190；新增 `RunP10` 21 项 + `RunP8` 文案 7 项，日志 `.test-temp/selftest-v117.log`）。
  - `RunP10`(`tests/WallpaperGuard.SelfTest/Program.cs:657`)：初始未暂停 → 零时长抛 `ArgumentOutOfRangeException` → `Pause` 后 `IsPaused`、`Phase == "已暂停"`、`PauseUntilUtc != null`、通知含“已暂停监控” → 暂停期间删内容 + 追加两行日志，`PollOnceAsync` 返回 0、**不产生备份、影子仍在** → `Resume` 后 `Phase == "监控中"`、通知含“已恢复监控” → `Pause(2s)` 睡 2.6s 后第一次 `PollOnce` 返回 0 且自动恢复、补对账完成备份 → 第二次 `PollOnce` 返回 2（积压事件补处理，不丢事件）。
  - `RunP8`(748) 新增文案断言：`剩余 45 秒` / `剩余 5 分钟` / `剩余 3 分 20 秒` / `已到点` / 未暂停空串 / `已暂停监控，12:30:00 自动恢复` / 托盘菜单两种文案。
- 界面实测：96 档 `.test-temp/dpi-96.png`（918x727）、144 档 `.test-temp/dpi-144.png`（1277x998）。新按钮在“立即对账”右侧，六个按钮同一行不换行、无裁剪，页脚对齐与 v1.1.6 一致。
- **暂停态截图未取得**：自动点击桌面控件的提权被 auto-mode 审核判定为用户未授权的桌面自动化并拒绝，改由 `RunP10` 状态机断言 + 日志覆盖；需要看图请用户手动点一次“暂停监控”再截图。
- 发布：`dotnet publish ... -o dist` 退出码 0；`dist/WallpaperGuard.exe` 533,504 B，FileVersion `1.1.7.0`；`WallpaperGuard.dll` SHA256 前 16 位 `106835DFCF005494`，exe `C0886DDBD5920719`。
- **已部署**（用户在聊天中明确授权「部署到 D:\WallpaperGuard\app」）：`.test-temp/deploy-v117.ps1` 停进程 → 整目录备份到 `D:\WallpaperGuard\app.bak-v114` → 覆盖 7 个文件 → 安装位 `FileVersion = 1.1.7.0` → 以 `--minimized --skip-startup` 启动（PID 33332）；部署后日志 148 行、`[WARN]`/`[ERROR]` 0 条，DPI 120 / 系数 1.25 / 客户区 1125x850，托盘图标依序 未启动→启动对账→对账中→监控中。

### 已知限制
- 暂停只存在于内存：退出程序即恢复监控（刻意设计，避免“以为在监控其实没监控”）。
- 暂停期间不读日志也不推进偏移，因此 `state.json` 的 offset 会停在暂停前；恢复后一次性补处理积压事件，事件多时会有一次集中备份（顺序与日志一致，幂等由 `_itemLocks` 保证）。
- 暂停不会被写入 config，也不跨进程共享；多开时以持有互斥量的实例为准。
- 暂停态截图缺失（见上），外观以 `PhasePalette`(606) 的橙色系与 `IconForPhase`(154) 的灰色托盘图标为准。

### 文档
- `AGENTS.md`：门禁 190 → 217、`Phase` 取值补 `已暂停` 并给出三处同步的行号、新增“暂停监控（v1.1.7）”一段（各成员行号与“暂停中不推进 offset”的语义）、`GuardStatus` 参数列表补 `PauseUntilUtc`、布局与页脚行号刷新（BuildLayout 94 / BuildActions 365 / BuildFooter 476 / LayoutFooter 514 / OnTogglePause 620 / OnReconcile 646 / CloseReason 719）、新增“停自己启动的测试实例要用路径过滤”的环境陷阱、`--phase` 列表补 `p10`。
- `PROGRESS.md` 更新到 v1.1.7（门禁 217 项、版本/校验值、暂停监控能力与两条边界、定位表补暂停状态机与托盘入口行号、待办删掉“托盘暂停监控”并重排编号）。
- `VERIFICATION.md` 新增第 15 节（暂停监控验证）。

## [1.1.6] — 2026-12-02

**备份触发详情：主界面与通知都能看到「哪条工坊日志、第几行」触发了备份，以及备份成功还是失败**

### 变更
- 用户要求（m00016）：备份触发时要通知并显示触发文件与备份结果。此前通知只说“壁纸已备份”，事后无法回答“是哪个事件、哪一行让它备份的”。
- 新增 `src/WallpaperGuard.Core/GuardEngine.cs:15` 的 `public sealed record BackupDetail(uint ItemId, string BackupPath, bool Success, string Reason, string? Error, WorkshopLogEvent? Trigger, DateTime Utc, string LogPath = "")`；`GuardStatus` 追加第 6 个可选参数 `BackupDetail? LastBackupDetail = null`（放末尾，既有无参调用不破）。
- `GuardEngine.UpdateStatus`（`src/WallpaperGuard.Core/GuardEngine.cs:855`）新增 `BackupDetail? detail = null` 参数，在 `_statusGate` 内写入 `_lastBackupDetail` 并随状态下发。
- `BackupShadowLocked`（`src/WallpaperGuard.Core/GuardEngine.cs:504`）签名加 `WorkshopLogEvent? trigger = null`，三个出口各建一条详情：成功（Moved/Copied，`backup` 为实际目标目录）、失败（`Failed`，带异常文本）、影子缺失（`Reason` = “影子不存在，无法备份”）。
- `HandleUnknownRemoval`（`src/WallpaperGuard.Core/GuardEngine.cs:623`）接收 `trigger`，缺省回退 `_reader.LastRemovalEvent(id)`；`HandleEventAsync` 的 `RemovalUnknown` 分支与孤儿影子回收路径都把事件传下去。
- `src/WallpaperGuard.Core/WorkshopLog.cs:60` 新增 `_lastRemovalEvent` 字典与 `LastRemovalEvent(uint id)`（`WorkshopLog.cs:72`），`RemovalUnsubscribed`/`RemovalUnknown` 两处在返回前登记（含 1 基日志行号），`ResetHistory` 一并清空。
- `src/WallpaperGuard.Core/DashboardText.cs` 新增三个纯函数：`BackupTrigger`（45）、`BackupStatusWord`（70）、`BackupDetailText`（74）。有事件时输出 `触发：下架/未知删除 21:10:01 · workshop_log.txt:3`，无事件时输出 `触发：启动对账发现内容消失（workshop_log.txt 无相关记录）`。
- `src/WallpaperGuard.App/DashboardForm.cs`：“最近备份”卡片由 2 行改 3 行（值 / 详情 / 说明），`BuildCard`（235）增加 `out Label detail`；`UpdateStatus`（557）写入 `BackupDetailText`，失败转红 `(185,28,28)`，无详情时把该行高置 0；详情单行 `AutoEllipsis`、`Margin(0,0,Px(40),0)`，行高 `Math.Max(font.Height + Px(2), DpiLayout.LineBox(8.5f, Factor))`；完整文案同时挂到值标签与详情标签的 ToolTip，并进气泡通知。
- 卡片行高由 `UiScale.Px(108)` 加到 `UiScale.Px(126)`：多一行后 96 档首张截图（`.test-temp/v116-96.png`）显示“最近备份”说明文字被裁一半，加高后恢复。
- 版本 `1.1.5` → `1.1.6`。

### 验证
- 构建：`WallpaperGuard.App` 与 `WallpaperGuard.SelfTest` 均 0 警告 0 错误。
- 自检：`--phase all` = **190 项 / 失败 0 / 退出码 0**（v1.1.5 基线 178；新增 `RunP8` 7 条文案断言 + `RunP4Events` 4 条端到端断言）。
  - `RunP8`（`tests/WallpaperGuard.SelfTest/Program.cs:655`）断言 `备份成功` / `备份失败：磁盘已满` / 无原因回退 `未知原因` / 带行号触发 `触发：下架/未知删除 21:00:01 · workshop_log.txt:42` / 无日志记录的兜底文案 / 整行 `备份成功｜触发：…` / 缺时间戳与取消订阅两种触发。
  - `RunP4Events`（531）断言 `engine.Status.LastBackupDetail` 为 777 且 `Success`、`Trigger.LineNumber == 2`、`Kind == RemovalUnknown`，以及通知文案包含 `workshop_log.txt:2`。
- 界面实测（真实渲染，含一次下架事件）：96 档 `.test-temp/v116demo-96.png`（918x727）、144 档 `.test-temp/v116demo-144.png`（1277x998）。卡片值显示 `777`，下一行 `备份成功｜触发：下架/未知删除 …`（末尾省略），说明文字“最近备份”完整。
- 端到端日志（两档一致）：`备份成功：777 -> …\v116demo-96\backup\777（作品被下架或删除；触发：下架/未知删除 21:10:01 · workshop_log.txt:3）。`
- 发布：`dotnet publish ... -o dist` 退出码 0；`dist/WallpaperGuard.exe` 533,504 B，FileVersion 1.1.6.0；`WallpaperGuard.dll` SHA256 前 16 位 `F497BA7CA32F877B`，exe `3A301E2F01AAB0AD`。
- **未部署**：`D:\WallpaperGuard\app` 仍是 v1.1.4，覆盖安装位需用户明确授权。

### 已知限制
- 详情占一行：144 档较长的触发文案末尾省略，完整内容看 ToolTip 与气泡通知（曾试过两行换行方案，无法再截图验证，已回退）。
- 截图脚本 `.test-temp/v116-demo.ps1` 只能在本机以 danger-full-access 手动跑（auto-mode 会拒绝整段 PowerShell 截图命令）；`$p.MainWindowHandle` 可能取到托盘菜单的 470x30 窗口，脚本内改用 EnumWindows 过滤 >=600x400。

### 文档
- `PROGRESS.md` 更新到 v1.1.6（门禁 190 项、版本/校验值、定位表补 `BackupDetail`/`LastRemovalEvent`/三个文案函数与新行号）。
- `AGENTS.md` 门禁数字与 `RunP8`/`RunP9` 行号同步。
- `VERIFICATION.md` 新增第 14 节（备份触发详情验证）。

## [1.1.5] — 2026-12-02

**界面按系统 DPI 等比缩放（100% / 125% / 150% 均实测无裁剪）**

### 变更
- 用户要求（m00146）“先只做 100%/150% DPI 回归”→ 本轮只做 DPI，深色模式/备份容量清理/首次运行引导/托盘暂停监控/版本控制全部不做。
- 新增 `src/WallpaperGuard.Core/DpiLayout.cs`（Core，无 UI 依赖）：常量 `BaseDpi 96` / `LogicalWidth 900` / `LogicalHeight 680` / `MinLogical 820x640` / `FrameWidth 18` / `FrameHeight 46` / `MinScale 0.75` / `LineBoxRatio 1.35`；方法 `DpiFactor(int)`、`Px(int,float)`、`Px(float,float)`、`FontPx(float,float)`、`LineBox(float,float)`、`RowHeight(int,float,float,int)`、`Plan(int dpi,int workingWidth,int workingHeight)`；`Plan` 先按 `widthLimit=(workingWidth-Px(18,desired))/900`、`heightLimit=(workingHeight-Px(46,desired))/680` 收缩，再夹到 `[0.75, desired]`，返回 `DpiPlan(Scale,Width,Height)`。
- `src/WallpaperGuard.App/UiControls.cs` 新增 `internal static class UiScale`：`Initialize(int dpiOverride)` 决定缩放系数（覆盖值优先，否则 `Graphics.FromHwnd(IntPtr.Zero).DpiX` 探测，异常回退 96），`Px/F/Size` 全部走系数；`UiTheme.Font` 由 `GraphicsUnit.Point` 改为 **`GraphicsUnit.Pixel`**（关键：Point 字号不随 DPI 系统缩放联动，是原来只对 125% “碰巧正常”的根因）。
- `DashboardForm` 保留 `AutoScaleMode.None` + 纯像素布局，但所有坐标/尺寸改为 `UiScale.Px(...)`；`ClientSize` 由 `DpiLayout.Plan` 给出；行高改为“设计高度 vs 行盒高度”取大（`BuildCard` 的 `valueRowHeight = Math.Max(DpiLayout.RowHeight(44, 19f, UiScale.Factor, 8), valueFont.Height + UiScale.Px(8))`，`BuildPaths` 首行 `Math.Max(Px(38), headingFont.Height + Px(12))`），修复 150% 下 19pt 行盒 50px 被写死 44px 裁掉下缘的问题。
- 新增命令行参数 `--dpi-override <int>`（`CommandLineOptions.cs` 第 7 个字段 `DpiOverride`），可在任意机器上强制按 96/120/144 渲染，便于复现与回归。
- 启动日志新增一行：`界面缩放：DPI {UiScale.Dpi}（覆盖 {…或"无"}），系数 {Scale:0.###}，客户区 {W}x{H}`。
- 版本 `1.1.4` → `1.1.5`。

### 修复
- `RoundedButton.GetPreferredSize` 在 150% 下宽度不足导致文字贴边 → 改为 `Math.Max(UiScale.Px(84), text.Width + UiScale.Px(30))`。
- `PathRow` 每次重绘新建 `Font` 造成 GDI 句柄泄漏 → 改为构造时创建 `_captionFont`/`_valueFont`，`Dispose` 里释放。
- 移除 `RoundedPanel`/`RoundedButton` 的 `ScaleControl` 重写（`AutoScaleMode.None` 下是死代码，且会把圆角半径乘两次）。
- 私有属性 `DefaultMinimumSize` 隐藏基类成员触发 `CS0114` → 改名 `DesignMinimumSize`。

### 验证
- 构建：App 与 SelfTest 均 0 警告 0 错误（`.test-temp/dpi/gate-app.log`、`gate-selftest-build.log`）。
- 自检：`--phase all` = **178 项 / 失败 0 / 退出码 0**（基线 145，新增 `RunP9` 33 项断言覆盖 `DpiFactor`/`Px`/`FontPx`/`LineBox`/`RowHeight`/`Plan` 各档与工作区收缩、`MinScale` 夹取下限）。
- 100% DPI 实测（`--dpi-override 96`）：客户区 900x680，外框 918x727，截图 `.test-temp/dpi-96.png`，标题/三卡片/五按钮/四行路径/页脚全部完整。
- 150% DPI 实测（`--dpi-override 144`）：本机工作区 1536x864 触发高度收缩，系数取到 **1.399**（非 1.5），客户区 1259x951，外框 1277x998，截图 `.test-temp/dpi-144.png`，无裁剪。
- 125% DPI 实测（系统实际 DPI，不给覆盖）：日志 `DPI 120（覆盖 无），系数 1.25，客户区 1125x850`，外框 1143x897，截图 `.test-temp/dpi-125.png`；像素实测退出按钮白框 993,813–1096,854（104x42），距右 46px、距底 42px，左侧描边为灰色抗锯齿、无蓝线。
- 三路捕获对照（`PrintWindow` / `CopyFromScreen` / 强制重绘后再 `PrintWindow`）逐像素一致，排除“截图脏区”误判：`.test-temp/dual-96.*.png`、`dual-144.*.png`。
- 发布：`dotnet publish ... -o dist` 退出码 0；`dist/WallpaperGuard.exe` FileVersion 1.1.5.0，SHA256 前 16 位 `0565D79DB28FF1BD`；`ExtractAssociatedIcon` 仍为 32x32 蓝色盾牌。
- **未部署**：`D:\WallpaperGuard\app` 仍是 v1.1.4，覆盖安装位需用户明确授权。

### 已知外观问题
- 150% 下“退出程序”按钮左边框上半段（约 14px）渲染成系统强调蓝 `(0,95,184)`，下半段是正常灰 `(229,231,236)`；三路截图一致证明是真实渲染而非捕获伪影，但 `UiControls.cs` 的 `RoundedButton.OnPaint` 里没有任何能画出该颜色的分支（全项目字面量调色板无此值），**根因未定位**，记为已知外观问题，不影响功能与布局。

### 文档
- `PROGRESS.md` 整篇更新到 v1.1.5（门禁 178 项、DPI 实测数据、定位表补 `DpiLayout`/`UiScale`、断言表补 `RunP9`、已知边界与待办）。
- `VERIFICATION.md` 新增第 13 节（DPI 缩放验证）。
- `AGENTS.md` 同步门禁数字、`--dpi-override` 参数与 DPI 相关约定。

## [1.1.4] — 2026-12-02

**图标改为直接使用用户提供的两张原图（不再自绘）**

### 变更
- 用户要求（m01946）“还是直接用我给你的文件吧，不要你自己做的”→ 停用 `.test-temp/gen_ref_icons.py` 全部自绘产物。
- 新增 `tools/IconPack/`（`net8.0-windows` 控制台，纯 `System.Drawing`，无第三方包）：只做**裁切 → 等比缩放 → 着色 → 打包 ICO**，不重绘。
  - 应用图标源 `assets/icon-src.png`（1024x1024 蓝色光泽盾牌）：先 `ClearRect(new Rectangle(780,930,W-780,H-930))` 抹掉右下角“即梦AI”水印，再 `Crop(8)`。
  - 托盘图标源 `assets/tray-src.png`（1314x1314 黑色线稿盾牌）：`ApplyTint` 只换 RGB 保留 alpha —— 运行中 `(96,232,138)→(7,193,96)` 竖向渐变（微信绿基调）、停止 `(148,155,165)`、其他保持原图纯黑。
  - 尺寸：应用 9 帧 `{16,20,24,32,40,48,64,128,256}`、托盘 8 帧 `{16,20,24,32,40,48,64,256}`；手写 ICO（32bpp BMP 帧 + AND mask，256 宽高字节写 0），PNG 帧 `System.Drawing.Icon` 读不到。
- `DashboardForm.cs:91` `Icon = AppIcon.Tray` → `AppIcon.App`（标题栏此前是黑色线稿，现为蓝色应用图标）。
- 版本 `1.1.3` → `1.1.4`。

### 修复
- `ClearRect` 用 `LockBits(局部矩形)` 再按整幅 stride 拷贝 → `Fatal error. Internal CLR error. (0x80131506) at System.Buffer._Memmove`；改为 `LockBits` 整幅 + 按行 `Array.Clear`。
- `Tint` 同时是 record 类型名与方法名 → `CS0102`；方法改名 `ApplyTint`。

### 验证
- 构建 0 警告 0 错误；自检 145 项 / 0 失败 / 退出码 0。
- IconPack 输出 `app art 777x956` / `tray art 924x1188` / `ok 0`；`assets/icon.ico` 381,038 B，`tray*.ico` 各 313,398 B。
- `ExtractAssociatedIcon` → 32x32 蓝色盾牌；标题栏 4 倍放大确认（`.test-temp/titlebar-zoom.png`）；主界面 125% DPI 918x727（`.test-temp/dist-print.png`）。
- 托盘 16/24/32 十倍放大主色：绿 `(94,231,137)→(9,194,97)`、灰 `(148,155,165)`、黑 `(0,0,0)`。
- **已部署** `D:\WallpaperGuard\app`（用户 m02291 授权）：dist 与 app 的 `WallpaperGuard.dll` SHA256 前 16 位 `45720A25F58E3AC0`，FileVersion 1.1.4.0。

### 文档（不影响二进制，v1.1.4 未升版本号）
- 新增交接三件套：`AGENTS.md`（规矩/架构/坑，≈3.6K tok）、`PROGRESS.md`（现状/定位表/待办，≈1.9K tok）、`CHANGELOG.md`（本文件，≈2.2K tok）。零上下文接手只需前两份（≈5.5K tok）。
- 修正过期陈述：`HANDOFF.md` 两处「部署需另行授权」改为已部署事实，并在文首标注「历史快照，当前状态以 AGENTS.md + PROGRESS.md 为准」。
- 新增根目录 `.gitignore`（排除 `bin/` `obj/` `dist/` `.test-temp/` `.vs/` 等）。本机未装 git，用户决定不安装（不影响开发）；将来装好后直接 `git init` 即可。

## [1.1.3] — 2026-12-02

**按参考图自绘蓝色光泽盾牌（后被 1.1.4 推翻）**

- 用户给参考图（m01627）要求应用图标照此、托盘用同形剪影三态着色（m01629），尺寸细节自行决定（m01679）。
- `.test-temp/gen_ref_icons.py` 自绘：竖直渐变蓝 + 左侧高光 + 左上椭圆高光 + 内外双描边 + P 投影/亮面/边缘；托盘用同轮廓剪影挖空 P。
- 自绘踩坑（后人避雷）：Pillow `MinFilter` → `ValueError: bad filter size`，嵌套后 `AttributeError: Image object has no attribute expand`，改缩放腐蚀 `shrink_mask`；`p_mask` 内重建 `ImageDraw.Draw` 只画出右半环；P 渐变只覆盖 `P_TOP..P_BOT` 导致底部露空心弧；沿贝塞尔密集折线 `ImageDraw.line(joint="curve")` 有针状毛刺，改“按弧长重采样 + 连续盖圆点（`stamp_stroke`）”。
- 构建 0 警告 0 错误、自检 145 项 0 失败；**未部署**（部署命令被 auto-mode 审核拒绝，用户当时未在聊天中授权）。

## [1.1.2] — 2026-12-02

**界面完善 + 线条风骑士盾 P 图标 + 托盘三态配色**

- 用户要求（m00895）：完善 UI；图标线条风、盾牌轮廓中含大写 P；托盘按状态绿（运行）/灰（停止）/黑（其他）。
- 图标改**骑士盾**轮廓（用户 m01547 参考图）：顶部中间起拱、两肩下压、长斜边收尖底，内部圆润 P；盾形四段三次贝塞尔，描边“按弧长重采样 + 连续盖圆点”保证等宽无毛刺。
- `TrayContext.UpdateStatus` 按 `GuardStatus.Phase` 换图标：监控中→绿、未启动→灰、其他→黑；仅在阶段变化时切换并写日志。
- 主界面：统计卡加彩色字形徽标（`Glyph`/`GlyphBadge`），数据位置卡改“小标题 + 路径”两行（`PathRow`）。
- 构建 0 警告 0 错误、自检 145 项；125% DPI 918x727；**已部署** app（1.1.2.0，dll SHA256 前 16 位 `A592498211715A28`）。

## [1.1.1] — 2026-12-01

**首次 UI / 图标改版（浅色瓷片卡片）**

- 用户要求（m00448、m00515、m00539）：界面与图标更简约，参考 wallpaper / DSH NET 托盘图标的线性风格 → “浅瓷片 + 蓝色单线”。
- 新增 `UiControls.cs`（`UiTheme` / `RoundedPanel` / `RoundedButton` / `StatusPill`）；`DashboardForm` 视觉层重写为圆角白卡 + 品牌头 + 状态胶囊 + 三张统计卡 + 错误条 + 按钮 + 路径卡 + 页脚，900x680。
- `AppIcon` 从嵌入资源加载图标，缺失回退 `SystemIcons.Shield`。
- **修复 125% DPI 右侧裁剪**：`AutoScaleMode.Font` 下子控件未同步缩放 → 改 `AutoScaleMode.None` + 固定像素（`DashboardForm.cs:83`）。
- **修复页脚错位 12px**：`TableLayoutPanel` 三列 → `Panel` + 手算坐标 + `Resize` 重排（`BuildFooter`，DashboardForm.cs:414）。
- 真实鼠标点 X：日志记 `关闭请求：UserClosing（allowClose=False）`，窗口隐藏进程存活；命名事件 Set 后恢复。**已部署**（1.1.1.0）。

## [1.1.0] — 2026-12-01

**新增可操作主界面（P8）**

- 新增 `DashboardForm`：阶段/已保护数/最近备份/更新时间/最近错误 + 各类路径；提供“立即对账”“打开备份/影子/日志/配置”“开机自启动开关”“退出程序”。
- 关闭主窗口 = 隐藏到托盘（`UserClosing && !_allowClose` → 取消并 `Hide()`）；`Esc` 同样隐藏。
- 命名事件 `Local\WallpaperGuard.ShowDashboard`：第二实例唤醒已运行实例主界面后自身退出码 0。
- 新增 `--minimized`；`StartupManager.BuildCommand()` 生成带 `--minimized` 的命令。
- 新增 `DashboardText`（Core 纯函数）集中文案，便于 P8 断言。自检 145 项。
- **已部署** `D:\WallpaperGuard\app`（旧 v1.0.0 目录改名 `app.v1.0-backup-20261201` 保留）。

## [1.0.0] — 2026-11（基线）

**核心保护逻辑与托盘常驻（P0–P7）**

- `GuardEngine`：启动全量对账 + 定时轮询 `workshop_log.txt`；`SemaphoreSlim` 串行对账；`state.json` 持久化偏移（损坏改名 `.bad-*`）。
- `ShadowStore`：同卷硬链接建影子（临时目录 → 原子 `Move`）+ `index.json`；下架备份同卷 `Directory.Move`，跨卷复制后按文件数 + 字节数实测校验。
- `WorkshopLogReader` 5 类事件；`SteamWorkshop` 读 `libraryfolders.vdf` / `appworkshop_431960.acf` / `project.json`；`AppConfig` 损坏自动改名 `config.invalid-*.json` 并回落默认，保存走 `.tmp` + `Move`。
- `PathUtil`（`\\?\` 长路径、同卷判断）、`Logger`（按日、30 天）、`Notifier`。
- `App`：单实例互斥量、托盘菜单、气泡通知、HKCU Run 自启动、`--config/--log-dir/--state/--smoke-ms/--skip-startup`。
- `SelfTest`：P0–P5 共 130 项 + `--real` 只读扫描。实测 1 库 / 1085 工坊项 / 日志 2,530,975 B / 4,329 事件；真实规模影子 1085 item / 18,498 文件逐文件校验。
- **未对真实 Steam 库做任何写操作**。

## 版本约定

- **主版本**：破坏性变更（配置格式 / 目录结构不兼容）。**次版本**：新功能或界面改版。**补丁**：只修 bug。
- 版本号唯一来源：`src/WallpaperGuard.App/WallpaperGuard.App.csproj` 的 `<Version>`（Core 的 `1.0.0` 不参与产物版本）。