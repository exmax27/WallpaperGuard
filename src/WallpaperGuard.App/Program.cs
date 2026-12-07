using System.Text;
using System.Threading;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // 卸载收尾（v1.1.27）必须在单实例锁之前跑：卸载器刚刚结束掉主程序，互斥量可能还挂在
        // 正在退出的进程上，走正常启动链会拿到 createdNew=false 后静默返回，结果就是一个影子目录
        // 都没删还报「卸载完成」。这里不看锁、不看配置校验，只做这一件事然后退出。
        // 参数本身有错时不抢这一步，交给下面的统一报错出口。
        var cleanupOptions = CommandLineOptions.Parse(args, out var cleanupErrors, out _);
        if (cleanupOptions.UninstallCleanup)
        {
            // 参数有错也照跑：这是卸载器拉起的无窗口子进程，弹不了对话框，
            // 参数问题写进报告让卸载器的日志去点名。
            RunUninstallCleanup(cleanupOptions, cleanupErrors);
            return;
        }

        // 单实例锁与唤醒事件必须同 scope：先用 Global\，拿不到再退回 Local\（见 SingleInstanceGuard）。
        // 早退发生在建 logger 之前，所以回退告警先记在 scopeFallback 里，等 logger 建好再写。
        var scope = SingleInstanceGuard.Acquire(out var mutex, out var createdNew, out var scopeFallback);
        using var _mutexOwner = mutex;
        if (!createdNew)
        {
            ShowDashboardSignal.RequestShow(scope);
            return;
        }

        // v1.1.25：唤醒事件在这里就建好。旧实现建在 dashboard 之后（要等向导、日志重建器都过了），
        // 这段时间里用户第二次双击启动，RequestShow 发到一个还不存在的事件上，那次请求就丢了
        // （表现为"双击没反应"）。AutoReset 事件会保留信号，等到后面 RegisterWait 注册上再补触发。
        using var showEvent = ShowDashboardSignal.CreateListener(scope);

        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

            var options = CommandLineOptions.Parse(args, out var optionErrors, out var optionWarnings);
            if (optionErrors.Count > 0)
            {
                // 参数明确给了却不可用时直接退出：带着默认值继续跑会让自动化脚本（--smoke-ms 等）永远等不到退出。
                var message = "命令行参数有误，程序未启动：" + Environment.NewLine +
                              string.Join(Environment.NewLine, optionErrors) + Environment.NewLine + Environment.NewLine +
                              "可用参数：--config <路径> --log-dir <目录> --state <文件> --data-dir <目录> --portable " +
                              "--smoke-ms <毫秒> --dpi-override <96|120|144> --setup --no-wizard --skip-startup --minimized " +
                              "--uninstall-cleanup --keep-data --cleanup-report <文件> --install-dir <目录>";
                try
                {
                    using var tempLogger = new Logger(options.LogDirectory);
                    tempLogger.Error(message);
                    // 参数错误是退出前最后一次写日志；Logger 不常驻句柄，这里不必额外收尾。
                }
                catch
                {
                    // 日志目录本身不可用时也要把错误弹出来。
                }

                MessageBox.Show(message, "WallpaperGuard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // Parse 内部已调过一次（配置/状态/日志的默认位置要跟着数据目录走）；这里再落一次是幂等的，
            // 万一将来 Parse 不再自己调用，启动链也不会退回 %APPDATA%。
            AppConfig.UseDataDir(options.DataDir);

            // 必须在创建任何窗体之前定好缩放系数：窗体用 AutoScaleMode.None，尺寸和字号都由它换算。
            var plan = UiScale.Initialize(options.DpiOverride);

            using var logger = new Logger(options.LogDirectory);
            logger.Info("WallpaperGuard 启动");
            if (scopeFallback != null)
                logger.Warn(scopeFallback);
            foreach (var unknown in optionWarnings)
                logger.Warn($"忽略无法识别的命令行参数：{unknown}");

            // 界面线程未处理异常：先落日志（默认弹窗不带堆栈，事后无法定位），再照旧弹给用户。
            Application.ThreadException += (_, e) => logger.Error("界面线程未处理异常", e.Exception);
            // 后台线程 / 未观察的任务异常默认既不弹窗也不落日志：进程要么静默死掉、要么带着
            // “故障但看着正常”的状态继续跑。两处都补上日志（v1.1.24）。
            // UnhandledException 无法阻止进程终止，只保证退出前留下堆栈。
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                logger.Error("进程级未处理异常" + (e.IsTerminating ? "（进程即将终止）" : string.Empty),
                    e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                logger.Error("未观察的任务异常", e.Exception);
                // 标记为已观察：否则终结器线程会按旧策略直接终止进程（.NET 8 默认不终止，但仍会触发本事件）。
                e.SetObserved();
            };
            logger.Info(
                $"界面缩放：DPI {UiScale.Dpi}（覆盖 {(options.DpiOverride > 0 ? options.DpiOverride.ToString() : "无")}），" +
                $"系数 {plan.Scale:0.###}，客户区 {plan.Width}x{plan.Height}");
            // 首次运行引导：只在缺配置（或 --setup 强制）且不在自动化入口时弹，写完配置再启动保护。
            var wizardShown = options.ShouldRunSetup && RunSetupIfNeeded(options, logger);

            var config = AppConfig.LoadOrCreateAt(options.ConfigPath, logger);

            // 换机器 / 换盘符 / 目录被移动后，配置里的旧路径会整片失效（Validate 只记日志、不阻断），
            // 表现是界面一直红条、一张影子都建不起来。这里在启动时先探测一次，失效就当场引导修复。
            if (!wizardShown && RunRepairIfNeeded(config, options, logger))
                config = AppConfig.LoadOrCreateAt(options.ConfigPath, logger);

            config.Validate(logger);
            if (!options.SkipStartup)
                StartupManager.Apply(config.AutoStart, logger);

            using var icon = new NotifyIcon
            {
                Icon = AppIcon.Tray,
                Text = UiText.Truncate("WallpaperGuard - 正在启动", 63),
                Visible = true
            };
            var notifier = new WinNotifier(icon);
            var engine = new GuardEngine(config, logger, notifier, options.StatePath);
            using var tray = new TrayContext(icon, engine, config, options.ConfigPath, logger);
            using var dashboard = new DashboardForm(engine, config, options.ConfigPath, logger);
            tray.DashboardRequested += dashboard.ShowDashboard;
            tray.PathSettingsRequested += dashboard.OpenPathSettings;
            tray.CleanupRequested += dashboard.OpenCleanup;
            tray.HelpRequested += dashboard.OpenHelp;
            dashboard.ExitRequested += tray.RequestExit;
            var showRegistration = ThreadPool.RegisterWaitForSingleObject(
                showEvent,
                (_, _) => dashboard.PostShowRequest(),
                null,
                Timeout.Infinite,
                executeOnlyOnce: false);

            System.Windows.Forms.Timer? smokeTimer = null;
            if (options.SmokeMilliseconds > 0)
            {
                smokeTimer = new System.Windows.Forms.Timer { Interval = options.SmokeMilliseconds };
                smokeTimer.Tick += (_, _) =>
                {
                    smokeTimer.Stop();
                    tray.RequestExit();
                };
                smokeTimer.Start();
            }

            engine.Start();
            if (!options.Minimized)
                dashboard.ShowDashboard();

            // v1.1.25：消息循环抛异常时（第三方 shell 扩展、托盘重建失败等）也要走到收尾，
            // 否则引擎的后台对账任务和等待注册都留着，异常路径上还会重复弹窗。
            try
            {
                Application.Run(tray);
            }
            finally
            {
                showRegistration.Unregister(null);
                smokeTimer?.Dispose();
                try
                {
                    engine.StopAsync().GetAwaiter().GetResult();
                }
                catch (Exception stopEx)
                {
                    logger.Error("停止监听时出错", stopEx);
                }

                logger.Info("WallpaperGuard 退出");
            }
        }
        catch (Exception ex)
        {
            try
            {
                using var fallbackLogger = new Logger();
                fallbackLogger.Error("WallpaperGuard 启动失败", ex);
            }
            catch
            {
                // 日志失败时仍尝试显示错误。
            }

            MessageBox.Show(
                "WallpaperGuard 启动失败：" + ex.Message,
                "WallpaperGuard",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            try
            {
                mutex.ReleaseMutex();
            }
            catch
            {
                // 已由系统释放时忽略。
            }
        }
    }

    /// <summary>
    /// 卸载收尾（v1.1.27）：删影子目录、删配置与日志目录，**备份目录只报告不删**。
    /// 结果写进 --cleanup-report 指定的文本文件（卸载器读它拼最终日志），
    /// 文件写不进去时退回默认数据目录下的 uninstall-cleanup.log，两者都失败就只留在退出码里。
    /// </summary>
    private static void RunUninstallCleanup(CommandLineOptions options, IReadOnlyList<string> optionErrors)
    {
        UninstallCleanupReport report;
        try
        {
            // v1.1.27 事故防护：--install-dir 让 Core 能判断「这次卸载是不是在给本机登记的那份安装收尾」。
            // 没有它时清理无法区分「给这份安装收尾」与「外来的另一份安装顺手把共享影子删了」。
            report = UninstallCleanup.Run(AppConfig.DataDir, options.ConfigPath, options.KeepData, options.InstallDir);
        }
        catch (Exception ex)
        {
            // 清理失败也必须给出可读的结果：卸载器在等这个文件，没有它用户只看到「卸载器还在」。
            report = new UninstallCleanupReport(
                new[] { "卸载收尾清理失败：" + ex.Message },
                false,
                false,
                null,
                true);
        }

        var text = report.Text;
        if (optionErrors.Count > 0)
        {
            // 参数有错时清理可能走了默认值：把这一点写进报告，别让用户以为「按 --keep-data 跑过了」。
            text = "命令行参数有误，清理按默认值执行：" + string.Join("；", optionErrors) +
                   Environment.NewLine + text;
        }

        var reportPath = options.CleanupReportPath;
        if (string.IsNullOrWhiteSpace(reportPath))
        {
            try
            {
                reportPath = Path.Combine(AppConfig.DefaultDataDir, "uninstall-cleanup.log");
            }
            catch
            {
                reportPath = null;
            }
        }

        if (!string.IsNullOrWhiteSpace(reportPath))
        {
            try
            {
                var parent = Path.GetDirectoryName(reportPath);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                File.WriteAllText(reportPath, text, new UTF8Encoding(false));
            }
            catch
            {
                // 报告写不进去不影响清理本身：卸载器会按「没拿到结果」记一条，退出码仍能反映失败。
            }
        }

        Environment.ExitCode = report.Failed ? 1 : 0;
    }

    /// <summary>
    /// 首次运行（或 --setup）时先让用户确认三处路径。配置已存在且非强制时直接跳过。
    /// 用户点“稍后再说”且此前没有配置时，用检测到的路径写一份初始配置，避免落到硬编码的 D:steam。
    /// </summary>
    private static bool RunSetupIfNeeded(CommandLineOptions options, Logger logger)
    {
        var exists = File.Exists(options.ConfigPath);
        if (exists && !options.ForceSetup)
            return false;

        var seed = exists
            ? AppConfig.LoadOrCreateAt(options.ConfigPath, logger)
            : SeedConfig();

        using var wizard = new SetupWizardForm(
            seed, options.ConfigPath, logger, autoDetect: !exists, WizardMode.FirstRun);
        wizard.ShowDialog();
        if (wizard.Saved || exists)
            return true;

        try
        {
            seed.SaveAt(options.ConfigPath);
            logger.Info($"引导被跳过，已按检测结果写入初始配置：{options.ConfigPath}");
        }
        catch (Exception ex)
        {
            logger.Error($"引导跳过时写初始配置失败：{options.ConfigPath}", ex);
        }

        return true;
    }

    /// <summary>
    /// 换机自愈：配置里的路径在这台机器上不成立（盘符变了、目录被移走、影子跨卷）时，
    /// 直接弹路径修复窗口并预填本机探测结果。返回 true 表示配置已写回，调用方要重新读一遍。
    /// 冒烟（--smoke-ms）与 --no-wizard 一律跳过，避免自动化脚本卡在模态窗口上；
    /// DPI 回归允许弹窗（路径本来就有效时不会触发，路径失效时正该看见修复窗口），
    /// 那类脚本要给无效路径就把 --no-wizard 一起传上。
    /// </summary>
    private static bool RunRepairIfNeeded(AppConfig config, CommandLineOptions options, Logger logger)
    {
        if (options.NoWizard || options.SmokeMilliseconds > 0)
            return false;

        SetupInspection inspection;
        try
        {
            inspection = SetupProbe.Inspect(config.SteamPath, config.ShadowRoot, config.BackupRoot, config.AppId);
        }
        catch (Exception ex)
        {
            logger.Warn($"启动路径体检失败，按原配置继续：{ex.Message}");
            return false;
        }

        if (!SetupProbe.NeedsRepair(inspection))
            return false;

        var reason = DashboardText.RepairReason(inspection);
        logger.Warn($"配置路径不可用：{reason}");

        var seed = config.Clone();
        var detected = SetupProbe.DetectSteamPath();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            seed.SteamPath = detected;
            seed.ShadowRoot = SetupProbe.SuggestShadowRoot(detected);
            seed.BackupRoot = SetupProbe.SuggestBackupRoot(detected);
            seed.NormalizePaths();
        }

        using var wizard = new SetupWizardForm(
            seed, options.ConfigPath, logger, autoDetect: true, WizardMode.Repair, reason);
        wizard.ShowDialog();
        if (!wizard.Saved)
        {
            logger.Warn(DashboardText.RepairSkipped);
            return false;
        }

        logger.Info($"路径已修复：{options.ConfigPath}");
        return true;
    }

    /// <summary>首次运行用的种子配置：优先采用注册表里探测到的 Steam 位置。</summary>
    private static AppConfig SeedConfig()
    {
        var config = new AppConfig();
        var detected = SetupProbe.DetectSteamPath();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            config.SteamPath = detected;
            config.ShadowRoot = SetupProbe.SuggestShadowRoot(detected);
            config.BackupRoot = SetupProbe.SuggestBackupRoot(detected);
        }

        config.NormalizePaths();
        return config;
    }
}
