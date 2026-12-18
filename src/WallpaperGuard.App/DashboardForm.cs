using System.Drawing;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>
/// 操作主界面：展示保护状态、数据位置，并提供对账、打开目录和自启动开关。
/// 关闭窗口只隐藏到托盘，不退出进程。
/// </summary>
/// <remarks>
/// 窗体固定使用 AutoScaleMode.None，DPI 缩放全部由 UiScale 手动完成：
/// 字号走 DpiLayout.FontPx、像素走 UiScale.Px，两者共用同一系数，
/// 因此 100% / 125% / 150% 下“框和字一起放大”，不会出现文字被卡片裁剪。
/// </remarks>
internal sealed class DashboardForm : Form
{
    private readonly GuardEngine _engine;
    private readonly AppConfig _config;
    private readonly string _configPath;
    private readonly Logger _log;
    private readonly ToolTip _tip = new() { AutoPopDelay = 12000, InitialDelay = 400 };

    /// <summary>每个控件上一次的悬停文案：ToolTip 读不回旧值，只能自己记着做脏检查。</summary>
    private readonly Dictionary<Control, string> _tips = new();

    private TableLayoutPanel _root = null!;
    private StatusPill _phasePill = null!;
    private RoundedPanel _errorPanel = null!;
    private Label _protectedValue = null!;
    private Label _backupValue = null!;
    private Label _backupDetail = null!;
    private RowStyle? _backupDetailRow;
    private float _backupDetailHeight;
    private Label _protectedDetail = null!;
    private RowStyle? _protectedDetailRow;
    private float _protectedDetailHeight;
    private Label _updatedValue = null!;
    private Label _errorLabel = null!;
    private Label _resultLabel = null!;
    private RoundedButton _reconcileButton = null!;
    private RoundedButton _pauseButton = null!;
    private RoundedButton _helpButton = null!;
    private PathRow _backupPathRow = null!;
    private CheckBox _autoStartCheck = null!;
    private Action? _layoutFooter;
    private bool _loading;
    private bool _reconciling;
    private bool _allowClose;

    /// <summary>模态子窗体的单飞标记：托盘菜单在模态期间仍可点击，不挡会叠出第二个窗口。</summary>
    private bool _wizardOpen;
    private bool _helpOpen;
    private bool _cleanupOpen;

    public DashboardForm(GuardEngine engine, AppConfig config, string configPath, Logger log)
    {
        _engine = engine;
        _config = config;
        _configPath = configPath;
        _log = log;

        BuildLayout();

        _engine.StatusChanged += OnStatusChanged;
        _loading = true;
        _autoStartCheck.Checked = _config.AutoStart;
        _loading = false;
        UpdateStatus(_engine.Status);

        FormClosing += OnFormClosing;
        _ = Handle;
    }

    /// <summary>本次启动实际使用的缩放系数，供日志与自检核对。</summary>
    public float ScaleFactor => UiScale.Factor;

    public event Action? ExitRequested;

    /// <summary>从托盘打开「路径设置」：先把主界面叫出来，再弹模态向导（窗体随主界面居中）。</summary>
    public void OpenPathSettings()
    {
        if (IsDisposed)
            return;

        ShowDashboard();
        OpenSetupWizard();
    }

    public void ShowDashboard()
    {
        if (IsDisposed)
            return;

        if (!Visible)
            Show();

        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;

        Activate();
        BringToFront();
        RepaintAll();
    }

    /// <summary>
    /// 整窗强制重绘一次。从托盘再次显示时系统可能只补画部分无效区，
    /// 自绘控件的圆角外侧就会留下未绘制的黑像素（用户报告的按钮“黑底”）。
    /// </summary>
    private void RepaintAll()
    {
        if (!IsHandleCreated || IsDisposed)
            return;

        Invalidate(true);
        Update();
    }

    public void PostShowRequest()
    {
        try
        {
            BeginInvoke(ShowDashboard);
        }
        catch (InvalidOperationException)
        {
            // 窗口正在销毁或已销毁。
        }
    }

    private void BuildLayout()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = UiTheme.Canvas;

        var plan = UiScale.Current;
        ClientSize = new Size(plan.Width, plan.Height);
        MinimumSize = new Size(
            Math.Max(DesignMinimumSize.Width, plan.Width - UiScale.Px(80)),
            Math.Max(DesignMinimumSize.Height, plan.Height - UiScale.Px(40)));

        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        Text = DashboardText.MainWindowTitle(AppInfo.Version);
        Icon = AppIcon.App;
        DoubleBuffered = true;
        KeyPreview = true;

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = UiTheme.Canvas,
            Padding = new Padding(UiScale.Px(26), UiScale.Px(22), UiScale.Px(26), UiScale.Px(16))
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(92)));
        // 备份卡多一行“触发详情”，卡片行相应加高 18px（详情为空时该行收起，剩余空间归说明文字）。
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(126)));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(62)));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(54)));

        _root.Controls.Add(BuildHeader(), 0, 0);
        _root.Controls.Add(BuildCards(), 0, 1);
        _root.Controls.Add(BuildError(), 0, 2);
        _root.Controls.Add(BuildActions(), 0, 3);
        _root.Controls.Add(BuildPaths(), 0, 4);
        _root.Controls.Add(BuildFooter(), 0, 5);

        Controls.Add(_root);
    }

    private static Size DesignMinimumSize => new(
        DpiLayout.Px(DpiLayout.MinLogicalWidth, UiScale.Factor),
        DpiLayout.Px(DpiLayout.MinLogicalHeight, UiScale.Factor));

    private Control BuildHeader()
    {
        var header = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(16),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Canvas
        };

        var logo = new PictureBox
        {
            Size = UiScale.Size(52, 52),
            Location = new Point(UiScale.Px(20), UiScale.Px(18)),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = AppIcon.AppImage,
            BackColor = UiTheme.Surface,
            AccessibleName = "WallpaperGuard 图标"
        };

        var title = new Label
        {
            Text = "WallpaperGuard",
            AutoSize = true,
            Location = new Point(UiScale.Px(86), UiScale.Px(19)),
            Font = UiTheme.Font(16f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface
        };

        var subtitle = new Label
        {
            Text = "硬链接影子 · 自动备份 · 状态监控",
            AutoSize = true,
            Location = new Point(UiScale.Px(88), UiScale.Px(50)),
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface
        };

        // 版本号跟标题同一行，字号小一号、用次要文字色；位置在标题宽度确定后由 PlacePill 对齐。
        var versionLabel = new Label
        {
            Text = DashboardText.VersionLabel(AppInfo.Version),
            AutoSize = true,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface,
            AccessibleName = "版本号"
        };

        _phasePill = new StatusPill
        {
            Text = "初始化",
            Location = new Point(UiScale.Px(600), UiScale.Px(27)),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _phasePill.SetStatus("初始化", UiTheme.TextMuted, Color.FromArgb(243, 244, 246), Color.FromArgb(55, 65, 81));

        // 说明书按钮（v1.1.22）：摆在状态胶囊左侧。放操作栏会变成第 8 个按钮挤不下，
        // 页头这块右侧本来就空着（只有胶囊），加一个次级按钮不影响任何既有坐标。
        _helpButton = UiTheme.Button(DashboardText.HelpButtonText);
        _helpButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _helpButton.Click += (_, _) => OpenHelp();
        _tip.SetToolTip(_helpButton, "三步上手、日常操作、常见问题；不用去安装目录翻文件");

        void PlacePill()
        {
            _phasePill.Location = new Point(
                Math.Max(UiScale.Px(20), header.ClientSize.Width - _phasePill.Width - UiScale.Px(22)),
                Math.Max(0, (header.ClientSize.Height - _phasePill.Height) / 2));
            var pillLeft = _phasePill.Location.X;
            _helpButton.Location = new Point(
                Math.Max(UiScale.Px(20), pillLeft - _helpButton.Width - UiScale.Px(12)),
                Math.Max(0, (header.ClientSize.Height - _helpButton.Height) / 2));
            versionLabel.Location = new Point(
                title.Right + UiScale.Px(10),
                title.Top + Math.Max(0, (title.Height - versionLabel.Height) / 2));
        }

        header.Resize += (_, _) => PlacePill();
        _phasePill.SizeChanged += (_, _) => PlacePill();
        title.SizeChanged += (_, _) => PlacePill();

        header.Controls.Add(logo);
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(versionLabel);
        header.Controls.Add(_phasePill);
        header.Controls.Add(_helpButton);
        // 页头高度 92，胶囊与按钮都是 36 上下，先摆一次再挂 Resize（PlacePill 里会重算）。
        PlacePill();
        return header;
    }

    private Control BuildCards()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = UiTheme.Canvas,
            Margin = new Padding(0)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3f));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _protectedValue = BuildCard(table, 0, "已保护壁纸", "—", Glyph.Shield, Color.FromArgb(37, 99, 235), true, out var protectedDetail);
        _protectedDetail = protectedDetail;
        if (_protectedDetail.Parent is TableLayoutPanel protectedHost)
        {
            _protectedDetailRow = protectedHost.RowStyles[1];
            _protectedDetailHeight = _protectedDetailRow.Height;
        }
        _backupValue = BuildCard(table, 1, "最近备份", "—", Glyph.Folder, Color.FromArgb(16, 185, 129), false, out var backupDetail);
        _backupDetail = backupDetail!;
        if (_backupDetail.Parent is TableLayoutPanel detailHost)
        {
            _backupDetailRow = detailHost.RowStyles[1];
            _backupDetailHeight = _backupDetailRow.Height;
        }
        _updatedValue = BuildCard(table, 2, "最近更新", "—", Glyph.Clock, Color.FromArgb(245, 158, 11), false, out _);
        return table;
    }

    private static Label BuildCard(
        TableLayoutPanel table,
        int column,
        string caption,
        string initial,
        Glyph glyph,
        Color tint,
        bool last,
        out Label detail)
    {
        var valueFont = UiTheme.Font(19f, FontStyle.Bold);
        var detailFont = UiTheme.Font(8.5f);
        // 详情只占一行：放不下时省略（完整文案在 ToolTip 与气泡通知里），保证说明文字不被挤掉。
        var detailHeight = Math.Max(detailFont.Height + UiScale.Px(2), DpiLayout.LineBox(8.5f, UiScale.Factor));

        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(14),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Canvas,
            Margin = new Padding(0, UiScale.Px(12), last ? 0 : UiScale.Px(12), 0),
            Padding = new Padding(UiScale.Px(18), UiScale.Px(14), UiScale.Px(16), UiScale.Px(12))
        };

        var inner = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = UiTheme.Surface,
            Margin = new Padding(0)
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 值行高度跟着字号走：150% 下 19pt 的行盒约 57px，写死 44 会把数字裁掉。
        var valueRowHeight = Math.Max(
            DpiLayout.RowHeight(44, 19f, UiScale.Factor, 8),
            valueFont.Height + UiScale.Px(8));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, valueRowHeight));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, detailHeight));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var value = new Label
        {
            Text = initial,
            Dock = DockStyle.Fill,
            AutoSize = false,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = valueFont,
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            Margin = new Padding(0, 0, UiScale.Px(40), 0)
        };
        detail = new Label
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSize = false,
            AutoEllipsis = true,
            Visible = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = detailFont,
            ForeColor = Color.FromArgb(107, 114, 128),
            BackColor = UiTheme.Surface,
            Margin = new Padding(0, 0, UiScale.Px(40), 0)
        };

        var captionLabel = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface
        };

        var badge = new GlyphBadge
        {
            Glyph = glyph,
            Tint = tint,
            Location = new Point(0, UiScale.Px(12)),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        card.Resize += (_, _) => badge.Location = new Point(
            Math.Max(0, card.ClientSize.Width - badge.Width - UiScale.Px(16)),
            UiScale.Px(13));

        inner.Controls.Add(value, 0, 0);
        inner.Controls.Add(detail, 0, 1);
        inner.Controls.Add(captionLabel, 0, 2);
        card.Controls.Add(inner);
        card.Controls.Add(badge);
        badge.BringToFront();
        table.Controls.Add(card, column, 0);
        return value;
    }

    private Control BuildError()
    {
        _errorPanel = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(10),
            FillColor = Color.FromArgb(254, 242, 242),
            BorderColor = Color.FromArgb(254, 202, 202),
            BackColor = UiTheme.Canvas,
            Margin = new Padding(0, UiScale.Px(12), 0, 0),
            Padding = new Padding(UiScale.Px(16), 0, UiScale.Px(16), 0),
            Visible = false
        };

        _errorLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Font = UiTheme.Font(9f),
            ForeColor = Color.FromArgb(153, 27, 27),
            BackColor = Color.FromArgb(254, 242, 242),
            Visible = false
        };
        _errorPanel.Controls.Add(_errorLabel);
        return _errorPanel;
    }

    private Control BuildActions()
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, UiScale.Px(16), 0, 0),
            BackColor = UiTheme.Canvas
        };

        _reconcileButton = UiTheme.Button("立即对账", true);
        _reconcileButton.Click += OnReconcile;
        flow.Controls.Add(_reconcileButton);

        _pauseButton = UiTheme.Button("暂停监控");
        _pauseButton.Click += OnTogglePause;
        _tip.SetToolTip(_pauseButton, "暂停 30 分钟：暂停期间不读工坊日志，恢复后自动补一次对账");
        flow.Controls.Add(_pauseButton);

        var backup = UiTheme.Button("打开备份目录");
        backup.Click += (_, _) => OpenDirectory(_config.BackupRoot);
        flow.Controls.Add(backup);

        var shadow = UiTheme.Button("打开影子目录");
        shadow.Click += (_, _) => OpenDirectory(_config.ShadowRoot);
        flow.Controls.Add(shadow);

        var logs = UiTheme.Button("打开日志");
        logs.Click += (_, _) => OpenFile(_engine.LogFilePath, false);
        flow.Controls.Add(logs);

        var config = UiTheme.Button("打开配置文件");
        config.Click += (_, _) => OpenFile(_configPath, true);
        flow.Controls.Add(config);

        var settings = UiTheme.Button("路径设置");
        settings.Click += (_, _) => OpenSetupWizard();
        _tip.SetToolTip(settings, "修改 Steam / 影子 / 备份路径；保存后需重启 WallpaperGuard 才生效");
        flow.Controls.Add(settings);

        // 说明书入口不放这里：这一行已经有 7 个按钮，96 DPI 下最右到 Px(830)，
        // 第 8 个会挤出客户区（900）；而行高 62 也放不下两行 36 高的按钮。
        // 入口改到页头、状态胶囊左侧（见 BuildHeader 的 _helpButton）。
        return flow;
    }

    private Control BuildPaths()
    {
        var headingFont = UiTheme.Font(10f, FontStyle.Bold);

        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(14),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Canvas,
            Margin = new Padding(0, UiScale.Px(12), 0, 0),
            Padding = new Padding(UiScale.Px(20), UiScale.Px(14), UiScale.Px(20), UiScale.Px(10))
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = UiTheme.Surface,
            Margin = new Padding(0)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(UiScale.Px(38), headingFont.Height + UiScale.Px(12))));
        for (var i = 0; i < 4; i++)
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

        var heading = new Label
        {
            Text = "数据位置",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = headingFont,
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            Margin = new Padding(0)
        };
        table.Controls.Add(heading, 0, 0);

        AddPathRow(table, 1, "影子目录", _config.ShadowRoot, false,
            () => ShellLauncher.OpenDirectory(_config.ShadowRoot));
        _backupPathRow = AddPathRow(table, 2, "备份目录", _config.BackupRoot, false,
            () => ShellLauncher.OpenDirectory(_config.BackupRoot),
            DashboardText.CleanupPathRowButton);
        _backupPathRow.ActionRequested += OpenCleanup;
        AddPathRow(table, 3, "日志文件", _engine.LogFilePath, false,
            () => ShellLauncher.OpenFile(_engine.LogFilePath, false));
        AddPathRow(table, 4, "配置文件", _configPath, true,
            () => ShellLauncher.OpenFile(_configPath, true));

        card.Controls.Add(table);
        return card;
    }

    private PathRow AddPathRow(
        TableLayoutPanel table,
        int row,
        string name,
        string value,
        bool last,
        Func<(bool Ok, string Error)> open,
        string? actionText = null)
    {
        var pathRow = new PathRow(name, value, last, actionText)
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0)
        };
        pathRow.OpenRequested += () =>
        {
            var (ok, error) = open();
            if (!ok)
                SetResult("打开失败：" + error, true);
        };
        _tip.SetToolTip(pathRow, value);

        table.Controls.Add(pathRow, 0, row);
        return pathRow;
    }

    private Control BuildFooter()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Canvas };

        _autoStartCheck = new CheckBox
        {
            Text = "开机自启动",
            AutoSize = true,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Canvas,
            Location = new Point(UiScale.Px(2), UiScale.Px(18)),
            AccessibleName = "开机自启动"
        };
        _autoStartCheck.CheckedChanged += OnAutoStartChanged;

        _resultLabel = new Label
        {
            Text = "就绪",
            AutoSize = false,
            Location = new Point(UiScale.Px(140), UiScale.Px(17)),
            Size = UiScale.Size(620, 20),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Canvas
        };

        // 项目仓库链接：摆在退出按钮左侧，点击用默认浏览器打开。
        var repoLink = new LinkLabel
        {
            Text = DashboardText.RepositoryLinkText,
            AutoSize = true,
            Font = UiTheme.Font(9f),
            LinkColor = UiTheme.Accent,
            ActiveLinkColor = UiTheme.AccentHover,
            VisitedLinkColor = UiTheme.Accent,
            LinkBehavior = LinkBehavior.HoverUnderline,
            BackColor = UiTheme.Canvas,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "GitHub 仓库链接"
        };
        _tip.SetToolTip(repoLink, DashboardText.RepositoryTooltip);
        repoLink.LinkClicked += (_, _) => OpenRepository();

        var exitButton = UiTheme.Button("退出程序");
        exitButton.Location = new Point(UiScale.Px(760), UiScale.Px(10));
        exitButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        exitButton.Click += (_, _) => ExitRequested?.Invoke();

        panel.Controls.Add(_autoStartCheck);
        panel.Controls.Add(_resultLabel);
        panel.Controls.Add(repoLink);
        panel.Controls.Add(exitButton);

        void LayoutFooter()
        {
            // 复选框 AutoSize 的宽度要等布局完成才稳定，因此按实测宽度推结果文案的起点。
            var textLeft = _autoStartCheck.Right + UiScale.Px(20);
            var buttonY = Math.Max(0, (panel.ClientSize.Height - exitButton.Height) / 2);
            exitButton.Location = new Point(
                Math.Max(0, panel.ClientSize.Width - exitButton.Width),
                buttonY);
            var linkLeft = Math.Max(0, exitButton.Left - UiScale.Px(16) - repoLink.Width);
            repoLink.Location = new Point(
                linkLeft,
                buttonY + Math.Max(0, (exitButton.Height - repoLink.Height) / 2));
            _resultLabel.Location = new Point(textLeft, buttonY + UiScale.Px(7));
            _resultLabel.Height = Math.Max(UiScale.Px(20), _resultLabel.Font.Height + UiScale.Px(4));
            _resultLabel.Width = Math.Max(UiScale.Px(80), linkLeft - textLeft - UiScale.Px(12));
        }

        _layoutFooter = LayoutFooter;
        panel.Resize += (_, _) => LayoutFooter();
        return panel;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // 首次显示后控件宽度才最终确定，此时再对齐页脚，避免文案挤在复选框旁边。
        _layoutFooter?.Invoke();
        // OnShown 早于用户看见的那一帧：这里先整窗重绘，避免首次显示残留黑角。
        RepaintAll();
    }

    private void OnStatusChanged(GuardStatus status)
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(new Action<GuardStatus>(UpdateStatus), status);
            }
            catch (InvalidOperationException)
            {
                // 窗口正在销毁或已销毁。
            }

            return;
        }

        UpdateStatus(status);
    }

    private void UpdateStatus(GuardStatus status)
    {
        if (IsDisposed)
            return;

        var palette = PhasePalette(status);
        _phasePill.SetStatus(DashboardText.Phase(status), palette.Dot, palette.Fill, palette.Text);
        SetText(_protectedValue, status.ProtectedCount.ToString("N0"));
        SetText(_backupValue, DashboardText.LastBackup(status));
        SetText(_updatedValue, DashboardText.RelativeTime(status.UpdatedUtc, DateTime.UtcNow));

        var detail = status.LastBackupDetail;
        var hasDetail = detail != null;
        // 详情被省略号截断，悬停时把完整文案给出来（值标签与详情标签都挂）。
        var detailText = hasDetail ? DashboardText.BackupDetailText(detail!) : string.Empty;
        SetText(_backupDetail, detailText);
        SetVisible(_backupDetail, hasDetail);
        // 没有详情时把整行收起，避免卡片里留一条空白。
        SetRowHeight(_backupDetailRow, hasDetail ? _backupDetailHeight : 0);
        SetFore(_backupDetail, hasDetail && !detail!.Success
            ? Color.FromArgb(185, 28, 28)
            : Color.FromArgb(107, 114, 128));
        SetTip(_backupValue, detailText);
        SetTip(_backupDetail, detailText);

        // 备份目录行顺带显示容量：张数 + 总占用，完整明细走悬停提示。
        var usage = DashboardText.BackupUsage(status.BackupUsage);
        // 备份目录行顺带显示容量与磁盘余量：可用行数不变（AGENTS：别为 PathRow 加行），
        // 只剩空间不足这种要人立刻处理的情况才写进标题，其余明细走悬停。
        var disk = status.Disk;
        _backupPathRow.Caption = disk is { NeedsAttention: true }
            ? "备份目录 · " + usage + " · 空间不足"
            : "备份目录 · " + usage;
        var hint = DashboardText.BackupUsageDetail(status.BackupUsage, _config.BackupRoot);
        if (disk != null)
            hint += "；备份盘 " + DashboardText.DiskDetail(disk);
        _backupPathRow.SetHint(hint);

        // 影子体检挂在“已保护壁纸”卡片上：正常时不占行（收起），有问题才展开一行。
        var health = status.Health;
        var healthText = DashboardText.ShadowHealthSummary(health);
        var hasHealth = healthText.Length > 0;
        SetText(_protectedDetail, healthText);
        SetVisible(_protectedDetail, hasHealth);
        SetRowHeight(_protectedDetailRow, hasHealth ? _protectedDetailHeight : 0);
        SetFore(_protectedDetail, health is { Clean: false }
            ? Color.FromArgb(185, 28, 28)
            : Color.FromArgb(107, 114, 128));
        var healthDetail = DashboardText.ShadowHealthDetail(health);
        SetTip(_protectedValue, healthDetail);
        SetTip(_protectedDetail, healthDetail);

        // 暂停状态在按钮与页脚提示里同步，避免用户以为还在监控。
        var pauseText = DashboardText.PauseStatus(status);
        var paused = pauseText.Length > 0;
        SetText(_pauseButton, paused ? "恢复监控" : "暂停监控");
        SetTip(_pauseButton, paused
            ? pauseText + "；点击立即恢复并补一次对账"
            : "暂停 30 分钟：暂停期间不读工坊日志，恢复后自动补一次对账");

        // 告警条一格两用：有错误优先显示错误（红），否则显示磁盘空间告警（琥珀）。
        var error = DashboardText.LastError(status);
        var hasError = error.Length > 0;
        var warning = hasError ? string.Empty : DashboardText.DiskWarning(status.Disk);
        var hasWarning = warning.Length > 0;
        var banner = hasError ? "最近错误：" + error : warning;
        var showBanner = hasError || hasWarning;
        SetText(_errorLabel, banner);
        SetVisible(_errorLabel, showBanner);
        SetTip(_errorLabel, hasError ? error : warning);
        ApplyBannerPalette(hasError);
        SetVisible(_errorPanel, showBanner);
        var bannerHeight = showBanner ? UiScale.Px(52) + UiScale.Px(12) : 0f;
        if (Math.Abs(_root.RowStyles[2].Height - bannerHeight) > 0.01f)
            _root.RowStyles[2].Height = bannerHeight;
    }

    /// <summary>
    /// 带脏检查的赋值：状态每 2 秒轮询一次就回调一遍，逐字段无脑赋值会让整窗反复重排重绘。
    /// </summary>
    private static void SetText(Control control, string text)
    {
        if (!string.Equals(control.Text, text, StringComparison.Ordinal))
            control.Text = text;
    }

    private static void SetVisible(Control control, bool visible)
    {
        if (control.Visible != visible)
            control.Visible = visible;
    }

    private static void SetFore(Control control, Color color)
    {
        if (control.ForeColor != color)
            control.ForeColor = color;
    }

    private static void SetRowHeight(RowStyle? style, float height)
    {
        if (style != null && Math.Abs(style.Height - height) > 0.01f)
            style.Height = height;
    }

    private void SetTip(Control control, string text)
    {
        // ToolTip 没有廉价的读取接口，用一张表记上次的文案，避免重复 SetToolTip 触发重排。
        if (_tips.TryGetValue(control, out var last) && string.Equals(last, text, StringComparison.Ordinal))
            return;

        _tips[control] = text;
        _tip.SetToolTip(control, text);
    }

    /// <summary>告警条配色：错误红、磁盘告警琥珀；面板是自绘的，改完要 Invalidate。</summary>
    private void ApplyBannerPalette(bool hasError)
    {
        var fill = hasError ? Color.FromArgb(254, 242, 242) : Color.FromArgb(255, 251, 235);
        var border = hasError ? Color.FromArgb(254, 202, 202) : Color.FromArgb(253, 230, 138);
        var fore = hasError ? Color.FromArgb(153, 27, 27) : Color.FromArgb(146, 64, 14);
        if (_errorPanel.FillColor == fill && _errorPanel.BorderColor == border && _errorLabel.ForeColor == fore)
            return;

        _errorPanel.FillColor = fill;
        _errorPanel.BorderColor = border;
        _errorPanel.BackColor = UiTheme.Canvas;
        _errorLabel.BackColor = fill;
        _errorLabel.ForeColor = fore;
        _errorPanel.Invalidate();
    }

    private static (Color Dot, Color Fill, Color Text) PhasePalette(GuardStatus status)
    {
        if (!string.IsNullOrEmpty(status.LastError))
            return (Color.FromArgb(220, 38, 38), Color.FromArgb(254, 242, 242), Color.FromArgb(153, 27, 27));

        return status.Phase switch
        {
            "监控中" => (Color.FromArgb(22, 163, 74), Color.FromArgb(236, 253, 245), Color.FromArgb(22, 101, 52)),
            "已暂停" => (Color.FromArgb(217, 119, 6), Color.FromArgb(255, 251, 235), Color.FromArgb(146, 64, 14)),
            "对账中" or "建立影子" => (Color.FromArgb(217, 119, 6), Color.FromArgb(255, 251, 235), Color.FromArgb(146, 64, 14)),
            _ => (Color.FromArgb(156, 163, 175), Color.FromArgb(243, 244, 246), Color.FromArgb(55, 65, 81))
        };
    }

    private void OnTogglePause(object? sender, EventArgs e)
    {
        try
        {
            if (_engine.IsPaused)
            {
                _engine.Resume("主界面手动恢复");
                SetResult("已恢复监控，正在补一次对账…", false);
            }
            else
            {
                _engine.Pause(TimeSpan.FromMinutes(30));
                SetResult("已暂停监控 30 分钟，恢复后自动补一次对账。", false);
            }
        }
        catch (Exception ex)
        {
            _log.Error("切换暂停状态失败", ex);
            SetResult("切换暂停状态失败：" + ex.Message, true);
        }
        finally
        {
            UpdateStatus(_engine.Status);
        }
    }

    private async void OnReconcile(object? sender, EventArgs e)
    {
        if (_reconciling)
            return;

        _reconciling = true;
        _reconcileButton.Enabled = false;
        SetResult("正在对账…", false);

        try
        {
            // 用户亲手点的对账不受「暂停监控」限制（v1.1.25 审计 P2 #9）。
            var summary = await _engine.ReconcileAsync(ignorePause: true);
            _log.Info($"主界面对账完成：建 {summary.ShadowsBuilt}，刷新 {summary.ShadowsRefreshed}，备份 {summary.Backups}，清理 {summary.Cleaned}。");
            SetResult(DashboardText.ReconcileResult(summary), false);
        }
        catch (Exception ex)
        {
            _log.Error("主界面对账失败", ex);
            SetResult("对账失败：" + ex.Message, true);
        }
        finally
        {
            _reconciling = false;
            _reconcileButton.Enabled = true;
            UpdateStatus(_engine.Status);
        }
    }

    private void OnAutoStartChanged(object? sender, EventArgs e)
    {
        if (_loading)
            return;

        var enabled = _autoStartCheck.Checked;
        try
        {
            _config.AutoStart = enabled;
            _config.SaveAt(_configPath);
            StartupManager.Apply(enabled, _log);
            SetResult(enabled ? "已开启开机自启动。" : "已关闭开机自启动。", false);
        }
        catch (Exception ex)
        {
            _log.Error("保存开机自启动设置失败", ex);
            _loading = true;
            _autoStartCheck.Checked = !enabled;
            _loading = false;
            SetResult("设置失败：" + ex.Message, true);
        }
    }

    /// <summary>打开内置使用说明窗口（v1.1.22）：新手不用再去安装目录找 .md 文件。</summary>
    public void OpenHelp()
    {
        if (_helpOpen)
            return;

        try
        {
            _helpOpen = true;
            using var form = new HelpForm(_log);
            form.ShowDialog(this);
        }
        catch (Exception ex)
        {
            // 说明窗口坏掉不能拖垮整个托盘程序：记日志并在页脚提示。
            _log.Error("打开使用说明失败", ex);
            SetResult("打开使用说明失败：" + ex.Message, true);
        }
        finally
        {
            _helpOpen = false;
        }
    }

    /// <summary>打开「清理旧备份」窗口；清理成功后刷新备份容量并提示结果。</summary>
    public void OpenCleanup()
    {
        // _reconciling 只挡「对账进行中」，挡不住模态期间再点一次托盘菜单。
        if (_reconciling || _cleanupOpen)
            return;

        try
        {
            _cleanupOpen = true;
            using var form = new CleanupForm(_engine, _log);
            form.ShowDialog(this);

            if (form.Changed && form.Result is { } result)
                SetResult(DashboardText.CleanupResultText(result), false);

            UpdateStatus(_engine.Status);
        }
        catch (Exception ex)
        {
            // 弹窗构造失败不能让整个托盘程序倒下：记日志并在页脚提示。
            _log.Error("打开清理窗口失败", ex);
            SetResult("打开清理窗口失败：" + ex.Message, true);
        }
        finally
        {
            _cleanupOpen = false;
        }
    }

    /// <summary>
    /// 运行中打开路径向导：传配置副本，避免改动正在跑的保护引擎；
    /// 保存后只提示「重启生效」，不热切换路径（影子与备份需要重新对账）。
    /// </summary>

    private void OpenSetupWizard()
    {
        // 模态窗口开着时消息泵还在转，托盘菜单照样能点：不加这道标记会叠出第二个向导，
        // 两个窗口各持一份配置副本，后保存的那份把先保存的盖掉。
        if (_wizardOpen)
            return;

        try
        {
            _wizardOpen = true;
            using var wizard = new SetupWizardForm(
                _config.Clone(),
                _configPath,
                _log,
                autoDetect: false,
                mode: WizardMode.Settings);
            wizard.ShowDialog(this);
            SetResult(wizard.Saved ? DashboardText.SettingsSavedHint : DashboardText.SettingsCancelledHint, false);
        }
        catch (Exception ex)
        {
            _log.Error("打开路径设置失败", ex);
            SetResult("打开路径设置失败：" + ex.Message, true);
        }
        finally
        {
            _wizardOpen = false;
        }
    }

    private void OpenRepository()
    {
        var (ok, error) = ShellLauncher.OpenUrl(DashboardText.RepositoryUrl);
        if (ok)
        {
            _log.Info("已打开 GitHub 仓库：" + DashboardText.RepositoryUrl);
            return;
        }

        _log.Warn("打开 GitHub 仓库失败：" + error);
        SetResult(DashboardText.RepositoryOpenFailed(error), true);
    }

    private void OpenDirectory(string path)
    {
        var (ok, error) = ShellLauncher.OpenDirectory(path);
        if (!ok)
            SetResult("打开失败：" + error, true);
    }

    private void OpenFile(string path, bool select)
    {
        var (ok, error) = ShellLauncher.OpenFile(path, select);
        if (!ok)
            SetResult("打开失败：" + error, true);
    }

    private void SetResult(string text, bool isError)
    {
        _resultLabel.Text = text;
        _resultLabel.ForeColor = isError ? Color.FromArgb(185, 28, 28) : UiTheme.TextMuted;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        _log.Info($"关闭请求：{e.CloseReason}（allowClose={_allowClose}）");
        if (e.CloseReason == CloseReason.UserClosing && !_allowClose)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Hide();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    public void AllowClose()
    {
        _allowClose = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _engine.StatusChanged -= OnStatusChanged;
            _tip.Dispose();
        }

        base.Dispose(disposing);
    }
}
