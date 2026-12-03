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
    public bool DryRun { get; set; } = false;
    public List<uint> IgnoreItemIds { get; set; } = new();

    public static string DataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WallpaperGuard");

    public static string ConfigPath => Path.Combine(DataDir, "config.json");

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

        try
        {
            var text = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<AppConfig>(text, JsonOptions) ?? new AppConfig();
            config.Normalize();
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
            created.SaveAt(configPath);
            return created;
        }
    }

    public void Normalize()
    {
        SteamPath = PathUtil.Normalize(SteamPath);
        ShadowRoot = PathUtil.Normalize(ShadowRoot);
        BackupRoot = PathUtil.Normalize(BackupRoot);
        if (UpdateRefreshDelaySeconds < 1) UpdateRefreshDelaySeconds = 1;
        if (PollSeconds < 1) PollSeconds = 1;
        IgnoreItemIds ??= new List<uint>();
    }

    /// <summary>
    /// 深拷贝一份配置：路径设置在运行中修改副本，避免影响正在跑的保护引擎。
    /// </summary>
    public AppConfig Clone()
    {
        var text = JsonSerializer.Serialize(this, JsonOptions);
        var clone = JsonSerializer.Deserialize<AppConfig>(text, JsonOptions) ?? new AppConfig();
        clone.Normalize();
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

    public void Validate(Logger log)
    {
        if (!Directory.Exists(SteamPath))
            log.Warn($"Steam 路径不存在：{SteamPath}");

        if (!PathUtil.SameVolume(ShadowRoot, SteamPath))
            log.Warn($"影子目录 {ShadowRoot} 与 Steam 不在同一磁盘卷；硬链接会失败。");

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
