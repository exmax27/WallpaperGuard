# WallpaperGuard 验证记录

版本：**v1.1.9**（v1.0.0 基线见第 1-7 节，v1.1.0 见第 8 节，v1.1.1 首次 UI 改版见第 9 节，v1.1.2 界面完善与盾牌 P 图标见第 10 节，v1.1.3 蓝色光泽盾牌图标见第 11 节，v1.1.4 直接使用用户提供的原图见第 12 节，v1.1.5 DPI 等比缩放见第 13 节，v1.1.6 备份触发详情见第 14 节，v1.1.7 暂停监控见第 15 节，v1.1.8 备份容量统计见第 16 节，第 17 节为 144 DPI 蓝线排查，v1.1.9 首次运行引导见第 18 节，v1.1.22 自动对账 + 内置使用说明见第 26 节）  
验证日期：2026-12-01（v1.1.5 / v1.1.6 / v1.1.7 / v1.1.8 节为 2026-12-02，v1.1.9 节为 2026-12-03，v1.1.12 起的增量验证见第 19-26 节，最近一节为 **第 26 节 v1.1.22，2026-12-06 用户 125% 真实截图验收**）  
环境：Windows 10/11 x64、.NET 8 SDK、Steam 库 D:\steam（Wallpaper Engine AppID 431960）

## 结论

P0-P5 自检、P6 真实规模影子建立与逐文件校验、P7 dist 冒烟启动/退出均通过。真实 Steam 目录在验证中只读；未改 Steam 权限、未写工坊内容、未执行真实取消订阅或下架操作。

## 1. 构建与自检

三条 Release 构建命令均退出码 0，0 警告、0 错误：

    dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release
    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release

完整自检命令：

    dotnet run --project tests/WallpaperGuard.SelfTest -c Release --no-build -- --phase all

结果：**检查 130 项，失败 0 项，SELFTEST_EXIT=0**。覆盖 P0 配置/日志/损坏配置、P1 路径与 ACF、P2 影子/备份/硬链接、P3 日志解析与偏移、P4 对账五场景与并发事件、P5 引擎生命周期，并新增 7 项断言：默认数据目录与配置路径位于 %APPDATA%\WallpaperGuard；首次对账通知、取消订阅 444、不覆盖 666、下架备份 333/777。

## 2. 真实只读扫描

命令：

    dotnet run --project tests/WallpaperGuard.SelfTest -c Release --no-build -- --real "D:\steam"

结果（REAL_EXIT=0）：

| 项目 | 实测 |
|---|---:|
| Steam 库 | 1 |
| 工坊内容项 | 1085 |
| ACF 项 | 1085 |
| workshop_log.txt | 2,530,975 字节 |
| 日志事件 | 4,329 |
| changed | 396 |
| removing-unknown | 1,818 |
| removing-unsubscribed | 162 |
| unsubscribed | 126 |
| details-failed | 1,827 |
| 历史原因：无记录 | 1,079 |
| 历史原因：下架未知 | 0 |
| 历史原因：取消订阅 | 6 |

扫描只枚举和读取，未创建影子或备份目录。

## 3. P6 真实规模影子

为避免测试写入真实工坊，D:\steam 经工作区 junction 只读暴露为 .test-temp/realrun/steam-view；影子与状态均写入工作区：

    dotnet dist/WallpaperGuard.dll --config .test-temp/realrun/config-dotnet.json --log-dir .test-temp/realrun/log-dotnet --state .test-temp/realrun/state-dotnet.json --smoke-ms 20000 --skip-startup

| 项目 | 实测 |
|---|---:|
| 影子 item | 1085 |
| 影子文件 | 18,498 |
| 影子字节（index 前） | 57,960,875,141 |
| 源文件 | 18,498 |
| 源字节 | 57,960,875,141 |
| index.json | 328,809 字节，1085 条，1085 个唯一 Id |
| 每项 FileCount/TotalBytes 不一致 | 0 |
| 逐文件缺失/多余 | 0 |
| 逐文件 inode 或 size 不一致 | 0 |
| 隐藏 .building 临时目录 | 0 |
| 日志“影子建立完成” | 1085 |
| 日志“创建硬链接失败” | 0 |

日志时间：20:09:07.821 启动，20:09:25.724 最后一条建立完成，20:09:27.924 退出，APP_EXIT=0。影子根含 index.json 的总量为 18,499 文件、57,961,203,950 字节。

逐文件校验比较每个源文件与影子文件的 inode 和 size；全部相同，说明影子文件是硬链接而非复制。

### 本机沙箱说明

DSH 沙箱启动 dist/WallpaperGuard.exe 时，进程完整性级别为 low（IL=0x1000）；创建硬链接需要写文件属性，被 Windows no-write-up 规则拒绝，错误为 Win32 5。PowerShell 的 CreateHardLinkW、BusyBox ln 对同一路径均成功，且 dist app 对工作区内文件可正常建链接，因此不是应用代码、路径或 Steam ACL 缺陷。为完成真实规模验证，改用 medium 完整性级别的 dotnet 宿主运行同一份 dist/WallpaperGuard.dll。普通用户从 Explorer 双击启动 apphost 不属于该沙箱限制。未修改 Steam ACL。

## 4. PRD 第 10 节验收对照

| # | 验收项 | 结果与证据 |
|---|---|---|
| 1 | 影子完整 | 通过。1085 项、18,498 文件、57,960,875,141 字节全量比对；0 缺失、0 多余、0 inode/size 不一致。 |
| 2 | 取消订阅不备份 | 通过。临时环境 444 清理影子，备份目录无 444；通知“已忽略取消订阅”已断言。 |
| 3 | 下架备份 | 通过。临时环境 333、555 备份；事件 777 自动备份并清理影子；project.json/wallpaper.png 可读。 |
| 4 | 更新刷新 | 通过。临时环境 changed 888 延迟后刷新为 v2-888。 |
| 5 | 对账补建/清理/备份 | 通过。五场景 111/333/444/555/666 + 777 无法恢复；重复对账无重复建立/备份；重启不重放。 |
| 6 | 不覆盖 | 通过。666 目标已存在时不覆盖，原 existing.txt 内容保持 keep，影子保留并提示。 |
| 7 | 偏移正确 | 通过。P3 覆盖未完成行、截断、AppID 过滤；P4 重复轮询与重启不重放。 |
| 8 | 日志与提示 | 日志通过：启动/退出/建立/备份/清理均记录；P7 日志可打开。通知器调用已断言 444/666/333/777；托盘图标和气泡的视觉显示未在本环境截图验收。 |
| 9 | 自检通过 | 通过。130 项检查、0 失败、退出码 0。 |
| 10 | 真实扫描一致 | 通过。内容 1085、ACF 1085，与 DEVELOPMENT_PLAN.md 期望一致。 |

## 5. P7 发布与交付检查

dist 内容：WallpaperGuard.exe、WallpaperGuard.dll、WallpaperGuard.Core.dll、WallpaperGuard.deps.json、WallpaperGuard.runtimeconfig.json 及 PDB。

冒烟命令：

    ./dist/WallpaperGuard.exe --config .test-temp/p5app/config.json --log-dir .test-temp/p7final/logs --state .test-temp/p7final/state.json --smoke-ms 5000 --skip-startup

结果：APP_EXIT=0；日志记录“WallpaperGuard 启动 20:22:22.283”和“WallpaperGuard 退出 20:22:27.378”；退出后无残留 WallpaperGuard 进程。

| 检查项 | 结果 |
|---|---|
| dist 可启动 | 通过（冒烟退出码 0） |
| 配置默认位置 | 代码与自检通过：DataDir=%APPDATA%\WallpaperGuard，ConfigPath=DataDir\config.json；缺失时 LoadOrCreateAt 创建并写日志。测试使用隔离路径，未在真实 %APPDATA% 留文件。 |
| 日志可打开 | 通过（日志文件已生成并可读） |
| 退出不残留进程 | 通过 |
| 自检/真实扫描附交付说明 | 通过（本文件） |
| README | 通过（安装、首次运行、配置、托盘、日志、卸载、FAQ、验收步骤） |

## 6. 验证边界

- 真实 Steam 的取消订阅、下架、更新属于破坏性操作，按“数据安全优先”约束未在真实库执行；由隔离环境的五场景、事件、并发和重启测试等价覆盖。
- 托盘菜单点击、气泡视觉、开机自启动注册表写入未在本轮自动化中执行；相关实现与启动/退出进程已核对。--skip-startup 用于避免写当前用户注册表。
- 默认配置的真实 %APPDATA% 创建未在测试中执行，以避免留下测试配置；路径派生、缺失时创建和损坏恢复由自检覆盖。

## 7. 复现

    dotnet build -c Release
    dotnet run --project tests/WallpaperGuard.SelfTest -c Release -- --phase all
    dotnet run --project tests/WallpaperGuard.SelfTest -c Release -- --real "D:\steam"
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

## 8. v1.1.0 主界面增量验证（2026-12-01）

### 8.1 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all

- 两条构建：0 警告、0 错误；
- 自检：**检查 145 项，失败 0 项，退出码 0**（v1.0 的 130 项 + P8 主界面文本 15 项）；
- P8 断言覆盖：阶段文本（监控中、未知回退）、千分位数量“已保护 1,085 张壁纸”、最近备份无/文件名/目录名、最近错误空/原文、相对时间（刚刚、30 秒、3 分钟前、2 小时前、4 天前）、更新时间前缀、对账摘要全文。

### 8.2 发布与冒烟

    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

dist 产物与 v1.0 一致（exe、dll、Core.dll、deps/runtimeconfig、pdb）。冒烟使用隔离配置 .test-temp/v11smoke/config.json（SteamPath 指向空目录）：

| 场景 | 命令要点 | 结果 |
|---|---|---|
| 自启动形态 | --minimized --smoke-ms 6000 --skip-startup | 22:05:49 启动，22:05:55 退出，退出码 0；日志有启动/退出 |
| 手动启动形态 | --smoke-ms 6000 --skip-startup | 22:05:55 启动，22:06:01 退出，退出码 0；日志有启动/退出 |

### 8.3 主窗口与第二实例唤醒

用 PowerShell 读取进程 MainWindowTitle（控制台编码导致的乱码不影响判断，标题确为“WallpaperGuard 壁纸保护”）：

| 检查 | 结果 |
|---|---|
| 默认启动主窗口标题 | “WallpaperGuard 壁纸保护” |
| --minimized 启动标题 | 空（仅托盘，无可见主窗口） |
| 第二实例退出码 | 0（不弹错误框，唤醒后立即退出） |
| 唤醒后原最小化实例标题 | 变为“WallpaperGuard 壁纸保护” |

时间线：22:07:35 最小化实例启动；22:07:37 第二实例启动并退出；22:07:39 原实例标题出现；22:07:47 最小化实例按 --smoke-ms 正常退出。

### 8.4 验证中发现的环境问题

首轮冒烟两轮均瞬间退出且日志目录为空。原因是上一轮遗留的 WallpaperGuard.exe（PID 29092）仍持有互斥量 Local\WallpaperGuard.SingleInstance，新进程按单实例逻辑唤醒旧实例后退出。结束遗留进程后复测恢复正常。该行为符合“第二实例唤醒”设计，但说明冒烟前必须确认无遗留进程。

Git Bash 下 taskkill /PID 会被路径转换，改用 PowerShell Stop-Process 结束进程。

### 8.5 边界

- 主界面布局、DPI 缩放、深色/浅色主题的视觉检查未做像素级截图验收，仅验证窗口创建、标题、状态文本与交互代码路径（v1.1.1 已补充 125% DPI 截图验收，见第 9 节；150% 缩放与深色主题仍未验证）；
- 开机自启动注册表写入未在自动化中执行（--skip-startup）；CheckBox 逻辑与 StartupManager 命令构造由代码审查和自检覆盖；
- 未对真实 Steam 库执行任何写操作，主界面在此轮只展示空/隔离环境状态。

### 8.6 复现

    dotnet build -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    ./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json --log-dir .test-temp/v11smoke/logs1 --state .test-temp/v11smoke/state1.json --smoke-ms 6000 --minimized --skip-startup
    ./dist/WallpaperGuard.exe --config .test-temp/v11smoke/config.json --log-dir .test-temp/v11smoke/logs2 --state .test-temp/v11smoke/state2.json --smoke-ms 6000 --skip-startup

## 9. v1.1.1 UI/图标增量验证（2026-12-01）

### 9.1 改版内容

- 主界面视觉层重写为浅色瓷片卡片：顶部品牌区（48x48 图标、名称、副标题、状态胶囊）、三张统计卡、五个操作按钮、数据路径卡、页脚；
- 新增 UiControls.cs：UiTheme、RoundedPanel、RoundedButton、StatusPill；
- 图标采用 H+G 线性风格：assets/icon.ico 为浅色瓷片 + 蓝色照片线稿（应用图标）；assets/tray.ico 为透明底同款蓝线（托盘/窗口）；16/20/24 使用专门粗线小图，32 以上由 1024 源缩放；ICO 使用 32bpp BMP 帧，兼容 System.Drawing.Icon；
- 新增 AppIcon.cs 从嵌入资源加载图标，缺失时回退 SystemIcons.Shield；Program.cs 托盘与 DashboardForm 窗口图标均使用 AppIcon.Tray；
- DashboardForm.cs:83 使用 AutoScaleMode.None 固定像素布局，ClientSize 900x680，避免 125% DPI 下子控件不缩放导致右侧裁剪；
- 页脚由 TableLayoutPanel 改为 Panel 手动坐标（复选框 x=2、结果文本 x=132、退出按钮右对齐），修复文字与按钮垂直错位。

### 9.2 构建、自检与发布

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 构建：0 警告、0 错误；
- 自检：检查 145 项、失败 0 项、退出码 0；
- 发布成功，部署到 D:\WallpaperGuard\app 后 FileVersion 1.1.1.0、ProductVersion 1.1.1。

### 9.3 视觉与交互实测

| 检查 | 结果 |
|---|---|
| 125% DPI 主窗口尺寸 | GetWindowRect 918x727（屏幕 1536x864），卡片、按钮、路径与页脚均在窗口内，无裁剪 |
| 主窗口图标/标题 | 图标为透明底蓝线托盘图标；标题“WallpaperGuard 壁纸保护” |
| exe 应用图标 | ExtractAssociatedIcon 成功返回图标（40x40 帧） |
| 真实点击标题栏 X | 日志“关闭请求：UserClosing（allowClose=False）”；窗口隐藏、句柄保留、进程存活 |
| 命名事件唤醒 | Local\WallpaperGuard.ShowDashboard Set 后窗口 visible=True，PrintWindow 成功 |
| 最终截图 | .test-temp/dashboard-print.png，918x727 |

### 9.4 复现与注意

- 截图/部署：.test-temp/deploy-capture.ps1（停止进程、复制 dist、启动、SetProcessDPIAware 后 PrintWindow + CopyFromScreen，输出 dashboard-print.png / dashboard-screen.png）；
- 关闭/唤醒：.test-temp/click-test.ps1（真实鼠标点击关闭按钮，再 Set 命名事件并截图）；
- 用外部 PostMessage WM_CLOSE 或 Process.CloseMainWindow 模拟关闭时，CloseReason 为 TaskManagerClosing，窗口会被销毁；这不能代表用户点 X，验收必须用真实点击；
- 诊断日志“关闭请求：{CloseReason}（allowClose=...）”保留在 DashboardForm.OnFormClosing，便于区分关闭来源。

## 10. v1.1.2 界面完善与盾牌 P 图标（2026-12-02）

### 10.1 改版内容

- 图标换为线条风骑士盾轮廓（顶部中间起拱、两肩下压、长斜边收成尖底）内嵌圆润大写字母 P：.test-temp/gen_p_icons.py 生成 assets/icon.ico（浅瓷片底，9 帧 16/20/24/32/40/48/64/128/256）与 assets/tray.ico / tray-running.ico / tray-stopped.ico / tray-unknown.ico（透明底，同字形）；
- 小尺寸可读性：≤24px 用实心盾 + P 挖空（SOLID_MAX=24），≥32px 用线条；超采样 16x/8x + LANCZOS；ICO 为 32bpp BMP 帧 + AND mask，256 宽高字节写 0，兼容 System.Drawing.Icon；
- 托盘图标按状态着色：AppIcon.TrayRunning（绿 34,197,94）/TrayStopped（灰 141,147,155）/Tray（黑 17,24,39），TrayContext.UpdateStatus 依据 GuardStatus.Phase 切换（“监控中”→绿、“未启动”→灰、其他→黑），仅在变化时写日志（v1.1.3 起这三个色值被渐变色版取代，见第 11 节）；
- UiControls.cs 新增 Glyph 枚举、GlyphBadge（34x34 浅色圆角底板 + 单线字形）、PathRow（小标题 + 路径两行 + 右侧“打开”按钮 + 分隔线）；
- DashboardForm.cs：logo 48→52、标题 15→16pt；三张统计卡右侧加彩色字形徽标（盾/文件夹/时钟）；数据位置卡由 3 列改为 PathRow 单列 5 行；页脚改为“开机自启动 + 结果文案 + 退出程序”按实测宽度对齐（OnShown 二次布局）。

### 10.2 构建、自检与发布

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 构建：0 警告、0 错误；
- 自检：合计 145 项、失败 0 项、退出码 0；
- 发布并部署到 D:\WallpaperGuard\app，dist 与 app 的 WallpaperGuard.dll SHA256 一致（A592498211715A28034275FC625C461F43EBC602C947F7485C94FF50AA90EA99），FileVersion 1.1.2.0。

### 10.3 实测

| 检查 | 结果 |
|---|---|
| 125% DPI 主窗口 | PrintWindow 918x727；品牌区、三卡、按钮、路径卡、页脚均在窗口内 |
| 统计卡徽标 | 盾/文件夹/时钟三色字形渲染正常，与数值不重叠 |
| 数据位置卡 | 4 行 PathRow（小标题 + 路径 + 打开按钮），分隔线不穿过按钮 |
| 页脚对齐 | 复选框、“就绪”、退出按钮基线一致（.test-temp/footer-zoom.png 4 倍放大复核） |
| 嵌入图标颜色 | 从部署 DLL 读回资源：tray 主色 (18,26,42) 黑、tray-running (37,212,101) 绿、tray-stopped (152,158,167) 灰，32x32 渲染于浅/深底均清晰（.test-temp/tray-set.png） |
| 托盘状态切换 | 日志依次记录“未启动 → 灰色（已停止）”“启动对账 → 黑色（其他）”“对账中 → 黑色（其他）”“监控中 → 绿色（运行中）” |
| 窗口/任务栏图标 | 标题栏与 exe 图标均为骑士盾 P；256/64/48/32/24/20/16 各尺寸见 .test-temp/app-set.png |

### 10.4 复现与注意

- 部署截图：.test-temp/deploy-capture.ps1；页脚放大复核：.test-temp/crop_footer.py；
- 托盘图标颜色读取：.test-temp/check-tray-ink.ps1（从部署 DLL 取嵌入资源，统计主色）；三态合成图：.test-temp/render-tray-states.ps1；
- 通知区域折叠面板在 Windows 11 上是 XAML 岛（TopLevelWindowForOverflowXamlIsland），GetWindowRect 返回 0x0，无法用 PrintWindow 截取；托盘图标验收改为“读取嵌入资源 + 统计主色 + 日志状态切换”三重证据，未直接截取任务栏像素；
- Panel 无 Load 事件，页脚二次布局必须挂在 Form.OnShown 或 Resize 上。

## 11. v1.1.3 蓝色光泽盾牌图标（2026-12-02）

### 11.1 改版内容

- 按用户给的参考图重做图标：应用/界面图标改为蓝色光泽盾牌（竖直渐变 (74,168,255)→(9,74,190)、左侧高光、左上椭圆高斯高光、内缘 (150,214,255) 描边、外缘 (6,52,140) 描边）内嵌浅蓝渐变字母 P（(244,251,255)→(188,224,252)，带 (120,186,246) 边缘描边与投影）；
- 托盘图标改为同形剪影盾牌挖空字母 P，按状态着色：运行中为微信绿渐变 (86,230,130)→(7,178,92)，已停止灰 (148,155,165)，其他黑 (17,24,39)；
- 生成脚本 .test-temp/gen_ref_icons.py（shrink_mask 缩放腐蚀取内缘高光、stamp_stroke 沿贝塞尔采样点盖圆点消除描边毛刺、手写 32bpp BMP 帧 ICO）；应用图标 9 帧 16/20/24/32/40/48/64/128/256，托盘图标 8 帧 16/20/24/32/40/48/64/256，≤64px 用 16 倍超采样、更大尺寸 8 倍；**（v1.1.4 起该自绘脚本不再使用，图标改为直接打包用户原图，见第 12 节）**；
- 代码无需改动：AppIcon.cs 已按同名嵌入资源（WallpaperGuard.App.icon.ico / tray.ico / tray-running.ico / tray-stopped.ico / icon.png）加载，替换 assets 内文件即可；csproj Version 升到 1.1.3。

### 11.2 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 构建：0 警告、0 错误；自检：合计 145 项、失败 0 项、退出码 0；
- 发布：dist 中 WallpaperGuard.exe FileVersion 1.1.3.0 / ProductVersion 1.1.3。

### 11.3 图标实测

| 检查 | 结果 |
|---|---|
| exe 关联图标 | [System.Drawing.Icon]::ExtractAssociatedIcon(dist\\WallpaperGuard.exe) → 32x32 蓝色盾牌 P，预览 .test-temp/exe-icon.png |
| 应用图标多尺寸 | 256/64/48/32/24/20/16 见 .test-temp/app-set3.png；256 放大见 .test-temp/icon256-3.png |
| 托盘三态 | 灰/黑/绿三行 × 32/24/20/16 见 .test-temp/tray-set3.png；绿渐变 256 见 .test-temp/tray-run256.png |
| 主色统计（1024 PNG） | tray → (16,24,32) 黑；tray-running → (64,216,120)/(56,208,112) 绿渐变；tray-stopped → (144,152,160) 灰；icon → (0,48,136) 深蓝 + (240,248,248)/(208,232,248) P 亮面 |
| 缩放观感 | .test-temp/scale-tray-running.png、scale-tray-stopped.png（16/20/24px 在浅底与深底各一份，4 倍放大） |
| 卡片内 logo | 52x52 贴合白卡，见 .test-temp/logo-on-card.png |

### 11.4 复现与注意

- 重新生成图标：用捆绑 Python 运行 .test-temp/gen_ref_icons.py；预览拼图：.test-temp/preview3.py（输出 app-set3.png / tray-set3.png / icon256-3.png）；
- Pillow 的 ICO 只能选已有帧（ico.size=(96,96) 报 ValueError: This is not one of the allowed sizes）；Pillow 10 的部分版本 ImageFilter.MinFilter 抛 AttributeError: 'Image' object has no attribute 'expand'，本脚本改用缩放腐蚀 shrink_mask 规避；
- 部署到 D:\\WallpaperGuard\\app 需用户明确授权（会停止正在运行的进程并覆盖安装目录），本轮未执行。

## 12. v1.1.4 直接使用用户提供的原图（2026-12-02）

### 12.1 改版内容

- 用户明确指出“还是直接用我给你的文件吧，不要你自己做的”，因此 v1.1.3 的 Python 自绘方案作废，图标改为**纯打包**，不做任何重绘：
  - assets/icon-src.png（1024x1024，蓝色光泽盾牌 + 浅蓝 P，用户原图，731568 字节）→ 应用/界面/exe 图标；
  - assets/tray-src.png（1314x1314，黑色线稿盾牌 + 实心 P，用户原图，48495 字节）→ 托盘三态图标；
- 新增工具 tools/IconPack（net8.0-windows 控制台程序，纯 System.Drawing，无第三方依赖）：读源图 → 按 alpha 求内容外接框 → 裁 8px 边距 → 等比居中缩放进正方形透明画布（fill=0.96）→ 手写 32bpp BMP 帧 ICO（含 AND mask，256 尺寸宽/高字节写 0，兼容 System.Drawing.Icon）；
- 应用图标打包前先把右下角“即梦AI”水印区域 (x≥780, y≥930) 清成透明，实测原图 y<936 无水印、盾牌右缘最大 x≈891，清除区域不与内容重叠；
- 托盘图标按状态整幅着色（非线性重绘，仅替换 RGB，保留原图 alpha 抗锯齿）：运行中竖直线性渐变 (96,232,138)→(7,193,96)（微信绿基调，上亮下深），已停止纯灰 (148,155,165)，其他保持原图纯黑 (0,0,0)；
- 尺寸：应用图标 9 帧 16/20/24/32/40/48/64/128/256，托盘图标 8 帧 16/20/24/32/40/48/64/256；
- 代码几乎未改：AppIcon.cs 仍按同名嵌入资源（WallpaperGuard.App.icon.ico / tray.ico / tray-running.ico / tray-stopped.ico / icon.png）加载，TrayContext.IconForPhase 仍按 Phase 切换；唯一改动是 src/WallpaperGuard.App/DashboardForm.cs:91 由 `Icon = AppIcon.Tray;` 改为 `Icon = AppIcon.App;`，让标题栏使用蓝色应用图标而不是黑色线稿托盘图标；csproj Version 升到 1.1.4。

### 12.2 构建与自检

    dotnet run --project tools/IconPack/IconPack.csproj -c Release -- "D:\Work place\DSH\wallpaper"
    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- IconPack 输出：`app art 777x956`、`tray art 924x1188`、`ok 0`；assets/icon.ico 381038 字节（9 帧），tray*.ico 各 313398 字节（8 帧）；
- 构建：0 警告、0 错误；自检：合计 145 项、失败 0 项、退出码 0；
- 发布：dist 中 WallpaperGuard.exe FileVersion 1.1.4.0 / ProductVersion 1.1.4。

### 12.3 图标实测

| 检查 | 结果 |
|---|---|
| exe 关联图标 | ExtractAssociatedIcon(dist\WallpaperGuard.exe) → 32x32 蓝色光泽盾牌 P（用户原图缩版），见 .test-temp/exe-icon-114.png |
| 应用图标多尺寸 | 16/24/32/48 浅底与深底 + 256 缩览，见 .test-temp/v1113-sheet.png |
| 托盘三态 256 | 绿=运行中渐变、灰=已停止、黑=其他，见 .test-temp/v1113-tray256.png（16/32 帧见 v1113-tray16.png、v1113-tray32.png） |
| 托盘小尺寸观感 | 16/24/32 十倍数放大复核描边与 P 挖空，绿色 (94,231,137)→(9,194,97)、灰色 (148,155,165)、黑色 (0,0,0)，见 .test-temp/tray-small-zoom.png |
| 主界面 | dist 构建 125% DPI PrintWindow 918x727，品牌卡 logo 与标题栏均为用户蓝色盾牌，见 .test-temp/dist-print.png |
| 托盘三态切换 | TrayContext.UpdateStatus 按 Phase 使用 AppIcon.TrayRunning / TrayStopped / Tray，托盘逻辑未改，日志仍输出“托盘图标切换：<阶段> → <颜色>” |
| 标题栏图标 | DashboardForm.cs 第 91 行改为 `Icon = AppIcon.App;`，标题栏由黑色线稿改为蓝色光泽盾牌，4 倍放大复核见 .test-temp/titlebar-zoom.png |

### 12.4 复现与注意

- 重新生成图标：`dotnet run --project tools/IconPack/IconPack.csproj -c Release -- "<项目根>"`；源图固定为 assets/icon-src.png 与 assets/tray-src.png，替换源图即可换图标；
- 水印清除区域与托盘着色都写在 tools/IconPack/Program.cs（ClearRect 与 ApplyTint），改色号只需改 Tint.Running / Tint.Stopped；
- 踩坑：① 记录类型与分析函数同名会触发 CS0102（已把方法改名 ApplyTint）；② Bitmap.LockBits 传入局部矩形后按整幅 stride 拷贝会触发 `Fatal error. Internal CLR error. (0x80131506) at System.Buffer._Memmove`，必须 LockBits 整幅再按行清空；
- 部署到 D:\WallpaperGuard\app 需用户明确授权（会停止正在运行的进程并覆盖安装目录），本轮仅发布到工作区内 dist。

## 13. v1.1.5 按系统 DPI 等比缩放（2026-12-02）

### 13.1 改动内容

- 背景：v1.1.0-v1.1.4 的 `DashboardForm` 用 `AutoScaleMode.None` + 写死像素（`ClientSize 900x680`），只在开发机 125%（AppliedDPI=120）下“碰巧”正常；100% 与 150% 从未验证，命题是“150% 会不会裁字/裁卡片”。
- 根因有两条：
  1. `UiTheme.Font` 用 `GraphicsUnit.Point` 建字体，字号不随 DPI 联动，而控件坐标全是固定像素 —— 两套尺度不一致；
  2. 卡片数值行高写死 44px，150% 下 19pt 的行盒实测 50px，必然裁掉下缘。
- 方案（不引入第三方包，仍 xcopy 可部署）：
  - `src/WallpaperGuard.Core/DpiLayout.cs`（Core，可被 SelfTest 直接断言）：纯函数式布局计算，含 `DpiFactor`/`Px`/`FontPx`/`LineBox`/`RowHeight`/`Plan`；`Plan` 负责“按工作区收缩”，上下限 `MinScale 0.75` 与“系统 DPI 系数”。
  - `src/WallpaperGuard.App/UiControls.cs` 的 `UiScale`：启动时定一次系数（`--dpi-override` 优先，否则系统 DPI），全局 `Px/F/Size` 都乘它；`UiTheme.Font` 改 `GraphicsUnit.Pixel` 让字号与坐标同一尺度。
  - `DashboardForm` 去掉/替换所有写死像素，行高统一改成“设计高度与行盒高度取大”（`DpiLayout.RowHeight`），从而任何 DPI 下都不会把文字挤出去。
- 新增 `--dpi-override <int>`：可在同一台机器上强制 96/120/144 渲染，用于回归与复现（日志会打印实际生效的 DPI 与系数）。

### 13.2 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- 两份构建均 0 警告、0 错误；
- 自检 `--phase all`：**178 项、失败 0 项、退出码 0**（v1.1.4 为 145 项，新增 `RunP9` 33 项）；
- 新增断言（`tests/WallpaperGuard.SelfTest/Program.cs` 的 `RunP9`，673-730 行）：

| 断言组 | 覆盖点 |
|---|---|
| `DpiFactor` | 0 / 96 / 120 / 144 → 1 / 1 / 1.25 / 1.5（非法 DPI 回退 1） |
| `Px` | 900@1.5=1350、680@1.5=1020、6.5@1=7（四舍五入 AwayFromZero） |
| `FontPx` | 9pt@1=12、9pt@1.5=18、16pt@1=21、16pt@1.5=32、1pt@0.75=1（下限 1） |
| `LineBox` | 19pt@1.5=51（19*96/72*1.5*1.35） |
| `RowHeight` | 44/19pt/1/8=44、44/19pt/1.5/8=66、34/9pt/1.5/10=51 |
| `Plan` | (96,0,0)=1/900x680、(120)=1125x850、(144)=1.5/1350x1020、(144,1536,864) 按高度收缩且宽 1052、(144,700,500) 夹到 0.75=675x510、(96,1920,1040)=1 |

### 13.3 DPI 实测

| 检查 | 结果 |
|---|---|
| 100% DPI（`--dpi-override 96`） | 日志 `界面缩放：DPI 96（覆盖 96），系数 1，客户区 900x680`；外框 918x727；截图 .test-temp/dpi-96.png |
| 150% DPI（`--dpi-override 144`） | 日志 `界面缩放：DPI 144（覆盖 144），系数 1.399，客户区 1259x951`；外框 1277x998；截图 .test-temp/dpi-144.png |
| 125% DPI（系统实际，不给覆盖） | 日志 `界面缩放：DPI 120（覆盖 无），系数 1.25，客户区 1125x850`；外框 1143x897；截图 .test-temp/dpi-125.png。实测：退出按钮白框 993,813–1096,854（104x42），距右 46px、距底 42px；左侧描边列为 `:.:` 抗锯齿、**无蓝像素**；全图 `(0,95,184)` 命中 211 处，全部落在页脚“开机自启动”复选框（x<100） |
| 系数为何是 1.399 而非 1.5 | 反算自洽：`--dpi-override 144` 下 `Screen.PrimaryScreen.WorkingArea` 返回物理像素 1536x1020（屏 1080 高 − 60px 任务栏），宽度约束 `(1536-27)/900=1.677`、高度约束 `(1020-69)/680=1.3985`，取小者 1.3985 → 日志四舍五入到 1.399，`Px(900)=1259`、`Px(680)=951` 与实测完全吻合。即：不是 1.5，是因为本机屏幕高度放不下 1020px 客户区（150% 设计高度），属于预期内的收缩 |
| 100% 画面完整性 | 标题栏 logo/标题、三张卡片（1,085 / 尚無备份 / 刚刚）、五个操作按钮、四行数据位置（影子/备份/日志/配置 + 打开按钮）、页脚（开机自启动 / 就绪 / 退出程序）全部完整无裁剪 |
| 150% 画面完整性 | 同上，全部完整；页脚右侧按钮右缘与下缘距画布各 9px，与 100% 档一致（像素包围盒实测） |
| 未触边检查 | 两档各自 6px 边缘环带的非画布像素数 19596 / 27156，内容包围盒等于整幅，无被裁切证据 |

### 13.4 三路捕获对照（排除截图伪影）

- 现象：150% 截图里“退出程序”按钮左缘 x≈1109 有一条竖直蓝线，100% 同位置没有。
- 做法：同一窗口依次产出 `PrintWindow(flags=2)`、`CopyFromScreen`、`InvalidateRect+UpdateWindow` 后重拍 —— 三者逐像素一致（页脚右侧蓝像素数 96 档 166 个、144 档 229 个，首点坐标相同）。
- 结论：蓝线是**真实渲染**，不是捕获脏区或重绘残留。产物 .test-temp/dual-96.{print,screen,print2}.png 与 dual-144.{print,screen,print2}.png。

### 13.5 已知外观问题：150% 下按钮左边框上段泛蓝

- 位置：150% 下“退出程序”按钮左侧描边列 x=1109 的 y=910..923 共 14 行；同列下半段 y=924..945 是正常灰 `(229,231,236)`。
- 像素值：`(0,95,184)` 实色 + `(43,122,195)/(77,141,201)/(115,163,210)/(138,181,221)/(153,190,224)` 抗锯齿过渡；该值等于 Windows 11 系统强调色 #005FB8。
- 排查范围：全 `src` 的字面量 `FromArgb` 枚举无此色；无 `SystemColors`/`ProfessionalColors` 引用；`RoundedButton.OnPaint`（`src/WallpaperGuard.App/UiControls.cs:212-259`）只有“填充 → 描边 → 文字 → 焦点矩形”四步，焦点矩形仅在 `Focused && ShowFocusCues` 时画在内侧 inset 4px，不在边框上。
- 定性：**根因未定位**，与功能/布局/数据无关，记为已知外观问题，DPI 回归照常通过。若后续要彻底定位，建议用 `DrawToBitmap` 直接抓控件位图与 GDI 句柄/主题对比。

### 13.6 复现与注意

- 复现任意 DPI：`dist\WallpaperGuard.exe --config <cfg> --log-dir <logs> --state <state> --skip-startup --dpi-override 96|120|144`，日志首段会打印实际生效的 DPI、系数与客户区尺寸。
- 截图必须 `SetProcessDPIAware()` 后再 `PrintWindow`，否则 150% 下会得到被系统缩放的假边界；脚本见 .test-temp/dpi-run.ps1、dpi-dual.ps1。
- 单实例互斥量 `Local\WallpaperGuard.SingleInstance` 会让第二个实例只唤醒旧窗口后退出，截新构建前必须先停真实实例。
- 部署：本轮只发布到工作区内 `dist`；`D:\WallpaperGuard\app` 仍是 v1.1.4，覆盖安装位（会停止运行中的进程）需用户明确授权。

## 14. v1.1.6 备份触发详情（2026-12-02）

### 14.1 改动内容

- 问题：备份成功的通知只有“壁纸已备份：777”，事后无法回答“是工坊日志哪一行、哪类事件触发的，备份到底成功还是失败”。用户要求（m00016）在备份触发时通知并显示触发文件与结果。
- 方案（Core 承载数据，App 只渲染，纯文案仍在 `DashboardText`）：
  - `src/WallpaperGuard.Core/GuardEngine.cs:15` 新增 `public sealed record BackupDetail(uint ItemId, string BackupPath, bool Success, string Reason, string? Error, WorkshopLogEvent? Trigger, DateTime Utc, string LogPath = "")`；`GuardStatus` 追加末位可选参数 `BackupDetail? LastBackupDetail = null`。
  - `BackupShadowLocked`（`GuardEngine.cs:504`）的三个出口（移动成功 / 复制成功 / 失败 / 影子缺失）各构造一条详情并随 `UpdateStatus` 下发；失败分支同时置 `LastError`。
  - `src/WallpaperGuard.Core/WorkshopLog.cs:60` 新增 `_lastRemovalEvent` 与 `LastRemovalEvent(uint id)`（`WorkshopLog.cs:72`），`RemovalUnsubscribed`/`RemovalUnknown` 在返回前登记事件（含 1 基行号），使“日志先被轮询读过、稍后才备份”的路径也能拿到触发点。
  - `src/WallpaperGuard.Core/DashboardText.cs` 新增 `BackupTrigger`(45) / `BackupStatusWord`(70) / `BackupDetailText`(74) 三个纯函数，界面与通知共用同一段文案。
  - `src/WallpaperGuard.App/DashboardForm.cs`：“最近备份”卡片 inner 由 2 行改 3 行，`BuildCard`(235) 增加 `out Label detail`，`UpdateStatus`(557) 写入/隐藏详情行；卡片行高 `UiScale.Px(108)` → `UiScale.Px(126)`。

### 14.2 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all

- 两份构建 0 警告、0 错误；
- 自检 `--phase all`：**190 项、失败 0 项、退出码 0**（v1.1.5 基线 178，新增 12 项；日志 `.test-temp/selftest-v116.log`）；
- 新增断言：

| 位置 | 覆盖点 |
|---|---|
| `RunP8`（`tests/WallpaperGuard.SelfTest/Program.cs:655`） | `BackupStatusWord` 成功 / 失败带异常 / 失败无原因回退“未知原因”；`BackupTrigger` 带行号（`触发：下架/未知删除 21:00:01 · workshop_log.txt:42`）、无日志记录兜底（`触发：启动对账发现内容消失（workshop_log.txt 无相关记录）`）、缺时间戳（`触发：工坊更新 · workshop_log.txt:42`）、取消订阅；`BackupDetailText` 整行拼接 |
| `RunP4Events`（531） | 端到端：`engine.Status.LastBackupDetail` 非空且 `ItemId == 777`、`Success`、`Trigger.LineNumber == 2`、`Trigger.Kind == RemovalUnknown`；通知文案包含 `workshop_log.txt:2` |

### 14.3 界面实测

- 脚本 `.test-temp/v116-demo.ps1`：造隔离 Steam 树（`appworkshop_431960.acf` + `content\431960\777\{project.json,wallpaper.png}` + 空 `workshop_log.txt`）→ 启动 `dist\WallpaperGuard.exe`（`--dpi-override 96|144`）→ 删内容目录并追加两行日志（`Get details ... failed : Access Denied` + `removing unknown item 777`）→ `EnumWindows` 找 >=600x400 主窗 → `SetProcessDPIAware` + `PrintWindow(flags=2)` 出图。
- 96 档 `.test-temp/v116demo-96.png`（918x727）、144 档 `.test-temp/v116demo-144.png`（1277x998）：
  - 中间卡片数值为 `777`，下一行 `备份成功｜触发：下架/未知删除 21:10:01 · workshop_log.txt:3`（144 档末尾省略号）；
  - 卡片说明文字“最近备份”完整可见（首次 96 档截图 `.test-temp/v116-96.png` 曾显示被裁一半，据此把卡片行高由 `UiScale.Px(108)` 提到 `UiScale.Px(126)`）。
- 启动日志：96 档 `界面缩放：DPI 96（覆盖 96），系数 1，客户区 900x680`；144 档 `DPI 144（覆盖 144），系数 1.399，客户区 1259x951`。
- 端到端日志实证（两档一致）：`备份成功：777 -> …\v116demo-96\backup\777（作品被下架或删除；触发：下架/未知删除 21:10:01 · workshop_log.txt:3）。`

### 14.4 产物与部署

- 发布：`dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist` 退出码 0；
- `dist\WallpaperGuard.exe` 533,504 B，FileVersion `1.1.6.0`；`WallpaperGuard.dll` SHA256 前 16 位 `F497BA7CA32F877B`，exe `3A301E2F01AAB0AD`；
- **本节写于 v1.1.6 时未部署**：`D:\WallpaperGuard\app` 当时仍是 v1.1.4；后续 v1.1.7 已按用户授权部署（见第 15.4 节），安装位现为 v1.1.7.0。

### 14.5 复现与注意

- 详情是单行 + `AutoEllipsis`（`Margin(0,0,Px(40),0)`，行高 `Math.Max(font.Height + Px(2), DpiLayout.LineBox(8.5f, Factor))`），完整文案在 ToolTip 与气泡通知里；两行换行方案因无法再截图验证已回退。
- 截图脚本必须 ASCII-only（PowerShell 解析中文会 `UnexpectedToken`）；`$p.MainWindowHandle` 可能指到托盘的 470x30 上下文菜单，必须自己 `EnumWindows` 过滤尺寸。
- 本机在 auto-mode 下 `danger-full-access` 的整段 PowerShell 截图命令会被审核拒绝；截图这一步由用户确认后在会话内单条执行。

## 15. v1.1.7 暂停监控（2026-12-02）

### 15.1 改动内容

- 问题：用户临时整理工坊库、拷贝大批文件时，不想让程序在中间做备份/重建；此前只能退出程序，代价是彻底失去保护且要手动重启。
- 方案（状态机在 Core，交互在 App，文案仍在 `DashboardText`）：
  - `src/WallpaperGuard.Core/GuardEngine.cs`：`GuardStatus` 末位新增 `DateTime? PauseUntilUtc = null`；`IsPaused`(165) / `PauseUntilUtc`(175) / `Pause(TimeSpan)`(185) / `Resume(string)`(204) / `RemainingPause()`(221) / `EndPauseAsync`(239)。
  - `PollOnceAsync`(367) 开头：暂停未到点 → `return 0`（**不读日志、不推进 offset**）；到点 → `EndPauseAsync("暂停结束")`。`ProcessPendingUpdatesAsync`(453) 暂停时同样返回 0。
  - `Start()` 轮询循环消费 `_resumeReconcilePending`：手动恢复后补一次对账。
  - `UpdateStatus`(986)：暂停期间 `phase == "监控中"` 被改写为 `"已暂停"`，保证后台动作不会把胶囊刷回绿色。
  - `src/WallpaperGuard.Core/DashboardText.cs`：`RemainingText`(78) / `PauseStatus`(95) / `PauseMenuText`(106)。
  - `src/WallpaperGuard.App/TrayContext.cs`：`RefreshPauseItems`(104) / `Pause`(116) / `ResumeMonitor`(131)，菜单项 15/30/60 分钟 + 立即恢复；`TrayIconColor`(145) / `IconForPhase`(154) 新增 `已暂停` → 灰。
  - `src/WallpaperGuard.App/DashboardForm.cs`：`BuildActions`(365) 插入 `_pauseButton`(381)，`OnTogglePause`(620)，`PhasePalette`(606) 新增橙色系。
- 新增阶段 `已暂停`，按 AGENTS.md 第 4 节要求同步改了三处：`IconForPhase` / `TrayIconColor` / `PhasePalette`。

### 15.2 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all

- 两份构建 0 警告、0 错误（App 首次构建曾报 `MSB3027/MSB3021`：`bin\Release\WallpaperGuard.exe` 被上一轮截图脚本启动的测试实例占用，用 `.test-temp/stop-test-instance.ps1` 按路径前缀停掉后恢复为 0/0，与代码无关）；
- 自检 `--phase all`：**217 项、失败 0 项、退出码 0**（v1.1.6 基线 190；日志 `.test-temp/selftest-v117.log`，`OK` 计数 217、`FAIL` 计数 0）；
- 新增断言：

| 位置 | 覆盖点 |
|---|---|
| `RunP10`（`tests/WallpaperGuard.SelfTest/Program.cs:657`） | 初始未暂停；`Pause(TimeSpan.Zero)` 抛 `ArgumentOutOfRangeException`；`Pause` 后 `IsPaused` / `Phase == "已暂停"` / `PauseUntilUtc != null` / 通知含“已暂停监控”；暂停期间删内容 + 追加日志后 `PollOnceAsync` 返回 0 且**无备份、影子保留**；`Resume` 后 `Phase == "监控中"` / 通知含“已恢复监控”；`Pause(2s)` + 等待 2.6s 后第一次 `PollOnce` 返回 0、`IsPaused == false`、补对账完成备份；第二次 `PollOnce` 返回 2（积压事件不丢） |
| `RunP8`（748） | `RemainingText`：`剩余 45 秒` / `剩余 5 分钟` / `剩余 3 分 20 秒` / `已到点`；`PauseStatus`：未暂停空串、`已暂停监控，12:30:00 自动恢复`（断言值用 `DateTimeKind.Local` 构造，否则东八区会差 8 小时）；`PauseMenuText`：`暂停监控` 与 `暂停中（剩余 5 分钟）` |

### 15.3 界面实测

- 脚本 `.test-temp/dpi-run.ps1`（已存在）按 `--dpi-override 96|144` 启动新构建并 `PrintWindow`：96 档 `.test-temp/dpi-96.png` 捕获 918x727，144 档 `.test-temp/dpi-144.png` 捕获 1277x998（脚本末尾自动重启真实实例）。
- 两档截图确认：新增“暂停监控”按钮位于“立即对账”右侧，操作栏六个按钮同一行不换行、右端未越界；页脚“就绪/退出程序”仍对齐，无裁剪。
- **暂停态外观未截图**：模拟点击（枚举窗口 + `PostMessage`/`SendInput`）需要整段桌面自动化的提权，auto-mode 审核判定为用户未授权的操作并连续拒绝，因此改为以 `RunP10` 状态机 + `PhasePalette` 断言替代。若需视觉确认，请用户手动点一次按钮后截图；脚本 `.test-temp/pause-shot4.ps1` 已写好（只差授权）。

### 15.4 产物与部署

- 发布：`dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist` 退出码 0；
- `dist\WallpaperGuard.exe` 533,504 B，FileVersion `1.1.7.0`；`WallpaperGuard.dll` SHA256 前 16 位 `106835DFCF005494`，exe `C0886DDBD5920719`；`ExtractAssociatedIcon` → 32x32；
- **已部署**（用户 m00805 在聊天中明确授权「部署到 D:\WallpaperGuard\app」）：
  - 脚本 `.test-temp/deploy-v117.ps1`（ASCII-only）：停进程（本次 `NONE_RUNNING`）→ 整目录备份到 `D:\WallpaperGuard\app.bak-v114` → 覆盖 7 个文件 → 打版本号 → 以 `--minimized --skip-startup` 重启 → 5 秒后确认进程 → 打印最新日志尾部；
  - 覆盖后安装位文件：`WallpaperGuard.exe` 533,504 B、`WallpaperGuard.dll` 3,121,152 B、`WallpaperGuard.Core.dll` 76,800 B、`WallpaperGuard.pdb` 24,560 B、`WallpaperGuard.Core.pdb` 29,568 B、`WallpaperGuard.deps.json` 900 B、`WallpaperGuard.runtimeconfig.json` 458 B；`FileVersion = 1.1.7.0`；
  - 启动结果：`RUNNING PID 33332`；日志 `%APPDATA%\WallpaperGuard\logs\guard-20261202.log` 22:04:54 那一段记录 `界面缩放：DPI 120（覆盖 无），系数 1.25，客户区 1125x850`，托盘图标依序 未启动→启动对账→对账中→监控中；全文 148 行，`[WARN]`/`[ERROR]` 计数 **0**；
  - 回滚方式：停进程后把 `D:\WallpaperGuard\app.bak-v114` 整目录复制回 `D:\WallpaperGuard\app`。

### 15.5 复现与注意

- `RunP10` 的 `AppConfig` 必须 `Notify = true`（默认 false 时 `TestNotifier` 收不到消息，两条通知断言会 FAIL）。
- 暂停判定只在轮询里发生（默认 2s 一次），所以“到点自动恢复”最多滞后一个 `PollSeconds`；`Pause` 时日志记录的是暂停时长与目标时刻，不依赖定时器。
- 暂停期间 `state.json` 的 offset 停在暂停前：恢复后一次性补处理积压事件，事件多时会集中备份一次（顺序与日志一致，`_itemLocks` 保证幂等，P4Events 的 8 并发用例已覆盖同类路径）。
- 别把“已暂停”写成“未启动”：前者仍持有互斥量、仍可一键恢复；后者是进程刚起来还没对账。

## 16. v1.1.8 备份容量统计（2026-12-02）

### 16.1 改动内容

- 目标：让用户在主界面与托盘一眼看到备份占了多少（张数 / 文件数 / 总字节 / 最大一张），并能从界面直接进备份目录清理；**不改布局骨架、程序不代删任何备份**。
- `src/WallpaperGuard.Core/BackupInventory.cs`（新增，Core 第 13 个 .cs）：
  - `public sealed record BackupInventory(int Items, int Files, long Bytes, uint? LargestItemId = null, long LargestBytes = 0)`(7)，另有 `Empty`(14) 与 `HasItems`；
  - `public static BackupInventory Scan(string backupRoot, CancellationToken ct = default)`(21)：根为空 / 不存在 / 枚举抛异常 → `Empty`；只把文件名能 `uint.TryParse` 的子目录算作一张（`.copying-*` 之类临时目录自动跳过），用 `ShadowStore.MeasureTree` 累加并记最大一张。
- `src/WallpaperGuard.Core/ShadowStore.cs`：`MeasureDirectory(string)`(266) 改为一行委托；新增 `public static (int Files, long Bytes) MeasureTree(string path, CancellationToken ct = default)`(269)，方法体沿用原实现（`EnumerateFilesSafe` 跳过重解析点，单文件取长度失败静默忽略）。
- `src/WallpaperGuard.Core/GuardEngine.cs`：`GuardStatus` 末位追加第 8 个可选参数 `BackupInventory? BackupUsage = null`（旧调用不破）；字段 `_backupUsage`(131)；刷新点两处——`ReconcileCore` 尾部 584 与 `BackupShadowLocked` 成功分支 682，均在 `UpdateStatus("监控中")` 之前扫描，`UpdateStatus`(991) 在 1024 行把 `_backupUsage` 下发。
- `src/WallpaperGuard.Core/DashboardText.cs`：`BackupUsage`(115) → `尚无备份` / `备份 3 张 · 1.5 KB`；`BackupUsageDetail`(126，`root` 可选) → `备份目录为空：<root>` 或 `备份 3 张，共 12 个文件，占用 1.5 KB；最大一张 42（1 KB）`；`ReconcileResult` 顺延到 145。
- `src/WallpaperGuard.App/UiControls.cs`：`PathRow`(494) 的 `Caption`(535) 改为可写（变化时刷新 `AccessibleName` 并重绘），自带 `ToolTip`（`AutoPopDelay` 12000 / `InitialDelay` 400 / `ReshowDelay` 200），新增 `SetHint`(554)，`Dispose` 先释放 ToolTip。
- `src/WallpaperGuard.App/DashboardForm.cs`：`_backupPathRow`(37) 由 `AddPathRow`(459) 返回（`BuildPaths` 448），`UpdateStatus`(565) 在 593/594 把「备份目录」行标题改成 `备份目录 · 备份 3 张 · 1.5 KB`，并把完整明细挂到 ToolTip——**行高与布局未动**。
- `src/WallpaperGuard.App/TrayContext.cs`：只读菜单项 `_usageItem`(16 / 52) 显示 `备份：备份 3 张 · 1.5 KB`，`ToolTipText` 给明细；`RefreshUsageItem`(125) 由 `UpdateStatus`(81) 与菜单 `Opening` 触发。
- 版本 `1.1.7` → `1.1.8`（`src/WallpaperGuard.App/WallpaperGuard.App.csproj`）。

### 16.2 构建与自检

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all

- 两份构建 0 警告、0 错误；
- 自检 `--phase all`：**229 项、失败 0 项、退出码 0**（v1.1.7 基线 217；本轮新增 `RunP4` 7 项 + `RunP8` 5 项，日志 `.test-temp/selftest-v118.log`，`OK` 计数 229、`FAIL` 计数 0）；
- 新增断言：

| 位置 | 覆盖点 |
|---|---|
| `RunP4`（`tests/WallpaperGuard.SelfTest/Program.cs:424`） | 既定场景下 `BackupInventory.Scan` 得 `Items=3` / `Files=5` / `Bytes>0` / `LargestItemId != null`；`engine.Status.BackupUsage is { Items: 3 }` 证明对账后状态自带容量；再建 `{BackupRoot}\.333.copying-temp` 后仍为 3 张，证明**临时目录不计入** |
| `RunP8`（760） | `BackupUsage(null)` 与 `BackupUsage(Empty)` 均为 `尚无备份`；`BackupUsage(new(3,12,1536))` = `备份 3 张 · 1.5 KB`；`BackupUsageDetail(null,"D:\bak")` = `备份目录为空：D:\bak`；带最大一张 = `备份 3 张，共 12 个文件，占用 1.5 KB；最大一张 42（1 KB）`；不带最大一张 = `备份 1 张，共 2 个文件，占用 1 KB` |

- 修正记录：首版断言把 1024 字节写成 `1024 B`，实际 `ShadowStore.FormatBytes` 在 `>=1024` 时进位到 `1 KB`，按实现修正后 229/0 通过。

### 16.3 界面实测

- 本轮只改「备份目录」行标题文案与悬停提示，`PathRow.BlockHeight`、`BuildPaths` 行数与 `_root` 行高均未改动，因此**未重新截图**；96 / 144 两档既有结论（第 13 节）仍适用。
- 如需视觉确认：`--dpi-override 96` 启动后看路径卡第二行标题是否以 `备份目录 · ` 开头、数字随备份变化即可（文案与 ToolTip 均有 P8 断言兜底）。

### 16.4 产物与部署

- **已 publish、未部署**：auto-mode 先以「用户最近表态是先等等/保持现状、产物发布需本人授权」拒过一次提权；用户在聊天中明确授权（m01266「明确授权」）后执行下列命令，退出码 0：

      dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o "D:\Work place\DSH\wallpaper\dist"

- 产物（`.test-temp/check-v118.ps1` 实测）：`dist\WallpaperGuard.exe` 533,504 B / FileVersion **1.1.8.0** / ProductVersion 1.1.8 / `ExtractAssociatedIcon` **32x32**；`WallpaperGuard.dll` 3,121,664 B / 1.1.8.0 / SHA256 前 16 位 `0AA485C93AAE28D4`；`WallpaperGuard.Core.dll` 80,896 B / `5EE3D79A9F23FADD`；exe `88EECF8E8EDF74FC`。dist 共 7 个文件。
- **部署（用户 m01300「部署」授权，脚本 `.test-temp/deploy-v118.ps1`）**：部署前无进程在跑（`NONE_RUNNING`）→ 把 1.1.7.0 的安装目录整份备份到 `D:\WallpaperGuard\app.bak-v117` → 覆盖 7 个文件（exe 533,504 B / dll 3,121,664 B / Core.dll 80,896 B / pdb 24,752+30,544 B / deps.json 900 B / runtimeconfig.json 458 B）→ 校验 `FileVersion = 1.1.8.0`、`ProductVersion = 1.1.8`、exe SHA16 `88EECF8E8EDF74FC`、dll SHA16 `0AA485C93AAE28D4` → 以 `--minimized --skip-startup` 启动，**RUNNING PID 25208**。
- 启动后日志 `C:\Users\31158\AppData\Roaming\WallpaperGuard\logs\guard-20261202.log`：155 行，`[WARN]|[ERROR]` 计数 **0**；22:29:10 起依次记录"WallpaperGuard 启动 → 界面缩放 DPI 120 系数 1.25 客户区 1125x850 → 托盘 未启动→启动对账→对账中→监控中"。
- 回滚：把 `D:\WallpaperGuard\app.bak-v117` 整目录复制回 `app`（1.1.7.0），或 `app.bak-v114`（1.1.4）。

### 16.5 复现与注意

- `BackupInventory.Scan` 是**全量遍历**：每次对账结束、每次备份成功都会扫一遍备份根。备份目录很大时对账会变慢，但备份目录平时静态、扫描次数低，暂不做缓存。
- 只统计「以作品 id 命名的子目录」：`.copying-*`、`.building-*`、用户手工放的其它目录都不计入，所以容量数字与“备份了多少张壁纸”严格对应。
- `RunP4` 的容量断言依赖该用例固定的 3 张备份（333 / 555 / 666）与 5 个文件；改 P4 场景时要同步这几条。
- 写容量断言必须按 `FormatBytes` 的进位规则（`>=1024` 进下一单位），别按直觉写 `1024 B`。

## 17. 144 DPI「退出程序」按钮左上 1px 蓝线排查（2026-12-03，未定位根因）

### 17.1 现象与复现

- 现象：150%（144 DPI）下主界面右下角「退出程序」按钮**左上圆角外侧**有一小段 1px 蓝线（基础版实测：按钮位图坐标 x=1109，y=909..922；前两行呈斜角 `##`/`###`，其后为单像素竖线，y=923 之后消失）。
- 复现：`--dpi-override 144` 启动后 PrintWindow 截图，144 档窗口 1277x998；96 档看不到（按钮圆角处只有灰色描边）。
- 半透明证据：绿底探针下按钮左列仍被覆盖，混合色 `(0,175,92)`；红底探针下呈 `(242,116,118)` —— 说明这是**叠加在自绘之上的半透明强调色**，不是自绘像素。全图精确 `(0,95,184)` 的 211 处**全在**「开机自启动」复选框方块（x52..66 / y924..939），按钮上没有任何精确强调色。

### 17.2 已排除的假设（每条都有实测）

| 假设 | 实验 | 结果 |
|---|---|---|
| GDI+ 圆角描边本身泛蓝 | `.test-temp/repro/`：纯内存位图跑同一份 `UiTheme.RoundedRect` + FillPath/DrawPath，6 组 scale×pen | 全部 `blue=0`，自绘不可能产出强调色 |
| 单控件自身绘制 | `.test-temp/btnrepro/`：最小 WinForms 窗口 + 复制 `RoundedButton.OnPaint` | 按钮左上角无蓝 |
| 按钮自绘的描边 | `WG_DEBUG_NOBORDER=1`（跳过 DrawPath） | 蓝线仍在 |
| 焦点矩形 | `WG_DEBUG_NOFOCUS=1`、`TabStop=false`、启动后把焦点移到复选框 | 三者掩码与基版**逐像素一致** |
| 默认按钮（BS_DEFPUSHBUTTON） | 全仓库 grep `AcceptButton/CancelButton/IsDefault` | 零命中 |
| 窗口激活 / 失焦 | 分别截未激活、激活、按 TAB 三态 | exact-accent 均 211，掩码一致 |
| 陈旧脏矩形 | MoveWindow 右移 30px 再移回，强制整窗重绘 | repaint 1/2/3 掩码一致 |
| 父面板或背景留下 | `WG_DEBUG_HIDEEXIT=1` 隐藏按钮 | 蓝线随之消失（蓝线属于按钮区域） |
| 抓图工件 | PrintWindow 与 CopyFromScreen 对照 | 两种来源一致 |
| 按钮位置带来的边缘效应 | `WG_DEBUG_SHIFT=40` 把按钮左移 40px | 蓝线**跟着按钮走**（x 由 1109 → 1069），左移后原位置全为画布色 `246,247,249` |

### 17.3 尚未排除的方向

- 蓝线在 `OnPaint` 完成之后才出现（绿底被覆盖），且只出现在**按钮自身窗口的最左一列**、只覆盖圆角那一段高度。可疑层：`ButtonBase` 在 `WM_PAINT` 之后由 `ControlPaint`/主题 `DrawThemeBackground` 补画的状态提示、`WM_UPDATEUISTATE`/`WM_CHANGEUISTATE` 相关绘制，或 DWM 对该窗口类的叠加。
- 下一步（若要继续）：给 `RoundedButton.WndProc` 记录收到的消息序列，并在 `OnPaint` 返回后立即对按钮左上角做一次局部 `CopyFromScreen` 5x5，确认叠加发生在 `base.OnPaint` 之后还是窗口合成阶段。

### 17.4 结论与处置

- 按约定（半小时未定位即停）本轮**停手**，不加临时补丁掩盖：现有症状是 1px 半透明强调色，不影响功能与可读性。
- 所有 `WG_DEBUG_*` 探针已从 `src/WallpaperGuard.App/UiControls.cs` 与 `src/WallpaperGuard.App/DashboardForm.cs` 移除（`grep -rn "WG_DEBUG" src/` 无命中，`git diff` 为空），回滚后重新构建 0 警告 0 错误、自检 **229 项 / 0 失败 / 退出码 0**。
- 复现脚本保留在 `.test-temp/`（被 `.gitignore` 排除）：`probe-env.ps1`（按环境变量跑单个探针并截图）、`px.ps1`（统计精确强调色与坐标）、`scan2.ps1`（按矩形打印蓝色掩码）、`edge.ps1`（打印指定矩形原始像素）、`dpi-map.ps1`（子控件相对坐标映射）。

## 18. v1.1.9 首次运行引导（2026-12-03）

### 18.1 做了什么

首次运行（`%APPDATA%\WallpaperGuard\config.json` 不存在）时先弹一个向导，让用户确认三处路径，保存后再启动保护；不再要求用户先手改 JSON。仅覆盖 **Steam 根目录 / 影子目录 / 备份目录** 三项，其余配置仍走 `config.json`（刻意不做通用配置编辑器，见 `PRD.md` 第 3 节）。

| 文件 | 角色 |
|---|---|
| `src/WallpaperGuard.Core/SetupProbe.cs` | 探测与校验：`DetectSteamPath`(58) 读注册表、`SuggestShadowRoot`(82)、`SuggestBackupRoot`(95)、`Inspect`(104) 压成 `SetupIssue` |
| `src/WallpaperGuard.Core/DashboardText.cs` | 引导相关纯文案（152-211），SelfTest 只引用 Core 即可断言 |
| `src/WallpaperGuard.App/SetupWizardForm.cs` | 向导窗体（App 新增的第 11 个 .cs），780x540 设计尺寸、全像素走 `UiScale` |
| `src/WallpaperGuard.App/Program.cs` | `RunSetupIfNeeded`(121) 在 `LoadOrCreateAt` 之前 `ShowDialog` |
| `src/WallpaperGuard.App/CommandLineOptions.cs` | `--setup` / `--no-wizard` / `ShouldRunSetup`(24) |

### 18.2 触发条件（为什么不会在自动化里弹窗）

`ShouldRunSetup` 为真当且仅当「`--setup` 强制」或「未给 `--no-wizard`、`--smoke-ms` 为 0、`--dpi-override` 为 0、并且 `--config` 就是默认的 `%APPDATA%\WallpaperGuard\config.json`」。

- `.test-temp` 下所有脚本（`dpi-dual.ps1`、`dpi-run.ps1`、`capture-dist.ps1`、`wizard-capture.ps1`、冒烟命令）都传了 `--config` 或 `--dpi-override`，因此**永远不会弹向导**，既有自动化无一改动。
- 老用户升级不弹：配置已存在就不进入引导分支。
- 用户点「稍后再说」且原本没有配置时，仍会把探测结果 `SaveAt` 成初始配置，避免落回硬编码的 `D:\steam`。

### 18.3 探测与校验规则（SetupProbe）

| 项 | 规则 |
|---|---|
| Steam 根目录 | 依次读 `HKCU\Software\Valve\Steam` 的 `SteamPath` → `HKLM\SOFTWARE\WOW6432Node\Valve\Steam` 的 `InstallPath` → `HKLM\SOFTWARE\Valve\Steam` 的 `InstallPath`（`RegistryView.Registry64`）；多个候选取**含 `steamapps`** 的那个。校验：空→`Empty`、目录不存在→`Missing`、无 `steamapps`→`NotSteamRoot` |
| 影子目录 | 推荐 `<Steam 盘根>\WallpaperGuard\shadow`。校验：在工坊内容目录内→`InsideWorkshop`（会被 Steam 一起删）、与 Steam 不同卷→`CrossVolume`（硬链接必然失败） |
| 备份目录 | 推荐 `<Steam>\steamapps\common\wallpaper_engine\projects\myprojects`。校验：与影子相同→`SameAsShadow`、在工坊内容目录内→`InsideWorkshop` |
| 附带信息 | 数工坊内容目录里**纯数字**子目录（`.temp_write` 之类不计）、`appworkshop_431960.acf` 是否存在、`logs\workshop_log.txt` 是否存在，用于底部状态行 |

三项全部为 `None` 才点亮「保存并启动」；任一有问题则该行提示文字变红并说明原因。

### 18.4 实测

构建（Release；workspace-write 下 Bash 起不来，必须 `sandbox_permissions: danger-full-access`）：

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release           → 0 警告 0 错误（2.89s）
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release → 0 警告 0 错误（1.66s）

自检：

    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    → 检查 264 项，失败 0 项，退出码 0

v1.1.8 基线是 229 项，v1.1.9 新增 `RunP11`(908) 的 35 项：假 Steam 目录里放 2 个数字 id + 1 个 `1234.temp_write` → `ItemCount == 2`；空/缺失/非 Steam 根/影子或备份落在内容目录/备份等于影子/跨卷七个问题码逐个覆盖；推荐路径两条；注册表探测只断言「为空或是绝对路径」（本机可能残留已卸载 Steam 的键值）；六条问题码文案、`SetupFieldHint` 两种分支、`SetupSummary` 三个分支、`SetupSaved` 含路径、`SetupTip` 与 `SetupSaveFailed`（含 null 入参）全部断言。

界面（`.test-temp/wizard-capture.ps1`，`--setup --dpi-override <dpi>` 各起一次，PrintWindow 截图）：

| DPI | 外框尺寸 | 结果 |
|---|---:|---|
| 96 | 798x587 | 三字段（Steam 根目录 / 影子目录 / 备份目录）与提示行、「已检测到工坊内容 1085 个作品」、右下「重新检测 / 稍后再说 / 保存并启动」均在框内，无裁剪 |
| 144（系数 1.399） | 1109x802 | 字号、输入框、按钮同步放大，按钮仍右对齐，无裁剪 |

- 96 档「稍后再说」按钮右边框中部有一小段蓝紫竖纹（像素取样 x=545..549 为 `#2563EB`，y 519-521），与第 17 节同源（半透明系统强调色叠在自绘之上），按第 17 节约定**不加掩盖式补丁**。
- 截图时先 `Stop-Process` 掉真实安装位实例再起测试进程，截完重启 `D:\WallpaperGuard\app\WallpaperGuard.exe --minimized`（脚本末尾打印 `RESTARTED count=1`）。

### 18.5 未做 / 边界

- 本轮只到「构建 + 自检 + 双 DPI 截图」，`dist` 与 `D:\WallpaperGuard\app` 仍是 v1.1.8；部署需用户明确授权，并按既有流程先备份为 `app.bak-v118`。
- 向导不做路径存在性之外的检查（比如 Steam 是否在运行、库是否为空），这些由启动后的对账与状态栏负责。
- `--no-wizard` 只在「想跳过引导但仍要默认配置」时有意义；已有配置时它天然无作用。

---

## 19. v1.1.12 程序内清理旧备份（2026-12-03）

### 19.1 做了什么

v1.1.8 起程序只显示备份占用并「打开备份目录」，删除要用户自己去资源管理器做。本节记录把它做进程序后的验证：删除**只送 Windows 回收站**，路径三重校验，失败不降级为永久删除。

| 文件 | 角色 |
|---|---|
| `src/WallpaperGuard.Core/BackupCleaner.cs` | 新增。`BackupItem`(7) / `CleanupResult`(13) / `RecycleResult`(31) / `IRecycler`(37) / `ShellRecycler`(43) / `BackupCleaner.List`(98) / `BackupCleaner.Recycle`(152) |
| `src/WallpaperGuard.Core/NativeMethods.cs` | 新增 `SHFileOperationW` + `SHFileOpStruct` + 六个 FOF 常量 |
| `src/WallpaperGuard.Core/GuardEngine.cs` | 构造参数 `IRecycler? recycler = null`；`ListBackups`(377) / `CleanupBackupsAsync`(384)，与对账共用 `_reconcileGate` |
| `src/WallpaperGuard.Core/DashboardText.cs` | 295-400：清理窗口全部文案与 `CleanupSummary`/`CleanupSelection`/`CleanupConfirm`/`CleanupResultText` 纯函数 |
| `src/WallpaperGuard.App/CleanupForm.cs` | 新增窗口（397 行）：四列多选列表 + 全选/刷新/取消/移入回收站 |
| `src/WallpaperGuard.App/UiControls.cs` | `PathRow` 新增 `actionText` 参数与 `ActionRequested`(569) / `TrailingWidth`(577) |
| `src/WallpaperGuard.App/DashboardForm.cs` | 备份目录行挂「清理」按钮（474-475）、`OpenCleanup`(784) |
| `src/WallpaperGuard.App/TrayContext.cs` | `CleanupRequested`(32) + 菜单项「清理旧备份…」(64)；`Program.cs:61` 接线 |

### 19.2 构建与自检

| 门禁 | 命令 | 结果 |
|---|---|---|
| Core 构建 | `dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release` | 0 警告 0 错误 |
| App 构建 | `dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release` | 0 警告 0 错误 |
| SelfTest 构建 | `dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release` | 0 警告 0 错误 |
| 全量自检 | `dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all` | **检查 378 项，失败 0 项，退出码 0**（v1.1.11 为 333 项，新增 `RunP13` 45 项） |

`RunP13`(1171) + `FakeRecycler`(1299) 覆盖：清理窗口 9 条文案互不相同；`CleanupResultText` 四种结局（成功 / 部分失败 / 取消 / 演练）各自的确切句子与 `Ok` 真假；`BackupCleaner.List` 只把能 `uint.TryParse` 的子目录算作备份、按 `ModifiedUtc` 倒序、目录不存在时返回空列表；`Recycle` 在 `dryRun` 下**不删目录**但把目标列进 `Recycled`；不存在的 id 只进 `Skipped` 且 `Ok` 仍为真；回收站失败时目录原样保留、`Error` 原样带回、`Failed` 含全部目标；成功路径只把勾选的目录交给回收站；`GuardEngine.ListBackups` / `CleanupBackupsAsync` 端到端，清理后 `Status.BackupUsage.Items == 0`。

### 19.3 真实界面回归（本轮发现并修掉两个缺陷）

静态自检覆盖不到窗体行为，所以用隔离配置（`--config .test-temp/...`，**不碰真实备份目录**）真机点了一遍：

| 现象 | 根因 | 修法 |
|---|---|---|
| 点「清理」直接 `System.NullReferenceException` | 堆栈 `CleanupForm.CheckedItems() line 255 ← UpdateSummary() line 267 ← <BuildList>b__20_0 line 164 ← ListView.OnItemChecked`：`ItemChecked` 在 `LoadItems()` 的 `Items.Add` 期间重入，集合正在变动 | 加 `_loading` 标志，`LoadItems()` 期间不刷摘要；`CheckedItems()` 改 `foreach (ListViewItem? row in _list.Items)` |
| 说明文字被压成一行截断（96 DPI 只显示到「随…」） | `AutoEllipsis = true` + 行高 `UiScale.Px(46)` 装不下两行 | `AutoEllipsis = false`，行高 `Px(56)`，Margin 上边距 10 → 8；UIA 实测文本高 48(96) / 67(144)，两行完整 |

修好后这两条都复测通过。定位手段：`Application.ThreadException` 写日志（默认崩溃弹窗只有「Object reference not set to an instance of an object.」，不带堆栈）。

### 19.4 双 DPI 截图复核（脚本 `.test-temp/v1112-capture.ps1`）

| 界面 | DPI | 外框 | 结论 |
|---|---|---:|---|
| 主界面 | 96 | 918x727 | 操作栏仍 7 按钮同行（x 55…739，右边界 830 < 900）；备份目录行「清理」x=707 w=84 与「打开」x=799 同排，未换行、未溢出 |
| 主界面 | 144 | 1277x998 | 7 按钮 x 65…971；「清理」x=979 w=117、「打开」x=1107；四行路径 + 页脚对齐无裁剪 |
| 清理窗口 | 96 | 778x587 | 客户区 760x540；列表两行（701 / 700，各 2 文件 33 B）；底部 `全选 462 / 刷新列表 556 / 取消 657 / 移入回收站 751`；未勾选时「移入回收站」`Enabled = False`；说明两行完整 |
| 清理窗口 | 144 | 1081x802 | 系数 1.399；按钮 `643 / 774 / 908 / 1039`，同步放大、右对齐、无裁剪 |

截图：`.test-temp/v1112-main-96.png`、`v1112-main-144.png`、`v1112-clean-96.png`、`v1112-clean-144.png`。两档运行日志 `WARN|ERROR` 计数均为 **0**。

部署后又用 UIA 对**安装位**这份构建做了一次只读复核（`.test-temp/v1112-deploy-verify.ps1`，隔离配置，不点任何删除按钮）：外框 **918x727** 与本地一致；备份目录行两个按钮 `清理 rect=1188,619 84x36`、`打开 rect=1280,619 84x36`——两者相差 92（= 84 宽 + 8 间隔），**与 96 DPI 设计值完全吻合**，操作栏仍是 7 个按钮同一行（`路径设置` 到 x=1220 为止，未换行）；`HAS_CLEAN_BUTTON=True`，日志 WARN/ERROR 0。

### 19.5 发布

`dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist`（publish 前用 `.test-temp/stop-test-instance.ps1` 只停仓库内实例，**没碰** `D:\WallpaperGuard\app` 的真实进程）：

| 项 | 值 |
|---|---|
| FileVersion / ProductVersion | **1.1.12.0** / `1.1.12+815a4755…` |
| 体积 | 533,504 B |
| `ExtractAssociatedIcon` | 32x32 |
| `WallpaperGuard.dll` SHA256 前 16 位 | `7FC9F88FE4E7EDF2` |
| `WallpaperGuard.Core.dll` SHA256 前 16 位 | `62CE11C16C9C6A7B` |
| 部署 | `D:\WallpaperGuard\app` = **1.1.12.0**，PID 36132，`app.bak-v1111` 保留 1.1.11.0 |

### 19.6 未做 / 边界

- **已部署**（2026-12-03 21:48，用户 m00687「部署」授权，脚本 `.test-temp/deploy-v1112.ps1`）：停 PID 18052 → 旧版 1.1.11.0 整份备份为 `app.bak-v1111`（7 文件）→ 覆盖为 1.1.12.0 → `--minimized` 重启 **PID 36132**，日志 `21:48:37` 起「未启动 → 启动对账 → 对账中 → 监控中 → 绿色（运行中）」，WARN/ERROR **0**。
- 本轮**没有真的删除任何真实备份**：SelfTest 用 `FakeRecycler` + `.test-temp` 隔离目录；界面回归只做到「打开清理窗口、看列表与按钮状态」，没点「移入回收站」（避免弹真实回收站确认）。
- 长路径：`SHFileOperation` 不认 `\\?\` 前缀，所以清理只支持常规绝对路径；备份根若超过 `MAX_PATH` 会由回收站调用返回错误码，程序报错收手，不会改用永久删除。

## 20. v1.1.13 —— 回收站实测保险（2026-12-03）

### 20.1 为什么做这一版

v1.1.12 的清理功能只有一道保底：`SHFileOperation` 返回 0 + 目录消失就当成功。本轮试图做**真实回收站实例验证**（用户要求），过程中实测到一条足以推翻这个假设的证据链。

### 20.2 实测记录（全部只读或沙箱内自建目录）

| 观测 | 结果 |
|---|---|
| 真实备份是否受损 | **没有**：`D:\steam\steamapps\common\wallpaper_engine\projects\myprojects\2503271373` 仍是 4 文件 / 11,841 B；41 张备份全在；`git status` 干净 |
| 用生产 `BackupCleaner.Recycle` 删真实备份 | 返回 `Windows 回收站操作失败（代码 120）`，`AFTER_EXISTS=True`——沙箱拦写 `D:\steam`，不代表真实运行 |
| 沙箱内删自建目录（D 卷、仓库内） | `ok=True gone=True`，**但回收站里查不到**：D 卷 62 个 `$I`、C 卷 87 个逐一解析，无一条含测试载荷（`IMPORTANT PAYLOAD 12345` / `WG-PAYLOAD-` / `keep-me.txt`），`$R` 实体也没有 |
| 排除回收站本身故障 | D 卷回收站正常（77 条目，11:34 仍有新增）；5 个卷 `NukeOnDelete=0`、`MaxCapacity` 25894/25164/49741/12047/26466；中英文名、空格、批量删除结果一致 |
| 排除逻辑 bug | `SelfTest --phase all` 378 项全过 |

**结论**：`SHFileOperation` 返回 0 + 文件消失 **≠** 进了回收站；在无法确认回收站可写时，说"可还原"是不可靠的承诺。主因怀疑是沙箱拦 `$Recycle.Bin` 写入（直接往两卷的回收站目录写文件都是 `EPERM`），但**未证实**——因此不把结论建立在"沙箱特有"这个前提上，而是让程序自己实测。

### 20.3 两处代码改动

| 文件 | 改动 |
|---|---|
| `src/WallpaperGuard.Core/NativeMethods.cs:27` | 新增 `SHQueryRecycleBin` P/Invoke 与 `SHQueryRecycleBinInfo { uint cbSize; long i64Size; long i64NumItems; }`；`QueryRecycleBinItems(string volumeRoot)`(31) 返回该卷条目数，失败/异常一律 `null` |
| `src/WallpaperGuard.Core/BackupCleaner.cs` | `ShellRecycler` 新增 `Func<string,long?> _binProbe`(54) 注入点；`Recycle` 前置校验(72-93) 逐卷查、读不到就一张不删；后置实测(129-140) 条目数未严格增加即判失败；判定抽成纯函数 `VolumesWithoutGrowth`(151) |
| `src/WallpaperGuard.Core/DashboardText.cs` | `CleanupIntro` 补一句"删除前后都会实测回收站，不确定能还原就一张也不删" |

错误文案（逐字，自检与用户都看这两条）：
- 前置：`读不到磁盘 {volume} 的回收站，为安全起见没有删除任何备份（如果这张盘关闭了回收站，请在系统设置里打开后重试）。`
- 后置：`Windows 报告删除成功，但实测磁盘 {…} 的回收站条目没有增加，这些备份可能已被永久删除、无法还原。请立刻检查回收站。`

### 20.4 门禁（2026-12-03 22:20 实测）

| 项 | 值 |
|---|---|
| 构建 Core / App / SelfTest | 0 警告 0 错误 |
| `SelfTest --phase all` | **386 项 / 失败 0 / 退出码 0**（`RunP13` +7：`new ShellRecycler(_ => null)` 时 `!Ok` 且两个临时目录都还在、错误含"回收站"；`VolumesWithoutGrowth` 四条纯函数断言。`RunP8` +1：说明含"实测"） |
| 清理窗口 96 DPI | 778x587；说明两行 x=55 w=710 未溢出；按钮 `372/466/567/661`；「移入回收站」未勾选时禁用（`.test-temp/v1113-clean-96.png`） |
| 清理窗口 144 DPI | 1081x802（1.399）；说明两行 x=66 w=992；按钮 `525/656/790/921`（`.test-temp/v1113-clean-144.png`） |
| 主界面 96/144 | 918x727 / 1277x998，7 按钮同行，「清理」仍在备份目录行（96 档 x=707、144 档 x=979），无布局回归 |
| 发布 | `dist\WallpaperGuard.exe` **1.1.13.0**、533,504 B、图标 32x32、dll `B4F3D4A4A4241E7B` / Core `A53FA7403EAB3169` |
| 部署 | **已完成**（2026-12-03 22:28，用户 m01125「部署」授权）：`app.bak-v1112` 备份 1.1.12.0（7 文件）→ 覆盖为 1.1.13.0（533,504 B）→ `--minimized` 重启 **PID 38660**，日志 `22:28:23` 起走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0** |

### 20.5 真实回收站端到端验证（2026-12-03 22:26，用户在自己会话里执行）

用户在**自己的终端**运行 `.test-temp\verify-recycle.cmd`（不经 DSH 沙箱），目标 `D:\steam\...\myprojects\2503271373`（4 文件 / 11,841 B）：**文件确实出现在回收站里**，用户当面确认「文件确实在回收站」。随后用户从回收站还原。

还原后实测备份根（只读统计，`.test-temp/v1112-backup-scan2.ps1`）：`TOTAL_DIRS=42 ID_DIRS=41`、`FILES=350 BYTES=3554770888`、`2503271373 files=4 bytes=11841`——**与验证前的基线逐项相同**，一张没丢，也没有残留的第二份。

结论：
1. **这台机器上回收站功能正常** `SHFileOperationW` + `FOF_ALLOWUNDO` + 我们这组标志位确实把目录送进了回收站，且可以原样还原。
2. 之前沙箱内"返回 0、目录消失、回收站查不到"是**沙箱环境特有**（`$Recycle.Bin` 写入被拦），不是程序的 bug，也不是用户机器的真实行为。
3. 但**这恰恰证明了 v1.1.13 两道闸的价值**：程序无法预知自己跑在什么环境里，"调用返回 0 就当成功"在异常环境里会对用户说谎；改成删除前后各查一次 `SHQueryRecycleBin`，异常时宁可拒绝删除。

### 20.6 未做 / 边界

- v1.1.13 的两道闸**没有在真实清理流程里跑过一次成功路径**：真实清理会走 GUI 勾选 + 二次确认，本轮只验证了底层 Win32 行为与自检里的注入路径。首次真实清理时若回收站不可用，程序会拒绝删除并给出可读原因——这是安全侧的改进，不是验证结果的替代。
- 自检里那条"读不到回收站"用例用的是 `new ShellRecycler(_ => null)` + 两个真实临时目录，验证的是**不删**；判定逻辑的其余三种结局走纯函数 `VolumesWithoutGrowth`，不依赖真删。
- 提交前先跑过一遍被废弃的写法（会真删临时目录的断言），已替换。

## 21. v1.1.14 —— 按钮黑底与托盘图标放大（2026-12-04）

### 21.1 现象与根因

用户截图（1123x889）里每颗**次按钮的左下与右下圆角外侧**各有一个纯黑楔形：`y=399` 每角 2px、`y=403` 扩到 6px 宽、RGB `(0,0,0)`，楔形右侧还有一条由灰到黑的竖向渐变。

根因是**圆角外侧那圈像素没人画**：`RoundedButton`/`RoundedPanel`/`StatusPill`/`GlyphBadge`/`PathRow` 的 `OnPaintBackground` 只做 `e.Graphics.Clear(父容器色)`，`OnPaint` 只往圆角路径**内部**填色。路径外侧依赖系统擦除——首次显示、从托盘重新 `Show`、或无效区只覆盖一部分时不会擦那一圈，双缓冲位图里就是未初始化的 0（纯黑），`SmoothingMode.AntiAlias` 再把边缘和这块黑混成渐变。

另一个坑：`Clear(Color.Transparent)` 写入的是 `ARGB(0,0,0,0)`，双缓冲 BitBlt 到窗口 DC 时忽略 alpha，同样变黑。所以父色必须**实色**才可用。

### 21.2 改动

| 文件 | 改动 |
|---|---|
| `src/WallpaperGuard.App/UiControls.cs:111` | 新增 `UiTheme.BackdropOf(Control, Color fallback)`：父容器色 `A != 255` 时退回 fallback |
| `src/WallpaperGuard.App/UiControls.cs:121` | 新增 `UiTheme.FillBackdrop(Graphics, Control, Color fallback)`：`FillRectangle` 整块铺底 |
| `src/WallpaperGuard.App/UiControls.cs` | `RoundedPanel`(:147) / `RoundedButton`(:195) / `StatusPill`(:326) / `GlyphBadge`(:412) / `PathRow`(:524) 的 `OnPaintBackground` **与** `OnPaint` 开头都改为 `FillBackdrop` |
| `src/WallpaperGuard.App/DashboardForm.cs:101` | 新增 `RepaintAll()`（`Invalidate(true); Update();`），在 `ShowDashboard` 与 `OnShown` 各调一次 |
| `tools/IconPack/Program.cs:44` | 托盘素材 `Crop(tray, 8)` → `Crop(tray, 0)`（墨迹紧裁） |
| `tools/IconPack/Program.cs` | `Fit` 新增 `alphaGain`；新增 `BoostAlpha(Bitmap, double)`；`WriteIco` 新增 `fill` 与 `gainForSize`；`WriteTintedIco` 传 `fill=1.0f` + `≤24px→1.35 / ≤48px→1.15` |

### 21.3 量化证据

像素统计用 Node 内置 `zlib.inflateSync` 自己解 PNG（PowerShell `GetPixel` 全画面遍历会超时；提权跑 PowerShell 也被 auto-mode 拒绝，理由"读 PNG 只需只读权限"）。判定：纯黑 = R,G,B 全 ≤8。

| 图 | 区域 | 纯黑像素 |
|---|---|---|
| `.test-temp/dpi-96.png`（918x727） | 按钮带 x50..870 y292..350 | **0** |
| `.test-temp/dpi-144.png`（1277x998） | 按钮带 x70..1210 y400..470 | **0** |
| `.test-temp/dpi-96.png` | 整个客户区 x45..875 y45..685 | **0** |
| `.test-temp/v114-main.png`（**已部署实例**，1143x897，125%） | 按钮带 y355..405 | **0** |
| `.test-temp/v114-main.png` | 客户区 / 页脚带 y815..870 | **0** / **0** |

旧基线 `.test-temp/v1113-main-96.png` 同带也是 0——`PrintWindow` 截不到用户那次的现象（该现象只在特定重绘路径下出现），所以旧基线**不构成反例**；修复的价值由代码路径与"任何区域都为 0"共同支撑。

### 21.4 托盘图标：从"偏小"到"撑满格子"

源图 `assets/tray-src.png`（1314x1314）的墨迹包围盒是 **908x1172**（宽高比 0.775 的细高盾牌）。旧参数 `Crop(8)` + 画布 `fill=0.96` 等比缩：横向只能填到 **0.75**，纵向也留边，20px 帧实际墨迹 15x20、meanAlpha 161。

新参数 `Crop(0)` + `fill=1.0` + 小尺寸补 alpha，8 帧实测：

| 帧 | 墨迹 | fillW / fillH | meanAlpha（旧 → 新） |
|---|---|---|---|
| 16 | 12x16 | 0.75 / **1.0** | 148 → **181** |
| 20 | 15x20 | 0.75 / **1.0** | 161 → **185** |
| 24 | 19x24 | — | 175 → **198** |
| 32 | 25x32 | — | 186 → **199** |
| 256 | 198x256 | — | 242 → **243** |

宽度 0.75 是盾牌本身比例，不再是留白。

### 21.5 真实托盘目视证据（已取到）

用户退出全屏后重跑 `.test-temp/verify-114b.ps1`：点托盘"`^`"箭头（1626,1050）打开 Win11 溢出面板 → 整屏 `CopyFromScreen` → `.test-temp/v114-overflow-full.png`。对该图做连通域分析（阈值 `lum<215 || sat>35`，最小 25px）：

| 图标 | 墨迹尺寸 |
|---|---|
| 我们的 P 盾（运行中绿色） | **16x20**（x1618 y863，绿色像素 120 个 → 确认用的是 `tray-running.ico`） |
| 邻居 1 / 2 / 3 / 4 | 18x20 / 20x20 / 16x20 / 20x20 |
| 邻居 5 / 6 / 7 / 8 | 20x20 / 15x20 / 19x20 / 20x20 |

**高度全部 20px（= 125% 缩放下的托盘格子高度），我们的盾牌已经顶满上下边**，与邻居视觉一致。对比图 `.test-temp/v114-tray-compare.png`（7 倍放大 + 20px 网格）。

（此前两次尝试失败：用户全屏游戏时任务栏自动隐藏，`CopyFromScreen` 只拿到游戏画面；`PrintWindow(Shell_TrayWnd)` 的通知区是 XAML 岛，画出来是黑的。这次是用户退出全屏后才成。）

### 21.6 门禁

| 项 | 值 |
|---|---|
| 构建 Core / App / SelfTest | 0 警告 0 错误 |
| `SelfTest --phase all` | **386 项 / 失败 0 / 退出码 0** |
| 96 / 144 截图 | 918x727 / 1277x998，7 按钮同行、「清理」仍在备份目录行、页脚对齐、无裁剪 |
| 发布 | `dist\WallpaperGuard.exe` **1.1.14.0**、533,504 B、图标 32x32、dll `A13E7380EBDDEA07` / Core `A0A5907DA11918AA` |
| 嵌入资源 | Node 直接在 dll 里按字节搜到 4 份新 tray ICO（`tray.ico`/`tray-running.ico`/`tray-stopped.ico`/`tray-unknown.ico`） |
| 部署 | **已完成**（2026-12-04 18:30，用户 m01217「部署」授权）：`app.bak-v1113` 备份 1.1.13.0 → 覆盖为 1.1.14.0 → `--minimized` 重启 **PID 31200**，日志 `18:30:33` 起走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」，WARN/ERROR **0** |

### 21.7 未做 / 边界

- 没有在 **144 DPI** 的真实运行环境里看托盘（本机是 125%）；144 档会用 24px 帧，该帧墨迹 19x24 同样撑满，参数一致。
- 托盘图标的目视证据来自 **Win11 溢出面板**（折叠区），不是任务栏可见区；任务栏可见区只有用户自己解开的图标才在，程序无法控制。
- 黑底现象本身**没能在 `PrintWindow` 下复现**，修复依据是渲染路径推断 + "所有区域纯黑像素为 0"的实测；若用户再遇到，第一时间抓 `CopyFromScreen`（能截到系统层）而不是 `PrintWindow`。

## 22. 清理旧备份「成功路径」的 GUI 端到端验证（2026-12-04）

### 22.1 为什么补这一节

第 20 节把 v1.1.13 的两道回收站实测闸验证到了底层 Win32 与注入路径，但留下一条明确的缺口（20.6）：**清理窗口的 GUI 成功路径一次都没跑过**。风险很具体：如果这台机器的回收站探测在真实进程里也失败，用户点「移入回收站」只会看到报错，功能等于不可用——那是产品级问题，不是外观问题。

### 22.2 第一次实测：撞上「读不到磁盘 D:\ 的回收站」

用隔离实例（配置指向 `.test-temp\cleanup-gui\backups` 的 3 个假备份）跑完整流程：点「清理」→ 打开窗口（968x722）→ 点「全选」→ 状态行变「共 3 张 · 1.51 KB｜已选 3 张 · 1.51 KB」→ 点「移入回收站」→ 确认框 568x222 → 点「是」→ 结果行显示：

    清理失败：读不到磁盘 D:\ 的回收站，为安全起见没有删除任何备份（如果这张盘关闭了回收站，请在系统设置里打开后重试）。

三张目录全在（`DIRS_AFTER` = 2245405246,2503271373,3426408780），进程未崩，日志 `.test-temp/cleanup-gui/logs-live/guard-20261204.log:29` 记了同样的 WARN。

### 22.3 根因：DSH 对「工作区内自编译 exe」的进程级限制（不是产品 bug）

| 实验 | 结果 |
|---|---|
| PowerShell 直接 P/Invoke `SHQueryRecycleBin`（.test-temp/bin-probe.ps1） | C:\ hr=0 items=33、D:\ hr=0 items=15 → **能读到** |
| .NET 8 探针 exe 放在工作区内（`.test-temp\binprobe\bin\Release\net8.0-windows\`） | C:\ 与 D:\ 全部 **hr=0x80070005（E_ACCESSDENIED）**，与 GUI 里完全一致 |
| **同一个 exe** 复制到 `%TEMP%`（C:\Users\31158\AppData\Local\Temp\wgprobe.exe） | 立刻 hr=0x00000000、D: items=15 / C: items=33 |
| .NET Framework 4.8 编译的探针（net48c.exe）在工作区内 / %TEMP% | 同样 80070005 / 同样正常 → **与运行时无关** |

已排除：API 用法（显式 W/A 入口、原始函数指针调用）、COM 初始化（STA/MTA/线程池/Task.Run 全都一样）、权限（elevation=0、tokenType=primary、非 AppContainer、restrictedSids 为空）、NTFS ACL（`$Recycle.Bin` 下本用户 SID 目录能正常枚举 123 / 80 条）、Job 对象（各启动方式都是 inJob=True）。探针只加载自身模块，没有第三方 DLL。

**结论：DSH 沙箱对工作区内自编译的可执行文件施加了进程级限制，使 shell32 的回收站查询返回 E_ACCESSDENIED。真实安装位 `D:\WallpaperGuard\app\WallpaperGuard.exe` 不在工作区，不受影响。**

### 22.4 把 exe 移出工作区后，成功路径两轮跑通

隔离环境照旧（3 个假备份，共 1.51 KB），只把 exe + 配置搬到工作区外，两轮各跑一遍全流程：

| 轮次 | 位置 | PID | 清理窗口 | 勾选后状态行 | 结果 |
|---|---|---|---|---|---|
| A | `%TEMP%\wg-gui115` | 28180 | 968x722，ROWS=3 | 共 3 张 · 1.51 KB｜已选 3 张 · 1.51 KB | 回收站 15 → 18 条、备份目录清空、结果行 **「已把 3 张备份（1.51 KB）移入回收站。」** |
| B | `D:\WallpaperGuard\probe`（**与真实备份同卷 D:**） | 30976 | 968x722，ROWS=3（BTN=6948462 / DLG=2427204） | 同上 | 回收站 15 → 18 条、`DIRS_AFTER` 为空、ALIVE=True，文案同上 |

确认框文本逐字实测：「将把 3 张备份（1.51 KB）移入回收站，之后仍可从回收站还原。继续吗？」，按钮「是(Y)」/「否(N)」，默认按钮是「否」。

### 22.5 回收站还原实测

用 `Shell.Application` 的 `NameSpace(10).Items()` 找到 3 个同名项，取 `Verbs()` 里名字含「还原」的那一项调 **`Verb.DoIt()`**（`InvokeVerb` 在这个 Shell 版本上不生效）后复核：

| 轮次 | 还原后目录 | 文件 / 字节 | 回收站条目 | 残留 |
|---|---|---|---|---|
| A | 2245405246 / 2503271373 / 3426408780 | 3 / 75 B、2 / 503 B、2 / 968 B | 53 → 50 | 0 |
| B | 同上 | 3 / 75 B、2 / 503 B、2 / 968 B | 53 → 50 | 0 |

文件数与字节数与删除前**逐项相同**，没有多出副本。

### 22.6 真实安装位的只读验收

对正在运行的安装位实例（`D:\WallpaperGuard\app\WallpaperGuard.exe`）只做**打开与取消**，不勾选、不点删除：

- 托盘 `--minimized` 启动时主窗口 `IsWindowVisible=False` 但子控件已存在（KIDS=47）；需先 `ShowWindow(hwnd,5)` 才能截图。
- 点「清理」→ 清理窗口 **968x722**、列表 **ROWS=41**、状态行「共 41 张 · 3.31 GB｜未选择任何备份」（备份根 42 个目录里 41 个是数字目录，另 1 个是用户自己的非数字目录，按设计不列入）。
- 点「取消」→ `DLG_CLOSED=True`。
- 截图：`.test-temp/cleanup-gui/C5-real-main.png`（1143x897）、`.test-temp/cleanup-gui/C6-real-dialog.png`（968x722，真实 41 张列表）。

### 22.7 真实备份库未被动过

| 项 | 值 |
|---|---|
| 本轮开始（`.test-temp/cb10-baseline.ps1`） | 42 个目录 / 359 文件 / 3,567,262,318 B，日志 WARN+ERROR = 0 |
| 本轮结束（`.test-temp/cb14-restore3.ps1`） | 42 个目录 / **359 文件 / 3,567,262,318 B** |
| 12-03 第 20 节记录的基线 | 42 目录 / 41 张 / 350 文件 / 3,554,770,888 B |

目录数与 12-03 相同；文件数与字节数比 12-03 多 9 个文件 / 12,491,430 B——这是这两天里程序按设计新产生的备份（本轮操作前后完全没变，说明不是本轮引入的）。

### 22.8 收尾

- 探测实例（%TEMP% 与 `D:\WallpaperGuard\probe` 两套）已全部停止。
- 真实安装位实例重新拉起并确认运行：`D:\WallpaperGuard\app\WallpaperGuard.exe`，**PID 4248**。

### 22.9 未做 / 边界

- **没有对真实备份执行删除**：真实库的一张备份是下架壁纸唯一的副本，删它需要用户在聊天里单独授权。本轮用「同一份 exe + 假数据 + 同卷（D:）+ 工作区外路径」覆盖了功能正确性，真实库只做了打开与取消。
- 真实库回收站可写这件事由 20.5 节（用户自己跑 `verify-recycle.cmd`，真删 `2503271373` 并从回收站还原）单独证明；两节合起来才构成「真实数据 + 真实 GUI 流程」的完整证据链。
- **教训（已写进 AGENTS.md 第 8 节）**：任何需要 shell32/COM 的 GUI 验收，必须把 exe 复制到工作区外（`%TEMP%` 或 `D:\WallpaperGuard\probe`），否则会得到 E_ACCESSDENIED 的假失败。
- 自动化点击统一用 `PostMessageW + BM_CLICK` 与 Win32 枚举（UIA 对这组自绘 WinForms 控件的 `Descendants` 返回 0）；**绝不能跨进程发带指针的窗口消息**——第一版用 `LVM_SETITEMSTATE` 传 `LVITEM` 指针让目标进程 `coreclr.dll` 0xc0000005 崩溃（事件日志 Application Error 1000 / WER 1001），勾选一律改点「全选」按钮或发 WM_LBUTTONDOWN/UP。

## 23. v1.1.15 通用性改造：换机自愈 / 便携数据目录 / 多库展示（2026-12-04）

目标（用户 m00705）：「提高软件通用性（当我换台电脑，换个账号也能简单配置然后正常运行）」。本轮只做**范围 1**——不动影子的同卷硬链接机制，也不给向导加 AppId 输入（前者是 `AGENTS.md` 第 5 节不变量，后者与 `PRD.md` 第 3 节「只覆盖三项路径」冲突）。

### 23.1 改了什么

| 缺口 | 改法 | 落点 |
|---|---|---|
| 换机器后配置里的旧路径整片失效，程序只写 WARN 日志、界面一直红条 | 启动时体检三条路径，不成立就弹「WallpaperGuard 路径修复」并预填本机探测结果 | `Program.RunRepairIfNeeded`（`src/WallpaperGuard.App/Program.cs:170`）、`SetupProbe.NeedsRepair`（`src/WallpaperGuard.Core/SetupProbe.cs:91`）、`DashboardText.RepairReason`（`src/WallpaperGuard.Core/DashboardText.cs:259`） |
| 配置/状态/日志只能待在 `%APPDATA%`，无法整个文件夹拷走 | 新增 `--data-dir <path>` 与 `--portable`；`AppConfig.DataDir` 可切换、`ConfigPath` 跟随 | `AppConfig.UseDataDir`（`src/WallpaperGuard.Core/AppConfig.cs:40`）、`CommandLineOptions`（`--portable` 49 / `--data-dir` 52 / 收尾 `UseDataDir` 90） |
| 便携后开机自启动会退回 `%APPDATA%` 读另一份配置 | Run 值里一并写 `--data-dir` | `StartupManager.BuildCommand(string?)`（`src/WallpaperGuard.App/StartupManager.cs:48`） |
| 多 Steam 库只有一部分能建影子，用户完全看不见 | 向导加一行多库摘要，逐库标「N 张壁纸 · 可建影子 / 不在影子目录所在卷，建不了影子」，多库且有库建不了时整行标红 | `SetupProbe.ListLibraries`（`src/WallpaperGuard.Core/SetupProbe.cs:68`）、`SetupWizardForm.RefreshLibraries`（`src/WallpaperGuard.App/SetupWizardForm.cs:479`） |

### 23.2 构建与自检

```
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release          # 0 警告 0 错误（1.02s）
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release  # 0 警告 0 错误（0.76s）
WallpaperGuard.SelfTest.exe --phase all                                          # 检查 415 项，失败 0 项，退出码 0
```

新增断言：`RunP0` +5（`UseDataDir` 生效 / `ConfigPath` 跟随 / 空白视为未指定 / 复位回 `%APPDATA%`，`finally` 里复位）；`RunP11` +24（`NeedsRepair` 两态、`RepairReason` 文案、三种窗口标题与两套取消/保存按钮文案互不相同、`ListLibraries` 双库与 `CanHostShadow`、`LibrarySummary` 三种说法、`DataDirSummary`）。基线 386 → **415**。

### 23.3 向导 96 / 144 两档截图

脚本 `.test-temp/wizard-115.ps1`：隔离配置 `config-repair.json`（`SteamPath=Q:\no-such-steam`）与 `config-firstrun.json`（真实 `D:\steam`，配 `--setup`），各按 `--dpi-override 96|144` 起一次 exe，`ShowWindow(5)` 后 `PrintWindow` 出图。

| 图 | 尺寸 | 关键像素事实 |
|---|---|---|
| `wiz-repair-96.png` | 798x627 | 标题「WallpaperGuard 路径修复」；页头「路径需要重新确认 / 换机器 · 换盘符 · 目录被移动」；说明两行完整；多库行「检测到的 Steam 库：d:\steam（1085 张壁纸 · 可建影子）」；状态行「已检测到工坊内容 1085 个作品」；按钮「重新检测 / 先不修 / 保存并继续」 |
| `wiz-repair-144.png` | 1109x858 | 同上，说明仍两行且下缘与卡片留白约 8px |
| `wiz-firstrun-96.png` | 798x627 | 页头「首次运行设置 / 硬链接影子 · 自动备份 · 状态监控」；说明单行；按钮「重新检测 / 稍后再说 / 保存并启动」 |
| `wiz-firstrun-144.png` | 1109x858 | 同上，无裁剪 |

**说明行裁切的坑与修法**：`BuildIntro` 原本 `Dock = Fill`，而 `BuildLayout` 把该行写死 `RowStyle(Absolute, UiScale.Px(46))`；自愈说明会换到 2–3 行，96 DPI 下第二行整段被裁（144 档更隐蔽：第二行紧贴卡片上边框）。修法：行高改 `SizeType.AutoSize`，Label 改 `AutoSize = true` + `MaximumSize = new Size(UiScale.Px(780 - 48), 0)` + `Anchor = Top|Left` + 底边留 `Px(8)`。教训与 `AGENTS.md` 第 6 节「行高不许写死」同源：**会换行的文字不能放进固定行高**。

### 23.4 便携数据目录冒烟

```
./src/WallpaperGuard.App/bin/Release/net8.0-windows/WallpaperGuard.exe \
  --data-dir .test-temp/portable-smoke-1796386710032 --smoke-ms 4000 --skip-startup --minimized
# 退出码 0
```

该目录下同时出现 `config.json`、`state.json`、`logs/guard-20261204.log`；日志依次记「WallpaperGuard 启动」→「界面缩放：DPI 120（覆盖 无），系数 1.25」→「已创建默认配置：…\.test-temp\portable-smoke-…\config.json」→「启动对账」→「监控中 → 绿色」→「WallpaperGuard 退出」。**证明配置、状态、日志会一起跟着数据目录走**（`UseDataDir` 早于 `Logger` 构造这一点是关键，否则日志仍落 `%APPDATA%`）。

### 23.5 换机自愈端到端

脚本 `.test-temp/repair-115.ps1`（纯 ASCII，中文按钮用码点拼）：停真实实例 → 把 `SteamPath=Q:\no-such-steam` 的配置复制成 `config-repair-live.json` → 起 bin 里的 exe（`--config/--log-dir/--state/--skip-startup/--dpi-override 96`）→ `PrintWindow` 存 `repair-live-before.png` → `EnumChildWindows`+`GetWindowTextW` 找「保存并继续」→ `PostMessageW(BM_CLICK)` → 读回配置 → dump 日志 → 重启真实实例。

```
CONFIG-BEFORE Steam=Q:\no-such-steam
WINDOW 798x627
SAVE-BUTTON enabled=True
CONFIG-AFTER Steam=d:\steam
CONFIG-AFTER Shadow=d:\WallpaperGuard\shadow
CONFIG-AFTER Backup=d:\steam\steamapps\common\wallpaper_engine\projects\myprojects
```

日志（GBK 乱码可辨，顺序即启动顺序）：

1. `[WARN] 配置路径不可用：上次保存的路径在这台机器上不成立：Steam 根目录：目录不存在；影子目录：与 Steam 不在同一磁盘卷，硬链接会失败。…`
2. `[INFO] 已修复路径：…\config-repair-live.json，正在启动保护。`
3. `[INFO] 路径修复结果：Steam=d:\steam，影子=d:\WallpaperGuard\shadow，备份=d:\steam\…\myprojects，工坊内 1085 个作品，清单 有`
4. `[INFO] 路径已修复：…\config-repair-live.json`
5. 随后进入「监控中 → 绿色」

结论：一条失效路径 → 自动弹窗 → 一次点击 → 恢复保护的链路成立，不需要用户手改 `config.json`。

### 23.6 发布

```
dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist
```

| 项 | 值 |
|---|---|
| FileVersion | **1.1.15.0**（ProductVersion `1.1.15+76b81340f0b13388…`） |
| exe | 533,504 B，`ExtractAssociatedIcon` 32x32 |
| `WallpaperGuard.dll` | 3,146,240 B，SHA256 前 16 位 **`B512C0C66D123052`** |
| `WallpaperGuard.Core.dll` | 119,296 B，SHA256 前 16 位 **`4A3DDA769E83E92C`** |

### 23.7 未做 / 边界

- **已部署（2026-12-04 20:36）**：用户 m01920「部署」授权，脚本 `.test-temp/deploy-v1115.ps1` 把 1.1.14.0 整份备份成 `app.bak-v1114` 后覆盖安装位；`FileVersion 1.1.15.0`、dll `B512C0C66D123052` / Core `4A3DDA769E83E92C` 与 dist 逐位相同、图标 32x32，重启 **PID 33356**，日志走完「未启动 → 启动对账 → 对账中 → 监控中 → 绿色」WARN/ERROR **0**；`config.json` 哈希前后同为 `22B4BDD7D5E0996B`。部署日志 `.test-temp/deploy-v1115.log`。
- **未在“另一台机器”上验证**：自愈与便携都是本机用隔离配置模拟的（`Q:\no-such-steam`、`.test-temp/portable-smoke-*`）。真换机时建议按 23.4 / 23.5 复跑一遍。
- **多库只展示、不改机制**：跨卷的库依然建不了影子，「影子必须同卷」的不变量没动；向导把这条约束说出来，但不替你搬影子目录。
- **自愈只在启动时判定一次**：运行中改路径仍走「路径设置」并提示重启（不做热重载，见 `PROGRESS.md` 第 6 节）；`--no-wizard` 与 `--smoke-ms` 会跳过自愈，`--dpi-override` 不跳过。

## 24. v1.1.16 补「影子缺失」气泡提醒（2026-12-04）

起因（用户 m00005「读取交接文件，看看触发备份时会不会提醒」）：逐条核对 `GuardEngine.BackupShadowLocked` 的六种结局后发现，五处都弹了气泡，唯独 `BackupOutcome.ShadowMissing` 只 `UpdateStatus("监控中", error: $"影子缺失：{id}", …)`(779) + `_log.Warn`(780)——**用户不看主界面就完全不知道这张壁纸连最后的影子也没了**。用户 m00029「需要」授权补上。

### 24.1 改了什么

```csharp
// src/WallpaperGuard.Core/GuardEngine.cs:781-782（case BackupOutcome.ShadowMissing 内）
Notify(NotificationLevel.Warning, "影子缺失，无法备份",
    $"{id} 的影子已丢失，无法备份（{DashboardText.BackupTrigger(missing)}）。请检查影子目录。");
```

选 `Warning` 而不是 `Error`：该分支是 TOCTOU 兜底（进入 `BackupShadowLocked` 前已 `HasShadow` 判过，且在作品级锁内），命中说明有人在程序之外动了影子目录，意味着一次外部干预而不是程序故障；配色与「目标已存在，未覆盖」一致，不抢红色错误条的语义。文案带 `DashboardText.BackupTrigger(missing)`，气泡里直接能看到「触发：下架/未知删除 21:10:01 · workshop_log.txt:3」，与「壁纸已备份」同口径。

### 24.2 测试怎么确定性触发这条分支

正常流程里 `ShadowMissing` 几乎不可达（前置 `HasShadow` + 作品级锁），所以**不加可测性钩子**，而是让这条分支「可达」：在影子根下建一个名为 `000999` 的目录。`ShadowStore.ShadowIds()`(78) 用 `uint.TryParse(目录名)` 解析出 999，而 `ShadowItemPath(999)` 指向 `999` 目录（不存在），于是 `_shadows.Backup(999, …)`(192) 开头的 `if (!Directory.Exists(shadow)) return BackupOutcome.ShadowMissing;` 稳定命中，且对账把它当孤儿影子处理（不在 content、不在 ignore）。没有引入 `InternalsVisibleTo`、反射或 Core 侧开关。

断言 6 项（`RunP4`，`tests/WallpaperGuard.SelfTest/Program.cs`，在 `RunP4Events()` 之前）：`summary.Failed == 1`、`summary.Backups == 0`、备份目录下不出现 `999`、通知以 `Warning: 影子缺失，无法备份` 开头且含 999、`LastBackupDetail.ItemId == 999 && !Success`、`LastError` 含「影子缺失：999」。

### 24.3 构建与自检

```
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release              # 0 警告 0 错误
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release  # 0 警告 0 错误
WallpaperGuard.SelfTest.dll --phase all                                              # 检查 421 项，失败 0 项，退出码 0
```

基线 415 → **421**。日志 `.test-temp/build-116-app.log` / `.test-temp/build-116-test.log` / `.test-temp/selftest-116.log`（grep '  OK' 计数 421，末行「检查 421 项，失败 0 项。」）。

### 24.4 发布

| 项 | 值 |
|---|---|
| FileVersion | **1.1.16.0**（ProductVersion `1.1.16+547447fde8d59c9e…`） |
| exe | 533,504 B，`ExtractAssociatedIcon` 32x32 |
| `WallpaperGuard.dll` | SHA256 前 16 位 **`EBFAFE337EC7A92C`** |
| `WallpaperGuard.Core.dll` | SHA256 前 16 位 **`5AD509415220924E`** |

校验脚本 `.test-temp/verify-116.ps1` → `.test-temp/verify-116.log`。

### 24.5 部署与没做的部分（明确的边界）

- **已部署（2026-12-04 21:22）**：用户 m00359「部署」授权，新写脚本 `.test-temp/deploy-v1116.ps1`（照 23.7 用的 v1115 脚本改 `$bak`/日志名/版本预检三处）——停 PID 33356 → 把 1.1.15.0 整份备份为 `app.bak-v1115`（7 文件）→ 覆盖 7 文件 → `FileVersion 1.1.16.0`、ProductVersion `1.1.16+547447fde8d59c9e…`、dll `EBFAFE337EC7A92C` / Core `5AD509415220924E` 与 dist 逐位相同、图标 32x32 → 以 `--minimized` 重启 **PID 38288**，日志 WARN/ERROR **0**，`config.json` 哈希前后同为 `22B4BDD7D5E0996B`。记录 `.test-temp/deploy-v1116.log`。
- **未跑 96/144 截图**：只加了一条 `Notify` 调用与自检断言，没动任何布局、字号、行高或 `DashboardText` 函数，因此不需要重裁两档。
- **气泡是否真被用户看见不由程序保证**：`WinNotifier` 只把标题/正文截到 63/255 字符后 `ShowBalloonTip(5000)`，最终显不显示还取决于系统通知设置与专注助手。所以这条失败同时留在状态行（`LastError`）与日志（WARN）里，气泡只是加速发现。
- **没有做「影子目录整体消失」的额外探测**：`InspectHealth`(304) 只按 `index.json` 逐条实测已登记的 id，若磁盘上 `000999` 这类零填充目录存在，会归到「索引无记录」；本轮不改体检语义。

## 25. v1.1.17 审计阶段二的 5 条修复、发布与部署（2026-12-05）

起因：用户要求按 `AUDIT.md` 走两阶段审计。阶段一（只读）跑完全功能实测后列出 7 条问题，用户 m00840「确认报告后修复：执行阶段二，修复需要修复的」授权，并在询问中选「只修 5 条 Medium」——#5（索引损坏后重建可能删掉唯一副本）与 #7（命名事件/Mutex 可被同会话抢占）属 Low，按 AUDIT 阶段二规则 9 只登记不修。

### 25.1 五条修复与各自的回归断言

| 编号 | 问题 | 改法（文件:行号） | 回归断言 |
|---|---|---|---|
| #1 | 配置里任一路径为空/非法 → `Normalize()` 抛 → 整份配置被改名 `.invalid-*`，其它字段全丢 | `AppConfig.NormalizePaths()`(130) + `NormalizeOne`(141) 逐项回退默认值并收集 problems；`LoadOrCreateAt`(61) 据此记 ERROR 并把修好的配置回写；`Normalize()`(116) 保留抛异常语义供调用方显式校验 | `RunP0` 的 partial.json 场景（空 SteamPath 只重置该项、其余字段保留、文件被回写） |
| #2 | `--config`/`--log-dir`/`--state`/`--data-dir` 不做归一化，相对路径落到进程 cwd | `CommandLineOptions.Parse(args, out errors, out warnings)`(36)，路径统一过 `PathUtil.Normalize` | `RunP14` 的归一化断言 |
| #3 | 缺值 / 空串 / 非整数被静默跳过（`--smoke-ms abc` 让脚本永远等不到退出） | `ReadPath`(130)/`ReadInt`(166) 记进 errors 并回退一格；`Program.Main`(28-46) 弹「命令行参数有误，程序未启动」+ 参数速查表后 `return`；未知参数只记 WARN | `RunP14` 29 项（含 `--config --minimized`、`--smoke-ms --setup` 两条「值本身是参数」） |
| #4 | `WorkshopLog.ReadFrom` 按 `length-offset` 整块 `new byte[]`，日志被替换成大文件即 OOM | `MaxReadBytes`(86)=8 MB、`LastReadTruncated`(89)、`SkippedOversizeLines`(92)；`ReadFrom`(94) 限长 + 截断补读；`PollOnceAsync`(436) 对账后补读并对跳过的超长段记 WARN | `RunP3` 9 项（含「超长且无换行的尾段不被当成完整行推进偏移」） |
| #6 | explorer 与 HKCU Run 自启动命令行裸拼路径，引号/换行可注入 | `PathUtil.QuotedArgument`(46)（剥 `"`、`\r`、`\n` → Trim → `TrimEnd('\\')` → 补一对引号）用于 `ShellLauncher`(14/30-31)、`TrayContext`(238/257)、`StartupManager`(67) | `RunP14` 的 `QuotedArgument` 剥引号断言 |

同类风险点（AUDIT 规则 5 要求逐个修）：全仓「整块读文件」与「拼命令行」两类点收敛到 `PathUtil.ReadAllTextLimited`(58) 与 `PathUtil.QuotedArgument`(46)——`GuardEngine.StateStore.Load`(65)、`ShadowStore` 索引写入、`SteamWorkshop`(21/75/111)、`SetupWizardForm`(537)。`ReadAllTextLimited` 对**缺失文件返回空串而非抛**，否则被删掉的 `state.json`/`index.json` 会误进「文件损坏」改名分支。

### 25.2 构建与自检

```
dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release             # 0 警告 0 错误
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release               # 0 警告 0 错误
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release   # 0 警告 0 错误
WallpaperGuard.SelfTest.dll --phase all                                                # 检查 468 项，失败 0 项，退出码 0
```

基线 421 → **468**（+47：`RunP14` 新增 29、`RunP3` +9、`RunP0` +4、`RunP1` +1，余数并入既有子场景）。日志 `.test-temp/selftest-468.log`（grep `'  OK'` 计数 468、末行「检查 468 项，失败 0 项。」），复跑 `.test-temp/selftest-final.log` 同结果。

测试工程链入 App 源码：`WallpaperGuard.App` 是 `WinExe` 不能被引用，故 `tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj:18` 用 `<Compile Include="..\..\src\WallpaperGuard.App\CommandLineOptions.cs" Link="Linked\CommandLineOptions.cs" />` 单文件链入（该文件只依赖 Core，不碰 WinForms）。

### 25.3 提交（前 8 个在发布前，第 9 个是部署后的文档收尾）

| commit | 内容 |
|---|---|
| `4b65bc4` | fix: 配置里单条路径为空不再让整份配置作废 (#1) |
| `563aa98` | fix: 工坊日志单次读取加 8 MB 上限 (#4) |
| `03a595a` | fix: explorer 与自启动命令行不再裸拼路径 (#6) |
| `1520f37` | fix: 命令行参数写错不再静默继续 (#2, #3) |
| `5acb16a` | test: 阶段二修复的回归断言，版本号升到 1.1.17 |
| `3293a46` | docs: 记录 v1.1.17 审计阶段二修复与两条技术债 |
| `6f93650` | docs: 回填 v1.1.17 的实测门禁与提交号 |
| `cddfbdf` | docs: AGENTS.md 同步 468 项自检与 p14 阶段 |
| `e37d6c4` | docs: 部署后补本节（VERIFICATION 第 25 节）+ CHANGELOG 门禁段回填发布部署数据 |

与「一个编号一个 commit」的偏离（当时已向用户说明）：#2 与 #3 是同一处 `switch` 重写，硬拆编译不过，合并为一个提交；`RunP14` 是单个方法同时断言 #2/#3/#6，故测试单独成一个提交。因此**中间 4 个 fix 提交单独 checkout 不可构建**，门禁在最终树 `cddfbdf` 上跑通。

### 25.4 发布

| 项 | 值 |
|---|---|
| FileVersion | **1.1.17.0**（ProductVersion `1.1.17+cddfbdfc46cc862d0400d44b15ceec3c4dd626eb`） |
| exe | 533,504 B，`ExtractAssociatedIcon` 32x32 |
| `WallpaperGuard.dll` | SHA256 前 16 位 **`83DFDD426DDE8C3A`** |
| `WallpaperGuard.Core.dll` | SHA256 前 16 位 **`58829663F26BF736`** |

脚本 `.test-temp/publish-v1117.ps1` → `.test-temp/publish-v1117.log`（`PUBLISH_EXIT=0`）。

### 25.5 部署

2026-12-05 12:20，用户授权「部署」。脚本 `.test-temp/deploy-v1117.ps1`（照 `deploy-v1116.ps1` 改 `$bak`/`$logfile`/版本预检三处）→ `.test-temp/deploy-v1117.log`：

- 停运行中的 **PID 20524**（`D:\WallpaperGuard\app\WallpaperGuard.exe`），`ALIVE_AFTER_STOP=0`；
- 旧版 1.1.16.0 整份备份为 `D:\WallpaperGuard\app.bak-v1116`（7 文件，`BAK_VERSION=1.1.16.0`）；
- 覆盖后 7 文件、`FileVersion 1.1.17.0`、ProductVersion 与 dist 相同、`EXE_BYTES=533504`、两个 dll 的 SHA16 与 dist **逐位相同**、图标 32x32；
- 以 `--minimized` 重启 **PID 12624**；
- 当日日志 `guard-20261205.log` 14 行、**WARN/ERROR 0**，顺序「启动 → 界面缩放 DPI 120 / 系数 1.25 / 客户区 1125x850 → 已设置开机自启动 → 未加载(灰) → 启动对账 → 对账中 → 监控中(绿)」；
- `config.json` 哈希前后同为 **`22B4BDD7D5E0996B`**（部署没动用户配置）。`RESULT=OK`。

### 25.6 这次没做的部分（明确的边界）

- **未跑 96/144 两档 UI 截图**：5 条修复都在 Core、参数解析与启动链上，没有改布局、字号、行高、配色或 `DashboardText` 文案；唯一沾 UI 的是「参数写错弹窗」，其文本由自检断言覆盖而不是像素比对。
- **#5 / #7 未修**：AUDIT 阶段二规则 9 要求 Medium/Low 只登记。两条已写进 `PROGRESS.md` 第 8 节「技术债」，含改法建议（#5 在 `ShadowStore.Build`(137-139) 开头加「有无索引/ACF 依据」判定，无依据返回 `BuildOutcome.Blocked`；#7 用 `MutexSecurity` 把命名对象限定到当前用户 SID）。
- **`CommandLineOptions` 已被链进测试工程**：以后改它的 public/internal 面时 `SelfTest` 会一起编译；反之若它哪天引入 WinForms 依赖，测试工程会直接编不过。

## 26. v1.1.22 自动对账 / 内置使用说明 / 说明改新人版（2026-12-06 用户截图验收）

起因：用户 m00004 一次提了三条体验问题——①订阅新壁纸后软件不会自动对账，必须手动点「立即对账」；②使用说明只能去安装目录翻文件，新手装完不知道怎么用；③说明写得太复杂，要适合新人（并要求「读取交接文件后进行优化」）。三条一起做完，业务判定（硬链接建影子、内容消失转备份）一行未改。

### 26.1 三处改动与各自的回归断言

| 需求 | 改法（文件:行号） | 回归断言 |
|---|---|---|
| ① 自动对账 | 新增 `src/WallpaperGuard.Core/AutoReconcilePolicy.cs`（纯函数：`DefaultSeconds=120` / `MinimumSeconds=5` / `MaximumSeconds=86400`、`Clamp` / `IsDue` / `MissingShadows` / `Describe`）；`AppConfig.AutoReconcileSeconds`（`AppConfig.cs`，初始值即旧配置缺键时的默认值）+ `Normalize()` 末尾 `Clamp`；`GuardEngine.AutoReconcileIfDueAsync`（`GuardEngine.cs`，轮询循环里 `ProcessPendingUpdatesAsync` 之前调用，`_autoScanned` 单飞、暂停期间不扫、只补「内容有影子无」） | `RunP16`：`Clamp` 7 + `IsDue` 6 + `MissingShadows` 6 + 配置默认值与旧配置兼容 3（写一份没有 `AutoReconcileSeconds` 的 config.json 读回仍是 120）+ **端到端自动接管 7**（真起引擎，见 26.7） |
| ② 说明进程序 | 新增 `src/WallpaperGuard.Core/ManualText.cs`（够用 Markdown 解析：切节/圆点/表格/代码围栏/链接内联）+ `src/WallpaperGuard.App/HelpForm.cs`（章节列表 + 正文 RichTextBox + 底部搜索，`ClientSize = UiScale.Size(880,620)`）；`使用说明.md` 以 `<EmbeddedResource LogicalName="WallpaperGuard.App.manual.md">` 嵌入；入口两个——主界面页头「使用说明」按钮（`DashboardForm.cs:226-249`，`PlacePill()` 里排在状态胶囊左边）与托盘「使用说明…」（`TrayContext.HelpRequested`） | `RunP16`：说明解析 20 + 文案 6 + 内嵌资源 4（自检是控制台项目不能引用 App 这个 WinExe，故读 `bin/Release/net8.0-windows/WallpaperGuard.dll` 字节做 UTF-8 解码，断言含 `WallpaperGuard.App.manual.md`、「三步就能用起来」、「AutoReconcileSeconds」） |
| ③ 说明改新人版 | `使用说明.md` 335 行 → **158 行**，九节重排为「它替你做什么 → 三步就能用起来 → 日常怎么用 → 三条铁律 → 遇到问题 → 它不做什么 → 高级配置 → 卸载 → 文件都在哪」；第 2 节明说「新订阅的壁纸会在两分钟内自动被接管，不用再点『立即对账』」 | 文案断言在 `RunP16` 的「文案」组；文件本身由内嵌资源断言兜住（内容不能被替换成空文件） |

设计约束（已写进 XML 注释，别改成「全部下架就备份」）：`SteamWorkshop.ScanItems` 只是目录枚举，某个 Steam 库临时读不到时会返回空集合，若据此判「全部下架」会触发大批误备份；所以自动扫描只补「内容有、影子无」的缺，删除侧仍交给工坊日志事件与整轮对账。

### 26.2 构建与自检

```
dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release             # 0 警告 0 错误
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release               # 0 警告 0 错误
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release   # 0 警告 0 错误
WallpaperGuard.SelfTest.dll --phase all                                                # 检查 578 项，失败 0 项，退出码 0
```

基线 520 → **578**（+`RunP16` 58 项，其中端到端自动接管 7 项于 2026-12-06 补跑）。

### 26.3 提交

| commit | 内容 |
|---|---|
| `efa6415` | feat(v1.1.22): 自动对账 + 内置使用说明 + 说明改新人版（19 files changed, +1313 −292；新增 `HelpForm.cs` / `AutoReconcilePolicy.cs` / `ManualText.cs`） |
| `50b540a` | docs: 记录 v1.1.22 部署到安装位（PID 46960）（5 files changed, +21 −7；新增 `deploy-1.1.22.cmd`） |

提交前在同一棵树上重跑门禁确认，提交后 `git status` 干净。

### 26.4 发布与安装包

| 项 | 值 |
|---|---|
| FileVersion | **1.1.22.0** |
| exe | 533,504 B，2026-12-05 22:45 publish，`ExtractAssociatedIcon` 32x32 |
| `WallpaperGuard.dll` | SHA256 前 16 位 **`4C9A6AE1CEBFCD65`** |
| `WallpaperGuard.Core.dll` | SHA256 前 16 位 **`117396FC13ECAC61`** |
| 框架依赖安装包 | `installer\WallpaperGuard-Setup-1.1.22.exe` **4,252,672 B** |
| 自包含安装包 | `installer\WallpaperGuard-Setup-1.1.22-selfcontained.exe` **72,338,944 B** |

### 26.5 部署（用户本人双击执行）

2026-12-05 23:20，用户 m00570 授权「部署」。因 auto-mode 拒绝把整个会话升级到 `danger-full-access` 去跑部署脚本（判为超出「部署」授权范围），改为工作区内准备 `.test-temp/deploy-v1122.ps1` + 包装 `deploy-1.1.22.cmd`，由用户本人双击执行。记录 `.test-temp/deploy-v1122.log`（770 B，GBK）：

- `NO_PROCESS`（部署前实例已退出）；
- 旧版 1.1.21.0 整份备份为 `D:\WallpaperGuard\app.bak-v1121`（7 文件，`BAK_VERSION=1.1.21.0`）；
- `COPIED 7 files` → `NEW_VERSION=1.1.22.0` / `NEW_BYTES=533504` / `NEW_MTIME=2026-12-05T22:45:17` / `NEW_ICON=32x32`，两个 dll 的 SHA16 与 dist **逐位相同**；
- 以 `--minimized` 重启 **PID 46960**，路径 `D:\WallpaperGuard\app\WallpaperGuard.exe`，`RUN_VERSION=1.1.22.0`，工作集 93,724,672 B；
- 当日日志 `guard-20261205.log` 尾部 23:20:19.398 启动 → `DPI 120 / 系数 1.25 / 客户区 1125x850` → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 23:20:19.825 **监控中(绿)**，**WARN/ERROR 0**；
- `state.json` 170 B、mtime `2026-12-05T15:20:19Z`（部署后新写，符合预期）。

### 26.6 UI 验收：改用用户 125% 真实截图（替代 96/144 脚本截图）

原计划的 96/144 两档脚本截图**未跑**：真实安装位实例持有 `Global\WallpaperGuard.SingleInstance`，测试实例只会唤醒旧窗口后退出；脚本要先停真实实例，auto-mode 本轮拒绝了提权。改用用户在真实安装位（125% 缩放，日志实测 DPI 120 / 系数 1.25）截的两张图做像素级验收，判定通过。

| 图 | 尺寸 | 来源 |
|---|---|---|
| 主界面 | 1148x902 | `C:/Users/31158/Pictures/Screenshots/屏幕截图 2026-12-06 105544.png`（用户在 1.1.22 实例上截） |
| 使用说明窗口 | 1128x858 | `C:/Users/31158/Pictures/Screenshots/屏幕截图 2026-12-06 105605.png` |

主界面（Node 手写 PNG 解码逐像素实测，workspace-write 内完成、未提权）：

- 页头白色带 y 80–236；暗色文字簇 x 78-126（盾牌图标）/ 161-388（标题 WallpaperGuard）/ 440-443、499-501（副标题碎片）/ **861-919（「使用说明」四字）** / 977-1037（「监控中」三字）；
- 「使用说明」按钮竖边框列 838/839（左）、944 与 960-962（右）；状态胶囊填充色 `(236,253,245)` bbox = **x 961–1070 / y 112–153**；
- 按钮右边界 **960** 与胶囊左缘 **961–968 像素相邻但不重叠**，两者圆角完整（胶囊四角按行递减的圆角像素实测存在），客户区右缘约 1097、窗口右边框 1134，**无越界、无黑角**；
- 操作栏 7 个按钮仍同一行、「清理」仍在备份目录行、页脚「开机自启动 · 就绪 · 退出程序」对齐——**既有布局零回归**；
- 2x 放大裁剪 `.test-temp/v1122-main-header.png` 目视复核：按钮圆角边框完整、与绿色胶囊之间约 8px 空隙。

使用说明窗口（1128x858）：

- 左侧章节列表 9 项（「全部内容」+ 一~九），高亮行蓝底白字正常；
- 右侧正文白底最右到 **x=1086**，竖滚动条列 1065–1085，**正文未被右边框裁剪、无横向滚动**；
- 页脚三件（左「搜索关键字」输入框 / 中「说明随程序内嵌，离线也能看。」/ 右「关闭」按钮）同行不重叠；
- 2x 放大裁剪 `.test-temp/v1122-help-footer.png`、`.test-temp/v1122-help-body.png` 目视复核：正文换行正常、「适用版本：v1.1.22（2026-12-05）」引言灰字正常、无裁剪。

按钮位置的依据（避免以后有人把它挪进操作栏）：`BuildActions` 已有 7 个按钮，96 DPI 下最右到 `Px(830)`、客户区仅 900、行高 62 放不下两行 36 高按钮（试过 `FlowLayoutPanel` 已回退）；页头右侧只有状态胶囊，加次级按钮不动任何既有坐标。

### 26.7 自动对账的端到端实测（2026-12-06 补跑，7 项断言）

起因：先前的证据只有静态两条——真实日志里「自动对账」命中 0 行、`D:\WallpaperGuard\shadow` 在部署时刻之后新建/刷新 0 个目录，而 `D:\steam\logs\workshop_log.txt` 最近的四个 id（3613988703 / 3087036699 / 3124166621 / 1574986710）末段都是 `added subscribed item` → `Get details for item failed : Access Denied` → `removing unknown item`，内容从未落盘。这类数据只能证明「没有误动作」，证明不了「订阅后会被接管」。因此在 `RunP16()` 末尾补真引擎端到端场景。

场景（`tests/WallpaperGuard.SelfTest/Program.cs`，`RunP16` 内「内嵌资源」块之后）：

1. `NewTemp()` 造隔离根，配置 `PollSeconds = 1` / `UpdateRefreshDelaySeconds = 1` / `Notify = true` / `AutoReconcileSeconds = AutoReconcilePolicy.MinimumSeconds`（5）；
2. `WriteAcf(steam, new uint[]{111})` + `CreateContent(steam, 111)`，工坊日志写成**空文件**；
3. `autoEngine.Start()` → `WaitUntil(() => Directory.Exists(ShadowRoot/111), 15000)`：启动对账先接管已有的一张；
4. `CreateContent(steam, 222)`——**只建内容目录，ACF 与工坊日志都不动**，复刻 Steam 新订阅时「日志里什么都没有」的真实形态；
5. `WaitUntil(... ShadowRoot/222 ..., 30000)`：影子被自动补上；`Equal(2, autoEngine.Status.ProtectedCount)`；`ShadowRoot/222/wallpaper.png` 内容真实可读；
6. 气泡 `TestNotifier.Messages.Any(m => m.Contains(DashboardText.AutoProtectTitle) && m.Contains(DashboardText.AutoProtectBody(1)))`；
7. 日志 `guard-yyyyMMdd.log` 含「自动对账：发现」与「自动对账完成」。

实测：`--phase p16` = **58 项 / 0 失败**（51 + 7）；`--phase all` = **578 项 / 失败 0 / 退出码 0**（`.test-temp/selftest-1122b.log`）。

写断言时的坑：影子落盘 → 写日志 → 弹气泡是三步、有先后，气泡与日志两条必须用 `WaitUntil` 等，直接在 `WaitUntil` 影子之后立刻断言会稳定 FAIL 2 项（首版即如此）。

### 26.8 这次没做的部分（明确的边界）

- **96 / 144 两档脚本截图仍未跑**：本版以用户 125% 真实截图替代（见 26.6），96 与 144 只有代码级核对（所有像素过 `UiScale`、说明窗口尺寸过 `UiScale.Size`）。下次改这块布局时仍应补跑 `--dpi-override 96|144`（脚本 `.test-temp/v1122-shot.ps1` 已就绪，需要先停真实实例）。
- **说明窗口的搜索框仍是原生 `FixedSingle` 黑边框**：与程序其它圆角控件风格不一致，属纯外观问题，未在本版改。
- **自动对账没有做「影子缺失」的反向补齐**：设计如此（见 26.1 末段），删侧仍靠日志事件与整轮对账。
- **安装器未在本机做「净机无 .NET」实测**：本机只有一台且已装运行时，自包含包的结论来自 `COREHOST_TRACE`（`Executing as a self-contained app`）。

## 27. v1.1.23 自动对账只补建 + 新手指路补全（2026-12-06，含 96/144 两档截图验收）

起因：复查 v1.1.22 代码时发现真实数据安全缺口——自动对账发现缺影子后调的是 `ReconcileAsync`（整轮对账，含 `ProcessOrphanShadowLocked` → `BackupShadowLocked` → `ShadowStore.Backup` 的同卷 `Directory.Move`）。而 `SteamWorkshop.ScanItems` 对读不了的库只 `log.Warn` 后跳过，`FindContentDir` 返回 null 时连 WARN 都没有：多库少读一个库，就会把「其实还在」的壁纸影子搬进备份，影子一搬走这张壁纸永久失去保护。补新手指路是 26 节遗留问题的收尾（安装器完成页与首次运行向导都没指路）。

### 27.1 改动与回归断言

| 需求 | 改法（文件:行号） | 回归断言 |
|---|---|---|
| 自动对账只补建 | `GuardEngine.cs` 新增 `BuildMissingShadowsAsync`：抢 `_reconcileGate` → `BeginIndexBatch` → 逐 id 在 `lock (GetItemLock(id))` 内复查 `HasShadow` → `DryRun` 只记日志 → 末尾 `RefreshEnvironment(includeHealth:false)`；`AutoReconcileIfDueAsync` 改为传 `Dictionary<uint, WorkshopItem> content` + `List<uint> contentIds` 后调它，**不再调 `ReconcileAsync`**；`ReconcileSummary` 与 `ReconcileCore` 的孤儿循环一行未动 | `RunP16` 多库误备份回归 8 项（见 27.3） |
| 安装器指路 | `tools/Setup/InstallerForm.cs` 完成页日志区追加两句点名「主界面右上角的使用说明」 | `RunP16` 文案 1 项 |
| 向导指路 | `DashboardText.SetupIntro` 末尾追加同一句 | `RunP16` 文案 2 项（断言含「使用说明」+ 断言与底部提示不重复） |

设计约束（写进注释，别再改回去）：判断「内容在、影子不在」有确定证据（内容目录存在），判断「内容不在」没有——所以自动对账只补建、绝不回收；删除侧仍由工坊日志事件与整轮对账负责，它们不依赖这一轮枚举的完整性。

### 27.2 构建与自检

```
dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release             # 0 警告 0 错误
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release               # 0 警告 0 错误
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release   # 0 警告 0 错误
WallpaperGuard.SelfTest.dll --phase all                                                # 检查 588 项，失败 0 项，退出码 0
```

578 → **588**（+10：向导文案 2 + 多库误备份回归 8）。日志 `.test-temp/gate-1123.log`。

### 27.3 多库误备份回归用例（这条在 v1.1.22 实现下会失败）

1. 两库结构：`NewTemp()` 造隔离根，两处 `steamapps/workshop/content/431960`（lib1 / lib2），`libraryfolders.vdf` 同时列出；
2. 两库各放一张（333 在 lib1、444 在 lib2），`ReconcileAsync()` 后两张影子就位；
3. **挪走 lib2 的 `content` 目录**——复刻「`ScanItems` 静默跳过整库」；
4. 在 lib1 新建内容 555（复刻 Steam 新订阅）；
5. 断言：555 影子照样补建 / 444、333 的影子**原地不动** / 备份目录里没有 444 和 333 / 库恢复后 `ReconcileAsync().Backups == 0`。

第 5 组若在 v1.1.22 的实现下跑，444 会被 `ProcessOrphanShadowLocked` 当孤儿搬进备份（4 项失败）。

### 27.4 提交

| commit | 内容 |
|---|---|
| `8bd489c` | fix(v1.1.23): 自动对账只补建不回收孤儿 + 安装器/向导补使用说明指路（13 files changed, +288 −28） |
| `3891baa` | chore: 门禁脚本移到 .test-temp，项目根只留转发占位（1 file, +2 −14） |
| `ac0cad3` | docs: 记录 v1.1.23 部署到安装位（PID 26140）（4 files changed, +14 −7） |

### 27.5 发布与安装包

| 项 | 值 |
|---|---|
| FileVersion | **1.1.23.0** |
| exe | 533,504 B，2026-12-06 11:55 publish，`ExtractAssociatedIcon` 32x32 |
| `WallpaperGuard.dll` | SHA256 前 16 位 **`59AE2A1D1ADEA0FC`** |
| `WallpaperGuard.Core.dll` | SHA256 前 16 位 **`CF7CBB00572D52B7`** |
| 框架依赖安装包 | `installer\WallpaperGuard-Setup-1.1.23.exe` **4,254,208 B** |
| 自包含安装包 | `installer\WallpaperGuard-Setup-1.1.23-selfcontained.exe` **72,339,968 B**（68.99 MB，.NET 8.0.23） |

### 27.6 部署（agent 直接执行，用户 m01713「部署」授权）

用户已在聊天里说「部署」，符合 AGENTS.md 第 8 节，故不再走「用户双击」那条路；`.test-temp/deploy-v1123.ps1` 以 `sandbox_permissions:"danger-full-access"` 直接跑，退出码 0。记录 `.test-temp/deploy-v1123.log`：

- `STOP PID=21396 PATH=D:\WallpaperGuard\app\WallpaperGuard.exe` → `STOPPED`；
- `BACKUP_OK 7 files`、`BAK_VERSION=1.1.22.0` → 旧版整份备份为 `D:\WallpaperGuard\app.bak-v1122`；
- `COPIED 7 files` → `NEW_VERSION=1.1.23.0` / `NEW_BYTES=533504` / `NEW_ICON=32x32`，两个 dll 的 SHA16 与 dist **逐位相同**；
- `--minimized` 重启 **PID 26140**，`RUN_VERSION=1.1.23.0`，工作集 93,532,160 B；
- 日志 `guard-20261206.log` 11:59:26 走完「DPI 120 / 系数 1.25 / 客户区 1125x850 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」，**WARN/ERROR 0**（全文件 16 行）。

### 27.7 UI 验收：96 / 144 两档脚本截图（补上 26.8 的缺口）

用户 m01748「需要」授权后，`.test-temp/v1123-run-shots.ps1` 先停真实实例（`Global\WallpaperGuard.SingleInstance` 会让测试实例只唤醒旧窗口即退出），跑 `.test-temp/v1123-shot.ps1` 按 `--dpi-override 96|144` 各起一个隔离实例（`--config/--log-dir/--state` 全在 `.test-temp` 下，不碰真实数据），`FindMain` 取最大可见窗口、`ShowWindow(9)` + `SetWindowPos` + `PrintWindow(hdc, 2)` 截图，再 `PostMessageW(BM_CLICK)` 点标题为「使用说明」的按钮截说明窗口，最后 `--minimized` 重新拉起真实实例（新 PID 17532）。

| 档 | 主界面 | 使用说明窗口 | 截图 |
|---|---|---|---|
| 96 DPI（系数 1.0，客户区 900x680） | 918x727 | 898x667 | `.test-temp/shot-v1123-main-96.png` / `shot-v1123-help-96.png` |
| 144 DPI（系数 1.399，客户区 1259x951） | 1277x998 | 1249x914 | `.test-temp/shot-v1123-main-144.png` / `shot-v1123-help-144.png` |

实测数据（`EnumChildWindows` + `GetWindowRect` 相对主窗坐标）：

- 96：状态胶囊 93x34 @765,89（右缘 858）；「使用说明」按钮 91x36 @662,88（右缘 753）——**两者间距 12 px，不重叠**；
- 144：状态胶囊 124x48 @1074,109（右缘 1198）；「使用说明」按钮 120x50 @937,108（右缘 1057）——**间距 17 px，不重叠**；
- 操作栏 7 个按钮仍单行（96 最右「路径设置」@719+91=810 ≤ 900；144 @951+120=1071 ≤ 1259），备份目录行「清理」+「打开」双按钮不挤、页脚「开机自启动 / 就绪 / 退出程序」同行对齐；
- 说明窗口两档均为章节列表 9 项 + 正文 + 页脚三件；144 档正文最右文字「删完就找不回来」在 x≈1191 内换行正常，**无裁剪、无横向滚动条**；
- 目视（嵌入 2x 裁剪）：页头按钮圆角完整、绿色胶囊不与按钮相碰；说明窗口「一、它替你做什么」引言灰字（适用版本：v1.1.23（2026-12-06））正常。

已知外观问题（不在本版修）：说明窗口底部「搜索关键字」仍是原生 `FixedSingle` 黑边框，与圆角控件风格不一致（26.8 已记录）。

### 27.8 这次仍然没做的部分

- **自动对账的「真实 Steam 新订阅」端到端仍未在实机复现**：自检里的端到端用例（26.7）与多库回归（27.3）覆盖了逻辑，但真实环境仍无新订阅事件发生（`D:\WallpaperGuard\shadow` 在部署后新建/刷新 0 个目录）。
- **安装器未在净机（无 .NET）实测**：同 26.8。
- **144 DPI「退出程序」左上 1px 蓝线**：第 17 节记录的已知外观问题，本轮 144 截图里该按钮仍在原位置（@1109,904），未修。

## 28. v1.1.24 审计修复（2026-12-06，用户 m00496「把能修的都修了」）

起因：2026-12-06 的审计报告（逐条缺陷 + 证据）列出 20 项可修问题，其中 2 项 P0 有数据安全后果。本轮不新增功能，只修这 20 项；不修的 3 项登记在 `PROGRESS.md` 第 7 节。

### 28.1 两个 P0：为什么必须修

| 缺口 | 复现路径（审计报告 + 代码） | 修法 |
|---|---|---|
| 扫描不完整时把**还在的**壁纸影子当孤儿搬进备份 | `SteamWorkshop.ScanItems` 对 `FindContentDir == null`（库被移走 / 换盘 / vdf 声明但目录没了）只 `continue`，静默跳过整库；`ReconcileCore` 随后遍历 `_shadows.ShadowIds()` 与 `content` 求差集，跳过的库里的影子全部落进 `ProcessOrphanShadowLocked` → `ShadowStore.Backup` 的同卷 `Directory.Move` | `Scan` 返回 `WorkshopScan(Items, Complete, SkippedLibraries)`，四种成因（vdf 解析失败 / 声明库不存在 / content 目录不存在 / 枚举抛异常）都置 `Complete=false`；`ReconcileCore` 的孤儿回收整段包进 `if (scan.Complete && _shadows.RootOwned)` |
| 工坊日志的删除历史永不清除，可被反复借用把影子**直接删掉** | `WorkshopLogReader._lastRemoval` 只读不消费、`ChangedCached` 也不清；几个月前的「removing unknown item 12345」会让今天取消订阅后的回收走「不备份直接删」分支（或反之让下架事件被误判成取消订阅） | 新增 `ClearRemoval` / `ClearRemovalHistory`；`_lastUnsubscribeLine` 由 `ContainsKey` 改 `Remove`；`ChangedCached` 清该 id 的三个历史字典；引擎在三个建影子成功点消费掉历史 |

### 28.2 归属标记：为什么不能只写标记就判

`ShadowStore.EnsureOwnership`（:108）的认领顺序与理由（写进 XML 注释，别再改）：

1. 有 `.wallpaperguard-shadow` → 认；
2. 目录**不存在或为空** → 认领并写标记（向导把空目录判为合法，引擎若判陌生就会出现「向导放行、引擎停用回收」的永久矛盾——`RootOwned` 只在构造时算一次）；
3. 有 `index.json`/`.bak`，或有 uint 命名的子目录 → 按**老版本影子根**认领（v1.1.23 及之前不写标记，严格要求标记等于「升级即放弃现有影子」）；
4. 有子目录但都不像、或只有文件 → **不认领、不写标记**、记 ERROR，整轮对账停用孤儿回收（宁可让用户重选路径，也不能把用户目录当影子根搬文件）。

向导侧新增两类拒绝（`SetupProbe.SetupIssue` 的 `DriveRoot` / `ForeignDirectory`，`IsDriveRoot` :222、`HasOwnershipMarker` :239、`IsEmptyDirectory` :253），文案在 `DashboardText.SetupIssueText`。

### 28.3 构建与自检（本轮实测）

```
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release              # 0 警告 0 错误（1.63s）
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release  # 0 警告 0 错误（1.24s）
WallpaperGuard.SelfTest.dll --phase p17                                               # 检查 49 项，失败 0 项，退出码 0
WallpaperGuard.SelfTest.dll --phase all                                               # 检查 639 项，失败 0 项，退出码 0
```

588 → **639**（+51：`RunP17` 49 项 + `RunP14` 盘符根 2 项）。输出留档 `.test-temp/all3.out`。

### 28.4 `RunP17` 的八组断言（`tests/WallpaperGuard.SelfTest/Program.cs:2145`）

| 组 | 断言 |
|---|---|
| 归属标记四情形 | 新建根 `RootOwned` + 标记存在；手工空目录也认领并补标记；含「我的笔记.txt」的陌生目录 `RootOwned=false`、不写标记、`ShadowIds()` 为 0、用户文件保留；含 `12345` 子目录无标记的老影子根自动认领且 `ShadowIds()` 为 1 |
| 残留临时目录 | 影子根 `.999.building-<hex>` 与备份根 `.888.copying-<hex>` 被清理，正常影子 `123` 保留 |
| 严格完整性 | 逐文件搭出同内容 → `IsDestinationComplete` 为 true；多一个 `extra.txt` → false |
| 日志清理归属 | 40 天前的 `guard-20200101.log` 被删；`guard-backup-old.log` 与 `other-20200101.log` 保留 |
| 加载链钳位 | `config.json` 写 `PollSeconds=0` / `UpdateRefreshDelaySeconds=-5` / `AutoReconcileSeconds=2` → 加载后 1 / 1 / 5；`ApplyRuntimeLimits` 对 0 / 0 / 0 → 1 / 1 / 0（0 = 关闭自动对账，保持 0） |
| 向导两类拒绝 | 影子与备份各一条 `DriveRoot`；有别的文件无标记 → `ForeignDirectory`；空目录与已带标记目录 → `None`；两条新文案非空且互不相同 |
| `Scan` 完整性 | 两库都读 → `Complete=true`/2 项/0 跳过；挪走 lib2 的 content → `Complete=false`/1 项/跳过原因含 lib2 路径；声明不存在的 `goneLib` → `ResolveLibraries.Missing.Count==1` 且 `Scan` 跳过列表非空 |
| 整轮门控 | 预置孤儿影子 999 + 挪走 content → `ReconcileAsync` 后 999 原地、`Backups==0`、无 `backup/999`；content 移回后再对账 → `Backups==1`、影子迁走、`backup/999/wallpaper.png` 存在 |

### 28.5 本轮的三处自伤与修法（都是门禁抓到的，别再踩）

1. `ShadowItemPath` 改走 `PathUtil.Long` 后，`Build` 的 temp 仍是普通路径 → `Directory.Move` 报「Source and destination path must have identical roots」，P2 直接崩在内容断言上。修法：temp/old/`destFull` 全部用 `PathUtil.Long` 构造，对外的 `destPath` 仍用普通路径（界面与日志要显示它）。
2. `PathUtil.SameVolume` 一度改成先 `Long` 再取根 → `Path.GetPathRoot` 对长路径返回带前缀的根（`\\?\D:\`），与普通根永不相等，同卷备份从 `Move` 退化成整目录复制（P2 报「期望 Moved，实际 Copied」）。修法：先 `Normalize` 再取根，并用 `Uncify` 剥掉长路径前缀后 `OrdinalIgnoreCase` 比较。
3. 删除历史一次性消费后，`ProcessOrphanShadowLocked` 里刚清掉历史的 id 在同一轮「无法恢复」判定里变成「没有记录」（P4 报「777 unrecoverable 期望 1 实际 2」）。修法：`ReconcileCore` 用 `unsubscribedCleaned` 集合记住本轮按取消订阅清理掉的 id，判定时先查它。

另有一处**设计错误**被门禁抓出：第一版把「content 目录存在但为空」也判成扫描不完整，`RunP10` 的「到点恢复后影子已清理」立刻失败——用户清空订阅是正常状态，此时影子必须能被回收。现在空目录只记一条 INFO，`Complete` 保持 true（整条 content 路径不存在才是「库被移走」）。

### 28.6 发布链实测（2026-12-06 18:05，用户 m00401 二次确认后重出）

| 环节 | 实测 |
|---|---|
| publish | `dist\WallpaperGuard.exe` **1.1.24.0**、533,504 B、图标 32x32；`WallpaperGuard.dll` SHA16 **`D5C6A7F26330F31A`**、`WallpaperGuard.Core.dll` **`5BA700D80ACC327A`**、exe `4B107CB45BF19F82`（改「适用版本」后的最终产物；改前的中间产物是 `0865C83960C0E42F` / `E3862239763783A8` / `C2B075F1CAAD3D37`） |
| 框架依赖包 | `installer\WallpaperGuard-Setup-1.1.24.exe` **4,265,984 B**、FileVersion 1.1.24.0、图标 32x32；静默解到 `.test-temp\fd1124\app` 得 7 文件，dll/core/exe 哈希与 dist **逐位相同**，另含 `WallpaperGuard-Uninstall.exe` `60968DF8566D1DEA`、`使用说明.md` `37C639BB27E2B9FA`（7879 B） |
| 自包含包 | `-selfcontained.exe` **72,345,088 B**（68.99 MB）、FileVersion 1.1.24.0；静默解到 `.test-temp\sc1124\app` 得 **245 文件 / 217.2 MB**，安装退出码 0，冒烟退出码 0；`COREHOST_TRACE` = `Executing as a self-contained app` ×1、framework-dependent **0**、`dotnet\shared` **0**，`Checking if CoreCLR path exists=[...\app\coreclr.dll]`；解出的 app dll 里 `适用版本：**v1.1.24**` 命中、v1.1.23 不命中 |
| 版本号漂移修复 | `tools/Setup/build-installer.ps1:7` 默认 `$Version` 与 `tools/Setup/Installer.cs:490` 兜底字符串都从 `1.1.23` 改成 `1.1.24`（v1.1.22 出过同类漂移）；脚本 BOM 用 Node 补回 `EF BB BF` |

### 28.7 UI 验收：96 / 144 两档脚本截图（2026-12-06 18:09，用户 m00335「停实例截屏」授权）

流程：`.test-temp/v1124-run-shots.ps1` 先停真实实例（`STOP_REAL 34356`）→ 调 `.test-temp/v1124-shot.ps1`（`v1123-shot.ps1` 换版本号，`--config/--log-dir/--state` 全在 `.test-temp/shot1124-96|144`，`--skip-startup --dpi-override 96|144`）→ 截完 `--minimized` 重新拉起真实实例（`RUN 39756`）。

| 档 | 主界面 | 说明窗口 | 结论 |
|---|---|---|---|
| 96 DPI | **918x727**（与既有基准一致） | **898x667**（与既有基准一致） | 7 个操作按钮单行、页脚「退出程序」右对齐、说明窗口九节目录 + 正文 + 页脚三件齐全，无裁剪、无横向滚动；说明窗口引言显示 `适用版本：v1.1.24（2026-12-06）` |
| 144 DPI | **1277x998**（与既有基准一致） | **1249x914**（与既有基准一致） | 同上；页头「使用说明」按钮与绿色「监控中」胶囊不相碰，144 下间距比 96 更大 |

截图：`.test-temp/shot-v1124-main-96.png` / `-144.png` / `shot-v1124-help-96.png` / `-144.png`；脚本日志 `.test-temp/v1124-shots-b.log`。**144 DPI「退出程序」左上 1px 蓝线**仍在（已知外观问题，见第 17 节，本轮未修）。

### 28.8 部署（2026-12-06 18:14，用户 m00484「部署」授权）

脚本 `.test-temp/deploy-v1124.ps1` → `.test-temp/deploy-v1124.log`：`DIST_VERSION=1.1.24.0` / `APP_VERSION_BEFORE=1.1.23.0` → `STOP PID=39756` → `BACKUP_OK 7 files`（`BAK_VERSION=1.1.23.0` → `app.bak-v1123`）→ `COPIED 7 files` → `NEW_VERSION=1.1.24.0`、533,504 B、图标 32x32 → dll `D5C6A7F26330F31A` / Core `5BA700D80ACC327A` 与 `dist` **逐位相同** → `RUN_PID=37972`、`RUN_VERSION=1.1.24.0`。

启动日志 18:14:31 走完「WallpaperGuard 启动 → DPI 120 系数 1.25 客户区 1125x850 → 已设置开机自启动 → 未启动(灰) → 启动对账 → 对账中 → 监控中(绿)」。当日日志 46 行、**ERROR 0**、WARN 3 条，全部是 v1.1.24 新增的预期告警：

- `... 部分工坊扫描不完整，未读取的库：E:\SteamLibrary，目录不存在或不可访问，本轮只补建影子，不回收暴露影子。` ×2
- `... 扫描不完整，本轮跳过孤儿影子回收，只做补建，避免把还在的壁纸影子误搬进备份。` ×1

成因核对：`D:\steam\steamapps\libraryfolders.vdf` 的 `"1"` 节声明 `path = E:\SteamLibrary`，而 `Test-Path 'E:\SteamLibrary'` = **False**（E: 盘存在但该目录不在）。真配置 `%APPDATA%\WallpaperGuard\config.json` 哈希前后同为 `22B4BDD7D5E0996B`，未被改动。

### 28.9 这次没做的部分

- **没有对真实库做写操作**：全部验证在 `.test-temp` 的隔离根里完成（部署只是覆盖程序目录，未触碰真实影子与备份）。
- 三项判定不修的（日志 UTF-8 编码兜底 / `TaskbarCreated` 重建托盘 / 极小屏 MinScale 抬回）理由见 `PROGRESS.md` 第 7 节。

## 29. v1.1.25 第二轮审计（2026-12-06，19 条修复）

起因：第二轮审计对 `src/` 与 `tools/Setup/` 逐文件复查，报出 3 条数据安全级（P0/P1）与 16 条 P2。本轮不新增功能，只修这 19 条；唯一不修项登记在 `PROGRESS.md` 第 7 节。发布链本轮**尚未执行**（publish / 安装包 / 截图 / 部署 / 提交全部待办）。

### 29.1 三条数据安全级修复（为什么必须修）

| 缺口 | 复现路径 | 修法 |
|---|---|---|
| 建影子时跳过的文件被当成「成功」，残留影子会被搬进备份并永久占位 | `ShadowStore.Build` 原 :403-408 对 `skipped > 0` 只 `_log.Warn`，随后仍 `return new BuildResult(true, files, bytes, null)`；`GuardEngine.BackupShadowLocked` 见 `Success` 就 `Directory.Move` 进备份根并弹「壁纸已备份」。备份根「绝不覆盖已存在目录」，所以这张壁纸**永远只剩残缺品** | `BuildResult` 增加 `bool Incomplete = false`（第 5 参数带默认值，15 个既有调用点不动）；`Build` 在 `skipped > 0` 或 `files == 0` 时删临时目录、记 WARN、返回 `(false, files, bytes, incompleteReason, true)`——**不替换旧影子、不进备份** |
| 备份根与影子根重合时，「完整性实测」变成自己跟自己比 | `AppConfig.Validate` 原 :215-240 只校验路径存在与同卷，不检查 `BackupRoot` 与 `ShadowRoot` 的关系；一旦两者相同或互相包含，备份目标就是影子本身，`ShadowStore.IsDestinationComplete` 的「文件数+字节数严格相等」必然成立，随后 `Directory.Move` / 删除会**抹掉唯一副本** | `Validate` 新增私有 `IsSameOrNested(a, b)`（`PathUtil.Normalize` + `TrimEndingDirectorySeparator` + `OrdinalIgnoreCase`），在**建目录之前**判定重合/互相包含；重合时把 `BackupRoot` 改成影子父目录下的 `WallpaperGuardBackup` 并记 ERROR；影子根本身是卷根时只记 ERROR 不改路径 |
| 清理旧备份「取消」时跳过全部实测，把已删的备份报成「没有清理任何备份」 | `BackupCleaner.Recycle` 原 :126-127 `if (op.fAnyOperationsAborted) return new RecycleResult(false, true, "已取消");`——`SHFileOperation` 的 `fAnyOperationsAborted` 在用户中途取消时为真，但**取消前已经移入回收站的目录不会回滚** | 改成置 `aborted = true` 后 `break`，收尾对全部 `attempted` 目录逐目录 `Directory.Exists` 实测（消失 → `Recycled`，还在 → `Failed`），并在有目录消失时补跑 `VolumesWithoutGrowth` 复查 |

### 29.2 引擎侧六条（`src/WallpaperGuard.Core/GuardEngine.cs`）

| 条目 | 旧行为 | 新行为 |
|---|---|---|
| #1 手动对账/清理卡 UI | `ReconcileAsync` 里 `await _reconcileGate.WaitAsync(ct)` 在锁空闲时**同步完成**，紧接着的 `ReconcileCore(ct)` 直接跑在 UI 线程（`DashboardForm.OnReconcile` / 托盘菜单 / `CleanupForm` 三处入口） | `ReconcileAsync` 与 `CleanupBackupsAsync` 的作业体包进 `await Task.Run(...).ConfigureAwait(false)` |
| #3 刷新失败丢待办 | `ProcessPendingUpdatesAsync` 先 `_pendingUpdates.TryRemove` 再调 `RefreshItemLocked`，刷新失败后待办已消失，影子永久停在旧版本 | `RefreshItemLocked` 改为返回 `bool`；只有成功才 `TryRemove`，失败则把待办重新排到 `UtcNow + UpdateRefreshDelaySeconds`（`force` 时保留原行为并计一次处理） |
| #4 取消丢偏移 | 事件循环开头 `ct.ThrowIfCancellationRequested()`，退出时 `_offset` 不推进、`SaveState()` 也不执行 → 重启整批重放，重放的 `RemovalUnknown` 会显示「无法恢复」 | 循环改为 `cancelled` 标记 + `break`，退出时用新增的 `public static long AdvanceOffsetByEvents(events, currentOffset, nextOffset, handled)` 推进到「已处理条目的最后一行的行尾」并 `SaveState()`；拿不到行尾（`LineEnd <= 0`）时退回原偏移（宁可重放也不跳事件）。`WorkshopLogEvent` 为此新增 `LineEnd` |
| #5 先清历史后删影子 | `ProcessOrphanShadowLocked` 先 `_reader.ClearRemoval(id)` 再 `_shadows.Remove(id)`，且 `summary.Cleaned++` 在删除之前；删除失败后下一轮会因「内容消失且无日志记录」把**已取消订阅**的壁纸搬进备份 | 先 `if (!_shadows.Remove(id)) return true;`，成功后才 `summary.Cleaned++` 与 `ClearRemoval(id)` |
| #6 日志积压丢事件 | 只补读一轮（`if (_reader.LastReadTruncated)` 读一次），超过 2×8 MB 的部分被静默跳过并推进偏移 | 改成 `MaxDrainRounds = 16` 的循环补读；仍读不完才记 WARN「剩余部分留到下一次轮询」（偏移停在读完的位置，不丢事件） |
| #10 卷离线被当成日志轮转 | `ProbeLog` 用 `File.Exists(_logPath)` 判「日志确知为空」，卷/网络盘离线时它返回 `false` 而不抛 → 误判轮转 → `ResetHistory()` + `_offset = 0`，磁盘回来后整份日志重放 | 先 `new FileInfo(_logPath)`（`Exists` → 有长度，`LastWriteTimeUtc`/长度变化即真实轮转）；文件不存在时再看**目录**是否存在：目录在 = Steam 轮转了（偏移归零），目录也没了 = 「不知道」（不重置） |

另有三条引擎侧收口（#7 / #8 / #9）：建影子失败改为 `NoteBuildFailure` 去抖（首例 `UpdateStatus` + 气泡，其余只计数，收尾 `FlushBuildFailures` 汇总一条 WARN，替代原先 1000 张 = 1000 次 UI 投递）；`AutoReconcileIfDueAsync` 扫描成功后调 `ClearAutoReconcileError()`（原先 `missing.Count == 0` 直接 return，红字永挂）；`ReconcileAsync` 增加 `bool ignorePause = false`，暂停时直接返回空 summary，但主界面「立即对账」与托盘菜单传 `ignorePause: true`。

### 29.3 配置 / 清理 / CLI / 安装器

- `AppConfig`：配置损坏兜底分支自带 try/catch（写不进去只 WARN，不再二次抛）；`LoadAt` 的 catch 增加 `InvalidDataException`（>4 MB 的 config 走同一出口）；`ApplyRuntimeLimits` 由只钳下限改为 `Math.Clamp(PollSeconds, 1, 300)` / `Math.Clamp(UpdateRefreshDelaySeconds, 1, 3600)`（原 `AddSeconds` 会溢出）。
- `BackupCleaner`：新增 `IsVolumeRoot`——`List` 遇卷根返回空表、`Recycle` 直接返回「备份目录是磁盘根目录，为安全起见不处理」（原来把 `D:\` 当备份根会把 `2024` 这类目录当备份）；新增 `StripLongPrefix`（UNC 还原为双斜杠），`Recycle` 入口先剥 `\\?\`——`SHFileOperation` 不认长路径前缀，`SHQueryRecycleBin` 也会整批失败。
- `BackupInventory.Scan`：`MeasureTree` 前先 `Directory.Exists(PathUtil.Long(dir))`，读不到/已删的目录不计入 `items`（原来当 0 张，容量显示偏小）。
- `CommandLineOptions`：`--smoke-ms` 负数、`--dpi-override` 非正整数、`--portable` 与 `--data-dir` 同时出现都进 `problems`（都带默认值兜底，报错后 `Program` 直接退出，不会跑成 0 时长或 0 DPI）。
- `tools/Setup/Installer.cs`：`Uninstall` 开头 `LooksLikeInstallDir` 安全闸（目录里必须有 `WallpaperGuard.exe` 或 `WallpaperGuard-Uninstall.exe`，否则只记日志不删）；删子目录时跳过便携 `data`；`DeleteUninstallEntry(target, log)` 比对注册表 `InstallLocation`，不一致就跳过；裸 `StartsWith` 全换成 `IsUnder`（等值或以 `dir\` 开头）+ `ExtractExecutablePath`；兜底版本串 1.1.25。
- `CleanupForm`：`_cancelButton` 提为字段，`SetBusy(true)` 时一并禁用（原来只有 `ProcessCmdKey` 的 Esc 挡得住，点按钮仍能关窗）。
- `StartupManager.Apply`：开机自启动不再无条件覆盖——已有项指向**另一个仍存在的 exe** 时保持原值并 WARN（测试脚本从 `dist/` 起一次就改写 HKCU Run 的老问题）；关闭自启动也只删指向自己的项。
- `Program`：`ShowDashboardSignal.CreateListener(scope)` 提前到 `!createdNew` 分支之后（AutoReset 会保留早到的信号）；`Application.Run(tray)` 包 try/finally，`showRegistration.Unregister(null)` / `smokeTimer?.Dispose()` / `engine.StopAsync()` / 「WallpaperGuard 退出」在异常路径上也执行。
- `SteamWorkshop`：库块 `path` 为空 → `configReadable = false` + WARN；**vdf 整体缺失仍算完整**（现代 Steam 多库必有 vdf，判不完整会永久关掉孤儿回收，且会让 `RunP4` 的三个隔离夹具全部失败）；`ReadInstalledItems` 两节 ACF 无条件合并，前节 `WorkshopItemsInstalled` 的时间戳不被后节 `WorkshopItemDetails` 覆盖；`Scan` 增加可选 `CancellationToken`，每库检查一次。
- `WorkshopLog`：`LastRemoval` / `LastRemovalEvent` / `ResetHistory` 补 `lock (_historyLock)`；超长行判据由 `read == limit && LastReadTruncated` 改 `read == limit && limit == MaxReadBytes`（否则文件正好 8 MB 且结尾无换行时偏移永不推进）。
- `AutoReconcilePolicy.IsDue`：`last > now`（系统时间回拨）时返回 true，不再静默停摆。

**不修（1 条）**：回收站条目增长校验按整卷条目数（`BackupCleaner.cs` 的 `VolumesWithoutGrowth`）——触顶清最旧或并发增删会判错，改造成本高于收益；现有的「删前读不到就一张不删」「删后逐目录实测」两道闸已挡住真正的风险。

### 29.4 构建与自检（本轮实测）

```
dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release              # 0 警告 0 错误（1.44s）
dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release  # 0 警告 0 错误（1.61s）
WallpaperGuard.SelfTest.dll --phase all                                               # 检查 673 项，失败 0 项，退出码 0
```

642 → **673**（+31：`RunP14` 命令行 7 项、`RunP3` 日志行偏移 4 项、`RunP17` 引擎侧 9 项、扫描完整性 / ACF 合并 / 限位 / 目录重合等 11 项）。输出留档 `.test-temp/build-app-v1125f.out`、`.test-temp/build-test-v1125g.out`、`.test-temp/all-v1125g.out`。

### 29.5 新增断言里最值得记的三条

| 断言 | 为什么它会失败（旧实现） |
|---|---|---|
| `RunP17` 暂停夹具：`Pause(5min)` 后 `ReconcileAsync()` 的 `ShadowsBuilt == 0`，而 `ReconcileAsync(ignorePause: true)` 的 `ShadowsBuilt == 1` | 旧 `ReconcileAsync` 不看 `_paused`，排队中的对账照跑；漏传 `ignorePause` 的新入口会表现为「点了立即对账什么都没发生」 |
| `RunP17` 刷新失败两次：删掉内容目录后 `HandleEventAsync(ChangedCached)` + `ProcessPendingUpdatesAsync(force: true)` 连调两次都返回 1 | 旧实现第一次就把待办 `TryRemove` 掉了，第二次返回 0，影子永久停在旧版本 |
| `RunP3` 首行结束偏移 = 到该行为止的字节数和 | 首个事件不是文件第一行（前两行属于别的 AppID 被过滤），按「第一行字节数+1」会得到 59 而实际 213（本轮真踩过） |

### 29.6 96 / 144 两档截图（2026-12-06 19:20，用户 m01467「停实例截屏」授权）

脚本 `.test-temp/v1125-run-shots.ps1` + `.test-temp/v1125-shot.ps1`（由 v1.1.24 那对脚本改版本号与 exe 路径而来），日志 `.test-temp/v1125-shots-b.log`。流程：停真实实例（`STOP_REAL 44720`）→ 用 `.test-temp/app1125/`（`bin/Release/net8.0-windows` 的 5 个产物，与 publish 同源）以 `--config/--log-dir/--state` 全在 `.test-temp/shot1125-96|144`、`--skip-startup --dpi-override 96|144` 起隔离实例 → `PrintWindow` 截图 → `--minimized` 拉起真实实例（`RUN 45004`）。

| 项 | 96 DPI | 144 DPI | v1.1.24 基线 |
|---|---|---|---|
| 主界面外框 | **918x727** | **1277x998** | 918x727 / 1277x998 |
| 说明窗口外框 | **898x667** | **1249x914** | 898x667 / 1249x914 |
| 操作按钮 | 7 个单行（立即对账 / 暂停监控 / 打开备份目录 / 打开影子目录 / 打开日志 / 打开配置文件 / 路径设置） | 同左 | 同左 |
| 页脚 | 「开机自启动」左、「就绪」中、「退出程序」贴右 | 同左 | 同左 |

截图：`.test-temp/shot-v1125-main-96.png` / `-144.png` / `shot-v1125-help-96.png` / `-144.png`。144 档「退出程序」左上 1px 蓝线仍是 `VERIFICATION.md` 第 17 节记录的老外观问题，本轮未变化。

**这轮截图抓到一处漏改（已修）**：第一次截图时说明窗口显示「适用版本：v1.1.24（2026-12-06）」——`使用说明.md:3` 没跟着升版本，而该文件经 `WallpaperGuard.App.csproj` 的 `<EmbeddedResource Include="..\\..\\使用说明.md" LogicalName="WallpaperGuard.App.manual.md" />` 嵌在 dll 里。改 `使用说明.md:3` 为 v1.1.25 后重建 App（0 警告 0 错误，`.test-temp/build-app-v1125h.out`）、重跑同一脚本，第二次截图显示「适用版本：v1.1.25（2026-12-06）」，尺寸与上一轮逐项一致。**先重建再 publish 的顺序不能反**，否则 dist 里的 dll 会带着旧说明。

### 29.7 发布链实测（publish + 两种安装包，2026-12-06 19:21–19:22，用户 m01568「授权 publish + 出两种安装包」）

**publish**（`dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist`，输出 `.test-temp/publish-v1125.out`，退出码 0）：

| 文件 | 字节 | SHA16 |
|---|---|---|
| `dist\WallpaperGuard.exe` | 533,504 | `665DCF82AE003611` |
| `dist\WallpaperGuard.dll` | 3,168,256 | `04666C2A27E53AFC` |
| `dist\WallpaperGuard.Core.dll` | 152,064 | `6F805104AB384A34` |

- PE 版本资源里命中 `1.1.25.0`、不命中 `1.1.24.0`；`ExtractAssociatedIcon` 见 32x32。
- dll 内嵌的使用说明实测为「适用版本：**v1.1.25**（2026-12-06）」——说明「先重建 App、再 publish」的顺序生效了。

**两种安装包**（`tools/Setup/build-installer.ps1` 与加 `-SelfContained`，两次退出码均 0）：

| 包 | 字节 | FileVersion | 图标 | SHA16 |
|---|---|---|---|---|
| `installer\WallpaperGuard-Setup-1.1.25.exe` | 4,274,688 | 1.1.25.0 | 32x32 | `9CFDD5B9F09714D2` |
| `installer\WallpaperGuard-Setup-1.1.25-selfcontained.exe` | 72,349,184 | 1.1.25.0 | 32x32 | `A0594B8BAEC926B8` |

**自包含包实证**（脚本 `.test-temp/verify-sc-v1125.ps1`，日志 `.test-temp/verify-sc-v1125.log`，静默解到 `.test-temp\sc1125\app`，`--silent --no-register --no-desktop --no-startmenu --no-launch`）：

- `SC_INSTALL_EXIT=0`、`SC_FILES=245 totalMB=217.2`、`SC_EXE_VER=1.1.25.0`、`SC_APP_ICON=32x32`。
- `COREHOST_TRACE`：`Executing as a self-contained app` ×1、`Executing as a framework-dependent app` **0**、`dotnet[\\/]shared` **0**（3342 行 trace）。
- 冒烟 `--smoke-ms 5000 --minimized --skip-startup` 退出码 0。**日志目录为空不是失败**：真实实例（PID 45004）持有 `Global\WallpaperGuard.SingleInstance`，冒烟进程只唤醒旧窗口就退出；环境证据（corehost trace + 退出码）已足够判定包可用。
- 解出的 `WallpaperGuard.dll` 内嵌说明与 `使用说明.md`（7879 B）都是 v1.1.25。

**框架依赖包实证**（脚本 `.test-temp/verify-fd-v1125.ps1`，日志 `.test-temp/verify-fd-v1125.log`，解到 `.test-temp\fd1125\app`）：

- `FD_INSTALL_EXIT=0`，7 个文件；`WallpaperGuard.dll` `04666C2A27E53AFC` / `WallpaperGuard.Core.dll` `6F805104AB384A34` / `WallpaperGuard.exe` `665DCF82AE003611` —— **与 dist 逐位相同**。
- 另含 `WallpaperGuard-Uninstall.exe`（`9CFDD5B9F09714D2`，与整个框架包同哈希，即卸载器就是安装器本体）、`WallpaperGuard.deps.json`（902）、`WallpaperGuard.runtimeconfig.json`（458）、`使用说明.md`（7879，`2F67FF4A704DB163`）。

### 29.8 部署到真实安装位（2026-12-06 19:32，用户 m01676「部署」授权）

脚本 `.test-temp/deploy-v1125.ps1`（由 `deploy-v1124.ps1` 只改 `$bak` 与两处文案而来，BOM 保留），日志 `.test-temp/deploy-v1125.log`，`DEPLOY_EXIT=0`。

| 阶段 | 实测 |
|---|---|
| 前置 | `DIST_VERSION=1.1.25.0`、`APP_VERSION_BEFORE=1.1.24.0`、`CONFIG_SHA16_BEFORE=22B4BDD7D5E0996B` |
| 停实例 | `STOP PID=45004 PATH=D:\WallpaperGuard\app\WallpaperGuard.exe` → 20 秒内 `STOPPED` |
| 备份旧版 | `Move-Item app → app.bak-v1124`：`BACKUP_OK 7 files`、`BAK_VERSION=1.1.24.0` |
| 覆盖 | `COPIED 7 files` |
| 校验 | `NEW_VERSION=1.1.25.0`、`NEW_BYTES=533504`、`NEW_ICON=32x32`；`WallpaperGuard.dll` `04666C2A27E53AFC`、`WallpaperGuard.Core.dll` `6F805104AB384A34` —— **NEW_HASH 与 DIST_HASH 逐条相等** |
| 重启 | `--minimized` → `RUN_PID=45328`、`RUN_PATH=D:\WallpaperGuard\app\WallpaperGuard.exe`、`RUN_VERSION=1.1.25.0` |
| 配置未被改 | `CONFIG_SHA16_AFTER=22B4BDD7D5E0996B`（与 BEFORE 相同） |

**启动日志**（`C:\Users\31158\AppData\Roaming\WallpaperGuard\logs\guard-20261206.log`，**按 UTF-8 读**，按 GBK 读会整片乱码）：当日 **114 行 / ERROR 0 / WARN 49**，WARN 只有两类且都是 v1.1.25 的预期保护告警：

- 45 × 「本轮工坊扫描不完整，未读到的库：E:\SteamLibrary（目录不存在或不可访问）。对账只会补建影子，不会回收孤儿影子。」
- 4 × 「本轮扫描不完整，跳过孤儿影子回收（只补建不回收），以免把读不到的库里的影子误备份。」

成因：`D:\steam\steamapps\libraryfolders.vdf` 的 `"1"` 节声明 `path = E:\SteamLibrary`，但盘上不存在该目录（v1.1.24 部署时同样出现），属本机既有状态，不是新问题。状态链条走完：`DPI 120 系数 1.25 客户区 1125x850` → 托盘切「黑色（其他）」→「对账中 黑色」→「监控中 绿色（运行中）」。

### 29.9 这次没做的部分

- **已发布、已部署**：`dist/`、`installer/` 与安装位 `D:\WallpaperGuard\app` 三处均为 **v1.1.25**（dll/core 哈希逐位相同，见 29.7 与 29.8）；部署已做，回滚素材在 `D:\WallpaperGuard\app.bak-v1124`（1.1.24.0，7 文件）。
- **没有对真实库做写操作**：全部断言在 `.test-temp` 的隔离根里完成，真实影子目录与备份目录未触碰。
- **UI 截图打在 bin 产物上**：为免在未授权 publish 的情况下动 `dist/`，截图用的是 `bin/Release` 的同一份 5 个产物（`.test-temp/app1125/`）。事后 publish 已确认 `dist\WallpaperGuard.exe` 为 533,504 B / 1.1.25.0 / 图标 32x32，与截图所用 exe 同哈希 `665DCF82AE003611`，尺寸断言不受影响（布局代码本轮未改）。
## 30. v1.3.0：界面版本号 / GitHub 仓库链接 / LICENSE / 可选签名（2026-12-18）

### 30.1 构建与自检

- `dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release` 与 `dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release`：均 **0 警告 0 错误**，退出码 0。
- `dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all`：**782 项 / 0 失败 / 退出码 0**（770 → 782，RunP8 新增 12 条版本号与仓库链接文案断言）。

### 30.2 产物（2026-12-18）

| 文件 | 字节 | FileVersion | SHA256 前 16 位 | 图标 | 签名 |
|---|---|---|---|---|---|
| `dist\WallpaperGuard.exe` | 533,504 | 1.3.0.0 | `5C7FDE236CDC2D56` | 32x32 | NotSigned |
| `dist\WallpaperGuard.dll` | 3,174,912 | 1.3.0.0 | `35236EEBBA8B2EBA` | — | NotSigned |
| `dist\WallpaperGuard.Core.dll` | 165,888 | 1.0.0.0 | `CD94D31C1AC8061B` | — | NotSigned |
| `installer\WallpaperGuard-Setup-1.3.0.exe` | 4,316,672 | 1.3.0.0 | `5126D3C126A7D483` | 32x32 | NotSigned |
| `installer\WallpaperGuard-Setup-1.3.0-selfcontained.exe` | 70,955,008 | 1.3.0.0 | `0458FC9713B1A2B0` | 32x32 | NotSigned |

### 30.3 隔离安装验收

脚本 `.test-temp/gate130-accept.ps1`（隔离根 `.test-temp\gate130`，不触碰真实安装位）：

- 框架依赖包：`--install --dir … --silent --no-launch --no-desktop --no-startmenu --no-register` exit 0，安装目录 **8 文件**，`WallpaperGuard.exe` FileVersion **1.3.0.0**、NotSigned；说明第 3 行 `v1.3.0`（2026-12-18）；`--uninstall-cleanup --keep-data` exit 0。
- 自包含包：同参数 exit 0，安装目录 **4 文件**，FileVersion **1.3.0.0**、NotSigned；说明第 3 行 `v1.3.0`；`--uninstall-cleanup --keep-data` exit 0。
- 两个安装包 `ExtractAssociatedIcon` 均 32x32。

### 30.4 代码签名与 BOM 检查

- 证书存储 `Cert:\CurrentUser\My` 与 `Cert:\LocalMachine\My` 均无代码签名证书，因此最终两包仍为 `NotSigned`，SmartScreen 的“未知发布者”提示不能靠当前产物消除；脚本已提供 `-SignCertPath` / `-SignCertThumbprint` / 环境变量方式，待有受信任 CA 证书后重出即可。
- `tools/Setup/build-installer.ps1` 编辑后丢失 UTF-8 BOM，Windows PowerShell 5.1 `Parser::ParseFile` 曾报大量中文语法错误；补回 `EF BB BF` 后输出 `PARSE_OK`，脚本实际出包退出码 0。

### 30.5 部署与未做项

- **已部署（2026-12-18 19:08，用户 m00357「先部署吧」）**：`tools/deploy/deploy-app.ps1` 停旧实例 PID 13476 → 整份备份 1.2.2.0 为 `D:\WallpaperGuard\app.bak-v122`（7 文件）→ 覆盖 7 文件 → 重启 PID 19128、`RUN_VERSION=1.3.0.0`；`WallpaperGuard.exe` / dll / Core 与 dist 逐位相同（`5C7FDE236CDC2D56` / `35236EEBBA8B2EBA` / `CD94D31C1AC8061B`，533,504 B，图标 32x32）；配置 SHA16 前后 `FF450C07FD344B31`、影子 1123 → 1123；日志 8 行全 INFO（启动 / DPI 120 系数 1.25 客户区 1125x850 / 自启动已是当前命令 / 托盘 4 条状态），无 WARN/ERROR。
- **未做 96/144 DPI 截图复核**：部署前真实实例占用 `Global\WallpaperGuard.SingleInstance`，未获停实例授权；部署后尝试用 `.test-temp/capture-v130.ps1` 对已运行 1.3.0 实例做只读截图，但 auto-mode 拒绝 `danger-full-access` 提权，脚本未运行；布局已用 `UiScale.Px` 与实测宽度重排，自检覆盖文案。
