using System;
using System.Diagnostics;
using System.IO;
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

        [STAThread]
        private static void Main(string[] args)
        {
            var opts = Options.Parse(args);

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
            var target = opts.TargetDir;

            if (opts.Silent)
            {
                Console.WriteLine(Installer.Uninstall(target));
                Environment.ExitCode = 0;
                return;
            }

            var answer = MessageBox.Show(
                "将从下面的目录删除 WallpaperGuard 程序文件：" + Environment.NewLine + Environment.NewLine +
                target + Environment.NewLine + Environment.NewLine +
                "影子目录与备份目录不会被删除（那里可能有你唯一的壁纸副本，请自行确认后再处理）。" +
                Environment.NewLine + Environment.NewLine + "继续卸载吗？",
                "卸载 WallpaperGuard", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
                return;

            var log = Installer.Uninstall(target);
            MessageBox.Show(log, "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                            options.TargetDir = Path.GetFullPath(args[++i]);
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
                }
            }

            return options;
        }
    }
}
