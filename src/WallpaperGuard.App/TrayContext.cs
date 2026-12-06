using System.Diagnostics;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

internal sealed class TrayContext : ApplicationContext
{
    private readonly NotifyIcon _icon;
    private readonly GuardEngine _engine;
    private readonly AppConfig _config;
    private readonly string _configPath;
    private readonly Logger _log;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _usageItem;
    private readonly ToolStripMenuItem _diskItem;
    private readonly ToolStripMenuItem _reconcileItem;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _resumeItem;
    private readonly SynchronizationContext _ui;
    private bool _reconciling;
    private bool _exiting;
    private string? _trayPhase;

    public event Action? DashboardRequested;

    /// <summary>托盘「路径设置」：主界面负责弹向导，这里只转发请求。</summary>
    public event Action? PathSettingsRequested;

    /// <summary>托盘「清理旧备份」：主界面负责弹清理窗口，这里只转发请求。</summary>
    public event Action? CleanupRequested;

    /// <summary>托盘「使用说明」：主界面负责弹说明窗口，这里只转发请求。</summary>
    public event Action? HelpRequested;

    public TrayContext(NotifyIcon icon, GuardEngine engine, AppConfig config, string configPath, Logger log)
    {
        _icon = icon;
        _engine = engine;
        _config = config;
        _configPath = configPath;
        _log = log;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _statusItem = new ToolStripMenuItem("状态：初始化") { Enabled = false };
        _usageItem = new ToolStripMenuItem("备份：尚无备份") { Enabled = false };
        _diskItem = new ToolStripMenuItem("备份盘：未知") { Enabled = false };
        _reconcileItem = new ToolStripMenuItem("立即对账", null, ReconcileNow);

        _pauseItem = new ToolStripMenuItem("暂停监控");
        foreach (var minutes in new[] { 15, 30, 60 })
        {
            var text = minutes == 60 ? "1 小时" : $"{minutes} 分钟";
            _pauseItem.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Pause(TimeSpan.FromMinutes(minutes))));
        }

        _resumeItem = new ToolStripMenuItem("立即恢复监控", null, (_, _) => ResumeMonitor());

        _menu = new ContextMenuStrip { ShowItemToolTips = true };
        _menu.Items.Add(new ToolStripMenuItem("打开主界面", null, (_, _) => DashboardRequested?.Invoke()));
        // 说明书入口放最上面第二项：新手第一次右键托盘就能看见，不用知道设置在哪。
        _menu.Items.Add(new ToolStripMenuItem(DashboardText.HelpMenuText, null, (_, _) => HelpRequested?.Invoke()));
        _menu.Items.Add(_statusItem);
        _menu.Items.Add(_usageItem);
        _menu.Items.Add(_diskItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("打开备份目录", null, (_, _) => OpenDirectory(_config.BackupRoot)));
        _menu.Items.Add(new ToolStripMenuItem(DashboardText.CleanupMenuText, null, (_, _) => CleanupRequested?.Invoke()));
        _menu.Items.Add(new ToolStripMenuItem("打开影子目录", null, (_, _) => OpenDirectory(_config.ShadowRoot)));
        _menu.Items.Add(new ToolStripMenuItem("打开日志", null, (_, _) => OpenPath(_engine.LogFilePath, false)));
        _menu.Items.Add(new ToolStripMenuItem("打开配置", null, (_, _) => OpenPath(_configPath, true)));
        _menu.Items.Add(new ToolStripMenuItem("路径设置…", null, (_, _) => PathSettingsRequested?.Invoke()));
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_reconcileItem);
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(_resumeItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("退出", null, (_, _) => ExitApplication()));

        _icon.ContextMenuStrip = _menu;
        _icon.DoubleClick += (_, _) => DashboardRequested?.Invoke();
        _menu.Opening += (_, _) =>
        {
            RefreshPauseItems(_engine.Status);
            RefreshUsageItem(_engine.Status);
            RefreshDiskItem(_engine.Status);
        };
        _engine.StatusChanged += OnStatusChanged;
        UpdateStatus(_engine.Status);
    }

    private void OnStatusChanged(GuardStatus status)
    {
        Post(() => UpdateStatus(status));
    }

    private void UpdateStatus(GuardStatus status)
    {
        if (_exiting)
            return;

        var pauseText = DashboardText.PauseStatus(status);
        _statusItem.Text = string.IsNullOrEmpty(pauseText)
            ? $"状态：{status.Phase}，已保护 {status.ProtectedCount} 张"
            : $"状态：{status.Phase}，{pauseText}";
        _statusItem.ToolTipText = string.IsNullOrEmpty(status.LastError)
            ? (string.IsNullOrEmpty(pauseText) ? "监控工坊壁纸并在下架时备份" : pauseText)
            : "最近错误：" + status.LastError;

        var tip = string.IsNullOrEmpty(pauseText)
            ? $"WallpaperGuard - {status.Phase}，保护 {status.ProtectedCount} 张"
            : $"WallpaperGuard - {pauseText}";
        if (!string.IsNullOrEmpty(status.LastError))
            tip += "，有错误";
        else if (status.Disk is { NeedsAttention: true })
            tip += "，磁盘空间不足";
        _icon.Text = UiText.Truncate(tip, 63);

        RefreshPauseItems(status);
        RefreshUsageItem(status);
        RefreshDiskItem(status);

        if (_trayPhase != status.Phase)
        {
            _trayPhase = status.Phase;
            _icon.Icon = IconForPhase(status.Phase);
            _log.Info($"托盘图标切换：{status.Phase} → {TrayIconColor(status.Phase)}。");
        }
    }

    private void RefreshPauseItems(GuardStatus status)
    {
        var paused = status.PauseUntilUtc != null;
        _pauseItem.Enabled = !paused;
        // 剩余时间在菜单每次打开时重算，不会停在打开菜单那一刻的旧值。
        _pauseItem.Text = paused ? DashboardText.PauseMenuText(status, DateTime.UtcNow) : "暂停监控";
        _resumeItem.Enabled = paused;
        _resumeItem.Text = paused && status.PauseUntilUtc is { } until
            ? $"立即恢复监控（{until.ToLocalTime():HH:mm} 自动恢复）"
            : "立即恢复监控";
    }

    /// <summary>菜单里的备份容量一行：张数 + 占用，悬停给出明细。</summary>
    private void RefreshUsageItem(GuardStatus status)
    {
        _usageItem.Text = "备份：" + DashboardText.BackupUsage(status.BackupUsage);
        _usageItem.ToolTipText = DashboardText.BackupUsageDetail(status.BackupUsage, _config.BackupRoot);
    }

    /// <summary>菜单里的磁盘一行：空间不足时直接在主文本里报警，明细走悬停。</summary>
    private void RefreshDiskItem(GuardStatus status)
    {
        var summary = DashboardText.DiskSummary(status.Disk);
        _diskItem.Text = status.Disk is { NeedsAttention: true }
            ? "备份盘：" + summary + "（空间不足）"
            : "备份盘：" + summary;
        _diskItem.ToolTipText = DashboardText.DiskDetail(status.Disk);
    }

    private void Pause(TimeSpan duration)
    {
        try
        {
            _engine.Pause(duration);
            var minutes = duration.TotalMinutes < 60 ? $"{duration.TotalMinutes:0} 分钟" : $"{duration.TotalHours:0.#} 小时";
            _icon.ShowBalloonTip(3000, "已暂停监控", $"暂停 {minutes}，恢复后自动补一次对账。", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            _log.Error("暂停监控失败", ex);
            _icon.ShowBalloonTip(4000, "暂停失败", ex.Message, ToolTipIcon.Error);
        }
    }

    private void ResumeMonitor()
    {
        try
        {
            _engine.Resume("托盘手动恢复");
        }
        catch (Exception ex)
        {
            _log.Error("恢复监控失败", ex);
            _icon.ShowBalloonTip(4000, "恢复失败", ex.Message, ToolTipIcon.Error);
        }
    }

    /// <summary>与 <see cref="IconForPhase"/> 对应的颜色名，仅用于日志可读性。</summary>
    private static string TrayIconColor(string phase) => phase switch
    {
        "监控中" => "绿色（运行中）",
        "已暂停" => "灰色（暂停监控）",
        "未启动" => "灰色（已停止）",
        _ => "黑色（其他）"
    };

    /// <summary>运行中显示绿色，暂停与停止都显示灰色（不再读取日志，避免误解为仍在保护）。</summary>
    private static Icon IconForPhase(string phase) => phase switch
    {
        "监控中" => AppIcon.TrayRunning,
        "已暂停" => AppIcon.TrayStopped,
        "未启动" => AppIcon.TrayStopped,
        _ => AppIcon.Tray
    };

    private async void ReconcileNow(object? sender, EventArgs e)
    {
        if (_reconciling)
            return;

        _reconciling = true;
        _reconcileItem.Enabled = false;
        try
        {
            // 用户亲手点的对账不受「暂停监控」限制（v1.1.25 审计 P2 #9）。
            var summary = await _engine.ReconcileAsync(ignorePause: true);
            _log.Info($"手动对账完成：建 {summary.ShadowsBuilt}，刷新 {summary.ShadowsRefreshed}，备份 {summary.Backups}，清理 {summary.Cleaned}。");
            _icon.ShowBalloonTip(3000, "对账完成", $"备份 {summary.Backups} 张，保护 {_engine.Status.ProtectedCount} 张。", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            _log.Error("手动对账失败", ex);
            _icon.ShowBalloonTip(5000, "对账失败", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            _reconciling = false;
            _reconcileItem.Enabled = true;
            UpdateStatus(_engine.Status);
        }
    }

    private void OpenDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                _icon.ShowBalloonTip(3000, "目录不存在", path, ToolTipIcon.Warning);
                return;
            }

            Process.Start(new ProcessStartInfo("explorer.exe", PathUtil.QuotedArgument(path)) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _log.Error($"打开目录失败：{path}", ex);
            _icon.ShowBalloonTip(3000, "打开失败", ex.Message, ToolTipIcon.Error);
        }
    }

    private void OpenPath(string path, bool selectFile)
    {
        try
        {
            if (!File.Exists(path))
            {
                _icon.ShowBalloonTip(3000, "文件不存在", path, ToolTipIcon.Warning);
                return;
            }

            var arguments = selectFile ? "/select," + PathUtil.QuotedArgument(path) : PathUtil.QuotedArgument(path);
            Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _log.Error($"打开文件失败：{path}", ex);
            _icon.ShowBalloonTip(3000, "打开失败", ex.Message, ToolTipIcon.Error);
        }
    }

    public void RequestExit() => ExitApplication();

    private void ExitApplication()
    {
        if (_exiting)
            return;

        _exiting = true;
        _icon.Visible = false;
        ExitThread();
    }

    private void Post(Action action)
    {
        if (_exiting)
            return;

        if (SynchronizationContext.Current == _ui)
            action();
        else
            _ui.Post(_ =>
            {
                if (!_exiting)
                    action();
            }, null);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _engine.StatusChanged -= OnStatusChanged;
            _icon.Visible = false;
            _icon.ContextMenuStrip = null;
            _menu.Dispose();
        }

        base.Dispose(disposing);
    }
}
