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
        /// <summary>
        /// 默认安装目录（v1.1.26）：先找本机已经装过的那份——旧版装在哪就升级到哪，
        /// 找不到才回落到 D:\WallpaperGuard\app（与现有安装位一致），没有 D: 盘再用用户的 Programs 目录。
        /// </summary>
        public static string DefaultTargetDir
        {
            get
            {
                var existing = DetectExistingInstallDir();
                if (existing != null)
                    return existing;

                return Directory.Exists(@"D:\")
                    ? @"D:\WallpaperGuard\app"
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        @"Programs\WallpaperGuard");
            }
        }

        /// <summary>
        /// 查本机已经装在哪（v1.1.26）。用户抱怨「新版安装时不找低版本目录，得自己找路径去覆盖」——
        /// 证据来源按可靠度排：自启动项里的 exe 路径 → 「应用和功能」登记的 InstallLocation → 几个常见位置。
        /// 只认目录里真有 WallpaperGuard.exe 的那一个；都没有返回 null。
        /// </summary>
        internal static string DetectExistingInstallDir()
        {
            var candidates = new List<string>();

            var fromRun = ReadAutoStartDir();
            if (fromRun != null)
                candidates.Add(fromRun);

            var fromRegistry = ReadRegisteredInstallLocation();
            if (fromRegistry != null)
                candidates.Add(fromRegistry);

            candidates.Add(@"D:\WallpaperGuard\app");
            candidates.Add(@"C:\WallpaperGuard\app");
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Programs\WallpaperGuard"));
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(programFiles))
                candidates.Add(Path.Combine(programFiles, @"WallpaperGuard"));

            foreach (var candidate in candidates)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(candidate))
                        continue;

                    var dir = Path.GetFullPath(candidate);
                    if (File.Exists(Path.Combine(dir, Program.AppExe)))
                        return dir;
                }
                catch
                {
                    // 路径本身不合法就试下一个。
                }
            }

            return null;
        }

        /// <summary>自启动项（HKCU Run）里指向本程序的那条 exe 所在目录；便携安装只留得下这个线索。</summary>
        private static string ReadAutoStartDir()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                           @"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null)
                        return null;

                    var command = key.GetValue("WallpaperGuard") as string;
                    if (string.IsNullOrWhiteSpace(command))
                        return null;

                    var exe = ExtractExecutablePath(command);
                    if (string.IsNullOrWhiteSpace(exe))
                        return null;

                    return Path.GetDirectoryName(exe);
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>「应用和功能」里登记的安装位置。</summary>
        private static string ReadRegisteredInstallLocation()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Program.UninstallKey, false))
                {
                    return key == null ? null : key.GetValue("InstallLocation") as string;
                }
            }
            catch
            {
                return null;
            }
        }

        internal static string StartMenuDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WallpaperGuard");
            }
        }

        /// <summary>
        /// 读内嵌 payload。自包含包是一个 zip（payload.bundle，v1.1.28 起里面只有一个打包好的单文件 exe），
        /// 框架依赖包是逐文件资源（payload.&lt;文件名&gt;）。两者的条目名都直接当安装相对路径用。
        /// </summary>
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

            // v1.1.26：覆盖安装要先说清楚「盖掉的是哪一版」；v1.2.0 起再讲清方向（升级/降级/同版本重装）。
            var previousVersion = ReadInstallVersion(target);
            if (previousVersion != null)
                log.AppendLine("检测到已安装版本 " + previousVersion + "，本次" + VersionAction(previousVersion, AppVersion) +
                               "到 " + AppVersion + "。");

            var stopped = StopRunning(target, log);
            if (stopped > 0)
                log.AppendLine("已结束正在运行的实例：" + stopped + " 个");

            var payload = ReadPayload();
            if (payload.Count == 0)
                throw new InvalidOperationException("安装包内没有可安装的文件（payload 资源为空）。");

            // 卸载程序 = 本 exe 的一份拷贝，靠 --uninstall 走卸载分支。
            var self = Assembly.GetExecutingAssembly().Location;
            if (File.Exists(self))
                payload.Add(new KeyValuePair<string, byte[]>(Program.UninstallExe, File.ReadAllBytes(self)));

            // 安装包自己可能就放在安装目录里：正在运行的这个 exe 换不掉，跳过它（旧版也一样）。
            var planned = new List<KeyValuePair<string, byte[]>>();
            foreach (var file in payload)
            {
                var relative = file.Key.Replace('/', '\\').TrimStart('\\');
                if (relative.Length == 0)
                    continue;

                var dest = Path.Combine(target, relative);
                if (string.Equals(Path.GetFullPath(dest), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                {
                    log.AppendLine("  跳过 " + relative + "（正在运行的安装包自身）");
                    continue;
                }

                planned.Add(new KeyValuePair<string, byte[]>(relative, file.Value));
            }

            if (planned.Count == 0)
                throw new InvalidOperationException("安装包内没有可安装的文件（payload 资源为空）。");

            // 框架依赖包只有 7 个文件，逐条打日志还行；文件多了（旧版自包含包是 250 个）只打汇总。
            var verbose = planned.Count <= 40;

            // 三步走（v1.1.26）：①全部解到安装目录里的临时目录（同卷）→ ②逐个换位，换下来的旧文件留作回滚 →
            // ③全成功才删旧文件，任何一个换不掉就整批回滚。
            // 老实现是「边读 payload 边 WriteAllBytes 覆盖」：中途有一个文件被占用（旧版还在跑、杀软正扫、
            // 句柄还没释放）就抛异常，目录里留下「一半新一半旧」的半成品，下一次连程序都起不来——
            // 这正是「覆盖低版本时安装失败」的现场。
            var stage = Path.Combine(target, ".setup-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var backup = Path.Combine(stage, ".previous");
            Directory.CreateDirectory(stage);
            long written = 0;
            var keepStage = false;

            try
            {
                foreach (var file in planned)
                {
                    var staged = Path.Combine(stage, file.Key);
                    var stagedParent = Path.GetDirectoryName(staged);
                    if (!string.IsNullOrEmpty(stagedParent))
                        Directory.CreateDirectory(stagedParent);

                    File.WriteAllBytes(staged, file.Value);
                    written += file.Value.Length;
                }

                log.AppendLine("  已解出 " + planned.Count + " 个文件，共 " + (written / 1024.0 / 1024.0).ToString("N1") + " MB");

                var failures = ApplyFiles(stage, backup, target, planned, verbose ? log : null, out var dirtyRollback, out var pendingReboot);

                // 暂存目录必须留下两种情况：回滚时还有文件没还原（dirtyRollback），或还有文件排队等重启替换。
                // 后者在「登记不上」时会被剔掉，所以只能按剔除后的结果算，不能按 ApplyFiles 内部当时的计数。
                keepStage = dirtyRollback || pendingReboot.Count > 0;

                if (keepStage)
                    log.AppendLine("  暂存目录暂不清理：" + stage);

                if (pendingReboot.Count > 0)
                {
                    log.AppendLine("  其中 " + pendingReboot.Count + " 个文件被占用，已登记为下次重启时替换：");
                    foreach (var name in pendingReboot)
                        log.AppendLine("    " + name);
                }
                if (failures.Count == 0)
                {
                    // v1.1.26：写完不算完，逐个按字节数核对一遍。安装包报「完成」但盘上还是旧文件，
                    // 是覆盖安装最难查的一类故障（前几次的失败恰恰没人能证明到底换成了没有）。
                    var mismatched = VerifyInstalled(target, planned, pendingReboot);
                    if (mismatched.Count > 0)
                    {
                        log.AppendLine("  安装后核对不一致（文件被别处改回或被占用）：");
                        foreach (var name in mismatched)
                            log.AppendLine("    " + name);

                        throw new InvalidOperationException(
                            "安装包已写入，但核对时发现 " + mismatched.Count + " 个文件与安装包不一致。" + Environment.NewLine +
                            "请退出 WallpaperGuard 后重新安装一次。" + Environment.NewLine +
                            "不一致：" + string.Join("、", mismatched.ToArray()));
                    }

                    if (pendingReboot.Count == 0)
                        log.AppendLine("  已核对 " + planned.Count + " 个文件与安装包一致。");
                }

                if (failures.Count > 0)
                {
                    log.AppendLine("  有 " + failures.Count + " 个文件换不掉，已回滚到安装前的状态：");
                    foreach (var name in failures.Count > 8 ? failures.GetRange(0, 8) : failures)
                        log.AppendLine("    " + name);
                    if (failures.Count > 8)
                        log.AppendLine("    …另有 " + (failures.Count - 8) + " 个");

                    throw new InvalidOperationException(
                        "有 " + failures.Count + " 个程序文件正被占用，安装没有生效（旧版本原样保留）。" + Environment.NewLine +
                        "请先退出 WallpaperGuard（托盘右键 → 退出）再装一次；实在退不掉就重启电脑后再装。" + Environment.NewLine +
                        "占用：" + string.Join("、", failures.GetRange(0, Math.Min(4, failures.Count)).ToArray()) +
                        (failures.Count > 4 ? " 等 " + failures.Count + " 个文件" : ""));
                }
            }
            finally
            {
                // 只有「有文件没还原」或「有文件等重启替换」时才留下暂存目录；
                // 其余情况整棵删掉——旧版自包含包会在暂存目录里建出运行时的子目录树，
                // 只按「是否为空」判断会把一堆空目录永久留在安装目录里（旧实现就漏了这一步）。
                if (!keepStage)
                    TryDeleteTree(stage);
            }

            // v1.1.29：先清掉上一版留下、这一版不再需要的程序文件（从 465 文件的扁平自包含包
            // 升级到单文件包时，那 250 个运行时 dll 会原地不动地变成垃圾），再写本版清单。
            CleanupPreviousVersionFiles(target, planned, log);

            // v1.1.29：把「这次装进来的文件清单」写进安装目录。卸载时只删清单里有的文件——
            // 用户自己扔进安装目录的东西（日志、截图、随手放的文档）不会被一起清掉。
            WriteInstallManifest(target, planned, log);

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

        public static string Uninstall(string targetDir, bool keepData = false)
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

            var stopped = StopRunning(target, log);
            if (stopped > 0)
                log.AppendLine("已结束正在运行的实例：" + stopped + " 个");

            // 影子目录与配置日志由主程序自己删（v1.1.27）：影子根的归属判据、便携数据目录的位置
            // 都在主程序那边，卸载器只有一份 net48 的拷贝，抄过来的判据迟早会和正式实现走岔。
            // 必须在删安装目录之前做——运行时这两样都不在安装目录里，但万一用户把它们指到了
            // 安装目录的子目录，先删子目录再删父目录才删得干净。
            // 也必须排在 DeleteUninstallEntry 前面：主程序判定「这个数据目录归不归这份安装」时
            // 要读「应用和功能」里的 InstallLocation，登记先被删掉就没有线索了（v1.1.27 事故防护）。
            RunCleanupViaApp(target, keepData, log);

            DeleteShortcuts(target, log);
            DeleteUninstallEntry(target, log);

            // 先去掉开机自启动，否则删完文件下次开机还会尝试拉起。
            TryRemoveAutoStart(target, log);

            if (!Directory.Exists(target))
            {
                log.AppendLine("安装目录已不存在，无需删除。");
                log.AppendLine();
                AppendUninstallSummary(log, keepData);
                return log.ToString();
            }

            var self = Assembly.GetExecutingAssembly().Location;

            // v1.1.29：只删「安装清单」里登记过的文件。旧版是「顶层文件全删」——用户往安装目录里
            // 放张截图或一份日志，卸载就连它一起删了，而且删掉的东西没有任何记录可查。
            // 清单读不到（1.1.28 及以前装的）或文件不在清单里时，只认程序自己的运行时 DLL 命名特征，
            // 其余一律保留并在日志里点名——宁可留个文件让用户手动删，也不能删错。
            var manifest = ReadInstallManifest(target, log);
            var kept = new List<string>();

            foreach (var file in Directory.EnumerateFiles(target))
            {
                var name = Path.GetFileName(file);
                if (string.Equals(Path.GetFullPath(file), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                {
                    log.AppendLine("  保留 " + name + "（正在运行，重启后可删）");
                    continue;
                }

                if (!IsInstalledFile(name, manifest))
                {
                    kept.Add(name);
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

            if (kept.Count > 0)
            {
                log.AppendLine("  保留 " + kept.Count + " 个不是本程序安装的文件（未删除）：");
                foreach (var name in kept.Count > 10 ? kept.GetRange(0, 10) : kept)
                    log.AppendLine("    " + name);
                if (kept.Count > 10)
                    log.AppendLine("    …另有 " + (kept.Count - 10) + " 个");
            }

            foreach (var dir in Directory.EnumerateDirectories(target))
            {
                // 便携模式（--portable）把配置/状态/日志放在 <安装目录>\data，那是用户数据，不能跟着程序一起删。
                // v1.1.27：--keep-data 时连 data 也留着（用户可能在便携模式里存着自己也没备份的配置）。
                if (string.Equals(Path.GetFileName(dir), PortableDataFolderName, StringComparison.OrdinalIgnoreCase))
                {
                    if (keepData)
                    {
                        log.AppendLine("  保留目录 " + Path.GetFileName(dir) + "（--keep-data）");
                        continue;
                    }

                    if (TryDeleteDirectoryTree(dir, log))
                        log.AppendLine("  已删除目录 " + Path.GetFileName(dir));
                    continue;
                }

                // v1.1.29：陌生子目录一律保留。安装目录里不该有本程序创建的子目录（自包含单文件版只有
                // 3 个文件、框架依赖版全是平铺的），出现目录就说明是用户自己放的东西。
                log.AppendLine("  保留目录 " + Path.GetFileName(dir) + "（不是本程序创建的）");
            }

            // 清单自己也删掉——它只是卸载时的依据，留着会让人以为还有程序文件。
            DeleteManifestFile(target, log);

            // 卸载器自己删不掉自己（映像还映射着）。正常运行路径上它已经从安装目录复制到了 %TEMP%，
            // 所以这里删的是临时副本——安装目录里那份在上一轮遍历文件时已经被删掉了。
            // v1.1.29：临时副本没建出来（就地卸载）时也挂了延迟删除，此时安装目录会随之被 rd 掉，
            // 所以要把这个事实传给下面那步，别一边说「重启后可删」一边又说「目录里还有残留」。
            var selfPath = Assembly.GetExecutingAssembly().Location;
            bool selfPendingInPlace = false;
            if (File.Exists(selfPath) && !TryDeleteSelfAfterExit(selfPath, log, out selfPendingInPlace))
                log.AppendLine("  卸载程序本身仍在：" + selfPath + "（可手动删除）");

            // 最后一步：安装目录空了就删掉它本身——「卸载完目录还在」正是用户报的那个问题。
            TryDeleteEmptyInstallDir(target, log, selfPendingInPlace ? selfPath : null);

            log.AppendLine();
            AppendUninstallSummary(log, keepData);
            return log.ToString();
        }

        /// <summary>卸载收尾的固定说明（v1.1.27：影子目录已删除，备份目录永远保留）。</summary>
        private static void AppendUninstallSummary(StringBuilder log, bool keepData)
        {
            log.AppendLine("卸载完成。");
            log.AppendLine("  · 已删除：程序文件、快捷方式、「应用和功能」登记、开机自启动、影子目录");
            if (!keepData)
                log.AppendLine("  · 已删除：配置与日志目录（--keep-data 可保留）");
            else
                log.AppendLine("  · 已保留：配置与日志目录（--keep-data）");

            // 备份目录是唯一「删了就回不来」的东西，这里必须把话说死。
            log.AppendLine("  · 保留未动：备份目录——里面是你的壁纸副本，卸载不会碰它，需要自己确认后再处理");
        }

        private static bool TryDeleteDirectoryTree(string dir, StringBuilder log)
        {
            try
            {
                ClearReadOnlyTree(dir);
                Directory.Delete(dir, true);
                return true;
            }
            catch (Exception ex)
            {
                log.AppendLine("  跳过目录 " + Path.GetFileName(dir) + "（" + ex.Message + "）");
                return false;
            }
        }

        private static void ClearReadOnlyTree(string dir)
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        var attributes = File.GetAttributes(file);
                        if ((attributes & FileAttributes.ReadOnly) != 0)
                            File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
                    }
                    catch
                    {
                        // 单个文件清不掉就继续，交给最终的 Delete 报错。
                    }
                }
            }
            catch
            {
                // 枚举失败同样交给 Delete。
            }
        }

        /// <summary>安装目录删空了就把目录本身也删掉：留一个空壳目录，用户会以为没卸载干净。</summary>
        /// <param name="pendingSelf">
        /// 就地卸载时卸载器自身还会在目录里待一会儿（已挂延迟删除）。忽略它，目录仍然会由那条
        /// 命令的 rd 收尾，不必在这儿多打一行「目录里还有内容」。
        /// </param>
        private static void TryDeleteEmptyInstallDir(string target, StringBuilder log, string pendingSelf)
        {
            try
            {
                if (!Directory.Exists(target))
                    return;

                // net48 的 Directory.EnumerateFileSystemEntries 是惰性枚举，这里只要「空不空」，
                // 用 GetFileSystemEntries 一次取回更直接（也不用为 IEnumerator 套 using）。
                var remaining = Directory.GetFileSystemEntries(target);
                if (pendingSelf != null)
                {
                    var pendingFull = Path.GetFullPath(pendingSelf);
                    remaining = Array.FindAll(remaining, e =>
                        !string.Equals(Path.GetFullPath(e), pendingFull, StringComparison.OrdinalIgnoreCase));
                }

                if (remaining.Length > 0)
                {
                    log.AppendLine("  安装目录里还有 " + Path.GetFileName(remaining[0]) + " 等未删除的内容，目录本身先留着：" + target);
                    return;
                }

                if (pendingSelf != null && File.Exists(pendingSelf))
                {
                    // 只剩还在运行的自己：不能替他删目录（rd 会失败），交给延迟删除那条命令收尾。
                    log.AppendLine("  安装目录里只剩卸载程序自身，本进程退出后连同目录一起删除：" + target);
                    return;
                }

                Directory.Delete(target, false);
                log.AppendLine("  已删除安装目录：" + target);
            }
            catch (Exception ex)
            {
                log.AppendLine("  安装目录未能删除（" + ex.Message + "）：" + target);
            }
        }

        /// <summary>
        /// 调用主程序做卸载收尾（删影子目录 / 配置日志）。主程序不在、跑不起来、没给出结果时
        /// 返回 false 并把原因写进日志——绝不猜一个影子目录去删。
        /// </summary>
        private static bool RunCleanupViaApp(string target, bool keepData, StringBuilder log)
        {
            try
            {
                var exe = Path.Combine(target, Program.AppExe);
                if (!File.Exists(exe))
                {
                    log.AppendLine("  跳过影子目录清理：安装目录里没有 " + Program.AppExe);
                    return false;
                }

                var reportPath = Path.Combine(Path.GetTempPath(),
                    "WallpaperGuard-cleanup-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");

                var arguments = "--uninstall-cleanup --cleanup-report \"" + reportPath + "\"";

                // v1.1.27 事故防护：告诉主程序「这次是给哪个安装目录收尾」。
                // 没有它，主程序只能看到 --portable 与否：目标目录没有 data 子目录时会退回 %APPDATA%
                // 的共享配置，照着那份配置里的影子根去删——2026-12-07 真实影子根就是这样被一次
                // 演练安装的卸载整根删掉的（1090 张，靠自动对账重建回来）。有了它，主程序会核对
                // 「应用和功能」登记的安装位置，不是本机那份就不动共享数据目录。
                arguments += " --install-dir \"" + target + "\"";

                // 便携模式（--portable）把配置/状态/日志放在 <安装目录>\data：不告诉主程序这一点，
                // 它会去读 %APPDATA% 里那份（可能根本不存在，也可能是另一台机器的旧配置），
                // 按错误的影子路径去删或者干脆不删。目录在就按便携模式跑。
                if (Directory.Exists(Path.Combine(target, PortableDataFolderName)))
                    arguments += " --portable";

                if (keepData)
                    arguments += " --keep-data";

                var start = new ProcessStartInfo(exe, arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = target
                };

                using (var process = Process.Start(start))
                {
                    if (process == null)
                    {
                        log.AppendLine("  影子目录清理未能启动：" + exe);
                        return false;
                    }

                    // 影子目录可能有几万个硬链接，删起来比启动慢得多，等足 5 分钟。
                    if (!process.WaitForExit(300000))
                    {
                        log.AppendLine("  影子目录清理超时（5 分钟），后台可能仍在删除，请稍后确认。");
                        return false;
                    }
                }

                if (File.Exists(reportPath))
                {
                    foreach (var line in File.ReadAllLines(reportPath))
                    {
                        if (line.Trim().Length > 0)
                            log.AppendLine("  " + line);
                    }

                    TryDeleteFile(reportPath);
                    return true;
                }

                log.AppendLine("  影子目录清理没有返回结果（主程序可能被安全软件拦住了）");
                return false;
            }
            catch (Exception ex)
            {
                log.AppendLine("  影子目录清理失败：" + ex.Message);
                return false;
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // 临时报告删不掉无妨，系统会清临时目录。
            }
        }

        /// <summary>
        /// 删掉正在运行的卸载器自己（v1.1.27）。正常路径上它是 %TEMP% 里的副本：
        /// 挂一个延迟删除的命令，等本进程退出后由系统删掉——正在执行的 exe 既不能 Delete，
        /// 也不能靠改名绕过去。
        /// 跑在别处（用户直接从安装目录双击）又没有管理员权限时只能如实说「还在」，
        /// 但那不影响前面已经把程序文件删干净。
        /// </summary>
        private static bool TryDeleteSelfAfterExit(string selfPath, StringBuilder log, out bool pendingInPlace)
        {
            pendingInPlace = false;
            try
            {
                var full = Path.GetFullPath(selfPath);
                var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
                var inTemp = full.StartsWith(tempRoot + "\\", StringComparison.OrdinalIgnoreCase);

                // v1.1.29 补：就地跑（临时副本没建出来，比如 %TEMP% 写不进去）时也走同一条延迟删除。
                // 以前这里只认 %TEMP%，就地那份只能登记「重启后删除」——那要管理员权限，
                // 普通用户于是永远看到「卸载程序本身仍在」。实际上正在运行的 exe 只要等它退出，
                // 普通权限就能删掉（不用改名、不用重启），所以两种情况都用 cmd 延迟删。
                // 就地时顺带请求删掉安装目录本身：目录里若还有用户自己的东西，rd 会失败，不会误删。
                var dirToRemove = inTemp ? null : Path.GetDirectoryName(full);
                if (ScheduleDeleteAfterExit(full, dirToRemove))
                {
                    if (inTemp)
                    {
                        log.AppendLine("  卸载程序（临时副本）会在本进程退出后删除");
                    }
                    else
                    {
                        pendingInPlace = true;
                        log.AppendLine("  卸载程序本身会在本进程退出后删除：" + full);
                    }

                    return true;
                }

                if (!inTemp && CanScheduleOnReboot() && MoveFileEx(full, null, MoveFileDelayUntilReboot))
                {
                    log.AppendLine("  卸载程序本身会在下次重启后自动删除：" + full);
                    return true;
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("  卸载程序自身删除失败：" + ex.Message);
            }

            return false;
        }

        /// <summary>
        /// 让系统在本进程退出后删掉 <paramref name="path"/>：起一个不带窗口的 cmd，
        /// 等两秒再用 del。路径只来自 Assembly.Location，不拼接任何用户输入。
        /// <paramref name="dirToRemove"/> 给了就再跟一条 rd——目录里若还有别的东西，rd 自己会失败，
        /// 所以这条既不需要预先判断空不空，也不会误删用户文件。
        /// </summary>
        private static bool ScheduleDeleteAfterExit(string path, string dirToRemove = null)
        {
            try
            {
                if (path.IndexOf('"') >= 0 || (dirToRemove != null && dirToRemove.IndexOf('"') >= 0))
                    return false;

                // 每 2 秒试一次、最多 60 次（约 2 分钟），删掉了就顺手 rd 掉安装目录再退。
                // 不能用「等固定 2 秒再删一次」：交互模式下结果窗口要等用户关，固定延时必然扑空。
                var command = "/c for /l %i in (1,1,60) do @(del /f /q \"" + path + "\" 2>nul"
                    + (dirToRemove != null ? " & if not exist \"" + path + "\" rd \"" + dirToRemove + "\" 2>nul" : string.Empty)
                    + " & if not exist \"" + path + "\" exit & choice /t 2 /d /y >nul)";

                var start = new ProcessStartInfo("cmd.exe", command)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (var process = Process.Start(start))
                {
                    return process != null;
                }
            }
            catch
            {
                return false;
            }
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

        /// <summary>
        /// 只结束时从目标目录启动的实例，避免误杀别处的 WallpaperGuard。
        /// v1.1.26：结束不掉（无权限 / 进程卡在退出里）不再静默跳过——后面覆盖文件必然失败，
        /// 这里就把原因写进日志，用户至少知道该关哪个程序。
        /// </summary>
        private static int StopRunning(string target, StringBuilder log)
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

                    // 旧实现只等 8 秒；杀进程后文件句柄的释放偶尔更慢（杀软扫描、卷快照），
                    // 等不够就会在随后的覆盖里报「正由另一进程使用」。
                    if (!process.WaitForExit(20000))
                        log.AppendLine("  未能结束进程 " + process.Id + "（" + path + "），请手动退出后重试");
                    else
                        count++;
                }
                catch (Exception ex)
                {
                    log.AppendLine("  结束进程失败：" + ex.Message);
                }
                finally
                {
                    process.Dispose();
                }
            }

            return count;
        }

        /// <summary>
        /// 读出目标目录里已安装的主程序版本（顺便核对它确实是本程序的同名 exe）。
        /// 目录不存在、exe 不可读、版本读不出来都返回 null——这只用于提示，不参与安全判断。
        /// </summary>
        internal static string ReadInstallVersion(string dir)
        {
            try
            {
                var exe = Path.Combine(dir, Program.AppExe);
                if (!File.Exists(exe))
                    return null;

                var info = FileVersionInfo.GetVersionInfo(exe);
                if (info == null)
                    return null;

                var version = info.FileVersion;
                if (string.IsNullOrWhiteSpace(version))
                    return null;

                return version.Trim();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 把暂存目录里的文件逐个换到目标位置（v1.1.26）。换下来的旧文件先移进 backup，
        /// 任何一个换不掉就整批回滚，调用方因此可以对外承诺「要么全换成新版，要么维持原样」。
        /// 返回换不掉的文件（相对路径）；<paramref name="keepStage"/> 为 true 表示回滚也有文件没还原，
        /// 这时暂存目录里的旧文件还不能删。
        /// </summary>
        internal static List<string> ApplyFiles(string stage, string backup, string target,
            List<KeyValuePair<string, byte[]>> files, StringBuilder log, out bool keepStage, out List<string> pendingReboot)
        {
            keepStage = false;
            pendingReboot = new List<string>();
            var done = new List<string>();
            var created = new List<string>();
            var failures = new List<string>();

            foreach (var file in files)
            {
                var relative = file.Key.Replace('/', '\\');
                var source = Path.Combine(stage, relative);
                var dest = Path.Combine(target, relative);
                var keep = Path.Combine(backup, relative);
                var movedOld = false;

                try
                {
                    var parent = Path.GetDirectoryName(dest);
                    if (!string.IsNullOrEmpty(parent))
                        Directory.CreateDirectory(parent);

                    if (File.Exists(dest))
                    {
                        var keepParent = Path.GetDirectoryName(keep);
                        if (!string.IsNullOrEmpty(keepParent))
                            Directory.CreateDirectory(keepParent);

                        TryClearReadOnly(dest);
                        File.Move(dest, keep);
                        movedOld = true;
                    }

                    File.Move(source, dest);
                    done.Add(relative);
                    if (!movedOld)
                        created.Add(relative);

                    if (log != null)
                        log.AppendLine("  已写入 " + relative + "（" + file.Value.Length.ToString("N0") + " 字节）");
                }
                catch (Exception ex)
                {
                    // 旧文件已经挪走的话，先把它放回去——安装目录里绝不能出现「文件没了」的中间态。
                    if (movedOld)
                    {
                        try
                        {
                            TryClearReadOnly(dest);
                            if (File.Exists(dest))
                                File.Delete(dest);

                            File.Move(keep, dest);
                            movedOld = false;
                        }
                        catch
                        {
                            // 放不回去就留给整批回滚再试一次。
                        }
                    }

                    if (!movedOld)
                    {
                        if (!relative.Equals(Program.AppExe, StringComparison.OrdinalIgnoreCase) && File.Exists(source))
                        {
                            // 只有主程序之外的附属文件才允许「重启时再换」（运行时/资源有旧的一份顶着用）。
                            // 这里只记账、先不登记内核：万一后面还有文件失败要整批回滚，就不该留下重启替换的尾巴。
                            pendingReboot.Add(relative);
                            if (log != null)
                                log.AppendLine("  " + relative + " 被占用，稍后登记为下次重启时替换（" + ex.Message + "）");
                            continue;
                        }
                    }
                    else
                    {
                        done.Add(relative);
                    }

                    if (log != null)
                        log.AppendLine("  写入 " + relative + " 失败（" + ex.Message + "）");

                    failures.Add(relative);
                    break; // 第一个失败就停：再往下换只会让回滚面更大。
                }
            }

            if (failures.Count == 0)
            {
                // 全部落位成功：换下来的旧文件不再需要。
                // 几个 "被占用" 的附属文件此时才真正登记进内核（重启后由系统在加载任何用户程序之前替换），
                // 它们还留在暂存目录里等重启，所以这里只清「旧文件」那一半。
                var scheduled = new List<string>();
                var unscheduled = new List<string>();
                foreach (var relative in pendingReboot)
                {
                    var source = Path.Combine(stage, relative.Replace('/', '\\'));
                    var dest = Path.Combine(target, relative.Replace('/', '\\'));
                    if (TryScheduleReplaceOnReboot(source, dest))
                        scheduled.Add(relative);
                    else
                        unscheduled.Add(relative);
                }

                if (unscheduled.Count == 0)
                {
                    pendingReboot.Clear();
                    pendingReboot.AddRange(scheduled);
                    TryDeleteTreeFiles(backup);
                    return failures;
                }

                // v1.1.27：登记不上（最常见是没有管理员权限，写不进 HKLM 的 PendingFileRenameOperations）
                // 就不能当作「装好了，重启一下就好」——那样留下的是新主程序 + 旧 dll 的组合，一跑就异常。
                // 这里把它当成安装失败，走下面的整批回滚，对外仍然是「要么全换成新版，要么维持原样」。
                pendingReboot.Clear();
                foreach (var relative in unscheduled)
                {
                    if (!failures.Contains(relative))
                        failures.Add(relative);
                }

                if (log != null)
                {
                    log.AppendLine("  有 " + unscheduled.Count + " 个被占用的文件没能登记为「下次重启时替换」" +
                                   "（这类登记需要管理员权限），已整批回滚到安装前的状态。");
                }
            }

            var dirty = Rollback(target, backup, done, created, log);
            if (dirty > 0)
            {
                keepStage = true;
                if (log != null)
                    log.AppendLine("  回滚时有 " + dirty + " 个文件没能还原，旧文件保留在：" + backup);
            }
            else
            {
                TryDeleteTree(backup);
            }

            return failures;
        }

        /// <summary>
        /// 装完逐个核对（v1.1.26）：长度与内容都要与安装包里的字节一致。
        /// 只认盘上的实测结果——「File.Move 没抛异常」不等于「文件真是新版」。
        /// </summary>
        internal static List<string> VerifyInstalled(string target, List<KeyValuePair<string, byte[]>> files,
            List<string> skip)
        {
            var bad = new List<string>();

            foreach (var file in files)
            {
                var relative = file.Key.Replace('/', '\\');
                if (skip != null && skip.Exists(name => string.Equals(name, relative, StringComparison.OrdinalIgnoreCase)))
                    continue;

                var dest = Path.Combine(target, relative);
                try
                {
                    if (!ContentEquals(dest, file.Value))
                        bad.Add(relative);
                }
                catch (Exception)
                {
                    bad.Add(relative);
                }
            }

            return bad;
        }

        private static bool ContentEquals(string path, byte[] expected)
        {
            if (!File.Exists(path))
                return false;

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (stream.Length != expected.Length)
                    return false;

                var buffer = new byte[81920];
                var offset = 0;
                while (offset < expected.Length)
                {
                    var count = Math.Min(buffer.Length, expected.Length - offset);
                    var read = stream.Read(buffer, 0, count);
                    if (read <= 0)
                        return false;

                    for (var i = 0; i < read; i++)
                    {
                        if (buffer[i] != expected[offset + i])
                            return false;
                    }

                    offset += read;
                }

                return true;
            }
        }

        /// <summary>把已经换上去的文件还原成旧版本：有备份的移回原位，本次新建的删掉。</summary>
        private static int Rollback(string target, string backup, List<string> done, List<string> created, StringBuilder log)
        {
            var dirty = 0;

            for (var i = done.Count - 1; i >= 0; i--)
            {
                var relative = done[i];
                var dest = Path.Combine(target, relative);
                var keep = Path.Combine(backup, relative);

                try
                {
                    if (File.Exists(keep))
                    {
                        TryClearReadOnly(dest);
                        if (File.Exists(dest))
                            File.Delete(dest);

                        File.Move(keep, dest);
                    }
                    else if (created.Contains(relative) && File.Exists(dest))
                    {
                        File.Delete(dest);
                    }
                }
                catch (Exception ex)
                {
                    dirty++;
                    if (log != null)
                        log.AppendLine("  回滚 " + relative + " 失败（" + ex.Message + "）");
                }
            }

            return dirty;
        }

        private static void TryClearReadOnly(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return;

                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
            }
            catch
            {
                // 清不掉就让后面的 Move 自己报错。
            }
        }

        /// <summary>递归删掉安装用的暂存目录；删不干净就留着，别在安装末尾再抛一次错。</summary>
        private static void TryDeleteTree(string dir)
        {
            try
            {
                if (Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
            catch
            {
                // 留一个临时目录不影响使用；下次安装/卸载会再清。
            }
        }

        /// <summary>
        /// 探一下本进程能不能往 HKLM 的 PendingFileRenameOperations 登记「重启后替换」。
        /// 只做一次「打开再关掉」：不开写权限什么都不会改，但能提前判断 MoveFileEx 会不会失败，
        /// 免得整批安装已经换上去之后才发现登记不上（那时旧文件已经被移走了）。
        /// </summary>
        private static bool CanScheduleOnReboot()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(
                           @"SYSTEM\CurrentControlSet\Control\Session Manager", true))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>只清「换下来的旧文件」，保留暂存目录里等着重启替换的新文件。</summary>
        private static void TryDeleteTreeFiles(string backup)
        {
            try
            {
                if (Directory.Exists(backup))
                    Directory.Delete(backup, true);
            }
            catch
            {
                // 同上，清不掉无害。
            }
        }

        /// <summary>
        /// 把「重启后用 source 覆盖 dest」登记进内核（v1.1.26），只给附属文件用。
        /// 主程序换不掉时走的是回滚 + 报错，绝不能登记成「装好了，重启一下就好」。
        /// </summary>
        private static bool TryScheduleReplaceOnReboot(string source, string dest)
        {
            try
            {
                if (!File.Exists(source))
                    return false;

                if (ScheduleReplaceOverride != null)
                    return ScheduleReplaceOverride(source, dest);

                // MOVEFILE_DELAY_UNTIL_REBOOT 写的是 HKLM 的 PendingFileRenameOperations，非管理员必然失败。
                // 先探一下能不能写：写不进去就别嘴硬说「重启后会换」——调用方会据此整批回滚。
                if (!CanScheduleOnReboot())
                    return false;

                // MOVEFILE_DELAY_UNTIL_REBOOT：路径必须是完整绝对路径，源文件要留到重启。
                return MoveFileEx(source, dest, MoveFileReplaceExisting | MoveFileDelayUntilReboot);
            }
            catch
            {
                return false;
            }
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
                // v1.1.27：登记的命令一律带 --from-temp——先把自己复制到 %TEMP% 再跑。
                // 否则卸载器自己就占着安装目录里的那份 exe，目录永远删不空（用户报的「卸载完目录还在」）。
                key.SetValue("UninstallString",
                    "\"" + Path.Combine(target, Program.UninstallExe) + "\" --uninstall --from-temp");
                key.SetValue("QuietUninstallString",
                    "\"" + Path.Combine(target, Program.UninstallExe) + "\" --uninstall --silent --from-temp");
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

        /// <summary>安装清单（v1.1.29）：一行一个相对路径，卸载只删这里登记过的文件。</summary>
        internal const string ManifestFileName = "install-manifest.txt";

        /// <summary>
        /// 把本次安装的文件清单写进安装目录。写失败不影响安装结果（没有清单时卸载会退回
        /// 「按运行时文件名特征判断」的老规则），但会在日志里说清楚。
        /// </summary>
        private static void WriteInstallManifest(string target, List<KeyValuePair<string, byte[]>> planned,
            StringBuilder log)
        {
            try
            {
                var lines = new List<string>();
                foreach (var file in planned)
                    lines.Add(file.Key);

                // 清单自己也是安装产物，卸载时要能删掉它。
                lines.Add(ManifestFileName);

                File.WriteAllLines(Path.Combine(target, ManifestFileName), lines.ToArray(),
                    new UTF8Encoding(false));
                log.AppendLine("  已写入安装清单（" + lines.Count + " 项）：" + ManifestFileName);
            }
            catch (Exception ex)
            {
                log.AppendLine("  安装清单写入失败（" + ex.Message + "），卸载将按文件名特征判断程序文件");
            }
        }

        /// <summary>读安装清单；没有/读不动返回 null（调用方退回老规则）。</summary>
        private static List<string> ReadInstallManifest(string target, StringBuilder log)
        {
            var path = Path.Combine(target, ManifestFileName);
            try
            {
                if (!File.Exists(path))
                    return null;

                var names = new List<string>();
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var text = line.Trim();
                    if (text.Length > 0)
                        names.Add(text);
                }

                return names.Count == 0 ? null : names;
            }
            catch (Exception ex)
            {
                if (log != null)
                    log.AppendLine("  安装清单读取失败（" + ex.Message + "），改按文件名特征判断程序文件");
                return null;
            }
        }

        private static void DeleteManifestFile(string target, StringBuilder log)
        {
            try
            {
                var path = Path.Combine(target, ManifestFileName);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                log.AppendLine("  安装清单未能删除（" + ex.Message + "）：" + ManifestFileName);
            }
        }

        /// <summary>
        /// 这个顶层文件是不是本程序装的。有清单就严格按清单；没有清单（1.1.28 及以前装的）
        /// 才退回「程序文件名特征」——两条都只认自己写的东西，绝不按「目录里的都删」来。
        /// </summary>
        internal static bool IsInstalledFile(string fileName, List<string> manifest)
        {
            if (string.IsNullOrEmpty(fileName))
                return false;

            if (string.Equals(fileName, ManifestFileName, StringComparison.OrdinalIgnoreCase))
                return true;

            if (manifest != null)
            {
                foreach (var entry in manifest)
                {
                    // 清单里可能带子目录（"runtimes\x.dll"），只比末段文件名。
                    var leaf = entry;
                    var slash = leaf.LastIndexOfAny(new[] { '\\', '/' });
                    if (slash >= 0)
                        leaf = leaf.Substring(slash + 1);

                    if (string.Equals(leaf, fileName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                return false;
            }

            return LooksLikeProgramFile(fileName);
        }

        /// <summary>
        /// 旧安装目录（没有清单）的文件名特征：主程序/卸载器/使用说明，或 .NET 运行时自带的
        /// dll/pdb/配置文件。用户随手放进来的 .txt、.jpg、.zip 一律不算——这正是 v1.1.29 的改动点。
        /// </summary>
        internal static bool LooksLikeProgramFile(string fileName)
        {
            if (string.Equals(fileName, Program.AppExe, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, Program.UninstallExe, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, Program.ManualFile, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, ManifestFileName, StringComparison.OrdinalIgnoreCase))
                return true;

            var ext = Path.GetExtension(fileName);
            if (string.Equals(ext, ".dll", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ext, ".pdb", StringComparison.OrdinalIgnoreCase))
                return true;

            return fileName.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase) ||
                   fileName.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 装新版时清掉上一版留下、这一版不再需要的程序文件（v1.1.29）。判据与卸载相同：
        /// 有清单按清单，没清单按文件名特征；且只删「不在本次安装清单里」的。
        /// </summary>
        private static void CleanupPreviousVersionFiles(string target, List<KeyValuePair<string, byte[]>> planned,
            StringBuilder log)
        {
            try
            {
                var current = new List<string>();
                foreach (var file in planned)
                    current.Add(Path.GetFileName(file.Key.Replace('/', '\\')));

                var previous = ReadInstallManifest(target, log);
                var removed = new List<string>();

                foreach (var file in Directory.EnumerateFiles(target))
                {
                    var name = Path.GetFileName(file);
                    if (string.Equals(name, ManifestFileName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var isCurrent = false;
                    foreach (var name2 in current)
                    {
                        if (string.Equals(name2, name, StringComparison.OrdinalIgnoreCase))
                        {
                            isCurrent = true;
                            break;
                        }
                    }

                    if (isCurrent || !IsInstalledFile(name, previous))
                        continue;

                    try
                    {
                        File.Delete(file);
                        removed.Add(name);
                    }
                    catch
                    {
                        // 删不掉的留给用户，不影响安装结果。
                    }
                }

                if (removed.Count > 0)
                {
                    log.AppendLine("  已清理上一版残留的 " + removed.Count + " 个文件");
                    foreach (var name in removed.Count > 8 ? removed.GetRange(0, 8) : removed)
                        log.AppendLine("    " + name);
                    if (removed.Count > 8)
                        log.AppendLine("    …另有 " + (removed.Count - 8) + " 个");
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("  上一版残留文件未能清理（" + ex.Message + "）");
            }
        }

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
        /// 返回类型不写 "string?"：这个工程不用 nullable 上下文，写问号只会换来一条 CS8632 警告；
        /// 调用方本来就逐个判 null，运行时语义不变。
        /// </summary>
        internal static string ExtractExecutablePath(string command)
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

        /// <summary>
        /// 自检用：临时替换「下次重启时替换」的实现。真写 HKLM 需要管理员，测试里给假实现，
        /// 才能同时覆盖「登记得上」和「登记不上」两条分支。生产运行时永远是 null。
        /// </summary>
        // 显式写 = null：生产构建里没有人给它赋值，不写会得到一条 CS0649「从未赋值」警告。
        internal static Func<string, string, bool> ScheduleReplaceOverride = null;

        private const int MoveFileDelayUntilReboot = 0x4;
        private const int MoveFileReplaceExisting = 0x1;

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
                    ? "1.3.0"
                    : version.Major + "." + version.Minor + "." + version.Build;
            }
        }

        /// <summary>
        /// 版本方向（v1.2.0）：主程序与安装包统一改成「主.次.修订」三段语义化版本，
        /// 次位留给功能、修订位留给修 bug；安装器不再笼统说“覆盖”，而是把这次是升级、降级
        /// 还是同版本重装讲清楚。**只影响提示与日志，绝不拦安装**——用户双击安装包就是要这一版。
        /// </summary>
        internal static string VersionAction(string installed, string current)
        {
            var older = ParseVersion(installed);
            var newer = ParseVersion(current);
            if (older == null || newer == null)
                return "安装";

            var compare = older.CompareTo(newer);
            return compare < 0 ? "升级" : compare > 0 ? "降级" : "重装";
        }

        /// <summary>安装窗口状态行：升级、降级、同版本重装各说一句，读不出旧版本号时按普通安装。</summary>
        internal static string UpgradeStatusText(string installed, string current)
        {
            if (string.IsNullOrEmpty(installed))
                return "准备就绪。";

            var action = VersionAction(installed, current);
            if (action == "升级")
                return "检测到已安装版本 " + installed + "，本次将原地升级为 " + current + "。";
            if (action == "降级")
                return "检测到已安装版本 " + installed + "，本次会把程序降回 " + current + "（仍是覆盖安装）。";
            if (action == "重装")
                return "检测到已安装版本 " + installed + "，本次是同版本重装。";
            return "检测到已安装版本 " + installed + "，本次将覆盖为 " + current + "。";
        }

        /// <summary>
        /// 解析 "1.2.0" / "1.1.30.0" 这类版本串；缺的段补 0，段数超过 4 或含非数字返回 null。
        /// 不用 Version.TryParse：它认 "1.2" 但会拒掉前导空格和缺段，这里宁可比它宽松。
        /// </summary>
        private static Version ParseVersion(string text)
        {
            if (string.IsNullOrEmpty(text))
                return null;

            var parts = text.Trim().Split('.');
            if (parts.Length == 0 || parts.Length > 4)
                return null;

            var numbers = new int[4];
            for (var i = 0; i < parts.Length; i++)
            {
                int number;
                if (!int.TryParse(parts[i], out number) || number < 0)
                    return null;
                numbers[i] = number;
            }

            return new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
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
