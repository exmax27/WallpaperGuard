using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WallpaperGuard.Setup
{
    internal static class Program
    {
        internal const string AppExe = "WallpaperGuard.exe";
        internal const string UninstallExe = "WallpaperGuard-Uninstall.exe";
        internal const string ManualFile = "使用说明.md";
        internal const string PayloadPrefix = "payload.";
        internal const string ManualResource = "payload.manual";

        /// <summary>自包含包：所有文件（含 .NET 运行时）打成单个 zip 资源，避免几百个资源条目撑爆资源表。</summary>
        internal const string BundleResource = "payload.bundle";
        internal const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WallpaperGuard";

        /// <summary>卸载器的临时副本（写在注册表的卸载命令里）：自己躺在这，才删得掉整个安装目录。</summary>
        internal const string UninstallTempPrefix = "Wallguard-Uninstall-";

        [STAThread]
        private static void Main(string[] args)
        {
            var opts = Options.Parse(args);

            // v1.1.27：--from-temp 把自己复制到 %TEMP% 再启动，原进程立刻退出。
            // 安装目录里不留一份 4 MB 的卸载器（删不掉自己、装着还会被当成「没卸干净」），
            // 注册表登记的命令走这条路；正常路径由 Process.Start 直接拉起新进程，这里只是保险。
            if (opts.FromTemp && RelaunchSelfFromTemp(opts.Silent))
                return;

            // v1.1.27 补：旧版（<=1.1.26）注册的卸载命令里没有 --from-temp，用户也可能直接双击
            // WallpaperGuard-Uninstall.exe --uninstall --silent。就地跑的结果是「自己删不掉自己」，
            // 目录于是留着——正是用户报的「卸载完目录还在」。静默模式下在这里补一次搬家；
            // 已在临时目录里就不再复制（按路径判断，不会套娃）。交互模式走 RunUninstall 里确认后的搬家。
            if (opts.Uninstall && opts.Silent && !IsTempLocation(Assembly.GetExecutingAssembly().Location) &&
                RelaunchSelfFromTemp(true))
                return;

            if (opts.Silent)
            {
                AttachConsole(-1);
                try
                {
                    // 控制台默认是 GBK，中文日志会变成问号；静默模式统一走 UTF-8。
                    Console.OutputEncoding = new System.Text.UTF8Encoding(false);
                }
                catch
                {
                    // 没有真实控制台（被重定向）时设置会失败，忽略。
                }
            }

            if (opts.PrintDir)
            {
                // v1.1.26：只回答「会装到哪」，什么都不写。用来核实「自动找低版本目录」到底找到了没有。
                AttachConsole(-1);
                Console.WriteLine(Installer.DefaultTargetDir);
                Environment.ExitCode = 0;
                return;
            }

            if (!opts.Silent)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
            }

            try
            {
                if (opts.Uninstall)
                    RunUninstall(opts);
                else
                    RunInstall(opts);
            }
            catch (Exception ex)
            {
                if (opts.Silent)
                {
                    Console.Error.WriteLine("失败：" + ex.Message);
                    Environment.ExitCode = 2;
                }
                else
                {
                    MessageBox.Show("安装程序出错：" + ex.Message, "WallpaperGuard",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// 清掉以前留下的临时副本（v1.1.27）。正常的副本由 cmd 在本进程退出后删除；
        /// 崩溃 / 断电 / 被任务管理器结束时会剩下几 MB 的孤儿——超过一天的一律视为孤儿。
        /// </summary>
        private static void CleanupStaleTempCopies()
        {
            try
            {
                var temp = Path.GetTempPath();
                foreach (var file in Directory.EnumerateFiles(temp, UninstallTempPrefix + "*.exe"))
                {
                    try
                    {
                        if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(file)).TotalDays < 1)
                            continue;
                        File.Delete(file);
                    }
                    catch
                    {
                        // 正在被别的进程用着就下次再说。
                    }
                }
            }
            catch
            {
                // 临时目录列不出来不影响卸载。
            }
        }

        /// <summary>
        /// 把自身复制到 %TEMP% 并按同样的参数重新启动（--from-temp），成功返回 true。
        /// 返回 false（临时目录写不进去）时调用方要接着往下走，就地卸载——不能什么都不做就退出。
        /// </summary>
        private static bool RelaunchSelfFromTemp(bool silent)
        {
            try
            {
                var self = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(self) || !File.Exists(self))
                    return false;

                CleanupStaleTempCopies();

                var copy = Path.Combine(Path.GetTempPath(),
                    UninstallTempPrefix + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                File.Copy(self, copy, true);

                // v1.1.27：把「自己现在所在的目录」明确告诉临时副本——它躺在 %TEMP% 里，
                // 再想靠 DetectExistingInstallDir 猜安装位，就可能猜回别的目录（用户报的「卸载完目录还在」）。
                // 只有当这个目录里真有主程序时才算数：用户把卸载器单独拷到桌面双击时，仍走原来的探测。
                var arguments = StripFromTemp(Environment.GetCommandLineArgs());
                var selfDir = Path.GetDirectoryName(self);
                if (!string.IsNullOrEmpty(selfDir) && File.Exists(Path.Combine(selfDir, AppExe)))
                    arguments = "--dir \"" + selfDir + "\" " + arguments;

                var started = Process.Start(new ProcessStartInfo(copy, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                return started != null;
            }
            catch (Exception ex)
            {
                // 静默模式下弹窗会让脚本永远等下去（QuietUninstallString 就带 --silent）。
                if (silent)
                    Console.Error.WriteLine("无法把卸载程序复制到临时目录：" + ex.Message);
                else
                    MessageBox.Show("无法把卸载程序复制到临时目录：" + ex.Message + Environment.NewLine +
                        "改为就地卸载（卸载程序本身会留在安装目录里）。", "WallpaperGuard",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        /// <summary>这个路径是不是在系统临时目录里（判断「我现在就是临时副本」用）。</summary>
        private static bool IsTempLocation(string path)
        {
            try
            {
                var full = Path.GetFullPath(path);
                var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
                return full.StartsWith(tempRoot + "\\", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 其余参数照抄，但**不再带 --from-temp**——带着它复制出来的副本会继续把自己再复制一次，无限套娃。
        /// 路径可能带空格，一律加引号。
        /// </summary>
        private static string StripFromTemp(string[] commandLine)
        {
            var parts = new List<string>();
            // [0] 是 exe 自身路径，跳过。
            for (var i = 1; i < commandLine.Length; i++)
            {
                if (string.Equals(commandLine[i], "--from-temp", StringComparison.OrdinalIgnoreCase))
                    continue;

                parts.Add(commandLine[i].IndexOf(' ') >= 0 ? "\"" + commandLine[i] + "\"" : commandLine[i]);
            }

            return string.Join(" ", parts.ToArray());
        }

        /// <summary>
        /// 卸载到底该删哪个目录（v1.1.27）。顺序：命令行明确给了 --dir 就用它（卸载命令、临时副本、
        /// 脚本都走这条）；否则看**卸载器自己现在躺在哪**——它本来就在安装目录里，
        /// 这是唯一可靠的事实，比让 DefaultTargetDir 去猜注册表和几个常见路径靠谱。
        /// 猜错的后果就是用户报的那句「卸载完了目录还在、软件还能打开」。
        /// </summary>
        private static string ResolveTarget(Options opts)
        {
            if (opts.DirSpecified)
                return opts.TargetDir;

            try
            {
                var selfDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (!string.IsNullOrEmpty(selfDir) && File.Exists(Path.Combine(selfDir, AppExe)))
                    return Path.GetFullPath(selfDir);
            }
            catch
            {
                // 取不到自身路径就退回默认探测结果。
            }

            return opts.TargetDir;
        }

        private static void RunInstall(Options opts)
        {
            if (opts.Silent)
            {
                string exePath;
                Console.WriteLine(Installer.Install(opts.TargetDir, opts.DesktopShortcut, opts.StartMenuShortcut,
                    opts.Launch, opts.Register, out exePath));
                Environment.ExitCode = 0;
                return;
            }

            Application.Run(new InstallerForm(opts));
        }

        private static void RunUninstall(Options opts)
        {
            var target = ResolveTarget(opts);

            if (opts.Silent)
            {
                var silentLog = Installer.Uninstall(target, opts.KeepData);
                Console.WriteLine(silentLog);
                Environment.ExitCode = 0;
                return;
            }

            if (!opts.Confirmed)
            {
                var answer = MessageBox.Show(
                    "将从下面的目录删除 WallpaperGuard 程序文件：" + Environment.NewLine + Environment.NewLine +
                    target + Environment.NewLine + Environment.NewLine +
                    "同时会删除影子目录（做好的壁纸副本）与配置、日志。" + Environment.NewLine +
                    "备份目录不会被删除——那里可能有你唯一的壁纸副本，需要你自己确认后再处理。" +
                    Environment.NewLine + Environment.NewLine + "继续卸载吗？",
                    "卸载 WallpaperGuard", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                    return;

                // 用户双击安装目录里这份卸载器时，本进程占着目录里的一份 exe：
                // 就算把其它文件全删了，它自己也删不掉（改名的登记要管理员权限），
                // 目录于是继续留着——用户报的「卸载完目录还在」就是这么来的。
                // 所以先把自己复制到 %TEMP%，交给带 --confirmed 的副本去干活（不再二次确认），本进程立刻退出。
                if (RelaunchFromTemp(target, opts.KeepData))
                    return;
                // 复制不过去（临时目录不可写）时退回就地执行：至少把程序文件删干净，
                // 卸载器本身留着并在日志里说明。
            }

            var log = Installer.Uninstall(target, opts.KeepData);

            // v1.1.28：结果不再交给 MessageBox——日志是逐文件列出的几百行「已删除 xxx.dll」，
            // MessageBox 会按文字自动撑大，一台机器上能长到超出屏幕，右下角的「确定」被挤到看不见，
            // 用户只能从任务栏关掉那个窗口（用户 m00009）。改用固定尺寸、记录可滚动的结果窗口。
            using (var form = new UninstallResultForm(log))
                form.ShowDialog();
        }

        /// <summary>
        /// 把卸载器自己复制到 %TEMP% 再启动一次（v1.1.27），成功返回 true。
        /// 注册表里登记的卸载命令本来就走的这条路（见 <see cref="Installer.WriteUninstallEntry"/> 的 --from-temp），
        /// 用户手工双击安装目录里的 WallpaperGuard-Uninstall.exe 时也得补上，否则「卸载完目录还在」。
        /// 副本是静默的，所以必须带 --confirmed：用户刚刚在对话框里点过「是」，
        /// 不能再让他在临时副本里点第二次（那样看着像「点了没反应，卸载器还在」）。
        /// </summary>
        private static bool RelaunchFromTemp(string target, bool keepData)
        {
            try
            {
                var self = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(self) || !File.Exists(self))
                    return false;

                if (IsTempLocation(self))
                    return false; // 已经在临时副本里跑了

                CleanupStaleTempCopies();

                var copy = Path.Combine(Path.GetTempPath(),
                    UninstallTempPrefix + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                File.Copy(self, copy, true);

                // 不带 --silent：副本跑完还要弹「卸载完成」给用户看一眼（--confirmed 只是跳过二次确认）。
                var arguments = "--uninstall --confirmed --dir \"" + target + "\"";
                if (keepData)
                    arguments += " --keep-data";

                var started = Process.Start(new ProcessStartInfo(copy, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                return started != null;
            }
            catch (Exception ex)
            {
                // 临时目录写不进去（少见）：退回到就地卸载，别因此让卸载停住。
                // 就地跑的后果是卸载器自己留着，日志里会如实写「卸载程序本身仍在」。
                Debug.WriteLine("复制卸载器到临时目录失败：" + ex.Message);
                return false;
            }
        }

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);
    }

    /// <summary>命令行：--silent --dir &lt;路径&gt; --uninstall --no-launch --no-desktop --no-startmenu。</summary>
    internal sealed class Options
    {
        public string TargetDir { get; private set; }
        public bool Silent { get; private set; }
        public bool Uninstall { get; private set; }
        public bool Launch { get; private set; }
        public bool DesktopShortcut { get; private set; }
        public bool StartMenuShortcut { get; private set; }
        public bool Register { get; private set; }
        public bool PrintDir { get; private set; }

        /// <summary>v1.1.27：卸载时保留配置与日志目录（默认会一起删掉）。</summary>
        public bool KeepData { get; private set; }

        /// <summary>v1.1.27：安装时把自身复制到 %TEMP% 再启动，安装目录里不留一份卸载器。</summary>
        public bool FromTemp { get; private set; }

        /// <summary>命令行里到底有没有给 --dir（没给时才允许用「卸载器自己所在的目录」兜底）。</summary>
        public bool DirSpecified { get; private set; }

        /// <summary>用户已经在上一轮对话框里确认过（临时副本用，不再弹二次确认）。</summary>
        public bool Confirmed { get; private set; }

        private Options()
        {
            TargetDir = Installer.DefaultTargetDir;
            Launch = true;
            DesktopShortcut = true;
            StartMenuShortcut = true;
            Register = true;
        }

        public static Options Parse(string[] args)
        {
            var options = new Options();

            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--dir":
                        if (i + 1 < args.Length && args[i + 1].Trim().Length > 0)
                        {
                            options.TargetDir = Path.GetFullPath(args[++i]);
                            options.DirSpecified = true;
                        }
                        break;
                    case "--silent":
                        options.Silent = true;
                        break;
                    case "--uninstall":
                        options.Uninstall = true;
                        break;
                    case "--no-launch":
                        options.Launch = false;
                        break;
                    case "--no-desktop":
                        options.DesktopShortcut = false;
                        break;
                    case "--no-startmenu":
                        options.StartMenuShortcut = false;
                        break;
                    case "--no-register":
                        options.Register = false;
                        break;
                    case "--print-dir":
                        options.PrintDir = true;
                        break;
                    case "--keep-data":
                        options.KeepData = true;
                        break;
                    case "--from-temp":
                        options.FromTemp = true;
                        break;
                    case "--confirmed":
                        options.Confirmed = true;
                        break;
                }
            }

            return options;
        }
    }
}
