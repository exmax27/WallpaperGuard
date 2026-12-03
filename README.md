# WallpaperGuard

WallpaperGuard 是一个 Windows 托盘小工具：在后台盯着 Steam 创意工坊日志，为 Wallpaper Engine 已订阅壁纸建立**硬链接影子副本**；当壁纸被下架、Steam 未知删除或更新时，尽量保住原始文件，避免“订阅还在、文件没了”的不可恢复情况。

当前版本：**v1.1.8**（2026-12-02）

> 开发者/接手的 AI：请先读 [`AGENTS.md`](AGENTS.md) 与 [`PROGRESS.md`](PROGRESS.md)（约 7.4K token 即可开工），本文件是面向用户的使用说明。

---

## 1. 它做什么

- 为每个已安装的创意工坊壁纸，在影子目录建立与源文件一一对应的硬链接；
- 监听 workshop_log.txt，识别三类事件：
  - removing unsubscribed item <id>：取消订阅，删除影子，**不备份**；
  - removing unknown item <id>：下架或未知删除，把影子移动到备份目录；
  - changed cached item <id>：壁纸更新，延迟后重建影子；
- 启动时做一次全量对账：补建缺失影子、刷新版本变化的影子、清理取消订阅残留、备份下架残留；
- 图形化主界面：查看保护状态、最近备份（含**触发它的工坊日志事件与行号**、备份成功或失败）、**备份占用（张数 / 总大小 / 最大一张）**、最近错误与路径，手动对账、暂停监控、开关开机自启动；
- 简约视觉：浅色瓷片卡片；应用图标直接使用用户提供的蓝色光泽盾牌原图（内嵌浅蓝字母 P），托盘图标用用户提供的黑色线稿盾牌剪影并按状态着色（绿＝运行中渐变、灰＝已停止、黑＝其他）；
- 托盘常驻、单实例、可自启动、气泡通知、日志可追溯；
- 提供只读真实扫描工具，核对 ACF、内容目录与日志规模。

### 它不做什么

- 不自动重新订阅、不自动把壁纸重新应用到桌面；
- 不修改 Steam 工坊源文件；
- 不做跨磁盘影子。影子目录必须与工坊内容在**同一 NTFS 卷**；
- 不做图形化配置编辑器（主界面只展示状态与执行操作，配置仍编辑 config.json）、壁纸预览、备份压缩或多版本保留；
- 不保证在“首次影子建立完成前就被删除”的壁纸能够恢复。

---

## 2. 工作原理

Wallpaper Engine 的壁纸文件位于：

    <Steam>\steamapps\workshop\content\431960\<itemid>\

Steam 的下架/删除操作最终会删除这个目录。WallpaperGuard 在另一个目录（默认 D:\WallpaperGuard\shadow）为每个文件创建 **NTFS 硬链接**：

- 硬链接与源文件共享同一份数据块，**不额外占用几十 GB 空间**；
- Steam 删除源文件时，只要影子链接还在，数据就还在；
- 影子目录结构与工坊一致：shadow\<itemid>\...；
- 影子与工坊必须同卷，否则硬链接无法建立，程序会明确报错，不会静默降级为复制。

程序不依赖杀毒软件拦截，也不 hook Steam 进程；它只读 Steam 日志和 ACF，写自己的影子/备份目录。

---

## 3. 环境要求

- Windows 10/11 x64；
- **.NET 8 Desktop Runtime x64**（框架依赖发布版需要；若使用 self-contained 包则不需要）；
- Steam 已安装 Wallpaper Engine（AppID 431960）；
- 影子目录所在磁盘为 NTFS，且与工坊内容同卷；
- 当前用户对影子目录、备份目录有写权限。

---

## 4. 安装

1. 取得发布目录 dist（至少包含 WallpaperGuard.exe、WallpaperGuard.dll、WallpaperGuard.Core.dll、.deps.json、.runtimeconfig.json 等文件）。
2. 把**整个 dist 目录**复制到固定位置，例如 D:\Apps\WallpaperGuard。不要只复制 exe。
3. 双击 WallpaperGuard.exe。首次运行会在 %APPDATA%\WallpaperGuard\ 创建配置、日志和状态文件。
4. 若你的 Steam 不在 D:\steam，先退出程序，编辑 %APPDATA%\WallpaperGuard\config.json 里的 SteamPath、BackupRoot、ShadowRoot，再重新启动。

> 如果启动时提示 `Access to the path '...\WallpaperGuard\logs' is denied`，说明当前进程不能写 %APPDATA%。请把整个 dist 复制到普通用户目录后再运行，不要从沙箱、只读目录或受限工作区直接启动。

> 程序未做代码签名，Windows SmartScreen 可能提示“未知发布者”。确认文件来源后再运行。

---

## 5. 首次运行

1. 启动后出现主界面，托盘同时出现盾牌图标并提示“WallpaperGuard 已启动”。若由开机自启动拉起，则只驻留托盘。
2. 程序读取所有 Steam 库的 ACF 与内容目录，为缺失影子补建。
3. 首次有 1000+ 张壁纸时需要建立大量硬链接，**可能耗时数分钟**；期间托盘状态会显示对账/监控状态。
4. 建立完成后，影子目录中每个 <itemid> 子目录应与工坊源目录的文件数、字节数一致。
5. 默认开启自启动（HKCU\Software\Microsoft\Windows\CurrentVersion\Run，值名 WallpaperGuard）。不需要时把配置里的 AutoStart 改为 false 并重启程序，程序会删除该启动项。

> 如果影子目录与 Steam 不在同一磁盘，日志会出现“硬链接会失败/影子建立失败”。请把 ShadowRoot 改到与工坊内容相同的卷。

---

## 6. 配置

配置文件：%APPDATA%\WallpaperGuard\config.json（首次运行自动创建）。

    {
      "SteamPath": "D:\\steam",
      "AppId": 431960,
      "ShadowRoot": "D:\\WallpaperGuard\\shadow",
      "BackupRoot": "D:\\steam\\steamapps\\common\\wallpaper_engine\\projects\\myprojects",
      "AutoStart": true,
      "Notify": true,
      "UpdateRefreshDelaySeconds": 10,
      "PollSeconds": 2,
      "DryRun": false,
      "IgnoreItemIds": []
    }

| 字段 | 说明 |
|---|---|
| SteamPath | Steam 根目录，用于找 logs\workshop_log.txt 和 steamapps\libraryfolders.vdf |
| AppId | Wallpaper Engine 的 AppID，固定 431960 |
| ShadowRoot | 影子目录；**必须与工坊内容同卷**，默认 D:\WallpaperGuard\shadow |
| BackupRoot | 备份目录；可与影子不同盘，默认 Wallpaper Engine 的 myprojects |
| AutoStart | 是否写入当前用户启动项 |
| Notify | 是否显示托盘气泡；失败仍会写日志 |
| UpdateRefreshDelaySeconds | 收到更新事件后延迟多少秒重建影子，默认 10 秒，避开更新写一半 |
| PollSeconds | 日志轮询间隔，默认 2 秒 |
| DryRun | true 时只记录“将建立/刷新/备份”，不实际改动影子与备份；用于演练 |
| IgnoreItemIds | 永不处理/备份的 itemid 列表 |

修改配置后需要退出并重启程序生效。

### 多 Steam 库

程序会读取 libraryfolders.vdf，扫描所有库中的 ACF 和内容。但 v1 只有一个 ShadowRoot：只有与 ShadowRoot 同卷的库能成功建立硬链接；其他卷上的壁纸会在日志中报错。跨卷影子是 v1.1 候选功能。

---

## 7. 主界面与托盘

### 主界面

v1.1.0 起提供操作主界面；v1.1.1 视觉改为浅色瓷片 + 线性图标，v1.1.2 给统计卡加了彩色字形徽标，v1.1.3/v1.1.4 图标改为用户提供的两张原图——蓝色光泽盾牌（界面）与线稿剪影盾牌 P（托盘）：

- 手动双击 WallpaperGuard.exe 时主界面自动打开；开机自启动只驻留托盘，不弹窗；
- 顶部为品牌区（应用图标、名称、副标题、状态胶囊），显示当前阶段（监控中/对账中/有错误）；
- 三张统计卡显示受保护壁纸数量、最近备份文件、最近更新时间；错误条在出现错误时展开；“最近备份”卡第二行显示形如 `备份成功｜触发：下架/未知删除 21:10:01 · workshop_log.txt:3` 的详情（失败时变红并给出原因，完整文案见悬停提示与托盘气泡）；
- 按钮：**立即对账**、**暂停监控/恢复监控**、打开备份目录、打开影子目录、打开日志、打开配置；
- 数据路径卡里的“备份目录”行标题直接显示占用，例如 `备份目录 · 备份 3 张 · 1.5 KB`；鼠标悬停给出“共 N 个文件、占用多少、最大一张是哪个 id”的完整明细，点“打开”直接进目录清理；
- 底部可开关“开机自启动”，显示最近一次对账结果，并提供退出程序；
- 关闭窗口只是隐藏到托盘，程序继续保护；需要彻底退出时用托盘菜单或主界面“退出程序”；
- 程序已在运行时再次双击 exe，会唤醒已运行实例的主界面，而不是报错。

托盘菜单：

- **打开主界面**；
- **状态**：当前阶段、受保护数量、最近错误；
- 只读的 `备份：备份 3 张 · 1.5 KB`（不可点，悬停给完整明细）；
- **打开备份目录**；
- **打开影子目录**；
- **打开日志**；
- **打开配置**；
- **立即对账**（手动触发一次全量对账）；
- **暂停监控**（15 / 30 / 60 分钟，暂停中该子菜单显示剩余时间；暂停期间不读工坊日志、不推进日志偏移，事件留到恢复后补处理）；
- **立即恢复监控**（仅暂停时可用，恢复后自动补一次全量对账）；
- **退出**。

托盘图标会随状态变色：**绿色（微信绿渐变）**表示正在监控，**灰色**表示已停止（未启动）或已暂停，**黑色**表示对账中等其他阶段。图标形状始终是用户提供的线稿剪影盾牌内嵌字母 P（只做整幅着色，不改形），与其他状态文字一起表达当前情况；主界面与 exe 使用用户提供的蓝色光泽盾牌原图（仅裁掉水印与留白）。

双击托盘图标打开主界面。退出只停止监听，不删除影子；已建立的影子会保留。

---

## 8. 日志、状态与数据位置

| 内容 | 默认位置 |
|---|---|
| 配置 | %APPDATA%\WallpaperGuard\config.json |
| 日志 | %APPDATA%\WallpaperGuard\logs\guard-yyyyMMdd.log，保留 30 天 |
| 状态（日志偏移） | %APPDATA%\WallpaperGuard\state.json |
| 影子 | D:\WallpaperGuard\shadow\<itemid>\ |
| 备份 | ...\wallpaper_engine\projects\myprojects\<itemid>\ |

日志会记录：启动/退出、对账结果、影子建立/刷新、备份、清理、“无法恢复”等。日志写入失败不会阻断保护逻辑，但此时你只能从托盘状态判断运行情况。

状态文件损坏时，程序会把它改名为 .bad-<时间戳>，从头读取日志，不会中断保护。

---

## 9. 备份与恢复（含占用统计）

- **取消订阅**：删除影子，不写备份；用户在 myprojects 里已有的项目不会被碰。
- **下架/未知删除**：把整个影子目录移动到 BackupRoot\<itemid>，并在托盘气泡与主界面“最近备份”卡里同时给出结果（成功/失败）和触发它的那条日志（事件类型、时间、`workshop_log.txt` 行号，例如 `触发：下架/未知删除 21:10:01 · workshop_log.txt:3`）；找不到对应日志时显示“启动对账发现内容消失（无相关记录）”。
- **备份目标已存在**：不覆盖。程序会比较目标与影子的文件数/字节数：目标足够完整时清理影子；目标不完整时保留影子并在托盘提示人工确认。
- **启动对账发现内容已消失**：按日志历史判断；无记录时保守备份，避免误删唯一副本。
- **ACF 有记录、内容与影子都没有**：写“无法恢复”日志并在托盘提示。

**备份占用看哪里**：主界面数据路径卡的“备份目录”行标题、托盘菜单的只读备份项都会显示 `备份 3 张 · 1.5 KB`（悬停看文件数与最大一张）。占用由程序实时统计，只统计以作品 id 命名的子目录（`.copying-*` 等临时目录不算）。程序**不会替你删除备份**：确认某张不需要了，点“打开备份目录”，在资源管理器里删掉对应的 `<itemid>` 目录即可。

备份是完整的壁纸工程文件。需要时你可以手动把 <itemid> 目录拷回工坊内容目录，或用 Wallpaper Engine 打开其中的 project.json。本工具不会自动重新订阅或把壁纸重新设成桌面。

> 影子可能是已删除壁纸的**唯一数据副本**。在确认备份完整之前，不要手工删除影子目录。

---

## 10. 卸载

1. 托盘右键 → **退出**。
2. 把配置里的 AutoStart 改为 false，重启一次让程序删除启动项；或手动删除注册表值 HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WallpaperGuard。
3. 删除程序安装目录。
4. 按需处理数据：
   - 备份目录里的 <itemid> 是你想保留的壁纸，先转移；
   - 影子目录可以删除（源文件仍在时不会影响源文件；若源文件已删除，影子就是唯一副本，先备份）；
   - %APPDATA%\WallpaperGuard 可删除，里面是配置、日志和状态。

---

## 11. 常见问题

**Q：日志里大量“影子建立失败：Access is denied”**

程序没有目标目录写权限，或影子目录不在工坊同卷。检查 ShadowRoot、磁盘格式和当前用户权限。跨卷时硬链接必然失败，v1 不自动复制。

**Q：提示“无法恢复：<id> 既无内容也无影子”**

该壁纸在影子建立前就被删除，且备份目录也没有对应文件。程序无法凭空恢复。以后尽量让程序先完成首次影子建立。

**Q：首次运行很慢 / 托盘一直显示对账中**

1000+ 张壁纸要逐个建硬链接，属正常一次性开销。完成后后续只处理增量事件。

**Q：更新壁纸后影子还是旧文件**

更新事件有 UpdateRefreshDelaySeconds 延迟；等待延迟结束或点“立即对账”。若日志格式变化导致事件未识别，对账仍会按 ACF 的 timeupdated 刷新。

**Q：备份目录已存在同名 itemid**

程序不覆盖。完整则清理影子，不完整则保留影子并提示人工合并。

**Q：没有生成日志**

确认 %APPDATA%\WallpaperGuard\logs 可写；也检查是否用了自定义 --log-dir。程序启动失败时会弹窗提示。

**Q：Steam 没运行，还能保护吗**

能。启动对账基于 ACF 与内容目录；日志监听只在 Steam 写 workshop_log.txt 时收到即时事件。

---

## 12. 自检与验收

在源码目录执行：

    dotnet build -c Release
    dotnet run --project tests/WallpaperGuard.SelfTest -c Release

自检共 145 项，覆盖 P0-P5 与 P8：路径/日志/ACF、硬链接影子与备份、日志解析与偏移、对账五场景、引擎生命周期、主界面文本格式化，以及默认配置路径和通知断言。退出码 0 表示全部通过。完整构建、自检、真实规模与发布验证结果见 [VERIFICATION.md](VERIFICATION.md)。

真实数据**只读**扫描（不会写 Steam）：

    dotnet run --project tests/WallpaperGuard.SelfTest -c Release -- --real "D:\steam"

输出各库内容数、ACF 数、去重总数和日志事件统计，并与实测规模对照。

发布：

    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

验收步骤（对应 PRD 第 10 节）：

1. 首次运行后抽查影子文件数与字节数，并与源目录全量比对；
2. 临时环境模拟取消订阅：影子删除、备份不新增；
3. 模拟下架/未知删除：影子进入备份，project.json 可读；
4. 模拟更新：延迟后影子内容为新版本；
5. 重启后对账能补建、清理、备份；
6. 备份目标已存在时不覆盖；
7. 重启/追加日志后偏移正确，不重复备份、不漏事件；
8. 日志可追溯，托盘有成功/失败提示；
9. 自检退出码 0；
10. --real 输出与真实规模一致；
11. 主界面可打开、显示状态并可对账；100% / 125% / 150% DPI 下窗口内容完整不裁剪（字号与控件随系统缩放）；关闭后程序驻留托盘；第二实例能唤醒主界面。

---

## 13. 已知限制

- 硬链接仅支持 NTFS 同卷；ReFS/exFAT/网络盘不支持；
- 影子建立是逐个进行的，首次全量耗时取决于壁纸文件数量；
- Steam 在影子建立完成前删除文件时，仍可能无法恢复；
- 单个 ShadowRoot 无法覆盖多卷 Steam 库；
- 日志格式随 Steam 更新可能变化，未知行会保留在日志中便于排查；
- 无图形化配置编辑器：主界面不编辑配置，修改 SteamPath/ShadowRoot 等仍需编辑 config.json；
- 无自动恢复桌面壁纸、无备份压缩/版本保留。

---

## 14. 命令行参数（诊断用）

    WallpaperGuard.exe [--config <path>] [--log-dir <path>] [--state <path>]
                       [--smoke-ms <毫秒>] [--minimized] [--skip-startup]

- --config：使用指定配置文件；
- --log-dir：指定日志目录；
- --state：指定状态文件；
- --smoke-ms：运行指定毫秒后自动退出，用于冒烟测试；
- --minimized：启动时不显示主界面，只驻留托盘（自启动项默认使用）；
- --skip-startup：不修改真实自启动注册表，测试隔离用。

正常使用不需要这些参数。
