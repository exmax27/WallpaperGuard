# WallpaperGuard PRD

> 版本：v1.1.8（开发依据；v1.1 增补主界面，v1.1.1 视觉改版，v1.1.2 界面完善与盾牌 P 图标，v1.1.3 蓝色光泽盾牌与托盘剪影图标，v1.1.4 改用用户提供的原图，v1.1.5 DPI 等比缩放，v1.1.6 备份触发详情，v1.1.7 暂停监控，v1.1.8 备份容量统计）
> 更新：2026-12-01
> 目标平台：Windows 10/11 x64，Steam + Wallpaper Engine
> 代码目录：本仓库 src/

## 1. 背景

Wallpaper Engine 的创意工坊壁纸保存在 Steam 工坊目录中。当壁纸作者删除作品、作品被举报下架、变为私有，或用户主动取消订阅时，Steam 可能删除本地工坊文件。Wallpaper Engine 官方说明其无法阻止 Steam 删除本地副本，用户只能自行备份。

当前用户使用火绒自定义防护拦截 Steam 删除，每次弹窗询问，再手动比对、移动文件，操作频繁且容易漏掉。

## 2. 目标

提供一个常驻托盘工具，在 Steam 删除 Wallpaper Engine 创意工坊壁纸时：

1. 自动区分“用户主动取消订阅”和“作品被删除/下架/私有化”；
2. 对后者自动把本地壁纸完整备份到 Wallpaper Engine 本地项目目录（可自定义）；
3. 对前者只清理保护副本，不备份；
4. 对创意工坊正常更新导致的文件迭代，不误判为删除，并刷新保护副本；
5. 不覆盖用户已有的同名本地项目；
6. 全程有日志、托盘提示，可人工追溯。

## 3. 非目标（v1 不做）

- 不替代火绒/杀毒软件，不拦截 Steam 进程写文件；
- 不修改 Steam 客户端或 Wallpaper Engine 程序；
- 不自动重新订阅、不自动上传、不自动发布；
- 不做云备份、不做压缩包；
- 不管理非 431960 的其他创意工坊 App；
- 不恢复已经被 Steam 删除且从未建立保护副本的壁纸；
- 不提供图形化配置编辑器：主界面只展示状态与执行操作，配置仍通过 config.json 编辑；
- 不做壁纸标题列表管理、缩略图预览。

## 4. 已实测确认的事实

### 4.1 本机路径

- Steam 根目录：D:\steam
- 创意工坊内容：D:\steam\steamapps\workshop\content\431960\<itemid>
- 工坊清单：D:\steam\steamapps\workshop\appworkshop_431960.acf
- 工坊日志：D:\steam\logs\workshop_log.txt
- 内容日志：D:\steam\logs\content_log.txt
- Wallpaper Engine 本地项目：D:\steam\steamapps\common\wallpaper_engine\projects\myprojects
- 库配置：D:\steam\steamapps\libraryfolders.vdf，另有 E:\SteamLibrary（当前为空）

### 4.2 数据规模（实测）

- 工坊内容目录共 1097 项 = 1085 个壁纸目录 + 12 个 0 字节 .temp_write_<hex> 文件；
- ACF 中 WorkshopItemsInstalled 与 WorkshopItemDetails 均为 1085 项；
- ACF SizeOnDisk 约 57,946,333,694 字节（约 57.9 GB）；
- myprojects 中已有 42 个以 itemid 命名的目录（用户手动搬入）。

### 4.3 日志判据（决定性）

workshop_log.txt 可以区分删除原因：

| 场景 | 日志特征 | 处理 |
|---|---|---|
| 用户主动取消订阅 | [AppID 431960] Unsubscribed from item <id>，随后 Detected workshop change : removing unsubscribed item <id> | 清理保护副本，不备份 |
| 作品被删除/下架/私有/访问被拒 | Get details for item <id> failed : Access Denied 或 File Not Found，随后 Detected workshop change : removing unknown item <id> | 备份 |
| 创意工坊正常更新 | Detected workshop change : changed cached item <id>, new manifest <...> | 刷新保护副本，不备份 |

补充事实：

- 日志中 removing unknown item 与 removing unsubscribed item 会混有其他 AppID，必须按最近的 [AppID 431960] 上下文过滤；
- 已核实近期被 removing unknown / removing unsubscribed 的 id 在磁盘上均已不存在，Steam 删除很快；
- ACF 本身不能区分“取消订阅”与“被下架”，只能作为当前已安装清单；
- content_log.txt 的更新提交表现为 135 updated, 0 moved, 0 deleted files，不是 removal。

## 5. 方案总览

采用“日志事件 + ACF 对账 + 硬链接影子副本”的组合，不依赖火绒拦截。

### 5.1 硬链接影子副本

- 对每个已安装工坊壁纸，在影子目录建立与工坊文件一一对应的硬链接；
- 硬链接与源文件共享数据块，不额外占用 57.9 GB 空间；
- Steam 删除源文件时，影子目录中的链接仍保留数据；
- 影子目录必须与工坊内容在同一磁盘卷（NTFS 硬链接限制）；
- 默认影子目录：D:\WallpaperGuard\shadow，可配置；
- 影子目录内每个壁纸一个 <itemid> 子目录，结构与工坊一致。

### 5.2 事件处理

常驻读取 workshop_log.txt 的新增内容：

1. removing unsubscribed item <id>：删除该 id 的影子副本；不备份；保留用户已存在的 myprojects 目录。
2. removing unknown item <id>：把该 id 的影子副本移动到备份目录；若影子不存在但工坊内容还在，先建影子再移动；若两边都不存在，记录错误并提示无法恢复。
3. changed cached item <id>：延迟若干秒（默认 10 秒）重建该 id 的影子副本，避免更新过程中链接到半成品文件。

### 5.3 启动对账

每次启动执行一次全量对账：

- 读取所有 Steam 库的 ACF 已安装清单与内容目录；
- 对 ACF 中存在、内容存在、但影子缺失的壁纸补建影子；
- 对 ACF 中 timeupdated 与影子记录不一致的壁纸重建影子；
- 对“影子存在但内容已消失”的壁纸，读取日志历史判断原因：
  - 取消订阅 → 清理影子；
  - 下架/未知 → 备份；
  - 无记录 → 保守备份（避免丢数据）。
- 对 ACF 中存在但内容已消失且无影子的壁纸，记录“无法恢复”。

首次运行需要为 1085 张壁纸建立影子，可能耗时数分钟；托盘显示进度。

### 5.4 备份规则

- 备份目标：<BackupRoot>\<itemid>，默认 BackupRoot 为 myprojects；
- 目标已存在：不覆盖；若目标文件数与字节数不少于影子，则清理影子；否则保留影子并在托盘提示人工确认；
- 同卷优先使用目录移动（瞬间完成）；跨卷或移动失败时改为复制，复制后校验文件数与总字节数，成功后再删除影子；
- 备份成功后记录原壁纸标题（读取 project.json）并提示。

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

字段说明：

- SteamPath：Steam 根目录，用于查找 logs\workshop_log.txt 与 steamapps\libraryfolders.vdf；
- AppId：固定 431960；
- ShadowRoot：影子目录，必须在工坊内容同一磁盘；
- BackupRoot：备份目录，可与影子不同磁盘；
- AutoStart：写入当前用户注册表 Run 项；
- Notify：是否显示托盘气泡；
- UpdateRefreshDelaySeconds：更新事件后延迟重建影子的秒数；
- PollSeconds：日志轮询间隔；
- DryRun：只记录不执行，用于演练；
- IgnoreItemIds：永不备份的 itemid 列表。

状态文件：%APPDATA%\WallpaperGuard\state.json（日志读取偏移、文件创建时间）。
日志文件：%APPDATA%\WallpaperGuard\logs\guard-yyyyMMdd.log，保留 30 天。

## 7. 主界面、托盘与运行

- 单实例运行；程序已运行时再次启动会唤醒已运行实例的主界面；
- 主界面（v1.1）：
  - 视觉（v1.1.1）：浅色瓷片卡片、圆角按钮/统计卡、状态胶囊；125% DPI 下内容完整不裁剪；
- 视觉（v1.1.2）：图标统一为线条风骑士盾轮廓（顶部起拱、两肩下压、尖底）+ 圆润大写字母 P（应用图标浅瓷片底、托盘图标透明底）；托盘图标按状态着色：绿色=监控中、灰色=未启动、黑色=其他；统计卡加彩色字形徽标，数据位置区改为“小标题 + 路径 + 打开”两行式；
- 视觉（v1.1.3/v1.1.4）：图标直接使用用户提供的两张 PNG 原图，不再自绘——应用/界面图标为蓝色光泽盾牌内嵌浅蓝渐变字母 P，打包时只裁掉右下角水印与留白；托盘图标为用户提供的黑色线稿盾牌剪影（描边盾 + 实心 P），整幅按状态着色：运行中微信绿渐变 (96,232,138→7,193,96)，已停止灰 (148,155,165)，其他保持原图黑 (17,24,39)；
  - 顶部阶段胶囊与受保护壁纸数量；
  - 最近备份、最近更新、最近错误三张卡片；
  - 暂停监控（v1.1.7）：主界面按钮 + 托盘 15/30/60 分钟与立即恢复，暂停期间不读工坊日志、到点自动恢复并补一次对账；新增阶段“已暂停”（胶囊橙色、托盘图标灰）；
  - 备份容量（v1.1.8）：“备份目录”行标题显示 `备份目录 · 备份 3 张 · 1.5 KB`，悬停给文件数与最大一张；托盘加只读备份摘要项；程序不代删备份，只提供入口（打开备份目录）；
  - 立即对账、暂停监控、打开备份目录/影子目录/日志/配置；
  - 开机自启动开关、最近对账结果、退出程序；
  - 手动双击启动显示主界面；开机自启动以 --minimized 仅驻留托盘；
  - 关闭窗口只隐藏到托盘，不停止保护；
- 托盘菜单：打开主界面、状态、备份摘要（只读，v1.1.8）、打开备份目录、打开影子目录、打开日志、打开配置、立即对账、暂停监控（15/30/60 分钟，v1.1.7）、立即恢复监控、退出；
- 双击托盘图标打开主界面；
- 启动时提示“已启动/正在建立影子”；
- 退出时停止日志监听，不删除影子。

## 8. 数据安全与异常

- 所有删除只针对影子目录内由本工具建立的 <itemid> 子目录；
- 不删除工坊内容、不删除 myprojects 已有目录；
- 影子重建使用临时目录，构建成功后再替换旧影子，构建失败保留旧影子；
- 备份目标已存在时绝不覆盖；
- 跨卷复制先写临时目录，校验通过后改名为最终目录；
- 日志文件被截断/轮换时自动重置偏移，并通过启动对账兜底；
- 所有异常写入日志并尽量以托盘提示告知，不静默丢数据。

## 9. v1 范围

### 做

- 日志监听与三类事件识别；
- 硬链接影子建立、刷新、清理；
- 下架/未知删除的自动备份；
- 启动全量对账；
- 主界面、托盘、配置、日志、自启动、单实例；
- 备份目录、影子目录可配置；
- 自检与真实数据只读扫描工具。

### 不做（v1.1 候选）

- 跨磁盘影子（自动在内容所在卷建影子）；
- 多用户/多 Steam 账号区分；
- 备份压缩、版本保留；
- 图形化配置编辑器（主界面不承担配置编辑）；
- 壁纸预览/标题列表管理；
- 定时全量对账（v1 仅启动时 + 事件驱动）。

## 10. 验收标准

1. 首次运行后，1085 个工坊壁纸在影子目录均有对应 <itemid> 目录，文件数与字节数与源一致；
2. 模拟“取消订阅”日志：影子被删除，备份目录不新增；
3. 模拟“下架/未知”日志：影子被移动到备份目录，project.json 可读，源文件删除后备份仍可打开；
4. 模拟“更新”日志：延迟后影子重建，文件内容为新版本；
5. 启动对账能补建缺失影子、清理取消订阅残留、备份下架残留；
6. 目标目录已存在时不覆盖；
7. 程序退出/重启后日志偏移正确，不重复备份、不漏事件；
8. 全程日志可追溯，托盘有成功/失败提示；
9. 自检全部通过；
10. 在真实 ACF/日志上只读扫描结果与实测规模一致；
11. 主界面可打开、显示状态并可对账；关闭窗口后程序继续驻留托盘；第二实例能唤醒主界面。

## 11. 风险与限制

- 硬链接依赖 NTFS 同卷；影子目录与工坊不同盘时 v1 会报错，不静默降级；
- Steam 在极短时间内删除文件时，若影子尚未建立，仍可能无法恢复；
- 首次建立 1085 张影子耗时较长，期间被删除的壁纸依赖事件监听即时补建；
- 日志格式随 Steam 更新可能变化，需要保留原始日志行以便排查；
- 火绒等安全软件可能拦截硬链接创建，需要将本工具加入信任；
- 用户手动移动/删除影子目录会造成保护缺口，启动对账会补建。

## 12. 待确认/默认决策

- v1 默认采用硬链接影子，不使用“仅靠火绒拦截”的方案；
- 默认影子目录 D:\WallpaperGuard\shadow；
- 默认备份目录沿用现有 myprojects；
- 默认开机自启开启，托盘提示开启；
- 若用户希望影子目录换盘，需要同时把工坊内容放到同一盘，或等待 v1.1 的跨盘影子。

## 13. 代码结构（计划）

- src\WallpaperGuard.Core：配置、日志、KeyValues/ACF 解析、影子、日志监听、对账引擎；
- src\WallpaperGuard.App：WinForms 托盘、通知、自启动、单实例；
- tests\WallpaperGuard.SelfTest：核心逻辑自检 + 真实数据只读扫描；
- README.md：构建、运行、配置、验收步骤。
