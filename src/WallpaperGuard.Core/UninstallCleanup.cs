using System.Text.Json;

namespace WallpaperGuard.Core;

/// <summary>卸载收尾清理的结果：删了什么、留了什么、有没有失败。</summary>
public sealed record UninstallCleanupReport(
    IReadOnlyList<string> Lines,
    bool ShadowRemoved,
    bool DataRemoved,
    string? BackupRoot,
    bool Failed)
{
    public string Text => string.Join(Environment.NewLine, Lines);
}

/// <summary>
/// 卸载时的收尾清理（v1.1.27）：删影子目录、删配置与日志目录，**永远不碰备份目录**。
/// </summary>
/// <remarks>
/// 为什么要有这一步：用户卸载后反馈「软件的相关文件夹都还在」——旧卸载器只删安装目录里的文件，
/// 影子目录（默认 D:\WallpaperGuard\shadow，可能在别的盘）、%APPDATA%\WallpaperGuard 都留着，
/// 几 GB 的硬链接副本白占空间。反过来，备份目录里是用户**唯一**的壁纸副本，一次误删就不可挽回，
/// 所以这里对它是「只读、只报告、绝不进入删除分支」。
///
/// 放在 Core 而不是安装包里：安装包是 net48 单文件、没有 JSON 库，也不知道配置结构；
/// 而影子目录的归属判定（标记文件 / 老版本影子根）本来就在 <see cref="ShadowStore"/> 里，
/// 复用同一套判据才不会出现「程序认为是自己的、卸载器认为是别人的」这种自相矛盾。
/// </remarks>
public static class UninstallCleanup
{
    /// <summary>
    /// 执行清理。<paramref name="dataDir"/> 是配置/状态/日志所在目录，
    /// <paramref name="configPath"/> 为空时按 <c>dataDir\config.json</c> 找。
    /// <paramref name="keepData"/> 为真时保留配置与日志（影子目录照删）。
    /// <paramref name="installDirOrNull"/> 是被卸载的安装目录，用来判断「这份清理是不是在给本机登记的那份安装收尾」；
    /// 为 null 时按「没有安装目录线索」处理（正常启动链）。
    /// </summary>
    public static UninstallCleanupReport Run(string dataDir, string? configPath, bool keepData = false,
        string? installDirOrNull = null)
    {
        var lines = new List<string>();
        var failed = false;
        var shadowRemoved = false;
        var dataRemoved = false;
        string? backupRoot = null;

        // dataDir 是卸载器算出来的数据目录，理论上不会为空；真为空时按默认目录找配置，
        // 而不是把 "config.json" 这种相对路径交给 File.Exists（那会去当前工作目录找）。
        var dataRoot = string.IsNullOrWhiteSpace(dataDir) ? AppConfig.DefaultDataDir : dataDir;
        var configToRead = configPath;
        if (string.IsNullOrWhiteSpace(configToRead))
            configToRead = Path.Combine(dataRoot, "config.json");

        // v1.1.27 事故防护：卸载器会把安装目录传进来，先问一句「这个数据目录归这份安装吗」。
        // 演练装到 D:\WallpaperGuard\e2e-*\app 的那一份跑卸载时没有 data 子目录，主程序退回
        // %APPDATA% 的共享配置，照着真实影子根 D:\WallpaperGuard\shadow 把 1090 张整根删了。
        var ownsData = OwnsDataDir(dataRoot, installDirOrNull, lines);

        var config = ReadConfig(configToRead, lines, out var shadowDeclared);

        if (config != null)
        {
            backupRoot = SafeFullPath(config.BackupRoot);
            if (backupRoot != null)
                lines.Add("备份目录保留未动：" + backupRoot);

            var shadow = SafeFullPath(config.ShadowRoot);
            if (!shadowDeclared)
            {
                // 配置里没写影子目录时，反序列化出来的 ShadowRoot 是 AppConfig 的**生产默认值**
                // （D:\WallpaperGuard\shadow），拿它去删等于「按出厂设置删用户真实数据」。
                // 2026-12-12 就是这么丢掉 1120 张影子的：自检里一条 "--keep-data" 用例写了 "{}"，
                // 每跑一次 --phase all 就把本机真实影子根整根删一次。删除路径一律要求配置显式声明。
                lines.Add("跳过影子目录清理：配置文件里没有影子目录字段（" + configToRead + "），不按默认路径删");
            }
            else if (shadow == null)
            {
                lines.Add("跳过影子目录清理：配置里的影子目录无效（" + config.ShadowRoot + "）");
            }
            else if (!Directory.Exists(PathUtil.Long(shadow)))
            {
                lines.Add("影子目录已不存在：" + shadow);
            }
            else if (!IsOwnShadowRoot(shadow))
            {
                // 指到了用户自己的目录（或别的程序的数据）：删掉就是不可挽回的数据丢失。
                lines.Add("跳过影子目录清理：" + shadow + " 没有本程序的归属标记，判断不是影子目录");
            }
            else if (!ownsData)
            {
                // 影子确实像影子，但这个数据目录不属于这次被卸载的那份安装。
                lines.Add("跳过影子目录清理：" + shadow + " 属于另一份 WallpaperGuard 安装（" +
                          installDirOrNull + "），不是这份安装的影子目录");
            }
            else if (TryDeleteTree(shadow, out var shadowError))
            {
                shadowRemoved = true;
                lines.Add("已删除影子目录：" + shadow);
            }
            else
            {
                failed = true;
                lines.Add("删除影子目录失败：" + shadow + "（" + shadowError + "）");
            }
        }
        else
        {
            lines.Add("没有读到配置，跳过影子目录清理（可在旧配置里确认影子目录位置后手动删除）");
        }

        // 配置与日志是程序自己生成的东西，卸载后留着只会让用户以为「没卸干净」。
        // 注意这里用的是 dataRoot（已经兜过默认值）：传进来的 dataDir 空着就去删空路径，那是灾难。
        if (keepData)
        {
            lines.Add("按 --keep-data 保留配置与日志：" + dataRoot);
        }
        else if (!Directory.Exists(PathUtil.Long(dataRoot)))
        {
            lines.Add("配置与日志目录已不存在：" + dataRoot);
        }
        else if (IsDangerousRoot(dataRoot))
        {
            lines.Add("跳过配置目录清理：" + dataRoot + " 看起来是系统目录，不像本程序的数据目录");
        }
        else if (!ownsData)
        {
            // 这个数据目录属于另一份安装，删了它那边下次启动就成了首次运行。
            lines.Add("跳过配置目录清理：" + dataRoot + " 属于另一份 WallpaperGuard 安装，不是这份安装的");
        }
        else if (TryDeleteTree(dataRoot, out var dataError))
        {
            dataRemoved = true;
            lines.Add("已删除配置与日志：" + dataRoot);
        }
        else
        {
            failed = true;
            lines.Add("删除配置与日志失败：" + dataRoot + "（" + dataError + "）");
        }

        return new UninstallCleanupReport(lines, shadowRemoved, dataRemoved, backupRoot, failed);
    }

    /// <summary>
    /// 这份清理有没有资格动它读到的那个数据目录里的影子与配置（v1.1.27 事故防护）。
    /// 判据按「数据目录属不属于这份安装」：
    /// ① 数据目录就在安装目录下面（便携安装的 <c>&lt;安装目录&gt;\data</c>）→ 属于，照旧删；
    /// ② 没有安装目录线索（正常启动链里就是 null）→ 无法判断，按旧行为继续；
    /// ③ 数据目录在安装目录外面，那就应该是「这份安装是它唯一的主人」——本机「应用和功能」里登记的位置
    ///    必须就是这次要卸载的目录；登记指向别处（或根本没有登记）时不敢动：2026-12-07 真实影子根
    ///    <c>D:\WallpaperGuard\shadow</c> 就是被一份演练安装的卸载按 %APPDATA% 的共享配置整根删掉的。
    /// </summary>
    private static bool OwnsDataDir(string dataRoot, string? installDirOrNull, List<string> lines)
    {
        if (string.IsNullOrWhiteSpace(installDirOrNull))
            return true;

        string installDir;
        string dataDir;
        try
        {
            installDir = PathUtil.Normalize(installDirOrNull);
            dataDir = PathUtil.Normalize(dataRoot);
        }
        catch
        {
            lines.Add("安装目录无效：" + installDirOrNull + "，这次不动影子与配置目录");
            return false;
        }

        if (IsUnder(dataDir, installDir))
            return true;

        // ① 开机自启动还指向另一份**确实存在**的安装 → 这个数据目录是它的，不能动。
        // 这一步比下面的「应用和功能」登记更可靠：登记项会被后来者（包括一次演练安装）覆盖，
        // 而自启动项只有本程序自己会改，且改的时候有「指向别处就不动」的保护（StartupManager.Apply）。
        var autoStart = ReadAutoStartInstallDir();
        if (autoStart != null && !string.Equals(autoStart, installDir, StringComparison.OrdinalIgnoreCase))
        {
            lines.Add("安装目录 " + installDir + " 不是本机开机自启动的那份（自启动指向 " + autoStart +
                      "），这次不动影子与配置目录");
            return false;
        }

        // ② 再看「应用和功能」里登记的安装位置。
        var registered = ReadRegisteredInstallDir();
        if (registered == null)
        {
            // 没有登记项（xcopy 部署、老版本安装包没写登记）：没有反证，按旧行为继续。
            lines.Add("没有找到「应用和功能」登记，无法核对安装位置：" + installDir);
            return true;
        }

        if (string.Equals(registered, installDir, StringComparison.OrdinalIgnoreCase))
            return true;

        lines.Add("安装目录 " + installDir + " 不是本机登记的那份（登记在 " + registered +
                  "），这次不动影子与配置目录");
        return false;
    }

    /// <summary><paramref name="path"/> 是否在 <paramref name="root"/> 下面（含相等）。</summary>
    private static bool IsUnder(string path, string root)
    {
        if (string.Equals(path, root, StringComparison.OrdinalIgnoreCase))
            return true;

        var prefix = root.TrimEnd('\\') + "\\";
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 自检用的测试缝：注入「应用和功能」里登记的安装位置（null 表示本机没有登记）。
    /// 生产路径永远是 null，走下面读注册表的实现。
    /// </summary>
    public static Func<string?>? RegisteredInstallDirProbe { get; set; }

    /// <summary>自检用的测试缝：注入开机自启动项指向的安装目录（null 表示没有自启动项）。</summary>
    public static Func<string?>? AutoStartInstallDirProbe { get; set; }

    /// <summary>
    /// 开机自启动项指向的安装目录（取不到或指向的 exe 已不存在时返回 null）。
    /// 残留的自启动项（文件已被删）不算线索——那时它指向的安装已经不存在了。
    /// </summary>
    private static string? ReadAutoStartInstallDir()
    {
        string? command;
        if (AutoStartInstallDirProbe != null)
        {
            command = AutoStartInstallDirProbe();
        }
        else
        {
            try
            {
                using var run = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", false);
                command = run?.GetValue("WallpaperGuard") as string;
            }
            catch
            {
                return null;
            }
        }

        if (string.IsNullOrWhiteSpace(command))
            return null;

        var exe = ExtractExecutable(command!);
        if (exe == null || !File.Exists(PathUtil.Long(exe)))
            return null;

        try
        {
            return Path.GetDirectoryName(PathUtil.Normalize(exe));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>从注册表命令行里取 exe 路径（与 StartupManager.ExtractExecutable 同规则）。</summary>
    private static string? ExtractExecutable(string command)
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

    /// <summary>「应用和功能」里登记的安装位置；读不到返回 null。</summary>
    private static string? ReadRegisteredInstallDir()
    {
        if (RegisteredInstallDirProbe != null)
        {
            var probed = RegisteredInstallDirProbe();
            if (string.IsNullOrWhiteSpace(probed))
                return null;
            try
            {
                return PathUtil.Normalize(probed);
            }
            catch
            {
                return null;
            }
        }

        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WallpaperGuard", false);
            if (key?.GetValue("InstallLocation") is string location && !string.IsNullOrWhiteSpace(location))
                return PathUtil.Normalize(location);
        }
        catch
        {
            // 注册表不可读时按「没有登记」处理。
        }

        return null;
    }

    /// <summary>
    /// 只读地读出配置里的影子根与备份根。读不到（文件不存在 / 解析失败）返回 null——
    /// 卸载流程绝不能因为「配置坏了」就中断，也不能在这里顺手写回一份默认配置。
    /// </summary>
    private static AppConfig? ReadConfig(string configPath, List<string> lines, out bool shadowDeclared)
    {
        shadowDeclared = false;
        try
        {
            if (!File.Exists(configPath))
            {
                lines.Add("没有找到配置文件：" + configPath);
                return null;
            }

            var json = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            // 「配置里写了影子目录」和「反序列化出来的值」是两件事：缺字段时那个值是出厂默认值，
            // 不是用户的选择。删除只认用户显式写下的路径（见 Run 里的说明）。
            shadowDeclared = DeclaresProperty(json, nameof(AppConfig.ShadowRoot));
            return config;
        }
        catch (Exception ex)
        {
            lines.Add("配置文件无法解析，跳过影子目录清理：" + configPath + "（" + ex.Message + "）");
            return null;
        }
    }

    /// <summary>JSON 顶层有没有这个字段（不区分大小写）。坏 JSON 返回 false——删除路径宁可跳过。</summary>
    private static bool DeclaresProperty(string json, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return false;

            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 这个目录是不是本程序的影子根：有归属标记，或是老版本（没有标记）的影子根。
    /// 判据与 <see cref="ShadowStore"/> 认领时的完全相同，避免两边结论不一致。
    /// public 是为了让自检能直接断言这套判据（卸载删影子是数据安全路径，不能只靠跑一遍才知道对不对）。
    /// </summary>
    public static bool IsOwnShadowRoot(string root)
    {
        try
        {
            if (File.Exists(ShadowStore.ShadowMarkerPath(root)))
                return true;

            // 删除用的判据必须比「认领」更严。ShadowStore.LooksLikeLegacyShadowRoot 只要看到
            // 任意一个 uint 命名的子目录就返回 true——那是为了不让老版本影子根被当成陌生目录拒绝，
            // 但拿来当删除依据太宽：用户自己的目录里只要有个叫 2024 / 999999 的子文件夹，整个目录
            // 就会被删掉（端到端演练里实测复现过）。删除只认真正的凭据：index.json 或它的 .bak。
            var longRoot = PathUtil.Long(root);
            return File.Exists(Path.Combine(longRoot, "index.json")) ||
                   File.Exists(Path.Combine(longRoot, "index.json.bak"));
        }
        catch
        {
            return false;
        }
    }

    private static string? SafeFullPath(string? path)
    {
        try
        {
            return string.IsNullOrWhiteSpace(path) ? null : PathUtil.Normalize(path);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>盘符根、用户目录、Windows 目录这些地方一律不碰——真删错了没人能救回来。</summary>
    private static bool IsDangerousRoot(string path)
    {
        string full;
        try
        {
            full = PathUtil.Normalize(path);
        }
        catch
        {
            return true;
        }

        if (full.Length <= 3)
            return true;

        var root = Path.GetPathRoot(full);
        if (!string.IsNullOrEmpty(root) && string.Equals(root.TrimEnd('\\'), full.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (var special in new[]
                 {
                     Environment.SpecialFolder.UserProfile,
                     Environment.SpecialFolder.Windows,
                     Environment.SpecialFolder.ProgramFiles,
                     Environment.SpecialFolder.ProgramFilesX86,
                     Environment.SpecialFolder.ApplicationData,
                     Environment.SpecialFolder.LocalApplicationData
                 })
        {
            try
            {
                var value = Environment.GetFolderPath(special);
                if (!string.IsNullOrWhiteSpace(value) &&
                    string.Equals(Path.TrimEndingDirectorySeparator(value), full, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch
            {
                // 取不到就不比这一项。
            }
        }

        return false;
    }

    private static bool TryDeleteTree(string dir, out string error)
    {
        try
        {
            var longPath = PathUtil.Long(dir);
            ClearReadOnly(longPath);
            Directory.Delete(longPath, true);
            error = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>只读属性会让 Directory.Delete 中途失败，先逐层清掉（失败不致命，后面会再报真实原因）。</summary>
    private static void ClearReadOnly(string dir)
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
            // 枚举失败（长路径 / 权限）同样交给最终的 Delete。
        }
    }
}
