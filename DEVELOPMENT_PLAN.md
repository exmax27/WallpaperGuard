# WallpaperGuard 开发计划

> 依据：PRD.md v1.1（v1.1 在 v1.0 基础上增补主界面）
> 目标：按阶段交付可运行、可验证、数据安全的 Windows 托盘工具
> 执行原则：每个阶段必须有可执行验证命令和明确完成标准；未通过验证不进入下一阶段。

## 0. 总体排期与门禁

| 阶段 | 内容 | 预计 | 门禁 |
|---|---|---|---|
| P0 | 仓库骨架、配置、文档 | 0.5 天 | dotnet build 通过 |
| P1 | 核心基础：路径、日志、ACF/KeyValues、Steam 扫描 | 1 天 | 单元自检通过 |
| P2 | 硬链接影子：建立、刷新、清理、备份 | 1.5 天 | 影子/备份自检通过 |
| P3 | 日志监听：解析、偏移、轮换、历史原因 | 1 天 | 日志自检通过 |
| P4 | 对账引擎：启动对账、事件处理、并发锁 | 1.5 天 | 场景自检通过 |
| P5 | 托盘应用：单实例、自启动、通知、菜单 | 1 天 | 手工启动/退出通过 |
| P6 | 真实数据只读扫描、演练、验收 | 1 天 | PRD 验收 1-10 |
| P7 | 发布打包、README、交付 | 0.5 天 | 可执行包 + 文档 |
| P8 | v1.1 主界面：状态展示、操作按钮、自启动开关、第二实例唤醒 | 0.5 天 | build + SelfTest 145 项 + 冒烟标题验证 |

总预计约 8 个工作日（v1.1 主界面另加 0.5 天）；单人可压缩，但 P2/P4 的验证不能跳过。

## 1. 目录与文件清单

    wallpaper/
      PRD.md
      DEVELOPMENT_PLAN.md
      README.md
      src/
        WallpaperGuard.Core/
          WallpaperGuard.Core.csproj
          AppConfig.cs
          Logger.cs
          PathUtil.cs
          NativeMethods.cs
          KeyValues.cs
          SteamWorkshop.cs
          ShadowStore.cs
          WorkshopLog.cs
          GuardEngine.cs
          Notifier.cs
        WallpaperGuard.App/
          WallpaperGuard.App.csproj
          app.manifest
          Program.cs
          TrayContext.cs
          WinNotifier.cs
          StartupManager.cs
      tests/
        WallpaperGuard.SelfTest/
          WallpaperGuard.SelfTest.csproj
          Program.cs

## 2. P0 仓库骨架

### T0.1 建立项目文件

- 创建 Core 类库（net8.0-windows，无 WinForms）。
- 创建 App WinExe（UseWindowsForms，引用 Core，longPathAware manifest）。
- 创建 SelfTest 控制台（引用 Core）。
- 确认 Directory.Build.props 不需要；保持简单。

验证：

    dotnet build src/WallpaperGuard.Core/WallpaperGuard.Core.csproj -c Release
    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release

完成标准：三条命令退出码 0，无编译警告阻断。

### T0.2 配置与日志

- AppConfig：默认值、加载/保存、损坏配置保留、路径规范化、目录创建。
- Logger：按日文件、线程安全、30 天清理、异常堆栈。
- 配置路径 %APPDATA%\WallpaperGuard\config.json；日志目录 %APPDATA%\WallpaperGuard\logs。

验证：SelfTest 中配置往返、损坏配置回退、日志写入。

## 3. P1 核心基础

### T1.1 路径与 Win32

- PathUtil：Normalize、Long（\?\ 前缀）、SameVolume、EnsureDirectory、DeleteDirectory。
- NativeMethods：CreateHardLinkW P/Invoke，Win32Exception 错误信息。

验证：同卷/跨卷判断；长路径前缀格式；硬链接 API 返回错误码可读。

### T1.2 KeyValues/ACF 解析

- 实现最小 Valve KeyValues 解析器：引号、转义、注释、花括号、嵌套。
- 读取 AppWorkshop\WorkshopItemsInstalled 下所有数字 itemid 与 timeupdated。
- 支持 BOM；键大小写不敏感；解析失败抛 FormatException 并记录。

验证：用真实 ACF 只读扫描，期望 1085 项；样例 ACF 单测。

### T1.3 Steam 库与内容扫描

- 解析 steamapps\libraryfolders.vdf，合并 SteamPath 与所有库。
- 定位 content\431960 与 appworkshop_431960.acf。
- 枚举数字 itemid 目录，忽略 .temp_write_*。
- 读取 project.json 的 title，失败回退 null。

验证：真实只读扫描输出库列表、内容项数 1085、ACF 项数 1085；E: 空库不报错。

## 4. P2 硬链接影子

### T2.1 ShadowStore 建立影子

- 影子目录必须与内容同卷，否则失败并明确报错。
- 每个 item 构建到 .<id>.building-<guid> 临时目录；成功后替换旧目录。
- 递归枚举文件，跳过 reparse point；对每个文件 CreateHardLinkW。
- 硬链接失败重试 3 次（100/200/300ms），仍失败则清理临时目录、保留旧影子。
- 成功后更新 shadow\index.json：id、contentPath、timeUpdated、builtUtc、fileCount、totalBytes。

验证：临时目录建 3 个文件（含中文名、嵌套、0 字节），建影子，删除源文件后影子内容仍可读；文件数/字节一致。

### T2.2 刷新与清理

- Build 对已存在 item 走临时目录 + 替换。
- Remove 只删除影子目录内 <id>，同步删索引。
- 索引损坏时重命名为 .bad 并重建，不阻断。

验证：刷新后内容为新版本；Remove 后影子与索引条目消失。

### T2.3 备份移动/复制

- 目标 <BackupRoot>\<itemid> 已存在：绝不覆盖。
- 同卷 Directory.Move 优先；失败回退复制。
- 复制到目标卷临时目录，校验 fileCount/totalBytes，再 Directory.Move 为最终目录。
- 成功后删除影子与索引；失败保留影子。
- 目标已存在时，若目标文件数/字节不少于影子，可清理影子；否则保留并提示。

验证：同卷移动、强制复制回退、目标已存在、复制中断清理临时目录四种场景。

## 5. P3 日志监听

### T3.1 解析器

- 维护 currentAppId：匹配 [AppID (\d+)]。
- 识别 removing unsubscribed item <id>、removing unknown item <id>、changed cached item <id>。
- 仅处理 currentAppId == 431960；上下文缺失时用 item 是否存在兜底。
- 历史原因扫描：全文件扫描，id -> 最后一次 removal 类型。

验证：样例日志含其他 AppID、三类事件、连续事件；历史映射正确。

### T3.2 Tailer

- FileStream(FileShare.ReadWrite|Delete) 从偏移读取；字节级 pending 缓冲。
- 只处理完整行；未完成行不推进 consumed offset。
- 文件截断：offset 归零；文件创建时间变化：从新文件开头读取并记录。
- 首次运行无 state：从文件末尾开始，避免重放历史 changed 事件。
- 每批事件处理完成后原子保存 state.json。
- 轮询间隔 PollSeconds；异常记录后继续。

验证：追加日志只读新增；截断/轮换；偏移持久化；重启不重复。

## 6. P4 对账引擎

### T4.1 启动对账

- 扫描 ACF、内容、影子、日志历史。
- 先处理“影子存在但内容消失”：取消订阅清理；未知/无记录备份。
- 再处理 ACF+内容：影子缺失补建；timeupdated 不一致刷新。
- ACF 有、内容无、影子无：记录无法恢复。
- 首次 1085 张顺序建立，托盘显示进度；每 10 张写日志。
- DryRun 只记录不执行。

验证：自检构造 5 个 item 场景，断言影子/备份/清理结果。

### T4.2 事件处理

- removing unsubscribed：加 item 锁，Remove 影子，不备份。
- removing unknown：加锁，目标存在则按规则处理；否则确保影子存在（缺失则从内容补建）后备份。
- changed cached：加入 pending 更新表；延迟 UpdateRefreshDelaySeconds 后刷新。
- 所有影子操作按 item 串行，避免 tailer 与 reconcile 竞态。

验证：事件与对账并发自检；重复事件幂等；备份目标不覆盖。

### T4.3 状态与通知

- 状态：已保护张数、当前阶段、最近错误。
- 通知：备份成功/失败、目标已存在、无法恢复、首次建立完成。
- 退出：取消 token、停止 tailer、停止更新计时器，不删除影子。

验证：托盘提示出现；退出后进程消失且影子保留。

## 7. P5 托盘应用

### T5.1 单实例与启动

- Local\WallpaperGuard.SingleInstance Mutex；重复启动提示后退出。
- HighDpiMode PerMonitorV2；ApplicationContext 无主窗口。
- 启动顺序：配置 -> 日志 -> NotifyIcon -> Notifier -> Engine -> TrayContext -> Engine.Start -> Application.Run。

### T5.2 菜单与通知

- 状态（只读）、打开备份目录、打开影子目录、打开日志、打开配置、立即对账、退出。
- 双击打开备份目录；NotifyIcon 使用 SystemIcons.Shield。
- WinNotifier 用 SynchronizationContext 回 UI 线程；tooltip 截断 63 字符。

### T5.3 自启动

- HKCU Software\Microsoft\Windows\CurrentVersion\Run，值名 WallpaperGuard。
- AutoStart=true 写入当前 exe 路径；false 仅在值包含 WallpaperGuard 时删除。
- 失败只记录，不影响运行。

验证：手工启动、菜单各项、退出、重启、注册表项。

## 8. P6 真实数据与验收

### T6.1 只读扫描

    dotnet run --project tests/WallpaperGuard.SelfTest -c Release -- --real D:\steam

输出：库列表、内容项数、ACF 项数、日志三类事件计数、历史原因计数。不得写 D:\steam 或影子目录。

期望：内容 1085、ACF 1085、unknown/unsubscribed 计数与已测日志量级一致。

### T6.2 临时环境演练

- SelfTest 构造临时 Steam 布局，执行完整对账，断言：
  - 111 ACF+内容无影子 -> 建影子；
  - 333 影子+内容删除+unknown -> 备份；
  - 444 影子+内容删除+unsubscribed -> 清理；
  - 555 影子+内容删除+无日志 -> 保守备份；
  - 666 目标已存在 -> 不覆盖。
- 所有临时数据在测试结束后清理；不得触碰真实目录。

### T6.3 实机首次运行

1. 退出火绒对 Steam 的删除拦截，或至少不再依赖它。
2. 以普通用户运行 WallpaperGuard；确认托盘出现，日志出现“开始对账”。
3. 等待首次 1085 张影子建立完成；抽查 3 个 item 的文件数/字节与源一致。
4. 手动取消订阅一张不重要的壁纸，确认影子被清理、myprojects 不新增。
5. 用测试 item 或已知下架 item 验证备份；确认备份目录可被 Wallpaper Engine 识别。
6. 重启工具，确认不重复备份、不漏事件。

### T6.4 验收对照

| PRD 验收 | 验证方式 |
|---|---|
| 1 影子完整 | 首次运行后抽查 + 全量计数 |
| 2 取消订阅不备份 | 临时环境 444 + 实机取消订阅 |
| 3 下架备份 | 临时环境 333 + 实机已知下架 |
| 4 更新刷新 | 临时环境 changed + 实机更新一张壁纸 |
| 5 对账补建/清理/备份 | 临时环境 5 场景 |
| 6 不覆盖 | 临时环境 666 |
| 7 偏移正确 | 重启/追加日志自检 |
| 8 日志与提示 | 手工检查 |
| 9 自检通过 | dotnet run SelfTest 退出码 0 |
| 10 真实扫描一致 | T6.1 输出 |

## 9. P7 发布

### T7.1 构建

    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

产物：dist\WallpaperGuard.exe 及依赖 dll。目标机需 .NET 8 Desktop Runtime。

可选：self-contained 单文件，体积更大但无需运行时；需确认本机有 runtime pack。

### T7.2 文档

- README：功能、安装、首次运行、配置、托盘、日志、卸载、常见问题、验收步骤。
- PRD 与开发计划归档。
- 记录版本与已知限制。

### T7.3 交付检查

- dist 可启动；
- 配置在 %APPDATA% 自动生成；
- 日志可打开；
- 退出不残留进程；
- 自检与真实扫描结果附在交付说明。

## 10. 任务依赖与并行

- P1 可在 P0 后并行：T1.1/T1.2/T1.3 相互独立。
- P2 依赖 T1.1；T2.1 -> T2.2 -> T2.3 顺序。
- P3 依赖 T1.2（日志解析独立，可与 P2 并行）。
- P4 依赖 P2+P3。
- P5 依赖 P4 的接口，可与 P4 后半并行。
- P6 依赖 P5 可运行。

## 11. 数据安全红线

- 任何删除只允许发生在 ShadowRoot 下、名称为纯数字的目录。
- 任何备份移动前检查目标不存在；移动/复制失败不得删除影子。
- 不在真实 Steam 目录上运行写入型自检。
- 首次实机运行前先做只读扫描；建议先备份 shadow\index.json。
- 发现日志格式不符时只记录、不猜测删除原因；对账采用保守备份。

## 12. 完成定义

全部满足才算 v1 完成：

- 三条 build 命令通过；
- SelfTest 全部通过，退出码 0；
- 真实只读扫描结果与 PRD 实测一致；
- 托盘可启动/退出/自启动；
- 临时环境 5 场景通过；
- PRD 验收 1-11 有记录；
- README 可让普通用户完成安装与首次运行。

## 13. P8 主界面（v1.1）

依据：PRD v1.1 第 7 节与验收第 11 条；v1.0 的 P0-P7 内容不变，P8 为增量交付。

### T8.1 状态展示与布局

- DashboardForm：阶段胶囊（监控中绿 / 对账中橙 / 有错误红 / 其他灰）、受保护壁纸数量、最近备份、最近更新、最近错误、最近对账结果；
- 文本格式化集中在 Core/DashboardText.cs（可自检，不依赖 WinForms）；
- 关闭窗口只隐藏到托盘，Esc 隐藏；真正退出走"退出程序"按钮或托盘菜单。

### T8.2 操作与启动集成

- 按钮：立即对账（异步执行、期间禁用按钮）、打开备份/影子/日志/配置目录；
- 开机自启动 CheckBox 写 config.json 并同步 HKCU Run 项，失败回滚勾选状态；
- Program：手动启动显示主界面；--minimized 只驻留托盘；第二实例通过命名事件 Local\WallpaperGuard.ShowDashboard 唤醒已运行实例；
- 托盘：菜单首项"打开主界面"，双击托盘打开主界面；
- StartupManager 生成的自启动命令追加 --minimized。

### T8.3 验证门禁

    dotnet build src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release
    dotnet build tests/WallpaperGuard.SelfTest/WallpaperGuard.SelfTest.csproj -c Release
    dotnet tests/WallpaperGuard.SelfTest/bin/Release/net8.0-windows/WallpaperGuard.SelfTest.dll --phase all
    dotnet publish src/WallpaperGuard.App/WallpaperGuard.App.csproj -c Release -r win-x64 --self-contained false -o dist

- SelfTest 共 145 项、0 失败、退出码 0（P0-P5 + P8）；
- 冒烟：dist\WallpaperGuard.exe --smoke-ms 6000（默认显示主界面）与 --minimized --smoke-ms 6000（无主窗口）均退出码 0 且日志有启动/退出；
- 第二实例启动后原进程 MainWindowTitle 变为"WallpaperGuard 壁纸保护"，证明唤醒有效；
- 验证前确认无遗留 WallpaperGuard 进程占用单实例互斥量（否则新进程只会唤醒旧实例后退出）。

### T8.4 文档

- README：主界面与托盘章节、--minimized、自检数量；
- PRD v1.1：第 7 节与验收第 11 条；
- VERIFICATION.md 记录 v1.1.0 实测。

## 14. P9 UI/图标改版（v1.1.1）

纯视觉增量，不改保护逻辑、配置契约与公开行为。

- AppIcon.cs：嵌入资源加载应用/托盘图标，失败回退 SystemIcons.Shield；
- UiControls.cs：UiTheme、RoundedPanel、RoundedButton、StatusPill；
- DashboardForm 视觉层：品牌区、状态胶囊、三张统计卡、操作按钮、数据路径卡、页脚；AutoScaleMode.None + 手动页脚坐标；
- assets/icon.ico、tray.ico（多尺寸 BMP 帧）、icon.png、tray.png（1024 源）；csproj 增加 ApplicationIcon 与 EmbeddedResource；
- 门禁：build 0 警告/错误、SelfTest 145 项 0 失败、publish、部署后 125% DPI 918x727 截图、真实点击关闭与命名事件唤醒；
- 结果见 VERIFICATION.md 第 9 节。

## 15. P10 界面完善与骑士盾 P 图标（v1.1.2）

纯视觉增量，不改保护逻辑、配置契约与公开行为。

- 图标：.test-temp/gen_p_icons.py 生成线条风盾牌轮廓内嵌字母 P；assets/icon.ico（浅瓷片底，9 帧）与 tray.ico / tray-running.ico / tray-stopped.ico / tray-unknown.ico（透明底）；≤24px 用实心盾 + P 挖空保证可读，≥32px 用线条；
- 托盘状态色：AppIcon.TrayRunning/TrayStopped/Tray，TrayContext.UpdateStatus 按 GuardStatus.Phase 切换（监控中→绿、未启动→灰、其他→黑），变化时写日志；csproj 新增两个 EmbeddedResource；
- UiControls 新增 Glyph/GlyphBadge/PathRow；DashboardForm 放大 logo 与标题、统计卡加彩色徽标、数据位置卡改两行式、页脚按实测宽度对齐（OnShown 二次布局）；
- 门禁：build 0 警告/错误、SelfTest 145 项 0 失败、publish、部署后 918x727 截图 + 页脚 4 倍放大复核 + 部署 DLL 图标主色统计 + 日志状态切换；
- 结果见 VERIFICATION.md 第 10 节。

## 16. P11 蓝色光泽盾牌图标（v1.1.3）

纯资源替换，不改代码契约、布局与保护逻辑。

- 依据用户参考图重画：应用图标 = 蓝色光泽盾牌 + 浅蓝渐变 P；托盘图标 = 同形剪影挖空 P，运行中微信绿渐变、已停止灰、其他黑；
- .test-temp/gen_ref_icons.py 生成 assets/icon.ico（9 帧）、tray.ico / tray-running.ico / tray-stopped.ico / tray-unknown.ico（各 8 帧）与 1024 预览 PNG；手写 32bpp BMP 帧 ICO，兼容 System.Drawing.Icon；
- AppIcon.cs 与 TrayContext.cs 无需改动，仅替换 assets 内同名文件；csproj Version 升到 1.1.3；
- 门禁：build 0 警告/错误、SelfTest 145 项 0 失败、publish 后 ExtractAssociatedIcon 读到 32x32 蓝色盾牌、多尺寸与三态合成图人工复核；
- 结果见 VERIFICATION.md 第 11 节；部署到 D:\WallpaperGuard\app 待用户授权。

## 17. P12 直接使用用户原图（v1.1.4）

v1.1.3 的 Python 自绘方案被用户否决（“还是直接用我给你的文件吧，不要你自己做的”），改为纯打包，不再重绘。

- 源图：assets/icon-src.png（用户蓝色光泽盾牌 1024x1024，731568 字节）、assets/tray-src.png（用户黑色线稿盾牌 1314x1314，48495 字节）；
- 新增 tools/IconPack（net8.0-windows 控制台，纯 System.Drawing，无第三方依赖）：alpha 求外接框 → Crop(8) → Fit 等比居中进正方形透明画布（fill=0.96）→ 手写 32bpp BMP 帧 ICO（含 AND mask，256 宽/高字节写 0）；
- 应用图标打包前 ClearRect(780,930,W-780,H-930) 清掉右下角即梦AI水印（实测 y<936 无水印、盾牌右缘 x≈891，不重叠内容）；
- 托盘着色只替换 RGB、保留原 alpha：Tint.Running = (96,232,138)→(7,193,96) 竖向渐变、Tint.Stopped = (148,155,165) 纯灰、tray.ico/tray-unknown.ico 用 null 保持原图纯黑；
- 尺寸：应用 9 帧 16/20/24/32/40/48/64/128/256，托盘 8 帧 16/20/24/32/40/48/64/256；assets/icon.ico 381038 字节，tray*.ico 各 313398 字节；
- AppIcon.cs / TrayContext.cs / csproj 嵌入资源清单均无需改动，只把 assets 内同名文件替换掉，Version 升到 1.1.4；
- 踩坑：记录类型 Tint 与同名方法冲突 → CS0102，方法改名 ApplyTint；Bitmap.LockBits(局部矩形) 后按整幅 stride 拷贝 → `Fatal error. Internal CLR error. (0x80131506) at System.Buffer._Memmove`，改为 LockBits 整幅再按行 Array.Clear；
- 门禁：IconPack 输出 `app art 777x956` / `tray art 924x1188`、build 0 警告 0 错误、SelfTest 145 项 0 失败、publish 后 ExtractAssociatedIcon 32x32、dist 启动 918x727 截图（.test-temp/dist-print.png）、托盘三态 10 倍放大复核（.test-temp/tray-small-zoom.png）；
- 结果见 VERIFICATION.md 第 12 节；部署到 D:\WallpaperGuard\app 待用户授权。


