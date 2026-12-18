using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>
/// 内置使用说明窗口：左边章节、右边正文，顶部可搜索关键字。
/// </summary>
/// <remarks>
/// 为什么要有这个窗口（v1.1.22）：说明书原来只是安装目录里的一个 .md 文件，
/// 新手装完根本不知道该去翻它。现在说明正文随程序内嵌（读不到时回退安装目录里的同名文件），
/// 主界面操作栏与托盘菜单都有入口，双击 exe 到「知道怎么用」之间不再需要找文件夹。
/// 渲染只做 Markdown 的够用子集（见 <see cref="ManualText"/>），不引第三方库。
/// </remarks>
internal sealed class HelpForm : Form
{
    private readonly Logger _log;
    private readonly IReadOnlyList<ManualSection> _sections;

    private ListBox _chapters = null!;
    private RichTextBox _body = null!;
    private TextBox _search = null!;
    private Label _status = null!;

    /// <summary>正文是否来自内嵌资源（决定页脚的来源说明）。</summary>
    private readonly bool _fromResource;

    // RichTextBox 逐行设置字体：这些 Font 只建一次，随窗口 Dispose 释放（每次渲染新建会漏 GDI 句柄）。
    private readonly Font _titleFont = UiTheme.Font(14f, FontStyle.Bold);
    private readonly Font _headingFont = UiTheme.Font(12f, FontStyle.Bold);
    private readonly Font _subHeadingFont = UiTheme.Font(10f, FontStyle.Bold);
    private readonly Font _bodyFont = UiTheme.Font(9.5f);
    private readonly Font _codeFont = new("Consolas", DpiLayout.FontPx(9f, UiScale.Factor), FontStyle.Regular, GraphicsUnit.Pixel);
    private readonly Font _listFont = UiTheme.Font(9.5f);

    private static readonly Color CodeBack = Color.FromArgb(243, 244, 246);
    private static readonly Color QuoteFore = Color.FromArgb(75, 85, 99);

    public HelpForm(Logger log)
    {
        _log = log;
        var markdown = LoadManual(out _fromResource);
        _sections = ManualText.Parse(markdown);

        BuildLayout();
        BuildChapters();
        ShowSection(DashboardText.HelpAllSections);
        ShowSource();
    }

    /// <summary>
    /// 读说明正文：先取程序集内嵌资源（安装包与 dist 都带），
    /// 再退回安装目录里的 使用说明.md（用户自己替换过说明时仍然生效）。
    /// </summary>
    private string LoadManual(out bool fromResource)
    {
        fromResource = false;
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ManualText.ResourceName);
            if (stream != null)
            {
                using var reader = new StreamReader(stream);
                var text = reader.ReadToEnd();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    fromResource = true;
                    return text;
                }
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"读取内嵌使用说明失败：{ex.Message}");
        }

        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, ManualText.FileName);
            if (File.Exists(path))
                return File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            _log.Warn($"读取使用说明文件失败：{ex.Message}");
        }

        _log.Warn("使用说明正文不可用：内嵌资源与安装目录文件都读不到。");
        return string.Empty;
    }

    private void BuildLayout()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = UiTheme.Canvas;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = DashboardText.HelpWindowTitle;
        Icon = AppIcon.App;
        ClientSize = UiScale.Size(880, 620);
        MinimumSize = UiScale.Size(720, 460);
        DoubleBuffered = true;
        KeyPreview = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = UiTheme.Canvas,
            Padding = new Padding(UiScale.Px(24), UiScale.Px(20), UiScale.Px(24), UiScale.Px(16))
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(84)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(56)));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        root.Controls.Add(BuildFooter(), 0, 2);
    }

    private Control BuildHeader()
    {
        var header = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            Radius = UiScale.Px(16),
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Canvas,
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
            Text = DashboardText.HelpHeaderTitle,
            Font = UiTheme.Font(15f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            BackColor = UiTheme.Surface,
            AutoSize = true,
            Location = new Point(UiScale.Px(86), UiScale.Px(16))
        };

        var subtitle = new Label
        {
            Text = DashboardText.HelpHeaderSubtitle,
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

    private Control BuildBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = UiTheme.Canvas,
            Margin = new Padding(0, UiScale.Px(10), 0, 0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, UiScale.Px(210)));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _chapters = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.Surface,
            ForeColor = UiTheme.TextPrimary,
            Font = _listFont,
            IntegralHeight = false,
            Margin = new Padding(0, 0, UiScale.Px(10), 0)
        };
        _chapters.SelectedIndexChanged += (_, _) =>
        {
            if (_chapters.SelectedItem is string name)
                ShowSection(name);
        };

        _body = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.Surface,
            ForeColor = UiTheme.TextPrimary,
            Font = _bodyFont,
            WordWrap = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            HideSelection = false,
            Margin = new Padding(0)
        };

        body.Controls.Add(_chapters, 0, 0);
        body.Controls.Add(_body, 1, 0);
        return body;
    }

    private Control BuildFooter()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = UiTheme.Canvas,
            Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, UiScale.Px(300)));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _search = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(9f),
            PlaceholderText = ManualText.SearchPlaceholder,
            Margin = new Padding(0, UiScale.Px(13), UiScale.Px(10), UiScale.Px(13))
        };
        _search.TextChanged += (_, _) => ApplyFilter(_search.Text);

        _status = new Label
        {
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(9f),
            ForeColor = UiTheme.TextMuted,
            BackColor = UiTheme.Canvas,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0, 0, UiScale.Px(10), 0)
        };

        var close = UiTheme.Button("关闭");
        close.Margin = new Padding(UiScale.Px(10), UiScale.Px(10), 0, 0);
        close.Click += (_, _) => Close();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = UiTheme.Canvas,
            AutoSize = true,
            Margin = Padding.Empty
        };
        buttons.Controls.Add(close);

        footer.Controls.Add(_search, 0, 0);
        footer.Controls.Add(_status, 1, 0);
        footer.Controls.Add(buttons, 2, 0);
        return footer;
    }

    /// <summary>装章节列表：第一项永远是「全部内容」；搜索时只列命中的章节。</summary>
    private void BuildChapters(string keyword = "")
    {
        var wanted = string.Empty;
        if (_chapters.SelectedItem is string current)
            wanted = current;

        _chapters.BeginUpdate();
        _chapters.Items.Clear();
        _chapters.Items.Add(DashboardText.HelpAllSections);
        foreach (var section in _sections)
        {
            if (ManualText.Matches(section, keyword))
                _chapters.Items.Add(section.Title);
        }

        if (_chapters.Items.Count == 1 && !string.IsNullOrWhiteSpace(keyword))
            _chapters.Items.Add(DashboardText.HelpNoMatch(keyword.Trim()));

        var index = wanted.Length > 0 ? _chapters.Items.IndexOf(wanted) : 0;
        _chapters.SelectedIndex = index >= 0 ? index : 0;
        _chapters.EndUpdate();
    }

    private void ApplyFilter(string keyword)
    {
        var trimmed = (keyword ?? string.Empty).Trim();
        BuildChapters(trimmed);
        if (_sections.Count == 0)
        {
            _status.Text = DashboardText.HelpMissingManual;
            return;
        }

        if (trimmed.Length == 0)
        {
            ShowSection(DashboardText.HelpAllSections);
            ShowSource();
            return;
        }

        // 有命中就跳到第一个命中章节，省得用户再点一次。
        foreach (var section in _sections)
        {
            if (!ManualText.Matches(section, trimmed))
                continue;

            ShowSection(section.Title);
            ShowSource();
            return;
        }

        _status.Text = DashboardText.HelpNoMatch(trimmed);
    }

    /// <summary>页脚恢复成「正文来源」说明。</summary>
    private void ShowSource() => _status.Text = DashboardText.HelpSource(_fromResource);

    private void ShowSection(string name)
    {
        if (_sections.Count == 0)
        {
            RenderLines(new[] { new ManualLine(ManualLineKind.Normal, DashboardText.HelpMissingManual) });
            return;
        }

        if (name == DashboardText.HelpAllSections)
        {
            RenderLines(ManualText.Flatten(_sections));
            return;
        }

        foreach (var section in _sections)
        {
            if (!string.Equals(section.Title, name, StringComparison.Ordinal))
                continue;

            var lines = new List<ManualLine> { new(ManualLineKind.Title, section.Title) };
            lines.AddRange(section.Lines);
            RenderLines(lines);
            return;
        }
    }

    /// <summary>把解析好的行画进 RichTextBox：标题粗、代码等宽带底、列表缩进。</summary>
    private void RenderLines(IReadOnlyList<ManualLine> lines)
    {
        _body.SuspendLayout();
        _body.Clear();
        _body.Font = _bodyFont;

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (i > 0)
                _body.AppendText(Environment.NewLine);

            var font = line.Kind switch
            {
                ManualLineKind.Title => _titleFont,
                ManualLineKind.Heading => _headingFont,
                ManualLineKind.SubHeading => _subHeadingFont,
                ManualLineKind.Code => _codeFont,
                _ => _bodyFont
            };

            var fore = line.Kind switch
            {
                ManualLineKind.Quote => QuoteFore,
                ManualLineKind.Title or ManualLineKind.Heading or ManualLineKind.SubHeading => UiTheme.TextPrimary,
                _ => UiTheme.TextPrimary
            };

            // 标题前多留一行空白，长文才好看；代码行保留原缩进。
            var indent = line.Kind switch
            {
                ManualLineKind.Bullet or ManualLineKind.Numbered => UiScale.Px(8),
                ManualLineKind.Code => Math.Max(UiScale.Px(4), EstimateIndent(line.Text)),
                _ => 0
            };

            _body.SelectionStart = _body.TextLength;
            _body.SelectionLength = 0;
            if (indent > 0)
                _body.SelectionIndent = indent;
            else
                _body.SelectionIndent = 0;
            _body.SelectionFont = font;
            _body.SelectionColor = fore;
            _body.SelectionBackColor = line.Kind == ManualLineKind.Code ? CodeBack : UiTheme.Surface;
            _body.AppendText(line.Kind == ManualLineKind.Code ? line.Text : line.Text.TrimStart());
        }

        _body.SelectionStart = 0;
        _body.SelectionLength = 0;
        _body.ScrollToCaret();
        _body.ResumeLayout();
    }

    /// <summary>代码行的前导空格换算成缩进像素（一个空格约半个字宽）。</summary>
    private int EstimateIndent(string text)
    {
        var spaces = 0;
        while (spaces < text.Length && text[spaces] == ' ')
            spaces++;

        return spaces * (UiScale.Px(4));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont.Dispose();
            _headingFont.Dispose();
            _subHeadingFont.Dispose();
            _bodyFont.Dispose();
            _codeFont.Dispose();
            _listFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
