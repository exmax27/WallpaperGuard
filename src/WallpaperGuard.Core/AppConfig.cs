using System.Text.Json;

namespace WallpaperGuard.Core;

public sealed class AppConfig
{
    public string SteamPath { get; set; } = @"D:\steam";
    public uint AppId { get; set; } = 431960;
    public string ShadowRoot { get; set; } = @"D:\WallpaperGuard\shadow";
    public string BackupRoot { get; set; } = @"D:\steam\steamapps\common\wallpaper_engine\projects\myprojects";
    public bool AutoStart { get; set; } = true;
    public bool Notify { get; set; } = true;
    public int UpdateRefreshDelaySeconds { get; set; } = 10;
    public int PollSeconds { get; set; } = 2;

    /// <summary>
    /// 自动对账间隔（秒），0 = 关闭。工坊日志只记下架/更新/取消订阅，用户新订阅一张壁纸时没有任何事件，
    /// 所以必须周期性轻量扫描内容目录，才能自动给新壁纸补建影子（v1.1.22）。
    /// 初始值同时充当「旧配置里没有这个键」时的默认值：反序列化时缺键会保留这里的 120。
    /// </summary>
    public int AutoReconcileSeconds { get; set; } = AutoReconcilePolicy.DefaultSeconds;

    public bool DryRun { get; set; } = false;
    public List<uint> IgnoreItemIds { get; set; } = new();

    /// <summary>默认数据目录：%APPDATA%\WallpaperGuard。</summary>
    public static string DefaultDataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WallpaperGuard");

    private static string? _dataDirOverride;

    /// <summary>
    /// 当前数据目录。默认是 %APPDATA%\WallpaperGuard；
    /// 传入 --data-dir / --portable 时改由 <see cref="UseDataDir"/> 覆盖，配置、状态、日志一起跟着走。
    /// </summary>
    public static string DataDir => _dataDirOverride ?? DefaultDataDir;

    /// <summary>是否已切到自定义（便携）数据目录。</summary>
    public static bool UsesCustomDataDir => _dataDirOverride != null;

    public static string ConfigPath => Path.Combine(DataDir, "config.json");

    /// <summary>
    /// 切换数据目录；传空表示回到默认的 %APPDATA%\WallpaperGuard。
    /// 只影响之后用到的 DataDir / ConfigPath，调用点必须在创建日志与读配置之前。
    /// </summary>
    public static void UseDataDir(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            _dataDirOverride = null;
            return;
        }

        _dataDirOverride = PathUtil.Normalize(directory);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public static AppConfig LoadOrCreate(Logger log) => LoadOrCreateAt(ConfigPath, log);

    public static AppConfig LoadOrCreateAt(string configPath, Logger log)
    {
        var directory = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(configPath))
        {
            var created = new AppConfig();
            created.SaveAt(configPath);
            log.Info($"已创建默认配置：{configPath}");
            return created;
        }

        string text;
        try
        {
            text = PathUtil.ReadAllTextLimited(configPath, 4 * 1024 * 1024);
        }
        catch (Exception readEx) when (readEx is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // 读不出来（文件被占用/权限不足/超过 4 MB 上限）不等于内容损坏：改名重写会连用户设置一起丢。
            // 本次用默认配置继续跑，原文件留在原地等下次启动再读（v1.1.24；v1.1.25 纳入超限）。
            log.Error($"配置文件读取失败，本次使用默认配置（原文件保持不变）：{configPath}", readEx);
            var fallback = new AppConfig();
            fallback.ApplyRuntimeLimits();
            return fallback;
        }

        try
        {
            var config = JsonSerializer.Deserialize<AppConfig>(text, JsonOptions) ?? new AppConfig();
            // 单个路径为空/非法只退回该项默认值，绝不让整份配置被判为“无法解析”而改名重写：
            // 那样会连 IgnoreItemIds、AppId 等用户设置一起丢掉（阶段二 #1）。
            var problems = config.NormalizePaths();
            if (problems.Count > 0)
            {
                log.Error($"配置里的路径无效，已改用默认值并回写：{string.Join("；", problems)}");
                try
                {
                    config.SaveAt(configPath);
                }
                catch (Exception saveEx)
                {
                    log.Warn($"回写修复后的配置失败：{saveEx.Message}");
                }
            }

            config.ApplyRuntimeLimits();
            return config;
        }
        catch (Exception ex)
        {
            var bad = Path.Combine(directory ?? DataDir, $"config.invalid-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            try
            {
                File.Move(configPath, bad, true);
            }
            catch
            {
                // 保留原文件失败也不阻断运行。
            }

            log.Error($"配置文件无法解析，已保留为 {bad}，本次使用默认配置。", ex);
            var created = new AppConfig();
            created.ApplyRuntimeLimits();
            try
            {
                created.SaveAt(configPath);
            }
            catch (Exception saveEx)
            {
                // 这条分支本意就是"配置坏了也继续跑"，写不进去不该冒到 Main 弹窗退出。
                log.Warn($"写回默认配置失败，本次只在内存里用默认配置：{saveEx.Message}");
            }

            return created;
        }
    }

    public void Normalize()
    {
        var problems = NormalizePaths();
        if (problems.Count > 0)
            throw new ArgumentException(string.Join("；", problems), nameof(AppConfig));

        ApplyRuntimeLimits();
    }

    /// <summary>
    /// 把运行期参数夹到安全区间（下限与上限），不抛异常、不动路径。
    /// 加载链必须调它：手改 config.json 写成 <c>"PollSeconds": 0</c> 会让
    /// <c>Task.Delay(TimeSpan.FromSeconds(0))</c> 抛 ArgumentOutOfRange，
    /// 被轮询循环当成“日志监听失败”吞掉，保护从此静默停摆（v1.1.24）。
    /// </summary>
    public void ApplyRuntimeLimits()
    {
        // 上限与下限一样要紧：手写一个超大值等于让轮询静默停摆，DateTime.AddSeconds 还会溢出。
        UpdateRefreshDelaySeconds = Math.Clamp(UpdateRefreshDelaySeconds, 1, 3600);
        PollSeconds = Math.Clamp(PollSeconds, 1, 300);
        AutoReconcileSeconds = AutoReconcilePolicy.Clamp(AutoReconcileSeconds);
    }

    /// <summary>
    /// 只归一化三处路径：单个路径为空或非法时退回该类默认值并记录问题，不抛异常。
    /// 加载已有配置走这里——一条路径写错不该让整份配置被判为“损坏”而改名重写。
    /// </summary>
    public List<string> NormalizePaths()
    {
        var defaults = new AppConfig();
        var problems = new List<string>();
        SteamPath = NormalizeOne(nameof(SteamPath), SteamPath, defaults.SteamPath, problems);
        ShadowRoot = NormalizeOne(nameof(ShadowRoot), ShadowRoot, defaults.ShadowRoot, problems);
        BackupRoot = NormalizeOne(nameof(BackupRoot), BackupRoot, defaults.BackupRoot, problems);
        IgnoreItemIds ??= new List<uint>();
        return problems;
    }

    private static string NormalizeOne(string name, string? value, string fallback, List<string> problems)
    {
        try
        {
            return PathUtil.Normalize(value ?? string.Empty);
        }
        catch
        {
            problems.Add($"{name} 为空或非法，本次改用 {fallback}");
            return fallback;
        }
    }

    /// <summary>
    /// 深拷贝一份配置：路径设置在运行中修改副本，避免影响正在跑的保护引擎。
    /// </summary>
    public AppConfig Clone()
    {
        var text = JsonSerializer.Serialize(this, JsonOptions);
        var clone = JsonSerializer.Deserialize<AppConfig>(text, JsonOptions) ?? new AppConfig();
        // 副本只用来编路径，不该因为原配置里有一条坏路径就抛异常（阶段二 #1）。
        clone.NormalizePaths();
        return clone;
    }

    public void Save() => SaveAt(ConfigPath);

    public void SaveAt(string configPath)
    {
        var directory = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var tmp = configPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(tmp, configPath, true);
    }

    /// <summary>
    /// 两个目录相等，或其中一个以另一个 + 分隔符开头（互相包含）。
    /// 只比较已归一化、去掉尾部分隔符的路径，不碰磁盘。
    /// </summary>
    private static bool IsSameOrNested(string a, string b)
    {
        var left = Path.TrimEndingDirectorySeparator(PathUtil.Normalize(a));
        var right = Path.TrimEndingDirectorySeparator(PathUtil.Normalize(b));
        if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
            return true;

        // 卷根（D:\）本身带尾部分隔符，直接拼会变成双斜杠、匹配不上子目录。
        var leftPrefix = left.EndsWith('\\') ? left : left + "\\";
        var rightPrefix = right.EndsWith('\\') ? right : right + "\\";
        return left.StartsWith(rightPrefix, StringComparison.OrdinalIgnoreCase)
               || right.StartsWith(leftPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public void Validate(Logger log)
    {
        if (!Directory.Exists(SteamPath))
            log.Warn($"Steam 路径不存在：{SteamPath}");

        if (!PathUtil.SameVolume(ShadowRoot, SteamPath))
            log.Warn($"影子目录 {ShadowRoot} 与 Steam 不在同一磁盘卷；硬链接会失败。");

        // 备份根与影子根重合（或互相包含）是致命配置：备份的 dest 就是影子目录本身，
        // IsDestinationComplete 拿自己量自己必然"相等"，于是会删掉唯一副本。必须在建目录之前纠正。
        try
        {
            if (IsSameOrNested(BackupRoot, ShadowRoot))
            {
                var shadowParent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(PathUtil.Normalize(ShadowRoot)));
                if (string.IsNullOrEmpty(shadowParent))
                {
                    log.Error($"备份目录 {BackupRoot} 与影子目录 {ShadowRoot} 重合，且影子目录是磁盘根目录，请手动改成别的备份目录。");
                }
                else
                {
                    BackupRoot = Path.Combine(shadowParent, "WallpaperGuardBackup");
                    log.Error($"备份目录与影子目录重合，已自动改用 {BackupRoot}");
                }
            }
        }
        catch (Exception ex)
        {
            log.Warn($"无法校验备份目录与影子目录是否重合：{ex.Message}");
        }

        try
        {
            Directory.CreateDirectory(ShadowRoot);
        }
        catch (Exception ex)
        {
            log.Error($"无法创建影子目录 {ShadowRoot}", ex);
        }

        try
        {
            Directory.CreateDirectory(BackupRoot);
        }
        catch (Exception ex)
        {
            log.Error($"无法创建备份目录 {BackupRoot}", ex);
        }
    }
}
