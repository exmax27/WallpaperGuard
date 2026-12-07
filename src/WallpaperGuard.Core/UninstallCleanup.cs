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
    /// </summary>
    public static UninstallCleanupReport Run(string dataDir, string? configPath, bool keepData = false)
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

        var config = ReadConfig(configToRead, lines);

        if (config != null)
        {
            backupRoot = SafeFullPath(config.BackupRoot);
            if (backupRoot != null)
                lines.Add("备份目录保留未动：" + backupRoot);

            var shadow = SafeFullPath(config.ShadowRoot);
            if (shadow == null)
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
    /// 只读地读出配置里的影子根与备份根。读不到（文件不存在 / 解析失败）返回 null——
    /// 卸载流程绝不能因为「配置坏了」就中断，也不能在这里顺手写回一份默认配置。
    /// </summary>
    private static AppConfig? ReadConfig(string configPath, List<string> lines)
    {
        try
        {
            if (!File.Exists(configPath))
            {
                lines.Add("没有找到配置文件：" + configPath);
                return null;
            }

            var json = File.ReadAllText(configPath);
            return JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex)
        {
            lines.Add("配置文件无法解析，跳过影子目录清理：" + configPath + "（" + ex.Message + "）");
            return null;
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
