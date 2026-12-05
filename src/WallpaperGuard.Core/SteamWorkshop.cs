using System.Text.Json;

namespace WallpaperGuard.Core;

public sealed record WorkshopItem(uint Id, string ContentPath, string? Title);

public static class SteamWorkshop
{
    public static List<string> FindLibraries(string steamPath)
    {
        var result = new List<string>();
        var root = PathUtil.Normalize(steamPath);
        AddLibrary(result, root);

        var libraryFile = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(libraryFile))
            return result;

        try
        {
            var parsed = KeyValues.Parse(PathUtil.ReadAllTextLimited(libraryFile, 4 * 1024 * 1024));
            var folders = parsed.Child("libraryfolders");
            if (folders == null)
                return result;

            foreach (var child in folders.Children.Values)
            {
                var path = child.Child("path")?.Value;
                if (!string.IsNullOrWhiteSpace(path))
                    AddLibrary(result, path);
            }
        }
        catch
        {
            // 库配置损坏时至少保留主 Steam 路径。
        }

        return result;
    }

    private static void AddLibrary(List<string> libraries, string path)
    {
        try
        {
            var normalized = PathUtil.Normalize(path);
            if (!Directory.Exists(normalized))
                return;
            if (!libraries.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                libraries.Add(normalized);
        }
        catch
        {
            // 忽略无效路径。
        }
    }

    public static string? FindContentDir(string library, uint appId)
    {
        var path = Path.Combine(PathUtil.Normalize(library), "steamapps", "workshop", "content", appId.ToString());
        return Directory.Exists(path) ? path : null;
    }

    public static string? FindAcfPath(string library, uint appId)
    {
        var path = Path.Combine(PathUtil.Normalize(library), "steamapps", "workshop", $"appworkshop_{appId}.acf");
        return File.Exists(path) ? path : null;
    }

    public static Dictionary<uint, string?> ReadInstalledItems(string acfPath)
    {
        var result = new Dictionary<uint, string?>();
        if (!File.Exists(acfPath))
            return result;

        var root = KeyValues.Parse(PathUtil.ReadAllTextLimited(acfPath, 4 * 1024 * 1024));
        var app = root.Child("AppWorkshop");
        if (app == null)
            return result;

        AddItemSection(result, app.Child("WorkshopItemsInstalled"));
        if (result.Count == 0)
            AddItemSection(result, app.Child("WorkshopItemDetails"));

        return result;
    }

    private static void AddItemSection(Dictionary<uint, string?> result, KvNode? section)
    {
        if (section == null)
            return;

        foreach (var pair in section.Children)
        {
            if (!uint.TryParse(pair.Key, out var id))
                continue;

            var timeUpdated = pair.Value.Child("timeupdated")?.Value
                ?? pair.Value.Child("latest_timeupdated")?.Value;
            result[id] = timeUpdated;
        }
    }

    public static string? ReadTitle(string itemDir)
    {
        try
        {
            var project = Path.Combine(itemDir, "project.json");
            if (!File.Exists(project))
                return null;

            using var document = JsonDocument.Parse(PathUtil.ReadAllTextLimited(project, 4 * 1024 * 1024));
            if (document.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                var value = title.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Length > 200 ? value[..200] : value;
            }
        }
        catch
        {
            // 标题只用于提示，读取失败不阻断。
        }

        return null;
    }

    public static List<WorkshopItem> ScanItems(uint appId, string steamPath, Logger log)
    {
        var result = new Dictionary<uint, WorkshopItem>();

        foreach (var library in FindLibraries(steamPath))
        {
            var contentDir = FindContentDir(library, appId);
            if (contentDir == null)
                continue;

            try
            {
                foreach (var dir in Directory.EnumerateDirectories(contentDir))
                {
                    var name = Path.GetFileName(dir);
                    if (!uint.TryParse(name, out var id))
                        continue;

                    if (!result.ContainsKey(id))
                        result[id] = new WorkshopItem(id, dir, null);
                }
            }
            catch (Exception ex)
            {
                log.Warn($"扫描工坊内容失败：{contentDir}：{ex.Message}");
            }
        }

        return result.Values.OrderBy(x => x.Id).ToList();
    }
}
