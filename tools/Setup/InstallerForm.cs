using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WallpaperGuard.Setup
{
    /// <summary>安装向导：一个窗口走完（选目录 → 解压 → 建快捷方式 → 启动）。</summary>
    internal sealed class InstallerForm : Form
    {
        private readonly TextBox _dir = new TextBox();
        private readonly CheckBox _desktop = new CheckBox();
        private readonly CheckBox _startMenu = new CheckBox();
        private readonly CheckBox _launch = new CheckBox();
        private readonly TextBox _log = new TextBox();
        private readonly Button _install = new Button();
        private readonly Button _cancel = new Button();
        private readonly Label _status = new Label();
        private readonly Label _runtime = new Label();

        public InstallerForm(Options opts)
        {
            Text = "WallpaperGuard 安装程序 " + Installer.AppVersion;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            ClientSize = new Size(640, 480);
            BackColor = Color.White;
            TrySetIcon();

            BuildLayout(opts);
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

        private void BuildLayout(Options opts)
        {
            var y = 16;

            var title = new Label();
            title.Text = "WallpaperGuard";
            title.Font = new Font(Font.FontFamily, 15F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(20, 24, 32);
            title.AutoSize = true;
            title.Location = new Point(20, y);
            Controls.Add(title);
            y += 34;

            var sub = new Label();
            sub.Text = "Steam 创意工坊壁纸保护工具 · 无需管理员权限，只装到当前用户";
            sub.ForeColor = Color.FromArgb(110, 118, 130);
            sub.AutoSize = true;
            sub.Location = new Point(22, y);
            Controls.Add(sub);
            y += 26;

            _runtime.AutoSize = false;
            _runtime.Location = new Point(22, y);
            _runtime.Size = new Size(596, 34);
            Controls.Add(_runtime);
            y += 38;

            Controls.Add(new Label { Text = "安装到：", AutoSize = true, Location = new Point(22, y + 4) });

            _dir.Text = opts.TargetDir;
            _dir.Location = new Point(90, y);
            _dir.Size = new Size(450, 26);
            Controls.Add(_dir);

            var browse = new Button();
            browse.Text = "浏览…";
            browse.Location = new Point(546, y - 1);
            browse.Size = new Size(72, 28);
            browse.Click += delegate { BrowseTarget(); };
            Controls.Add(browse);
            y += 40;

            _desktop.Text = "创建桌面快捷方式";
            _desktop.Checked = opts.DesktopShortcut;
            _desktop.AutoSize = true;
            _desktop.Location = new Point(90, y);
            Controls.Add(_desktop);

            _startMenu.Text = "创建开始菜单快捷方式";
            _startMenu.Checked = opts.StartMenuShortcut;
            _startMenu.AutoSize = true;
            _startMenu.Location = new Point(270, y);
            Controls.Add(_startMenu);
            y += 28;

            _launch.Text = "安装完成后立即启动";
            _launch.Checked = opts.Launch;
            _launch.AutoSize = true;
            _launch.Location = new Point(90, y);
            Controls.Add(_launch);
            y += 34;

            _log.Location = new Point(22, y);
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.WordWrap = false;
            _log.BackColor = Color.FromArgb(247, 248, 250);
            _log.BorderStyle = BorderStyle.FixedSingle;
            _log.Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point);
            _log.Size = new Size(596, 210);
            _log.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            // v1.1.27：卸载现在会删影子目录与配置日志，这句旧文案反过来了必须改。
            _log.Text = "点「开始安装」把程序文件写入上面的目录。" + Environment.NewLine +
                        "影子目录、备份目录、配置和日志都不在这个目录里。" + Environment.NewLine +
                        "卸载会删掉程序文件、影子目录与配置日志；备份目录永远不动。";
            Controls.Add(_log);
            y += 220;

            _status.Location = new Point(22, y);
            _status.Size = new Size(400, 24);
            _status.ForeColor = Color.FromArgb(110, 118, 130);
            // v1.1.26：默认目录改成「先找已安装的那份」之后，这里要说清楚找没找到、找到的是哪一版，
            // 否则用户只会看到路径凭空变成另一个目录。
            // v1.2.0：方向由 Installer.VersionAction 判定（升级 / 降级 / 同版本重装），
            // 不再把“升级”写死——否则拿旧包盖回去时窗口会骗人。
            var existingVersion = Installer.ReadInstallVersion(opts.TargetDir);
            _status.Text = Installer.UpgradeStatusText(existingVersion, Installer.AppVersion);
            if (existingVersion != null)
                Text = "WallpaperGuard 安装程序 " + Installer.AppVersion + "（" +
                       Installer.VersionAction(existingVersion, Installer.AppVersion) + " " + existingVersion + "）";
            Controls.Add(_status);

            _install.Text = "开始安装";
            _install.Location = new Point(434, y - 2);
            _install.Size = new Size(96, 30);
            _install.Click += delegate { DoInstall(); };
            Controls.Add(_install);

            _cancel.Text = "取消";
            _cancel.Location = new Point(538, y - 2);
            _cancel.Size = new Size(80, 30);
            _cancel.Click += delegate { Close(); };
            Controls.Add(_cancel);

            AcceptButton = _install;
            CancelButton = _cancel;

            RefreshRuntimeHint();
        }

        private void RefreshRuntimeHint()
        {
            if (Installer.IsSelfContained)
            {
                // 自包含包把 .NET 运行时一起打进主程序的单个 exe（v1.1.28），用户不需要另装任何东西。
                _runtime.Text = "本安装包自带 .NET 8 运行时，无需另装，装完即可用。";
                _runtime.ForeColor = Color.FromArgb(20, 130, 70);
                return;
            }

            string version;
            if (RuntimeProbe.HasDesktopRuntime(out version))
            {
                _runtime.Text = "已检测到 .NET " + version + " 桌面运行时，可以安装。";
                _runtime.ForeColor = Color.FromArgb(20, 130, 70);
            }
            else
            {
                _runtime.Text = "未检测到 .NET 8 桌面运行时 —— 装完程序会打不开。" + Environment.NewLine +
                                "点这里复制下载地址，装好运行时再启动。";
                _runtime.ForeColor = Color.FromArgb(190, 80, 20);
                _runtime.Cursor = Cursors.Hand;
                _runtime.Click += delegate { CopyRuntimeLink(); };
            }
        }

        private void CopyRuntimeLink()
        {
            try
            {
                Clipboard.SetText(RuntimeProbe.DownloadUrl);
                SetStatus("下载地址已复制到剪贴板。");
            }
            catch
            {
                MessageBox.Show("请手动打开：" + Environment.NewLine + RuntimeProbe.DownloadUrl,
                    "下载 .NET 8 桌面运行时", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BrowseTarget()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择 WallpaperGuard 的安装目录";
                dialog.SelectedPath = Directory.Exists(_dir.Text) ? _dir.Text : Installer.DefaultTargetDir;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _dir.Text = dialog.SelectedPath;
            }
        }

        private void SetStatus(string text)
        {
            _status.Text = text;
        }

        private void DoInstall()
        {
            var target = _dir.Text.Trim();
            if (target.Length == 0)
            {
                SetStatus("请先填安装目录。");
                return;
            }

            try
            {
                target = Path.GetFullPath(target);
            }
            catch (Exception ex)
            {
                SetStatus("目录不合法：" + ex.Message);
                return;
            }

            // 装到影子目录里会把程序文件混进被保护的数据，先拦住。
            if (LooksLikeDataDir(target))
            {
                SetStatus("这个目录看起来是影子目录，请换一个。");
                MessageBox.Show(this,
                    "选的目录里有影子索引（index.json），说明它是影子目录。" + Environment.NewLine +
                    "装进那里会让程序文件混进被保护的数据，请换一个空目录。",
                    "换个目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            SetStatus("正在安装…");
            Application.DoEvents();

            try
            {
                string exePath;
                var log = Installer.Install(target, _desktop.Checked, _startMenu.Checked, false, true, out exePath);
                _log.Text = log;

                string version;
                if (!Installer.IsSelfContained && !RuntimeProbe.HasDesktopRuntime(out version))
                {
                    _log.AppendText(Environment.NewLine +
                        "注意：本机没有 .NET 8 桌面运行时，程序暂时打不开。" + Environment.NewLine +
                        "下载地址：" + RuntimeProbe.DownloadUrl + Environment.NewLine);
                }

                // v1.1.23：完成页必须告诉新手「装完之后看哪儿」。
                // 说明书写在安装目录里，但没人会去翻文件夹——真正能读的地方是主界面的「使用说明」按钮。
                _log.AppendText(Environment.NewLine + Environment.NewLine +
                    "装好了。第一次用先打开主界面，点右上角的「使用说明」，三步就能上手。" + Environment.NewLine +
                    "安装目录里也有一份 使用说明.md，跟程序里的内容一样。");

                SetStatus("安装完成。");
                _install.Text = "重新安装";
                _cancel.Text = "关闭";

                if (_launch.Checked && File.Exists(exePath))
                    Process.Start(new ProcessStartInfo(exePath) { WorkingDirectory = target, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _log.Text = "安装失败：" + ex.Message;
                SetStatus("安装失败。");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private static bool LooksLikeDataDir(string target)
        {
            var name = Path.GetFileName(target.TrimEnd('\\'));
            if (string.Equals(name, "shadow", StringComparison.OrdinalIgnoreCase))
                return true;

            try
            {
                return File.Exists(Path.Combine(target, "index.json"));
            }
            catch
            {
                return false;
            }
        }

        private void SetBusy(bool busy)
        {
            _install.Enabled = !busy;
            _cancel.Enabled = !busy;
            _dir.Enabled = !busy;
            _desktop.Enabled = !busy;
            _startMenu.Enabled = !busy;
            _launch.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }
    }

    /// <summary>判断本机有没有 .NET 8 桌面运行时（framework-dependent 部署的前提）。</summary>
    internal static class RuntimeProbe
    {
        public const string DownloadUrl = "https://dotnet.microsoft.com/download/dotnet/8.0";

        /// <summary>
        /// 以磁盘上的 sharedfx 目录为准：只看注册表会误判 —— 注册表项在卸载后可能残留，
        /// 而 RuntimeInformation.FrameworkDescription 之类又只能在 .NET 里读。
        /// 先扫标准安装根（含 DOTNET_ROOT），找不到再问 dotnet --list-runtimes。
        /// </summary>
        public static bool HasDesktopRuntime(out string version)
        {
            version = "";

            var best = "";
            foreach (var root in SharedFxRoots())
            {
                try
                {
                    if (!Directory.Exists(root))
                        continue;

                    foreach (var dir in Directory.GetDirectories(root))
                    {
                        var name = Path.GetFileName(dir);
                        if (!name.StartsWith("8.", StringComparison.Ordinal))
                            continue;
                        if (!File.Exists(Path.Combine(dir, "System.Windows.Forms.dll")))
                            continue;

                        if (CompareVersion(name, best) > 0)
                            best = name;
                    }
                }
                catch
                {
                    // 读不到就换下一个位置。
                }
            }

            if (best.Length > 0)
            {
                version = best;
                return true;
            }

            return ProbeByListRuntimes(out version);
        }

        /// <summary>
        /// 只认 64 位运行时根：发布产物是 win-x64 自包含 apphost，装个 x86 运行时也跑不起来。
        /// </summary>
        private static string[] SharedFxRoots()
        {
            var roots = new List<string>();
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(pf))
                roots.Add(Path.Combine(pf, @"dotnet\shared\Microsoft.WindowsDesktop.App"));

            var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
            if (!string.IsNullOrEmpty(dotnetRoot))
                roots.Add(Path.Combine(dotnetRoot, @"shared\Microsoft.WindowsDesktop.App"));

            return roots.ToArray();
        }

        /// <summary>兜底：问 dotnet 自己。非标准安装位置（自定义 DOTNET_ROOT）也能覆盖到。</summary>
        private static bool ProbeByListRuntimes(out string version)
        {
            version = "";

            try
            {
                var psi = new ProcessStartInfo("dotnet", "--list-runtimes")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };

                using (var proc = Process.Start(psi))
                {
                    if (proc == null)
                        return false;

                    var text = proc.StandardOutput.ReadToEnd();
                    if (!proc.WaitForExit(5000))
                    {
                        try { proc.Kill(); } catch { }
                        return false;
                    }

                    foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        // 形如：Microsoft.WindowsDesktop.App 8.0.23 [C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App]
                        if (!line.StartsWith("Microsoft.WindowsDesktop.App ", StringComparison.Ordinal))
                            continue;

                        var rest = line.Substring("Microsoft.WindowsDesktop.App ".Length).Trim();
                        var space = rest.IndexOf(' ');
                        var ver = space > 0 ? rest.Substring(0, space) : rest;
                        if (!ver.StartsWith("8.", StringComparison.Ordinal))
                            continue;

                        if (CompareVersion(ver, version) > 0)
                            version = ver;
                    }
                }
            }
            catch
            {
                return false;
            }

            return version.Length > 0;
        }

        private static int CompareVersion(string a, string b)
        {
            Version va;
            Version vb;
            if (Version.TryParse(a, out va) && Version.TryParse(b, out vb))
                return va.CompareTo(vb);

            return string.Compare(a, b, StringComparison.Ordinal);
        }
    }

    /// <summary>把文件属性（版本号、图标）写进 exe，让资源管理器里看着像个正规程序。</summary>
    internal static class ResourceEmbedder
    {
        public static void Apply(string exePath)
        {
            // 由 build-setup 脚本用 csc 的 /win32icon 完成；此处留空以免运行期改自己。
        }
    }
}
