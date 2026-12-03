using System.Threading;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

internal static class Program
{
    private const string MutexName = @"Local\WallpaperGuard.SingleInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            ShowDashboardSignal.RequestShow();
            return;
        }

        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

            var options = CommandLineOptions.Parse(args);

            // 必须在创建任何窗体之前定好缩放系数：窗体用 AutoScaleMode.None，尺寸和字号都由它换算。
            var plan = UiScale.Initialize(options.DpiOverride);

            var logger = new Logger(options.LogDirectory);
            logger.Info("WallpaperGuard 启动");

            // 界面线程未处理异常：先落日志（默认弹窗不带堆栈，事后无法定位），再照旧弹给用户。
            Application.ThreadException += (_, e) => logger.Error("界面线程未处理异常", e.Exception);
            logger.Info(
                $"界面缩放：DPI {UiScale.Dpi}（覆盖 {(options.DpiOverride > 0 ? options.DpiOverride.ToString() : "无")}），" +
                $"系数 {plan.Scale:0.###}，客户区 {plan.Width}x{plan.Height}");
            // 首次运行引导：只在缺配置（或 --setup 强制）且不在自动化入口时弹，写完配置再启动保护。
            if (options.ShouldRunSetup)
                RunSetupIfNeeded(options, logger);

            var config = AppConfig.LoadOrCreateAt(options.ConfigPath, logger);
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
            dashboard.ExitRequested += tray.RequestExit;
            using var showEvent = ShowDashboardSignal.CreateListener();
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
            Application.Run(tray);
            showRegistration.Unregister(null);
            smokeTimer?.Dispose();
            engine.StopAsync().GetAwaiter().GetResult();
            logger.Info("WallpaperGuard 退出");
        }
        catch (Exception ex)
        {
            try
            {
                new Logger().Error("WallpaperGuard 启动失败", ex);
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
    /// 首次运行（或 --setup）时先让用户确认三处路径。配置已存在且非强制时直接跳过。
    /// 用户点“稍后再说”且此前没有配置时，用检测到的路径写一份初始配置，避免落到硬编码的 D:steam。
    /// </summary>
    private static void RunSetupIfNeeded(CommandLineOptions options, Logger logger)
    {
        var exists = File.Exists(options.ConfigPath);
        if (exists && !options.ForceSetup)
            return;

        var seed = exists
            ? AppConfig.LoadOrCreateAt(options.ConfigPath, logger)
            : SeedConfig();

        using var wizard = new SetupWizardForm(seed, options.ConfigPath, logger, autoDetect: !exists);
        wizard.ShowDialog();
        if (wizard.Saved || exists)
            return;

        try
        {
            seed.SaveAt(options.ConfigPath);
            logger.Info($"引导被跳过，已按检测结果写入初始配置：{options.ConfigPath}");
        }
        catch (Exception ex)
        {
            logger.Error($"引导跳过时写初始配置失败：{options.ConfigPath}", ex);
        }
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

        config.Normalize();
        return config;
    }
}
