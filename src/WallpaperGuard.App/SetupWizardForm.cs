using System.Drawing;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>向导的三种用途；文案与按钮跟着换，字段与校验逻辑完全共用。</summary>
internal enum WizardMode
{
    /// <summary>首次运行（缺配置或 --setup）。</summary>
    FirstRun,

    /// <summary>运行中打开「路径设置」，保存后提示重启才生效。</summary>
    Settings,

    /// <summary>启动时发现路径在这台机器上不成立，自动弹出来修复。</summary>
    Repair
}

/// <summary>
/// 路径向导：确认 Steam 根目录、影子目录与备份目录。
/// 首次运行（缺配置或 --setup）时弹出；运行中可从主界面「路径设置」或托盘菜单再次打开，
/// 这时传入的是配置副本，保存后提示重启才生效。自动化脚本靠 --config / --dpi-override 绕开。
/// </summary>
internal sealed class SetupWizardForm : Form
{
    private static readonly Color IssueRed = Color.FromArgb(185, 28, 28);

    private readonly AppConfig _config;
    private readonly string _configPath;
    private readonly Logger _log;
    private readonly WizardMode _mode;

    private TextBox _steamBox = null!;
    private TextBox _shadowBox = null!;
    private TextBox _backupBox = null!;
    private Label _steamHint = null!;
    private Label _shadowHint = null!;
    private Label _backupHint = null!;
    private Label _intro = null!;
    private Label _libraries = null!;
    private Label _status = null!;
    private RoundedButton _saveButton = null!;

    private readonly string? _repairReason;

    private bool _loading;
    private bool _shadowAuto;
    private bool _backupAuto;
    private bool _saved;

    private bool IsSettings => _mode == WizardMode.Settings;

    /// <summary>启动自愈模式：路径在这台机器上不成立时弹出，说明原因并预填探测结果。</summary>
    private bool IsRepair => _mode == WizardMode.Repair;

    /// <param name="seed">待确认的配置；路径设置模式下应传副本，避免改动正在运行的对象。</param>
    /// <param name="mode">首次运行 / 运行中路径设置 / 启动自愈，三种模式共用同一套字段，只换文案与顶部说明。</param>
    /// <param name="repairReason">自愈模式下开场要说明的原因；传空则由当前字段的校验结果现场生成。</param>
    public SetupWizardForm(
        AppConfig seed,
        string configPath,
        Logger log,
        bool autoDetect,
        WizardMode mode = WizardMode.FirstRun,
        string? repairReason = null)
    {
        _config = seed;
        _configPath = configPath;
        _log = log;
        _mode = mode;
        _repairReason = repairReason;

        BuildLayout();
        LoadValues(seed, autoDetect);
        UpdateInspection();
    }

    /// <summary>用户点“保存并启动”后是否已把配置落盘。</summary>
    public bool Saved => _saved;

    private void BuildLayout()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = UiTheme.Canvas;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = _mode switch
        {
            WizardMode.Settings => DashboardText.SettingsWindowTitle,
            WizardMode.Repair => DashboardText.RepairWindowTitle,
            _ => DashboardText.SetupWindowTitle
        };
        Icon = AppIcon.App;
        ClientSize = UiScale.Size(780, 580);
        DoubleBuffered = true;
        KeyPreview = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = UiTheme.Canvas,
            Padding = new Padding(UiScale.Px(24), UiScale.Px(20), UiScale.Px(24), UiScale.Px(16))
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(84)));
        // 说明行按内容自适应高度：自愈说明可能是两行，写死高度会把第二行裁掉。
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(34)));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(56)));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildIntro(), 0, 1);
        root.Controls.Add(BuildFields(), 0, 2);
        root.Controls.Add(BuildStatus(), 0, 3);
        root.Controls.Add(BuildFooter(), 0, 4);
    }

    private Control BuildHeader()
    {
        var header = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(16),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            Margin = new Padding(0, 0, 0, 0)
        };

        var logo = new PictureBox
        {
            Image = AppIcon.AppImage,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = UiTheme.Surface,
            Location = new Point(UiScale.Px(22), UiScale.Px(18)),
            Size = UiScale.Size(48, 48)
        };

        var title = new Label
        {
            Text = _mode switch
            {
                WizardMode.Settings => DashboardText.SettingsHeaderTitle,
                WizardMode.Repair => DashboardText.RepairHeaderTitle,
                _ => DashboardText.SetupHeaderTitle
            },
            Font = UiTheme.Font(15f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            AutoSize = true,
            Location = new Point(UiScale.Px(86), UiScale.Px(16))
        };

        var subtitle = new Label
        {
            Text = _mode switch
            {
                WizardMode.Settings => DashboardText.SettingsHeaderSubtitle,
                WizardMode.Repair => DashboardText.RepairHeaderSubtitle,
                _ => DashboardText.SetupHeaderSubtitle
            },
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface,
            AutoSize = true,
            Location = new Point(UiScale.Px(88), UiScale.Px(48))
        };

        header.Controls.Add(logo);
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control BuildIntro()
    {
        _intro = new Label
        {
            Text = _mode switch
            {
                WizardMode.Settings => DashboardText.SettingsIntro,
                WizardMode.Repair => _repairReason ?? string.Empty,
                _ => DashboardText.SetupIntro
            },
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Canvas,
            // 自愈模式这句话会随失效项数量涨到两三行，所以说明行按文本自适应：
            // 宽度上限取客户区去掉左右 Padding 后的宽度，换行算出来的高度才准；
            // 写死 46 设计像素时，96 DPI 下第二行会被整段裁掉（v1.1.15 实测）。
            AutoSize = true,
            MaximumSize = new Size(UiScale.Px(780 - 48), 0),
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = false,
            Margin = new Padding(UiScale.Px(2), UiScale.Px(10), 0, UiScale.Px(8))
        };

        return _intro;
    }

    private Control BuildFields()
    {
        var card = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(14),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            Padding = new Padding(UiScale.Px(20), UiScale.Px(16), UiScale.Px(20), UiScale.Px(8)),
            Margin = Padding.Empty
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            BackColor = UiTheme.Surface
        };
        card.Controls.Add(table);

        _steamBox = AddField(table, 0, DashboardText.SetupSteamLabel, out _steamHint);
        _shadowBox = AddField(table, 1, DashboardText.SetupShadowLabel, out _shadowHint);
        _backupBox = AddField(table, 2, DashboardText.SetupBackupLabel, out _backupHint);

        // 多库摘要：换机器后最常见的困惑是“为什么只有一部分壁纸有影子”，
        // 这里把每个库、作品数、能不能建影子一次说清（只占两行，不新增输入框）。
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, DpiLayout.LineBox(8.5f, UiScale.Factor) * 2 + UiScale.Px(12)));
        _libraries = new Label
        {
            Text = string.Empty,
            Font = UiTheme.Font(8.5f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = false,
            Margin = new Padding(0, UiScale.Px(2), 0, 0)
        };
        table.Controls.Add(_libraries, 0, 6);

        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(
            new Label
            {
                Text = _mode switch
                {
                    WizardMode.Settings => DashboardText.SettingsTip,
                    WizardMode.Repair => DashboardText.SetupTip,
                    _ => DashboardText.SetupTip
                },
                Font = UiTheme.Font(8.5f),
                ForeColor = UiTheme.TextMuted,
                BackColor = UiTheme.Surface,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft,
                AutoEllipsis = false,
                Margin = new Padding(0, UiScale.Px(6), 0, 0)
            },
            0,
            7);

        _steamBox.TextChanged += (_, _) => OnSteamChanged();
        _shadowBox.TextChanged += (_, _) =>
        {
            if (_loading) return;
            _shadowAuto = false;
            UpdateInspection();
        };
        _backupBox.TextChanged += (_, _) =>
        {
            if (_loading) return;
            _backupAuto = false;
            UpdateInspection();
        };

        return card;
    }

    private TextBox AddField(TableLayoutPanel table, int index, string caption, out Label hintLabel)
    {
        var inputHeight = DpiLayout.RowHeight(44, 9f, UiScale.Factor, 10);
        var hintHeight = DpiLayout.LineBox(8.5f, UiScale.Factor) + UiScale.Px(10);
        var inputRow = index * 2;

        table.RowStyles.Add(new RowStyle(SizeType.Absolute, inputHeight));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, hintHeight));

        var labelWidth = UiScale.Px(112);
        var row = new TableLayoutPanel
        {
            ColumnCount = 3,
            RowCount = 1,
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Surface,
            Margin = Padding.Empty
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelWidth));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var captionLabel = new Label
        {
            Text = caption,
            Font = UiTheme.Font(9.5f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0, 0, UiScale.Px(8), 0)
        };

        var box = new TextBox
        {
            Font = UiTheme.Font(9f),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            ForeColor = UiTheme.TextPrimary,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = new Padding(0, (inputHeight - DpiLayout.LineBox(9f, UiScale.Factor) - UiScale.Px(10)) / 2, UiScale.Px(8), 0)
        };

        var browse = UiTheme.Button(DashboardText.SetupBrowseButton);
        browse.Margin = new Padding(0, Math.Max(0, (inputHeight - UiScale.Px(36)) / 2), 0, 0);
        browse.Click += (_, _) => BrowseInto(box);

        row.Controls.Add(captionLabel, 0, 0);
        row.Controls.Add(box, 1, 0);
        row.Controls.Add(browse, 2, 0);
        table.Controls.Add(row, 0, inputRow);

        hintLabel = new Label
        {
            Text = string.Empty,
            Font = UiTheme.Font(8.5f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Surface,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(labelWidth, 0, UiScale.Px(8), UiScale.Px(8))
        };
        table.Controls.Add(hintLabel, 0, inputRow + 1);

        return box;
    }

    private Control BuildStatus()
    {
        _status = new Label
        {
            Text = string.Empty,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Canvas,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(UiScale.Px(4), 0, 0, 0)
        };

        return _status;
    }

    private Control BuildFooter()
    {
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = UiTheme.Canvas,
            Padding = new Padding(0, UiScale.Px(12), 0, 0),
            Margin = Padding.Empty
        };

        _saveButton = UiTheme.Button(
            _mode switch
            {
                WizardMode.Settings => DashboardText.SettingsSaveButton,
                WizardMode.Repair => DashboardText.RepairSaveButton,
                _ => DashboardText.SetupSaveButton
            },
            true);
        _saveButton.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        _saveButton.Click += OnSave;

        var cancel = UiTheme.Button(_mode switch
        {
            WizardMode.Settings => DashboardText.SettingsCancelButton,
            WizardMode.Repair => DashboardText.RepairCancelButton,
            _ => DashboardText.SetupCancelButton
        });
        cancel.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        cancel.Click += (_, _) => Skip();

        var detect = UiTheme.Button(DashboardText.SetupDetectButton);
        detect.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        detect.Click += (_, _) => AutoFill(force: true);

        footer.Controls.Add(_saveButton);
        footer.Controls.Add(cancel);
        footer.Controls.Add(detect);
        return footer;
    }

    private void LoadValues(AppConfig seed, bool autoDetect)
    {
        SetText(_steamBox, seed.SteamPath);
        SetText(_shadowBox, seed.ShadowRoot);
        SetText(_backupBox, seed.BackupRoot);
        _shadowAuto = true;
        _backupAuto = true;

        if (autoDetect)
            AutoFill(force: true);
    }

    private void AutoFill(bool force)
    {
        var detected = SetupProbe.DetectSteamPath();
        if (string.IsNullOrWhiteSpace(detected))
        {
            ShowStatus(DashboardText.SetupNoSteamDetected, warn: true);
            UpdateInspection();
            return;
        }

        if (!force && Directory.Exists(_steamBox.Text))
            return;

        SetText(_steamBox, detected);
        _shadowAuto = true;
        _backupAuto = true;
        SetText(_shadowBox, SetupProbe.SuggestShadowRoot(detected));
        SetText(_backupBox, SetupProbe.SuggestBackupRoot(detected));
        UpdateInspection();
    }

    private void OnSteamChanged()
    {
        if (_loading)
            return;

        if (_shadowAuto)
            SetText(_shadowBox, SetupProbe.SuggestShadowRoot(_steamBox.Text));
        if (_backupAuto)
            SetText(_backupBox, SetupProbe.SuggestBackupRoot(_steamBox.Text));

        UpdateInspection();
    }

    private void UpdateInspection()
    {
        var inspection = SetupProbe.Inspect(_steamBox.Text, _shadowBox.Text, _backupBox.Text, _config.AppId);
        ApplyIssue(_steamHint, DashboardText.SetupSteamHint, inspection.SteamIssue);
        ApplyIssue(_shadowHint, DashboardText.SetupShadowHint, inspection.ShadowIssue);
        ApplyIssue(_backupHint, DashboardText.SetupBackupHint, inspection.BackupIssue);
        _saveButton.Enabled = inspection.Ok;
        ShowStatus(DashboardText.SetupSummary(inspection), warn: !inspection.Ok);

        if (IsRepair && string.IsNullOrEmpty(_repairReason))
            _intro.Text = DashboardText.RepairReason(inspection);

        RefreshLibraries(inspection);
    }

    /// <summary>
    /// 刷新多库摘要：列出这台机器上所有 Steam 库，并标出哪个库与影子目录同卷。
    /// 只在 Steam 路径成立时才有意义，读不到就收起这一行。
    /// </summary>
    private void RefreshLibraries(SetupInspection inspection)
    {
        if (inspection.SteamIssue != SetupIssue.None)
        {
            _libraries.Text = string.Empty;
            _libraries.Visible = false;
            return;
        }

        var libraries = SetupProbe.ListLibraries(inspection.SteamPath, _config.AppId, inspection.ShadowRoot);
        _libraries.Text = DashboardText.LibrarySummary(libraries);
        _libraries.ForeColor = libraries.Count > 1 && libraries.Any(l => !l.CanHostShadow)
            ? IssueRed
            : UiTheme.TextMuted;
        _libraries.Visible = true;
    }

    private static void ApplyIssue(Label label, string hint, SetupIssue issue)
    {
        label.Text = DashboardText.SetupFieldHint(hint, issue);
        label.ForeColor = issue == SetupIssue.None ? UiTheme.TextMuted : IssueRed;
    }

    private void ShowStatus(string text, bool warn)
    {
        _status.Text = text;
        _status.ForeColor = warn ? IssueRed : UiTheme.TextMuted;
    }

    private void BrowseInto(TextBox box)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择目录",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = Directory.Exists(box.Text) ? box.Text : string.Empty
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        box.Text = dialog.SelectedPath;
        box.SelectionStart = box.TextLength;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var inspection = SetupProbe.Inspect(_steamBox.Text, _shadowBox.Text, _backupBox.Text, _config.AppId);
        if (!inspection.Ok)
        {
            ShowStatus(DashboardText.SetupSummary(inspection), warn: true);
            return;
        }

        _config.SteamPath = inspection.SteamPath;
        _config.ShadowRoot = inspection.ShadowRoot;
        _config.BackupRoot = inspection.BackupRoot;
        _config.NormalizePaths();

        try
        {
            _config.SaveAt(_configPath);
        }
        catch (Exception ex)
        {
            _log.Error($"引导保存配置失败：{_configPath}", ex);
            ShowStatus(DashboardText.SetupSaveFailed(ex.Message), warn: true);
            return;
        }

        _saved = true;
        _log.Info(_mode switch
        {
            WizardMode.Settings => DashboardText.SettingsSaved(_configPath),
            WizardMode.Repair => "已修复路径：" + DashboardText.SetupSaved(_configPath),
            _ => DashboardText.SetupSaved(_configPath)
        });
        _log.Info(
            $"{ModeName()}结果：Steam={_config.SteamPath}，影子={_config.ShadowRoot}，" +
            $"备份={_config.BackupRoot}，工坊内 {inspection.ItemCount} 个作品，清单 {(inspection.HasManifest ? "有" : "无")}");
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Skip()
    {
        _log.Info(_mode switch
        {
            WizardMode.Settings => DashboardText.SettingsSkipped,
            WizardMode.Repair => DashboardText.RepairSkipped,
            _ => DashboardText.SetupSkipped
        });
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private string ModeName() => _mode switch
    {
        WizardMode.Settings => "路径设置",
        WizardMode.Repair => "路径修复",
        _ => "引导"
    };

    private void SetText(TextBox box, string value)
    {
        var previous = _loading;
        _loading = true;
        box.Text = value;
        box.SelectionStart = box.TextLength;
        _loading = previous;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Skip();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
