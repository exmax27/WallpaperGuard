using Microsoft.Win32;

namespace WallpaperGuard.Core;

/// <summary>引导页三条路径的检查结论；只描述问题，不携带界面文案。</summary>
public enum SetupIssue
{
    /// <summary>没有问题。</summary>
    None,

    /// <summary>路径为空或无法规范化。</summary>
    Empty,

    /// <summary>目录不存在。</summary>
    Missing,

    /// <summary>目录存在，但不是 Steam 根目录（缺少 steamapps）。</summary>
    NotSteamRoot,

    /// <summary>与 Steam 不在同一磁盘卷，硬链接会失败。</summary>
    CrossVolume,

    /// <summary>落在创意工坊内容目录里，会随下架/更新一起被删。</summary>
    InsideWorkshop,

    /// <summary>备份目录与影子目录相同。</summary>
    SameAsShadow,

    /// <summary>路径是磁盘根目录（如 D:\）：本程序会往里搬/删目录，指到这里有误删用户文件的风险。</summary>
    DriveRoot,

    /// <summary>目录已存在、里面有别的东西，又没有本程序的归属标记：极可能是路径填错了。</summary>
    ForeignDirectory
}

/// <summary>一次路径检查的结果：三处问题码 + 只读探测到的事实。</summary>
public sealed record SetupInspection(
    string SteamPath,
    string ShadowRoot,
    string BackupRoot,
    int ItemCount,
    bool HasManifest,
    bool HasWorkshopLog,
    SetupIssue SteamIssue,
    SetupIssue ShadowIssue,
    SetupIssue BackupIssue)
{
    /// <summary>三条路径都通过检查时才可以继续。</summary>
    public bool Ok =>
        SteamIssue == SetupIssue.None &&
        ShadowIssue == SetupIssue.None &&
        BackupIssue == SetupIssue.None;
}

/// <summary>一个 Steam 库（libraryfolders.vdf 里的一行），以及它对建影子是否可用。</summary>
/// <param name="Path">库根目录（含 steamapps 的那一级）。</param>
/// <param name="ItemCount">该库下 431960 工坊内容里的作品数。</param>
/// <param name="HasContentDir">该库是否真的存在 content\431960 目录。</param>
/// <param name="CanHostShadow">该库与影子目录同卷，硬链接影子才建得起来。</param>
public sealed record SteamLibrary(string Path, int ItemCount, bool HasContentDir, bool CanHostShadow);

/// <summary>
/// 首次运行引导的探测逻辑：注册表找 Steam、按 Steam 根推荐影子/备份目录、校验三条路径。
/// 只读，不创建目录、不写文件，便于自检直接断言。
/// </summary>
public static class SetupProbe
{
    public const uint DefaultAppId = 431960;

    /// <summary>
    /// 列出这台机器上所有 Steam 库（含主库），并标出哪些库能建影子。
    /// 换机器后路径变了的自愈向导用它说明“影子为什么只对其中一个库生效”。
    /// </summary>
    public static IReadOnlyList<SteamLibrary> ListLibraries(string? steamPath, uint appId, string? shadowRoot)
    {
        var steam = Normalize(steamPath);
        if (steam.Length == 0)
            return Array.Empty<SteamLibrary>();

        var shadow = Normalize(shadowRoot);
        var libraries = new List<SteamLibrary>();
        foreach (var library in SteamWorkshop.FindLibraries(steam))
        {
            var contentDir = SteamWorkshop.FindContentDir(library, appId);
            var count = contentDir == null ? 0 : CountItems(contentDir);
            var canHostShadow = shadow.Length > 0 && PathUtil.SameVolume(library, shadow);
            libraries.Add(new SteamLibrary(library, count, contentDir != null, canHostShadow));
        }

        return libraries;
    }

    /// <summary>
    /// 启动自愈判定：三条路径有一项不合法就值得重新确认（换电脑后盘符变了、目录被移走最常见）。
    /// 纯函数，自检直接断言。
    /// </summary>
    public static bool NeedsRepair(SetupInspection inspection) => !inspection.Ok;

    /// <summary>探测本机 Steam 安装位置：HKCU SteamPath → HKLM WOW6432Node InstallPath → HKLM InstallPath。</summary>
    public static string? DetectSteamPath()
    {
        string? fallback = null;
        foreach (var candidate in new[]
                 {
                     ReadRegistry(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                     ReadRegistry(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                     ReadRegistry(RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath")
                 })
        {
            var path = Normalize(candidate);
            if (path.Length == 0)
                continue;

            if (Directory.Exists(Path.Combine(path, "steamapps")))
                return path;

            fallback ??= path;
        }

        return fallback;
    }

    /// <summary>推荐影子目录：放在 Steam 所在卷的独立目录，保证能建硬链接。</summary>
    public static string SuggestShadowRoot(string? steamPath)
    {
        var steam = Normalize(steamPath);
        if (steam.Length == 0)
            return string.Empty;

        var root = Path.GetPathRoot(steam);
        return string.IsNullOrEmpty(root)
            ? Path.Combine(steam, "WallpaperGuard", "shadow")
            : Path.Combine(root, "WallpaperGuard", "shadow");
    }

    /// <summary>推荐备份目录：Wallpaper Engine 的本地项目目录（导入后可直接看到壁纸）。</summary>
    public static string SuggestBackupRoot(string? steamPath)
    {
        var steam = Normalize(steamPath);
        return steam.Length == 0
            ? string.Empty
            : Path.Combine(steam, "steamapps", "common", "wallpaper_engine", "projects", "myprojects");
    }

    /// <summary>检查三条路径；只读，不会创建目录。</summary>
    public static SetupInspection Inspect(
        string? steamPath,
        string? shadowRoot,
        string? backupRoot,
        uint appId = DefaultAppId)
    {
        var steam = Normalize(steamPath);
        var shadow = Normalize(shadowRoot);
        var backup = Normalize(backupRoot);
        var contentRoot = steam.Length == 0 ? string.Empty : ContentRoot(steam, appId);

        // 只在目录**已存在且非空**时才判"别人的目录"：不存在的目录会被本程序新建成自己的影子根。
        // 「像老版本影子根」（有 index.json 或有 uint 命名的子目录）与引擎的认领判据共用同一处逻辑：
        // v1.1.23 及之前不写归属标记，老用户升级时若在这里判陌生，会弹一次没有根据的「路径修复」，
        // 而引擎其实照样认领——向导必须说和引擎一样的话。
        Func<string, bool> isForeign = path =>
            Directory.Exists(path) &&
            !HasOwnershipMarker(path) &&
            !IsEmptyDirectory(path) &&
            !ShadowStore.LooksLikeLegacyShadowRoot(path);

        var itemCount = 0;
        var hasManifest = false;
        var hasWorkshopLog = false;
        var steamIssue = SetupIssue.None;

        if (steam.Length == 0)
        {
            steamIssue = SetupIssue.Empty;
        }
        else if (!Directory.Exists(steam))
        {
            steamIssue = SetupIssue.Missing;
        }
        else if (!Directory.Exists(Path.Combine(steam, "steamapps")))
        {
            steamIssue = SetupIssue.NotSteamRoot;
        }
        else
        {
            itemCount = CountItems(contentRoot);
            hasManifest = File.Exists(Path.Combine(steam, "steamapps", "workshop", $"appworkshop_{appId}.acf"));
            hasWorkshopLog = File.Exists(Path.Combine(steam, "logs", "workshop_log.txt"));
        }

        var shadowIssue = SetupIssue.None;
        if (shadow.Length == 0)
            shadowIssue = SetupIssue.Empty;
        else if (IsDriveRoot(shadow))
            shadowIssue = SetupIssue.DriveRoot;
        else if (contentRoot.Length > 0 && IsInside(shadow, contentRoot))
            shadowIssue = SetupIssue.InsideWorkshop;
        else if (steam.Length > 0 && !PathUtil.SameVolume(shadow, steam))
            shadowIssue = SetupIssue.CrossVolume;
        else if (isForeign(shadow))
            shadowIssue = SetupIssue.ForeignDirectory;

        var backupIssue = SetupIssue.None;
        if (backup.Length == 0)
            backupIssue = SetupIssue.Empty;
        else if (IsDriveRoot(backup))
            backupIssue = SetupIssue.DriveRoot;
        else if (shadow.Length > 0 && string.Equals(backup, shadow, StringComparison.OrdinalIgnoreCase))
            backupIssue = SetupIssue.SameAsShadow;
        else if (contentRoot.Length > 0 && IsInside(backup, contentRoot))
            backupIssue = SetupIssue.InsideWorkshop;

        return new SetupInspection(
            steam,
            shadow,
            backup,
            itemCount,
            hasManifest,
            hasWorkshopLog,
            steamIssue,
            shadowIssue,
            backupIssue);
    }

    /// <summary>路径是否就是某个磁盘的根（"D:\"、UNC 共享根）。</summary>
    private static bool IsDriveRoot(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path);
            return root != null && string.Equals(
                Path.TrimEndingDirectorySeparator(path),
                Path.TrimEndingDirectorySeparator(root),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>目录里是否有本程序的归属标记文件。</summary>
    private static bool HasOwnershipMarker(string path)
    {
        try
        {
            return File.Exists(ShadowStore.ShadowMarkerPath(path));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>目录是否为空（一个条目都没有）。读不了按"非空"处理，即更保守。</summary>
    private static bool IsEmptyDirectory(string path)
    {
        try
        {
            using var e = Directory.EnumerateFileSystemEntries(PathUtil.Long(path)).GetEnumerator();
            return !e.MoveNext();
        }
        catch
        {
            return false;
        }
    }

    private static string ContentRoot(string steam, uint appId) =>
        Path.Combine(steam, "steamapps", "workshop", "content", appId.ToString());

    /// <summary>候选是否就是 root 或位于 root 之下（忽略大小写与尾部斜杠）。</summary>
    private static bool IsInside(string candidate, string root)
    {
        if (string.Equals(candidate, root, StringComparison.OrdinalIgnoreCase))
            return true;

        var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static int CountItems(string contentRoot)
    {
        try
        {
            if (!Directory.Exists(contentRoot))
                return 0;

            var count = 0;
            foreach (var dir in Directory.EnumerateDirectories(contentRoot))
            {
                if (uint.TryParse(Path.GetFileName(dir), out _))
                    count++;
            }

            return count;
        }
        catch
        {
            return 0;
        }
    }

    private static string? ReadRegistry(RegistryHive hive, string keyPath, string valueName)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(keyPath);
            return key?.GetValue(valueName) as string;
        }
        catch
        {
            // 注册表不可读时按“未探测到”处理，引导页由用户手填。
            return null;
        }
    }

    /// <summary>规范化路径；空串或非法路径返回空串，调用方据此判定 Empty。</summary>
    private static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        try
        {
            return PathUtil.Normalize(path);
        }
        catch
        {
            return string.Empty;
        }
    }
}
