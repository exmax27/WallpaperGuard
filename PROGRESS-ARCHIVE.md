# PROGRESS-ARCHIVE.md — 历史门禁与交接流水（从 PROGRESS.md 拆出）

> **不是当前状态**。当前门禁用 `PROGRESS.md` 第 3 节（只保留最近一版 v1.1.27 的 7 行）。
> 这里放 v1.1.25 及以前每一次门禁实跑的明细（自检项数怎么涨的、每版 publish/部署/截图/冒烟的实测值、
> 以及从 v1.1.7 到 v1.1.25 的逐版数字）。只有要回答「某版的数字哪来的 / 某一项当时怎么验的」时才读。

## 历史门禁明细（v1.1.25 → v1.1.7，新的在上）

| 门禁 | 结果 |
|---|---|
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
