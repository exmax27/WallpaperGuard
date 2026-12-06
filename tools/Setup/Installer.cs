using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace WallpaperGuard.Setup
{
    internal static class Installer
    {
        /// <summary>默认装到 D:\WallpaperGuard\app（与现有安装位一致）；没有 D: 盘就用用户的 Programs 目录。</summary>
        public static string DefaultTargetDir
        {
            get
            {
                return Directory.Exists(@"D:\")
                    ? @"D:\WallpaperGuard\app"
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        @"Programs\WallpaperGuard");
            }
        }

        internal static string StartMenuDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WallpaperGuard");
            }
        }

        /// <summary>读内嵌 payload。自包含包是一个 zip（payload.bundle），框架依赖包是逐文件资源（payload.&lt;文件名&gt;）。</summary>
        public static List<KeyValuePair<string, byte[]>> ReadPayload()
        {
            var bundle = TryReadBundle();
            if (bundle != null)
            {
                // 使用说明仍走独立的 payload.manual 资源：中文文件名不进 zip，避免编码差异。
                var manual = TryReadManual();
                if (manual != null)
                    bundle.Insert(0, new KeyValuePair<string, byte[]>(Program.ManualFile, manual));
                return bundle;
            }

            var list = new List<KeyValuePair<string, byte[]>>();
            var assembly = Assembly.GetExecutingAssembly();

            foreach (var name in assembly.GetManifestResourceNames())
            {
                // 注意顺序：payload.manual 也以 payload. 开头，必须先判等再走通用前缀剥离，
                // 否则使用说明会被解成没有扩展名的 "manual"。
                string fileName;
                if (name == Program.ManualResource)
                    fileName = Program.ManualFile;
                else if (name.StartsWith(Program.PayloadPrefix, StringComparison.Ordinal))
                    fileName = name.Substring(Program.PayloadPrefix.Length);
                else
                    continue;

                using (var stream = assembly.GetManifestResourceStream(name))
                {
                    if (stream == null)
                        continue;

                    using (var buffer = new MemoryStream())
                    {
                        stream.CopyTo(buffer);
                        list.Add(new KeyValuePair<string, byte[]>(fileName, buffer.ToArray()));
                    }
                }
            }

            return list;
        }

        /// <summary>安装包内是否自带 .NET 运行时（存在 payload.bundle 资源即为自包含版）。</summary>
        public static bool IsSelfContained
        {
            get
            {
                foreach (var name in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                {
                    if (name == Program.BundleResource)
                        return true;
                }

                return false;
            }
        }

        private static byte[] TryReadManual()
        {
            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream(Program.ManualResource))
            {
                if (stream == null)
                    return null;

                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return buffer.ToArray();
                }
            }
        }

        /// <summary>
        /// 自包含包：payload.bundle 是一个 zip，里面保留了相对路径（含 .NET 运行时的语言子目录）。
        /// 没有该资源时返回 null，让调用方走逐文件 payload.* 的旧路径。
        /// </summary>
        private static List<KeyValuePair<string, byte[]>> TryReadBundle()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var found = false;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (name == Program.BundleResource)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return null;

            var list = new List<KeyValuePair<string, byte[]>>();
            using (var stream = assembly.GetManifestResourceStream(Program.BundleResource))
            {
                if (stream == null)
                    return null;

                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    foreach (var entry in archive.Entries)
                    {
                        // 目录条目以 / 结尾，没有内容。
                        if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                            continue;
                        if (entry.Length == 0 && string.IsNullOrEmpty(entry.Name))
                            continue;

                        var relative = entry.FullName.Replace('\\', '/');
                        using (var item = entry.Open())
                        {
                            using (var buffer = new MemoryStream())
                            {
                                item.CopyTo(buffer);
                                list.Add(new KeyValuePair<string, byte[]>(relative, buffer.ToArray()));
                            }
                        }
                    }
                }
            }

            return list;
        }

        public static string Install(string targetDir, bool desktop, bool startMenu, bool launch, bool register,
            out string exePath)
        {
            var log = new StringBuilder();
            var target = Path.GetFullPath(targetDir);
            exePath = Path.Combine(target, Program.AppExe);

            Directory.CreateDirectory(target);
            log.AppendLine("安装目录：" + target);

            var stopped = StopRunning(target);
            if (stopped > 0)
                log.AppendLine("已结束正在运行的实例：" + stopped + " 个");

            var files = ReadPayload();
            if (files.Count == 0)
                throw new InvalidOperationException("安装包内没有可安装的文件（payload 资源为空）。");

            // Windows 的 .exe 正在被自己执行时无法覆盖：先把自己拷贝成临时名再写。
            var self = Assembly.GetExecutingAssembly().Location;
            long written = 0;
            var writtenCount = 0;
            // 自包含包有 250 个文件（含 .NET 运行时），逐条打日志会刷爆窗口；超过 40 个只打汇总。
            var verbose = files.Count <= 40;
            foreach (var file in files)
            {
                var dest = Path.Combine(target, file.Key);
                if (string.Equals(Path.GetFullPath(dest), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                    continue;

                // 自带运行时会有语言子目录（如 zh-Hans\xxx.resources.dll），先建父目录。
                var parent = Path.GetDirectoryName(dest);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                File.WriteAllBytes(dest, file.Value);
                written += file.Value.Length;
                writtenCount++;
                if (verbose)
                    log.AppendLine("  已写入 " + file.Key + "（" + file.Value.Length.ToString("N0") + " 字节）");
            }

            if (!verbose)
                log.AppendLine("  已写入 " + writtenCount + " 个文件，共 " + (written / 1024.0 / 1024.0).ToString("N1") + " MB");

            // 卸载程序 = 本 exe 的一份拷贝，靠 --uninstall 走卸载分支。
            var uninstallPath = Path.Combine(target, Program.UninstallExe);
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstallPath), StringComparison.OrdinalIgnoreCase)
                && File.Exists(self))
            {
                File.Copy(self, uninstallPath, true);
                log.AppendLine("  已写入 " + Program.UninstallExe);
            }

            if (startMenu)
            {
                Shortcut.Create(Path.Combine(StartMenuDir, "WallpaperGuard.lnk"), exePath, target, exePath);
                log.AppendLine("  已创建开始菜单快捷方式");
            }

            if (desktop)
            {
                var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                Shortcut.Create(Path.Combine(desktopDir, "WallpaperGuard.lnk"), exePath, target, exePath);
                log.AppendLine("  已创建桌面快捷方式");
            }

            if (register)
            {
                WriteUninstallEntry(target);
                log.AppendLine("  已在「应用和功能」登记（当前用户）");
            }
            else
            {
                log.AppendLine("  跳过「应用和功能」登记（--no-register）");
            }

            if (launch && File.Exists(exePath))
            {
                Process.Start(new ProcessStartInfo(exePath) { WorkingDirectory = target, UseShellExecute = true });
                log.AppendLine("已启动 WallpaperGuard（首次运行会弹路径引导）。");
            }

            return log.ToString();
        }

        public static string Uninstall(string targetDir)
        {
            var log = new StringBuilder();
            var target = Path.GetFullPath(targetDir);

            // 安全闸（v1.1.25）：--dir 可能来自旧版注册表里写错的卸载命令，也可能是用户手输。
            // 目录里连一个属于本程序的 exe 都没有时，一个文件都别碰——卸载器删错目录是不可挽回的。
            if (Directory.Exists(target) && !LooksLikeInstallDir(target))
            {
                log.AppendLine("目标目录里没有 " + Program.AppExe + " / " + Program.UninstallExe + "，判断不是安装目录，已取消卸载。");
                log.AppendLine("目录：" + target);
                return log.ToString();
            }

            var stopped = StopRunning(target);
            if (stopped > 0)
                log.AppendLine("已结束正在运行的实例：" + stopped + " 个");

            DeleteShortcuts(target, log);
            DeleteUninstallEntry(target, log);

            if (!Directory.Exists(target))
            {
                log.AppendLine("安装目录已不存在，无需删除。");
                return log.ToString();
            }

            // 先去掉开机自启动，否则删完文件下次开机还会尝试拉起。
            TryRemoveAutoStart(target, log);

            var self = Assembly.GetExecutingAssembly().Location;
            foreach (var file in Directory.EnumerateFiles(target))
            {
                var name = Path.GetFileName(file);
                if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                {
                    log.AppendLine("  保留 " + name + "（正在运行，重启后可删）");
                    continue;
                }

                try
                {
                    File.Delete(file);
                    log.AppendLine("  已删除 " + name);
                }
                catch (Exception ex)
                {
                    log.AppendLine("  跳过 " + name + "（" + ex.Message + "）");
                }
            }

            foreach (var dir in Directory.EnumerateDirectories(target))
            {
                // 便携模式（--portable）把配置/状态/日志放在 <安装目录>\data，那是用户数据，不能跟着程序一起删。
                if (string.Equals(Path.GetFileName(dir), PortableDataFolderName, StringComparison.OrdinalIgnoreCase))
                {
                    log.AppendLine("  保留目录 " + Path.GetFileName(dir) + "（便携模式的数据，请自行确认后再处理）");
                    continue;
                }

                try
                {
                    Directory.Delete(dir, true);
                    log.AppendLine("  已删除目录 " + Path.GetFileName(dir));
                }
                catch (Exception ex)
                {
                    log.AppendLine("  跳过目录 " + Path.GetFileName(dir) + "（" + ex.Message + "）");
                }
            }

            // 正在运行的 exe 删不掉：登记成"下次重启时删除"，别把一个 4 MB 的卸载程序永远留在盘上。
            var selfPath = Assembly.GetExecutingAssembly().Location;
            if (File.Exists(selfPath) && MoveFileEx(selfPath, null, MoveFileDelayUntilReboot))
                log.AppendLine("  卸载程序本身会在下次重启后自动删除");
            else
                log.AppendLine("  卸载程序本身仍在：" + selfPath + "（可手动删除）");

            log.AppendLine();
            log.AppendLine("程序文件已移除。以下内容保留未动，请自行确认后再处理：");
            log.AppendLine("  · 上一步里跳过的文件（通常正被占用）");
            log.AppendLine("  · 配置与日志：%APPDATA%\\WallpaperGuard");
            log.AppendLine("  · 影子目录、备份目录（可能在别的盘，里面是你的壁纸副本）");
            return log.ToString();
        }

        /// <summary>只在自启动项确实指向本安装目录时才删；指向别处的同名项留给它自己。</summary>
        private static void TryRemoveAutoStart(string target, StringBuilder log)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null)
                        return;

                    var command = key.GetValue("WallpaperGuard") as string;
                    if (command == null)
                        return;

                    // v1.1.25：老实现用 command.IndexOf(target) 做子串判断，C:\WallpaperGuard\app 会命中
                    // C:\WallpaperGuard\app2 里的同名项。改成先取出 exe 路径再按目录边界比较。
                    var launchPath = ExtractExecutablePath(command);
                    if (launchPath == null || !IsUnder(target, launchPath))
                    {
                        log.AppendLine("  跳开机自启动清理（该项指向别处：" + command + "）");
                        return;
                    }

                    key.DeleteValue("WallpaperGuard", false);
                    log.AppendLine("  已移除开机自启动");
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("  跳过自启动清理（" + ex.Message + "）");
            }
        }

        /// <summary>只结束时从目标目录启动的实例，避免误杀别处的 WallpaperGuard。</summary>
        private static int StopRunning(string target)
        {
            var count = 0;

            foreach (var process in Process.GetProcessesByName("WallpaperGuard"))
            {
                try
                {
                    var path = process.MainModule == null ? null : process.MainModule.FileName;
                    if (path == null || !IsUnder(target, path))
                        continue;

                    process.Kill();
                    process.WaitForExit(8000);
                    count++;
                }
                catch
                {
                    // 读不到主模块（权限/已退出）时跳过，交给后面的文件写入报错。
                }
                finally
                {
                    process.Dispose();
                }
            }

            return count;
        }

        /// <summary>只删指向本安装目录的快捷方式——别人手工指向别处的同名 .lnk 不碰。</summary>
        private static void DeleteShortcuts(string target, StringBuilder log)
        {
            var paths = new[]
            {
                Path.Combine(StartMenuDir, "WallpaperGuard.lnk"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "WallpaperGuard.lnk")
            };

            foreach (var path in paths)
            {
                try
                {
                    if (!File.Exists(path))
                        continue;

                    var linked = Shortcut.ReadTarget(path);
                    if (!string.IsNullOrEmpty(linked) && !IsUnder(target, linked))
                    {
                        log.AppendLine("  跳过快捷方式 " + path + "（指向 " + linked + "）");
                        continue;
                    }

                    File.Delete(path);
                    log.AppendLine("  已删除快捷方式 " + path);
                }
                catch (Exception ex)
                {
                    log.AppendLine("  跳过快捷方式 " + path + "（" + ex.Message + "）");
                }
            }

            try
            {
                if (Directory.Exists(StartMenuDir) && !Directory.EnumerateFileSystemEntries(StartMenuDir).Any())
                    Directory.Delete(StartMenuDir);
            }
            catch
            {
                // 目录删不掉不影响卸载结果。
            }
        }

        private static void WriteUninstallEntry(string target)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Program.UninstallKey))
            {
                if (key == null)
                    return;

                key.SetValue("DisplayName", "WallpaperGuard");
                key.SetValue("DisplayVersion", AppVersion);
                key.SetValue("Publisher", "WallpaperGuard");
                key.SetValue("InstallLocation", target);
                key.SetValue("DisplayIcon", Path.Combine(target, Program.AppExe));
                key.SetValue("UninstallString", "\"" + Path.Combine(target, Program.UninstallExe) + "\" --uninstall");
                key.SetValue("QuietUninstallString",
                    "\"" + Path.Combine(target, Program.UninstallExe) + "\" --uninstall --silent");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", EstimateKilobytes(target), RegistryValueKind.DWord);
            }
        }

        private static void DeleteUninstallEntry(string target, StringBuilder log)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Program.UninstallKey))
                {
                    if (key == null)
                        return;

                    // v1.1.25：登记项可能是另一次安装写的（同时存在两份），别把别人的卸载入口删了。
                    if (key.GetValue("InstallLocation") is string location &&
                        !string.IsNullOrWhiteSpace(location) &&
                        !string.Equals(Path.GetFullPath(location), target, StringComparison.OrdinalIgnoreCase))
                    {
                        log.AppendLine("  跳过「应用和功能」登记清理（该登记指向 " + location + "）");
                        return;
                    }
                }

                Registry.CurrentUser.DeleteSubKeyTree(Program.UninstallKey, false);
                log.AppendLine("  已移除「应用和功能」登记");
            }
            catch (Exception ex)
            {
                log.AppendLine("  跳过注册表清理（" + ex.Message + "）");
            }
        }

        /// <summary>便携模式（--portable）把配置/状态/日志放在 exe 同级的 data 目录。</summary>
        private const string PortableDataFolderName = "data";

        /// <summary>
        /// 卸载前的安全闸：目录里至少要有一个属于本程序的 exe（主程序或卸载器）。
        /// 只看顶层文件——目录可能只被装了一半（用户中途取消），或干脆是 --dir 写错的别处目录。
        /// </summary>
        internal static bool LooksLikeInstallDir(string dir)
        {
            try
            {
                return File.Exists(Path.Combine(dir, Program.AppExe)) ||
                       File.Exists(Path.Combine(dir, Program.UninstallExe));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>path 是否落在 dir 里面（或就是 dir）；按目录边界比较，不做子串匹配。</summary>
        internal static bool IsUnder(string dir, string path)
        {
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(path))
                return false;

            var root = dir.TrimEnd('\\');
            if (root.Length == 0)
                return false;

            if (string.Equals(path, dir, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(path, root, StringComparison.OrdinalIgnoreCase))
                return true;

            return path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 从注册表里的自启动命令行取出 exe 路径：形如 "C:\a b\WallpaperGuard.exe" --minimized。
        /// 取不到返回 null（宁可不动那一项）。
        /// </summary>
        internal static string? ExtractExecutablePath(string command)
        {
            var text = command.Trim();
            if (text.Length == 0)
                return null;

            if (text[0] == '"')
            {
                var end = text.IndexOf('"', 1);
                return end > 1 ? text.Substring(1, end - 1) : null;
            }

            var space = text.IndexOf(' ');
            return space < 0 ? text : text.Substring(0, space);
        }

        private const int MoveFileDelayUntilReboot = 0x4;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);

        private static int EstimateKilobytes(string target)
        {
            try
            {
                var bytes = Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories)
                    .Select(f => new FileInfo(f).Length)
                    .Sum();
                return (int)Math.Min(int.MaxValue, bytes / 1024);
            }
            catch
            {
                return 0;
            }
        }

        public static string AppVersion
        {
            get
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;
                return version == null
                    ? "1.1.25"
                    : version.Major + "." + version.Minor + "." + version.Build;
            }
        }
    }

    /// <summary>用 WScript.Shell 建 .lnk，避免为 COM 定义一整套 interop 接口。</summary>
    internal static class Shortcut
    {
        private const BindingFlags Get = BindingFlags.GetProperty;
        private const BindingFlags Set = BindingFlags.SetProperty;
        private const BindingFlags Invoke = BindingFlags.InvokeMethod;

        public static void Create(string linkPath, string targetPath, string workingDir, string iconPath)
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null)
                throw new InvalidOperationException("系统没有 WScript.Shell，无法创建快捷方式。");

            object shell = null;
            object link = null;
            try
            {
                shell = Activator.CreateInstance(type);
                if (shell == null)
                    throw new InvalidOperationException("无法创建 WScript.Shell 实例。");

                var parent = Path.GetDirectoryName(linkPath);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                link = type.InvokeMember("CreateShortcut", Invoke, null, shell, new object[] { linkPath });
                if (link == null)
                    throw new InvalidOperationException("无法创建快捷方式对象。");

                var linkType = link.GetType();
                linkType.InvokeMember("TargetPath", Set, null, link, new object[] { targetPath });
                linkType.InvokeMember("WorkingDirectory", Set, null, link, new object[] { workingDir });
                linkType.InvokeMember("IconLocation", Set, null, link, new object[] { iconPath + ",0" });
                linkType.InvokeMember("Description", Set, null, link, new object[] { "WallpaperGuard 壁纸保护" });
                linkType.InvokeMember("Save", Invoke, null, link, null);

                _ = linkType.InvokeMember("TargetPath", Get, null, link, null);
            }
            finally
            {
                if (link != null && Marshal.IsComObject(link))
                    Marshal.ReleaseComObject(link);
                if (shell != null && Marshal.IsComObject(shell))
                    Marshal.ReleaseComObject(shell);
            }
        }

        /// <summary>读 .lnk 的 TargetPath；读不到返回 null。</summary>
        public static string ReadTarget(string linkPath)
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null)
                return null;

            object shell = null;
            object link = null;
            try
            {
                shell = Activator.CreateInstance(type);
                if (shell == null)
                    return null;

                link = type.InvokeMember("CreateShortcut", Invoke, null, shell, new object[] { linkPath });
                if (link == null)
                    return null;

                return link.GetType().InvokeMember("TargetPath", Get, null, link, null) as string;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (link != null && Marshal.IsComObject(link))
                    Marshal.ReleaseComObject(link);
                if (shell != null && Marshal.IsComObject(shell))
                    Marshal.ReleaseComObject(shell);
            }
        }
    }
}
