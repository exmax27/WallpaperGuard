using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>
/// 清理旧备份：列出备份目录里的备份，勾选后移入 Windows 回收站。
/// 只动备份目录，不碰影子与创意工坊；删除一律可还原，不做永久删除。
/// </summary>
internal sealed class CleanupForm : Form
{
    private static readonly Color IssueRed = Color.FromArgb(185, 28, 28);

    private readonly GuardEngine _engine;
    private readonly Logger _log;

    private ListView _list = null!;
    private Label _status = null!;
    private RoundedButton _recycleButton = null!;
    private RoundedButton _refreshButton = null!;
    private RoundedButton _selectAllButton = null!;
    private RoundedButton _cancelButton = null!;

    private bool _busy;
    private bool _loading;
    private bool _changed;
    private List<BackupItem> _items = new();
    private CleanupResult? _result;

    public CleanupForm(GuardEngine engine, Logger log)
    {
        _engine = engine;
        _log = log;

        BuildLayout();
        // 统计备份要逐目录实测文件数（备份根 3.4 GB 时约 33-69 ms，更大时更久），
        // 放到线程池里跑，窗口立刻可见、不再在构造函数里卡住 UI 线程。
        _ = LoadItemsAsync();
    }

    /// <summary>本次窗口里是否真的清理掉了备份（供调用方决定要不要刷新界面/提示）。</summary>
    public bool Changed => _changed;

    /// <summary>最近一次清理的结果；没清理过时为 null。</summary>
    public CleanupResult? Result => _result;

    private void BuildLayout()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = UiTheme.Canvas;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = DashboardText.CleanupWindowTitle;
        Icon = AppIcon.App;
        ClientSize = UiScale.Size(760, 540);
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(56)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(34)));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(56)));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildIntro(), 0, 1);
        root.Controls.Add(BuildList(), 0, 2);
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
            Margin = new Padding(0)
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
            Text = DashboardText.CleanupHeaderTitle,
            Font = UiTheme.Font(15f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            AutoSize = true,
            Location = new Point(UiScale.Px(86), UiScale.Px(16))
        };

        var subtitle = new Label
        {
            Text = DashboardText.CleanupHeaderSubtitle,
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
        return new Label
        {
            Text = DashboardText.CleanupIntro,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Canvas,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            // 说明是两行中文，开 AutoEllipsis 会被压成一行截断；让它自然换行。
            AutoEllipsis = false,
            Margin = new Padding(UiScale.Px(2), UiScale.Px(8), 0, 0)
        };
    }

    private Control BuildList()
    {
        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            GridLines = false,
            HideSelection = false,
            MultiSelect = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.Surface,
            ForeColor = UiTheme.TextPrimary,
            Font = UiTheme.Font(9f),
            Margin = new Padding(0, UiScale.Px(6), 0, UiScale.Px(6))
        };

        _list.Columns.Add(DashboardText.CleanupColumnId, UiScale.Px(110), HorizontalAlignment.Left);
        _list.Columns.Add(DashboardText.CleanupColumnFiles, UiScale.Px(90), HorizontalAlignment.Right);
        _list.Columns.Add(DashboardText.CleanupColumnSize, UiScale.Px(110), HorizontalAlignment.Right);
        _list.Columns.Add(DashboardText.CleanupColumnModified, UiScale.Px(160), HorizontalAlignment.Left);
        // 装载列表时 Add/Clear 也会触发 ItemChecked，此刻集合正在变动，
        // 重入 CheckedItems 会拿到半成品项（曾导致 NullReferenceException），用 _loading 挡掉。
        _list.ItemChecked += (_, _) =>
        {
            if (!_loading)
                UpdateSummary();
        };
        _list.DoubleClick += (_, _) => ToggleSelected();

        return _list;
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

        _recycleButton = UiTheme.Button(DashboardText.CleanupRecycleButton, true);
        _recycleButton.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        _recycleButton.Click += OnRecycle;

        _cancelButton = UiTheme.Button(DashboardText.CleanupCancelButton);
        _cancelButton.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        _cancelButton.Click += (_, _) => Close();

        _refreshButton = UiTheme.Button(DashboardText.CleanupRefreshButton);
        _refreshButton.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        _refreshButton.Click += (_, _) => _ = LoadItemsAsync();

        _selectAllButton = UiTheme.Button(DashboardText.CleanupSelectAllButton);
        _selectAllButton.Margin = new Padding(UiScale.Px(10), 0, 0, 0);
        _selectAllButton.Click += (_, _) => ToggleAll();

        footer.Controls.Add(_recycleButton);
        footer.Controls.Add(_cancelButton);
        footer.Controls.Add(_refreshButton);
        footer.Controls.Add(_selectAllButton);
        return footer;
    }

    /// <summary>
    /// 重新统计备份列表。统计本身在线程池里跑（<see cref="GuardEngine.ListBackups"/> 会逐目录实测字节数），
    /// 填表回到 UI 线程；过程中按钮与列表禁用，避免用户勾到一半时列表被清空。
    /// </summary>
    private async Task LoadItemsAsync()
    {
        if (_busy || _loading)
            return;

        _loading = true;
        SetBusy(true);
        SetStatus(DashboardText.CleanupLoading, false);

        string? failure = null;
        try
        {
            var items = await Task.Run(() => _engine.ListBackups());
            if (IsDisposed)
                return;

            _items = items;
            _list.BeginUpdate();
            _list.Items.Clear();

            foreach (var item in _items)
            {
                var row = new ListViewItem(item.Id.ToString(CultureInfo.InvariantCulture)) { Tag = item };
                row.SubItems.Add(item.Files.ToString(CultureInfo.InvariantCulture));
                row.SubItems.Add(ShadowStore.FormatBytes(item.Bytes));
                row.SubItems.Add(item.ModifiedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                _list.Items.Add(row);
            }

            _list.EndUpdate();
        }
        catch (Exception ex)
        {
            _log.Warn($"读取备份列表失败：{ex.Message}");
            failure = "读取备份列表失败：" + ex.Message;
        }
        finally
        {
            _loading = false;
            // 任务跑完时窗口可能已经关掉（Esc / 右上角），别再去碰已释放的控件。
            if (!IsDisposed)
                SetBusy(false);
        }

        if (IsDisposed)
            return;

        // SetBusy(false) 会顺手刷一次摘要；仍在窗口里的清理结果与失败提示不能被它盖掉。
        UpdateSummary();
        if (failure != null)
            SetStatus(failure, true);
        else if (_result != null)
            SetStatus(DashboardText.CleanupResultText(_result), !_result.Ok);
    }

    private List<BackupItem> CheckedItems()
    {
        var checkedItems = new List<BackupItem>();
        foreach (ListViewItem? row in _list.Items)
        {
            // 集合变动期间可能枚举到空位，防御一次，别让界面线程炸掉。
            if (row is { Checked: true, Tag: BackupItem item })
                checkedItems.Add(item);
        }

        return checkedItems;
    }

    private void UpdateSummary()
    {
        if (_list == null || _status == null)
            return;

        var checkedItems = CheckedItems();
        var totalBytes = 0L;
        foreach (var item in _items)
            totalBytes += item.Bytes;

        var selectedBytes = 0L;
        foreach (var item in checkedItems)
            selectedBytes += item.Bytes;

        // 清理刚做完时结果文案要留住，别被计数刷掉。
        if (_result == null)
        {
            var summary = _items.Count == 0
                ? DashboardText.CleanupEmpty
                : DashboardText.CleanupSummary(_items.Count, totalBytes)
                  + "　|　" + DashboardText.CleanupSelection(checkedItems.Count, selectedBytes);
            SetStatus(summary, false);
        }

        _selectAllButton.Enabled = !_busy && _items.Count > 0;
        _recycleButton.Enabled = !_busy && checkedItems.Count > 0;
        _list.Enabled = !_busy;
    }

    private void ToggleSelected()
    {
        if (_busy)
            return;

        foreach (ListViewItem row in _list.SelectedItems)
            row.Checked = !row.Checked;
    }

    private void ToggleAll()
    {
        if (_busy || _items.Count == 0)
            return;

        var allChecked = true;
        foreach (ListViewItem? row in _list.Items)
        {
            if (row is not { Checked: true })
            {
                allChecked = false;
                break;
            }
        }

        foreach (ListViewItem row in _list.Items)
            row.Checked = !allChecked;
    }

    private async void OnRecycle(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        var checkedItems = CheckedItems();
        if (checkedItems.Count == 0)
        {
            SetStatus(DashboardText.CleanupSelection(0, 0), true);
            return;
        }

        var bytes = 0L;
        foreach (var item in checkedItems)
            bytes += item.Bytes;

        var confirm = MessageBox.Show(
            this,
            DashboardText.CleanupConfirm(checkedItems.Count, bytes),
            DashboardText.CleanupConfirmTitle,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes)
            return;

        SetBusy(true);
        SetStatus("正在移入回收站…", false);

        try
        {
            var ids = checkedItems.Select(i => i.Id).ToList();
            _result = await _engine.CleanupBackupsAsync(ids);
            if (_result.Recycled.Count > 0)
                _changed = true;

            // 结果文案先记住，重新统计完再回填（统计期间状态栏要让位给「正在统计…」）。
            SetStatus(DashboardText.CleanupResultText(_result), !_result.Ok);
        }
        catch (Exception ex)
        {
            _log.Error("清理备份失败", ex);
            SetStatus("清理备份失败：" + ex.Message, true);
        }
        finally
        {
            SetBusy(false);
        }

        // 删掉的目录已不在盘上，重新统计一遍才能让列表、张数与字节数对上（统计在后台跑，界面不卡）；
        // 失败提示与清理结果由 LoadItemsAsync 末尾按 _result 回填。
        if (!IsDisposed)
            _ = LoadItemsAsync();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _recycleButton.Enabled = !busy;
        _refreshButton.Enabled = !busy;
        // v1.1.25：统计/清理进行中不允许关窗。旧实现只有 Esc 挡了 _busy，
        // 「取消」按钮照旧能点——清理请求已经发出去，窗口却没了，用户看不到结果。
        _cancelButton.Enabled = !busy;
        _selectAllButton.Enabled = !busy && _items.Count > 0;
        _list.Enabled = !busy;
        if (!busy)
            UpdateSummary();
    }

    private void SetStatus(string text, bool warn)
    {
        _status.Text = text;
        _status.ForeColor = warn ? IssueRed : UiTheme.TextMuted;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && !_busy)
        {
            Close();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
