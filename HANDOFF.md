# HANDOFF.md — 部署 / 回滚手册与部署历史

> **本文件只管三件事**：怎么把新版本装到安装位、装坏了怎么回滚、以前每次部署的实测值。
> 状态看 `PROGRESS.md`，规矩与架构看 `AGENTS.md`，改动的理由看 `CHANGELOG.md`，复现证据看 `VERIFICATION.md`。
> 旧版这里曾有一份 v1.1.18 的全量快照（结构行号、验证命令、已知边界），内容已全部并入 `AGENTS.md` 与 `PROGRESS.md`，不再在此重复维护。

## 1. 一分钟接手

```bash
cd "D:/Work place/DSH/wallpaper"
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release          # 期望 0 警告 0 错误
dotnet exec tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all   # 期望 782 项 / 0 失败
Get-Process WallpaperGuard | Select-Object Id, Path                                # 安装位是否在跑、跑的是哪份
```

安装位现役：**v1.3.0.0**（`D:\WallpaperGuard\app`，2026-12-18 19:08 部署，用户 m00357「先部署吧」，脚本 `tools/deploy/deploy-app.ps1`；旧版 1.2.2.0 整份备份为 `app.bak-v122`，7 文件）。当前没有必须做的事。

## 2. 部署流程（唯一正确顺序）

> **前置条件**：必须先拿到用户在聊天里的明确「部署」授权。`ask_user_question` 里点选的选项**不算授权**，auto-mode 审核会拒。

1. **停旧实例**——循环 `$p.Kill(); $p.WaitForExit(5000)` 最多 6 次，别信 `Stop-Process -Force`（实测停完立刻还能看到旧 PID）。清零前绝不进入下一步。
2. **整份备份旧目录**：`D:\WallpaperGuard\app` → `app.bak-v<旧版本号去点>`（例如 1.1.25 → `app.bak-v1125`，1.2.0 → `app.bak-v120`，7 文件）。**不要只备份 exe**。
3. **整目录覆盖** `dist\` 的 7 个文件（exe / dll ×2 / pdb ×2 / deps.json / runtimeconfig.json），不要只换 exe。
4. **核对**：`FileVersion`、字节数（533,504 B）、图标 32x32（`ExtractAssociatedIcon`）、dll/Core 的 SHA256 前 16 位与 `dist` **逐位相同**。
5. **`--minimized` 重启**，等日志走完「WallpaperGuard 启动 → 界面缩放 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」。
6. **事后核对**：`%APPDATA%\WallpaperGuard\config.json` 的 SHA16 前后一致（真实配置没被碰）、`D:\WallpaperGuard\shadow` 子目录数前后一致、当日日志 `WARNERR` 只有已知的 `E:\SteamLibrary` 扫描不完整噪声。

现成脚本：**`tools/deploy/deploy-app.ps1`**（v1.2.0 起放进仓库并参数化——`.test-temp/` 下的临时脚本会被 auto-mode 判「未审计」直接拒）。用法：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/deploy/deploy-app.ps1 `
  -Target "D:\WallpaperGuard\app" -Backup "D:\WallpaperGuard\app.bak-v122" `
  -ExpectVersion 1.3.0.0 -ExpectBefore 1.2.2.0 -ExpectBytes 533504
```

固定输出 `APP_VERSION_BEFORE` / `BACKUP_OK` / `COPIED` / `NEW_VERSION` / `NEW_ICON` / 三个 `HASH …same=` / `CONFIG_SHA16_BEFORE|AFTER` / `SHADOW_DIRS_BEFORE|AFTER` / `RUN_PID` / `RUN_VERSION` / `WARNERR_TAIL60` / `DONE`；任何一步对不上就 throw 停下，不会半装。配套 `tools/deploy/restart-app.ps1` 只在部署后实例意外退出时用来按 `--minimized` 重新拉起（正常部署流程不需要它）；`tools/deploy/proc-check.ps1` 是只读自查（打印安装位进程 PID/路径/启动时间/内存 + HKCU Run 里的自启动命令），用于第 6 步事后核对。

**部署侧的坑**（其余环境坑见 `AGENTS.md` 第 8 节）：

- 脚本正文纯 ASCII 更稳；**含中文的 .ps1 必须前置 BOM**（`EF BB BF`），否则按 GBK 解析报 `ParserError`，且中文比较会假阴性。用 `edit` 工具改这种 .ps1 会丢 BOM，改完要用 Node 写回。
- 只读的哈希/列目录**不要提权跑 bash**（auto-mode 会以「读哈希无需 full-access」拒绝）；直接在 `run_code` 里用 Node `fs` + `crypto` 读。
- **卸载行为（v1.1.29 起）**：安装时写 `install-manifest.txt` 登记本程序装了哪些文件，卸载只删清单里登记的；用户自己放进安装目录的文件与子目录一律保留并在日志/结果窗里点名。卸载器自身挂 `cmd` 重试删除（每 2 秒一次、最多 60 次），删空后连带 `rd` 掉安装目录。
- publish 前先停 `bin` 里跑着的实例，否则 `MSB3027/MSB3021`；停测试实例用 `.test-temp/stop-test-instance.ps1`（按 `Path` 前缀过滤，别把安装位真实实例一起杀了）。

## 3. 回滚

把对应备份目录**整目录**复制回 `app` 即可（先停实例）：

| 想回到 | 复制这个目录 |
|---|---|
| 1.2.2.0 | `D:\WallpaperGuard\app.bak-v122`（部署 1.3.0 时生成） |
| 1.2.0.0 | `D:\WallpaperGuard\app.bak-v120`（部署 1.2.2 时生成） |
| 1.1.30.0 | `D:\WallpaperGuard\app.bak-v1130`（部署 1.2.0 时生成） |
| 1.1.29.0 | `D:\WallpaperGuard\app.bak-v1129`（7 文件） |
| 1.1.28.0 | `D:\WallpaperGuard\app.bak-v1128`（7 文件） |
| 1.1.27.0 | `D:\WallpaperGuard\app.bak-v1127`（7 文件） |
| 1.1.25.0 | `app.bak-v1125`（7 文件） |
| 1.1.24.0 | `app.bak-v1124` |
| 1.1.23.0 | `app.bak-v1123` |
| 1.1.22.0 | `app.bak-v1122` |
| 1.1.21.0 | `app.bak-v1121` |
| 1.1.19.0 | `app.bak-v1119` |
| 1.1.18.0 | `app.bak-v1118` |
| 1.1.17.0 | `app.bak-v1117` |
| 1.1.16.0 | `app.bak-v1116` |
| 1.1.15.0 | `app.bak-v1115` |
| 1.1.14.0 | `app.bak-v1114` |
| 1.1.13.0 | `app.bak-v1113` |
| 1.1.12.0 | `app.bak-v1112` |
| 1.1.11.0 | `app.bak-v1111` |
| 1.1.10.0 | `app.bak-v1110` |
| 1.1.9.0 | `app.bak-v119` |
| 1.1.8.0 | `app.bak-v118` |
| 1.1.7.0 | `app.bak-v117` |
| 1.1.4.0 | `app.bak-v114` |
| 1.0.0 | `app.v1.0-backup-20261201` |

**没有 `app.bak-v1120` / `app.bak-v1126`**：v1.1.20 与 v1.1.26 都从未部署（v1.1.26 出过安装包，改动并进了 v1.1.27）。

## 4. 部署历史（每次的实测值）

| 时间 | 版本 | 旧版备份 | PID | 关键实测 |
|---|---|---|---|---|
| 2026-12-18 19:08 | 1.3.0 | `app.bak-v122` | 19128 | exe `5C7FDE236CDC2D56` / dll `35236EEBBA8B2EBA` / Core `CD94D31C1AC8061B` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `FF450C07FD344B31`；影子 **1123 → 1123**；日志 8 行全是 INFO（启动 / DPI 120 系数 1.25 / 自启动已是当前命令 / 托盘图标 4 条），无 WARN / ERROR / 自愈 / 全量重建；未取得 96/144 DPI 截图（auto-mode 拒绝提权） |
| 2026-12-12 19:05 | 1.2.2 | `app.bak-v120` | 15372 | exe `C0C7238B4B661F66` / dll `518CEE15078DE4D9` / Core `64492BA24308B5AF` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `FF450C07FD344B31`；影子 **1120 → 1120**；日志 8 行全是 INFO（启动 / DPI 120 系数 1.25 / 自启动已是当前命令 / 托盘图标 4 条），**无 WARN / ERROR / 自愈 / 全量重建**；`.wallpaperguard-shadow` 归属标记由 `RestoreMarker` 在 19:05:51.887 自动补写（114 B） |
| 2026-12-12 15:41 | 1.2.0 | `app.bak-v1130` | 28864（部署脚本拉起的；15:42:33 退出后由 `tools/deploy/restart-app.ps1` 以 30992 重新拉起） | exe `40FFA212F3DB550B` / dll `4C3451475453B8C6` / Core `613B8C4847BECDFF` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `FF450C07FD344B31`；影子 1119 → 1119；日志走完 未启动→启动对账→对账中→监控中(绿)，WARN 只有已知 `E:\SteamLibrary` 扫描不完整噪声，ERROR 0；DPI 120 系数 1.25 客户区 1125x850；部署后独立复核索引 1119 条 0 不符 / 0 缺失 / 0 无记录 |
| 2026-12-10 23:02 | 1.1.30 | `app.bak-v1129` | 17040 | exe `C9170C15FFEFF7A5` / dll `CA42E88BD784AE79` / Core `D8DFD207033542C2` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `FF450C07FD344B31`；影子 1119 → 1119；日志走完 未启动→启动对账→对账中→监控中(绿)，WARNERR 尾 60 行 22 条（均为已知 `E:\SteamLibrary` 扫描不完整噪声 + 影子体检 stale 索引告警），ERROR 0；DPI 120 系数 1.25 客户区 1125x850 |
| 2026-12-07 22:22 | 1.1.29 | `app.bak-v1128` | 35392 | exe `F5734E452C2E7AE3` / dll `3745663103EA3949` / Core `CAF6A32910FB202F` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `22B4BDD7D5E0996B`；影子 1090 → 1090；日志走完 未启动→启动对账→对账中→监控中(绿)，WARNERR 尾 60 行 5 条（`E:\SteamLibrary` 噪声 + 跳过孤儿回收），ERROR 0；DPI 120 系数 1.25 客户区 1125x850 |
| 2026-12-07 20:51 | 1.1.28 | `app.bak-v1127` | 37800 | exe `CB997FE713355427` / dll `28018BE494DE6BE4` / Core `6E91DD613C3E3044` 与 dist 逐位相同（533,504 B，图标 32x32）；配置 SHA16 前后 `22B4BDD7D5E0996B`；影子 1090 → 1090；日志走完 未启动→启动对账→对账中→监控中(绿)，WARN 只有 `E:\SteamLibrary` 噪声、ERROR 0；界面 DPI 120 系数 1.25 客户区 1125x850 |
| 2026-12-07 18:25 | 1.1.27 | `app.bak-v1125` | 2156 | exe `511BE86D73AD4E1A` / dll `68DF79641793BB6C` / Core `DBB959E8EAE87146` 与 dist 逐位相同；配置 SHA16 前后 `22B4BDD7D5E0996B`；影子 1090 → 1090；日志只有 `E:\SteamLibrary` WARN |
| 2026-12-06 19:32 | 1.1.25 | `app.bak-v1124` | 45328 | dll `04666C2A27E53AFC` / Core `6F805104AB384A34`；日志 114 行、WARN 49（E:\SteamLibrary）、ERROR 0 |
| 2026-12-06 18:14 | 1.1.24 | `app.bak-v1123` | 37972 | dll `D5C6A7F26330F31A` / Core `5BA700D80ACC327A`；日志 46 行、WARN 3、ERROR 0 |
| 2026-12-06 11:59 | 1.1.23 | `app.bak-v1122` | 26140 | dll `59AE2A1D1ADEA0FC` / Core `CF7CBB00572D52B7`；WARN/ERROR 0 |
| 2026-12-05 23:20 | 1.1.22 | `app.bak-v1121` | 46960 | dll `4C9A6AE1CEBFCD65` / Core `117396FC13ECAC61`；用户双击 `deploy-1.1.22.cmd` 执行；WARN/ERROR 0 |
| 2026-12-05 19:31 | 1.1.21 | `app.bak-v1119` | 14728 | 旧实例 PID 11836；单实例改 `Global\` |
| 2026-12-05 18:27 | 1.1.19 | `app.bak-v1118` | 36248 | 停 PID 35076；配置哈希 `22B4BDD7D5E0996B`；WARN/ERROR 0 |
| 2026-12-05 18:13 | 1.1.18 | `app.bak-v1117` | 35076 | dll `A9E5494D3037C32B` / Core `04FCEDF86DD3C48D`；日志 22 行、WARN/ERROR 0；60 s 空转 CPU 增量 0 |
| 2026-12-05 12:20 | 1.1.17 | `app.bak-v1116` | 12624 | dll `83DFDD426DDE8C3A` / Core `58829663F26BF736`；停 PID 20524 |
| 2026-12-04 21:22 | 1.1.16 | `app.bak-v1115` | 38288 | dll `EBFAFE337EC7A92C` / Core `5AD509415220924E`；WARN/ERROR 0 |
| 2026-12-04 20:36 | 1.1.15 | `app.bak-v1114` | 33356 | dll `B512C0C66D123052` / Core `4A3DDA769E83E92C`；界面 1143x897 复核通过 |
| 2026-12-04 18:30 | 1.1.14 | `app.bak-v1113` | 31200 | dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA`；按钮带纯黑像素 0；托盘 16x20 顶满 |
| 2026-12-03 22:28 | 1.1.13 | `app.bak-v1112` | 38660 | dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169`；WARN/ERROR 0 |
| 2026-12-03 21:48 | 1.1.12 | `app.bak-v1111` | 36132 | dll `7FC9F88FE4E7EDF2` / Core `62CE11C16C9C6A7B`；部署后 UIA 复核「清理」rect=1188,619 84x36 |
| 2026-12-03 20:52 | 1.1.11 | `app.bak-v1110` | 18012 | dll `2322003689A076E2` / Core `FE8A1CAE6D553A7E`；日志第 129-135 行状态链完整 |
| 2026-12-03 20:02 | 1.1.10 | `app.bak-v119` | 20256 | dll `AA01B3AA0E1F9E01` / Core `D2E5609FF9A5A9F6`；日志 113 行、WARN/ERROR 0 |
| 2026-12-03 19:25 | 1.1.9 | `app.bak-v118` | 23636 | dll `807243C9BC1244D4` / Core `4259E93422E00F8E`；19:25:50「对账中 → 监控中」 |
| 2026-12-02 22:29 | 1.1.8 | `app.bak-v117` | 25208 | exe `88EECF8E8EDF74FC` / dll `0AA485C93AAE28D4`；日志 155 行、WARN/ERROR 0 |
| 2026-12-02 22:04 | 1.1.7 | `app.bak-v114`（1.1.4） | — | 日志 148 行、WARN/ERROR 0 |
| 2026-12-02 12:47 | 1.1.2 | — | — | 换骑士盾 P 图标后重新发布覆盖 |
| 2026-12-01 23:19 | 1.1.1 | — | — | 主界面 918x727 截图与关闭/唤醒测试通过 |
| 2026-12-01 22:18 | 1.1.0 | `app.v1.0-backup-20261201` | — | 首次把 dist 覆盖到安装位（原 v1.0.0 改名备份） |

- **v1.1.5 / v1.1.6 从未单独部署**，内容已包含在后继版本的二进制里。
- 自启动项当前为 `"D:\WallpaperGuard\app\WallpaperGuard.exe" --minimized`（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WallpaperGuard`）。
- 每版的逐条改动理由见 `CHANGELOG.md`；每版的自检项数与发布链实测见 `PROGRESS-ARCHIVE.md`。
