# PERF-HISTORY.md — 性能优化的历史执行记录（从 PROGRESS.md 拆出）

> **本文件只放历史证据，不是当前状态**。当前状态看 `PROGRESS.md`，规矩看 `AGENTS.md`。
> 拆分原因：这些报告合计 531 行、占 `PROGRESS.md` 的 63%，但只在「某条优化当时为什么这么做、实测多少」时才需要读；
> 平时查进度、改代码都不必翻它。
>
> 阅读顺序：先看本文件顶部这一节「结论速览」，再按需跳到对应轮次。

## 结论速览（全部已完成，无待办）

| 轮次 | 版本 | 做了什么 | 关键实测 |
|---|---|---|---|
| 阶段一（只读审查） | — | 三维度审查（资源占用 / 数据库 / IO 网络），确认 25 项 + 疑似 3 项 + 未知 3 项，去重 20 条独立问题 | 基线 1085 张影子 / 18,498 文件 / 54 GB；空转 CPU 0.078 %、对账尾 1852.53 ms |
| 阶段二 · 高危 | v1.1.18 | 空转不写 state.json、日志无变化不开句柄、`UpdateStatus` 不枚举影子根、体检移出启动路径 | 空转 CPU 0.078 % → **0**；`state.json` 零写入；对账尾 **1852.53 → 45.27 ms** |
| 阶段二 · 第三轮 | v1.1.19 | `index.json` 批量落盘、枚举一次取 `FileInfo`、`Build` 少建目录 | 300 张连建影子 **2433.1 → 907.9 ms**、索引写入 200 → 2 次 |
| 中危收口 · 第四轮 | v1.1.20 | 备份成功后增量累加、`HasAnyFile`、清理统计脱 UI 线程、`UpdateStatus` 脏检查、`Logger` 可释放 | 自检 483 → 502；常驻写句柄实测后**回退**（会让别人读不到日志） |
| 第八步 · 第五轮 | v1.1.21 | 单实例 `Global\` + 回退 `Local\` | 第二个实例退出码 0、不建日志 |
| 复核 · 第六轮 | v1.1.21 部署位 | 只读复跑，验证 4 条高危确实消掉 | 空转 600 s CPU **0.0156 s**、`state.json` 零写入、对账尾 **32.95 ms** |

> 上表数字的逐条证据（命令、探针、口径修正）在下面各轮记录里；**口径修正不要删**——它们是「当时的结论后来被修正」的痕迹。

---
## 阶段一 · 优化报告：三维度只读审查（2026-12-05）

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

## 阶段二 · 高危优化执行记录（2026-12-05）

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

## 阶段二 · 第三轮执行记录（2026-12-05）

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

## 中危收口 · 第四轮执行记录（2026-12-05，v1.1.20）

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

## 第八步 · 第五轮执行记录（2026-12-05，v1.1.21）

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

## 复核 · 第六轮执行记录（2026-12-05，v1.1.21 部署位实测）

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
## 历史 · 阶段一 首轮报告（全量 / 整个项目，2026-12-05）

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

