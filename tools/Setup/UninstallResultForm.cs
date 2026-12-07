using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WallpaperGuard.Setup
{
    /// <summary>
    /// 卸载结果窗口（v1.1.28）。旧实现是 <c>MessageBox.Show(log, "卸载完成", ...)</c>：卸载日志里逐条列着
    /// 「已删除 xxx.dll」，一台安装目录里有几百个文件，MessageBox 会按文字把窗口撑到整屏并超出屏幕，
    /// 「确定」按钮被挤到可见区外面，用户只能从任务栏关掉它（用户 m00009 报的就是这个）。
    /// 这里换成固定尺寸窗口：上面是结果摘要（删了什么、留了什么），下面是可滚动的详细记录，
    /// 「关闭」按钮固定在右下角，Esc 也能关。
    /// </summary>
    internal sealed class UninstallResultForm : Form
    {
        private const int ContentWidth = 672;

        private readonly TextBox _detail = new TextBox();
        private readonly Button _close = new Button();

        public UninstallResultForm(string log)
        {
            var text = log ?? string.Empty;

            Text = TitleFor(text);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = true;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            ClientSize = new Size(720, 520);
            BackColor = Color.White;
            TrySetIcon();

            var title = new Label();
            title.Text = IsCancelled(text) ? "卸载已取消" : "卸载完成";
            title.Font = new Font(Font.FontFamily, 15F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(20, 24, 32);
            title.AutoSize = true;
            title.Location = new Point(24, 18);
            Controls.Add(title);

            var summaryLines = Summary(text);
            var summary = new Label();
            summary.Text = summaryLines.Length == 0 ? "详见下面的详细记录。" : string.Join(Environment.NewLine, summaryLines);
            summary.ForeColor = Color.FromArgb(60, 68, 80);
            summary.AutoSize = false;
            summary.Location = new Point(24, 58);
            summary.Size = new Size(ContentWidth, Math.Max(24, summaryLines.Length * 21 + 4));
            Controls.Add(summary);

            var detailTitle = new Label();
            detailTitle.Text = "详细记录（可滚动）";
            detailTitle.ForeColor = Color.FromArgb(110, 118, 130);
            detailTitle.AutoSize = true;
            detailTitle.Location = new Point(24, summary.Bottom + 12);
            Controls.Add(detailTitle);

            _detail.Location = new Point(24, detailTitle.Bottom + 6);
            _detail.Multiline = true;
            _detail.ReadOnly = true;
            _detail.ScrollBars = ScrollBars.Both;
            _detail.WordWrap = false;
            // 单行 TextBox 的 32767 字符上限在这里会把尾部（也就是摘要那几行）截掉，
            // 多行模式虽然默认放得下，显式放大一次省得以后被默认值坑。
            _detail.MaxLength = 1000000;
            _detail.BackColor = Color.FromArgb(247, 248, 250);
            _detail.BorderStyle = BorderStyle.FixedSingle;
            _detail.Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point);
            _detail.Size = new Size(ContentWidth, ClientSize.Height - _detail.Top - 64);
            _detail.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _detail.Text = text;
            Controls.Add(_detail);

            _close.Text = "关闭";
            _close.Size = new Size(96, 30);
            _close.Location = new Point(ClientSize.Width - _close.Width - 24, ClientSize.Height - _close.Height - 20);
            _close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _close.Click += delegate { Close(); };
            Controls.Add(_close);

            AcceptButton = _close;
            CancelButton = _close;
            ActiveControl = _close;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 文本塞进 TextBox 后控件默认停在末尾，用户先看到的是最后一行。
            // 这里退回顶部；焦点留在「关闭」上，免得光标压在记录里。
            try
            {
                _detail.SelectionStart = 0;
                _detail.SelectionLength = 0;
                _detail.ScrollToCaret();
                _close.Focus();
            }
            catch
            {
                // 只是初始滚动位置，失败不影响关闭。
            }
        }

        private void TrySetIcon()
        {
            try
            {
                var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                    Icon = icon;
            }
            catch
            {
                // 图标只是外观，取不到就算了。
            }
        }

        /// <summary>安全闸把卸载挡下来的那条日志（「不是安装目录，已取消卸载」）。</summary>
        internal static bool IsCancelled(string log)
        {
            return !string.IsNullOrEmpty(log) && log.IndexOf("已取消卸载", StringComparison.Ordinal) >= 0;
        }

        internal static string TitleFor(string log)
        {
            return IsCancelled(log) ? "WallpaperGuard 卸载已取消" : "WallpaperGuard 卸载完成";
        }

        /// <summary>
        /// 摘要就是日志里 <c>AppendUninstallSummary</c> 写的那几条「· …」行（删了什么、留了什么）；
        /// 取消卸载时没有这几行，改取开头两句原因。最多三行，超出的一律留在详细记录里。
        /// </summary>
        internal static string[] Summary(string log)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(log))
                return lines.ToArray();

            var cancelled = IsCancelled(log);
            foreach (var raw in log.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = raw.Trim();
                if (line.Length == 0)
                    continue;

                if (!cancelled)
                {
                    if (line.StartsWith("·", StringComparison.Ordinal))
                        lines.Add(line);
                }
                else if (!line.StartsWith("目录：", StringComparison.Ordinal))
                {
                    lines.Add(line);
                }

                if (lines.Count >= 3)
                    break;
            }

            return lines.ToArray();
        }
    }
}
