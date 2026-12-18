using System.Text.Json;

namespace WallpaperGuard.Core;

public sealed record WorkshopItem(uint Id, string ContentPath, string? Title);

/// <summary>
/// 一次内容目录扫描的结果，以及这次扫描是否"读全了"。
/// </summary>
/// <remarks>
/// 为什么要单独带完整性标记（v1.1.24 修复）：<see cref="SteamWorkshop.ScanItems"/> 遇到读不到的内容目录
/// （库被移走、盘符变了、权限不足）只会记一条 WARN 就跳过整个库。整轮对账若把这轮枚举当成全集，
/// 就会把"其实还在那个没读到的库里"的影子判成孤儿，搬进备份——影子一搬走，这张壁纸就再也不受保护。
/// 所以调用方必须先看这个标记：不完整时只能补建，不能回收。
/// </remarks>
/// <param name="Items">读到的作品（按 id 升序）。</param>
/// <param name="Complete">是否所有 Steam 库都读成功（缺库、读目录异常、空库都算不完整）。</param>
/// <param name="SkippedLibraries">没能读全的库（用于日志点名）。</param>
public sealed record WorkshopScan(
    List<WorkshopItem> Items,
    bool Complete,
    IReadOnlyList<string> SkippedLibraries);

/// <summary>Steam 库清单的解析结果：找到的库、声明了但这次读不到的库、库配置本身是否读得动。</summary>
/// <param name="Libraries">实际存在、可枚举的库根目录。</param>
/// <param name="Missing">libraryfolders.vdf 里声明了、但目录这次不存在（或路径非法）的库。</param>
/// <param name="ConfigReadable">libraryfolders.vdf 是否解析成功（解析失败时只能看见主库，其余库等于没读到）。</param>
public sealed record LibrarySet(List<string> Libraries, List<string> Missing, bool ConfigReadable);

/// <summary>
/// v1.2.1：「本轮工坊扫描不完整」这类提示的去重闸。
/// </summary>
/// <remarks>
/// 每个轮询周期（默认 2 秒）都会扫一次内容目录，而一个读不到的库（库被移走、盘符变了）
/// 会一直读不到。旧实现每轮无条件写一条 WARN，实测一天上万行，把真正需要看的告警埋掉。
/// 现在：同一组提示只在内容变化时写一次；内容不变则每 <see cref="RepeatAfter"/> 提醒一次，
/// 既不刷屏、也不至于让问题永远沉默。线程安全，按提示组（扫描 / ACF）各用一个实例。
/// </remarks>
public sealed class ScanWarningGate
{
    public static readonly TimeSpan RepeatAfter = TimeSpan.FromMinutes(30);

    private readonly object _gate = new();
    private string? _last;
    private DateTime _lastUtc;

    /// <summary>判断这条提示现在该不该写。返回 true 表示调用方应当写日志。</summary>
    public bool ShouldLog(string message, DateTime nowUtc)
    {
        lock (_gate)
        {
            if (string.Equals(_last, message, StringComparison.Ordinal) && nowUtc - _lastUtc < RepeatAfter)
                return false;

            _last = message;
            _lastUtc = nowUtc;
            return true;
        }
    }

    /// <summary>
    /// 这一轮没有提示时调用：下一轮再出现同样的问题会重新提示一次。
    /// 注意只能对「本轮确实完整读全了」的调用方调用——扫描侧的兜底提示永远读不到这个消息，
    /// 拿它去 Reset 会让闸门永远重开、退化成每轮都写。
    /// </summary>
    public void Reset()
    {
        lock (_gate)
        {
            _last = null;
            _lastUtc = default;
        }
    }
}

public static class SteamWorkshop
{
    public static List<string> FindLibraries(string steamPath) => ResolveLibraries(steamPath, null).Libraries;

    /// <summary>解析 Steam 库清单，并把"声明了但这次读不到"的库单独记下来。</summary>
    public static LibrarySet ResolveLibraries(string steamPath, Logger? log)
    {
        var libraries = new List<string>();
        var missing = new List<string>();
        var configReadable = true;

        var root = PathUtil.Normalize(steamPath);
        AddLibrary(libraries, missing, root);

        var libraryFile = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(libraryFile))
            return new LibrarySet(libraries, missing, configReadable);

        try
        {
            var parsed = KeyValues.Parse(PathUtil.ReadAllTextLimited(libraryFile, 4 * 1024 * 1024));
            var folders = parsed.Child("libraryfolders");
            if (folders == null)
                return new LibrarySet(libraries, missing, configReadable);

            foreach (var child in folders.Children.Values)
            {
                var path = child.Child("path")?.Value;
                if (string.IsNullOrWhiteSpace(path))
                {
                    // v1.1.25：库块里没有 path 说明这份清单没读全（键名变了 / 文件被截断）。
                    // 旧实现静默跳过 → 那个库里的壁纸被当成"内容已删除"，影子会被误搬进备份。
                    configReadable = false;
                    log?.Warn("库配置 libraryfolders.vdf 里有一个库块没有 path 字段，本轮按「扫描不完整」处理。");
                    continue;
                }

                AddLibrary(libraries, missing, path);
            }
        }
        catch (Exception ex)
        {
            // 库配置损坏时至少保留主 Steam 路径，但必须记成"没读全"：
            // 否则别的库里的壁纸会被当成"内容已删除"，影子被误搬进备份。
            configReadable = false;
            log?.Warn($"库配置 libraryfolders.vdf 解析失败，本轮只扫描主 Steam 库：{ex.Message}");
        }

        return new LibrarySet(libraries, missing, configReadable);
    }

    private static void AddLibrary(List<string> libraries, List<string> missing, string path)
    {
        try
        {
            var normalized = PathUtil.Normalize(path);
            if (!Directory.Exists(normalized))
            {
                // 声明过的库这次读不到（盘没挂载 / 目录被移走）：记录下来，让调用方保守处理。
                if (!missing.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                    missing.Add(normalized);
                return;
            }

            if (!libraries.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                libraries.Add(normalized);
        }
        catch
        {
            // 忽略无效路径。
            if (!missing.Contains(path, StringComparer.OrdinalIgnoreCase))
                missing.Add(path);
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

        // v1.1.25：两节按 id 逐个合并，而不是"前一节为空才看后一节"。
        // 实际 ACF 里 WorkshopItemsInstalled 常常只有一部分 id（只列有新版本信息的），
        // 另一部分只出现在 WorkshopItemDetails；旧实现会让后半部分作品的时间戳恒为 null，
        // 于是每次对账都判成"内容有新版本"，无限重建影子。
        AddItemSection(result, app.Child("WorkshopItemsInstalled"));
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

            // 合并顺序即优先级：前一节（WorkshopItemsInstalled）已有的时间戳一律不许被后一节覆盖，
            // 后一节只补它的空缺（别的 id 或时间戳为 null 的条目）。
            if (result.TryGetValue(id, out var existing) && existing != null)
                continue;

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

    /// <summary>只要作品清单（老接口，等价于 <see cref="Scan"/> 的 Items）。</summary>
    public static List<WorkshopItem> ScanItems(uint appId, string steamPath, Logger log) => Scan(appId, steamPath, log).Items;

    /// <summary>扫描所有 Steam 库的工坊内容目录，并如实报告这一轮是否"读全了"。</summary>
    /// <remarks>
    /// v1.1.24：旧实现遇到 FindContentDir 返回 null（库被移走、盘符变了）就静默跳过整库，
    /// 不写日志也不告诉调用方。对账侧据此把那些库里的影子全判成孤儿——内容其实还在，影子却被搬进备份，
    /// 壁纸从此失去保护（这是本项目唯一会破坏数据状态的一类缺陷）。现在：缺库、读目录异常、库配置损坏、
    /// 空内容目录都记成不完整，并把原因写进日志。
    /// </remarks>
    public static WorkshopScan Scan(uint appId, string steamPath, Logger log, CancellationToken ct = default, ScanWarningGate? warningGate = null)
    {
        var result = new Dictionary<uint, WorkshopItem>();
        var libraries = ResolveLibraries(steamPath, log);

        var skipped = new List<string>();
        var complete = libraries.ConfigReadable;

        foreach (var library in libraries.Missing)
        {
            skipped.Add($"{library}（目录不存在或不可访问）");
            complete = false;
        }

        foreach (var library in libraries.Libraries)
        {
            ct.ThrowIfCancellationRequested();

            var contentDir = FindContentDir(library, appId);
            if (contentDir == null)
            {
                // 这个库里没有本 AppID 的内容目录：可能真的一张都没订阅（多库是常态，另一个库只装别的游戏），
                // 也可能是库被动走了。两种情况在文件系统上无法区分，因此一律保守处理成"没读全"：
                // 宁可少回收几个孤儿影子（只占空间、不丢数据），也不能把还在的壁纸搬进备份——这是本项目的底线。
                // 有 ACF 的库是更强的异常信号（清单说这里有内容，目录却没了），单独点名。
                var acfPath = FindAcfPath(library, appId);
                skipped.Add(acfPath == null
                    ? $"{library}（没有本 AppID 的内容目录）"
                    : $"{library}（有 ACF 但没有本 AppID 的内容目录）");
                complete = false;
                log.Warn(acfPath == null
                    ? $"扫描工坊内容：{library} 下没有 AppID {appId} 的内容目录，本轮按「扫描不完整」处理。"
                    : $"扫描工坊内容：{library} 下有 ACF 却没有 AppID {appId} 的内容目录，本轮按「扫描不完整」处理。");
                continue;
            }

            try
            {
                var found = 0;
                foreach (var dir in Directory.EnumerateDirectories(contentDir))
                {
                    var name = Path.GetFileName(dir);
                    if (!uint.TryParse(name, out var id))
                        continue;

                    found++;
                    if (!result.ContainsKey(id))
                        result[id] = new WorkshopItem(id, dir, null);
                }

                // 目录在、但一张都没枚举到：这是正常状态（用户把订阅清空了，影子该被回收）。
                // v1.1.25 一度想用「ACF 里还列着条目」把它升级成"扫描不完整"（挂载点掉线 / 杀软隔离目录内容），
                // 但 ACF 的条目滞后于内容删除：Steam 删完内容时 ACF 往往还留着旧 id，
                // 于是每次正常删除都会永久关掉孤儿回收。真正的"看不见"已由下面三条覆盖：
                // 库目录缺失、FindContentDir 返回 null、枚举目录抛异常。这里只记一条日志。
                if (found == 0)
                    log.Info($"扫描工坊内容：{contentDir} 里没有订阅的壁纸。");
            }
            catch (Exception ex)
            {
                skipped.Add($"{contentDir}（{ex.Message}）");
                complete = false;
                log.Warn($"扫描工坊内容失败：{contentDir}：{ex.Message}");
            }
        }

        // v1.2.1：调用方可以传一个去重闸，同一组「读不到的库」不再每轮刷一条。
        // 不传（自检、一次性扫描）时保持原样：每次都如实写。
        // 这里不碰 warningGate.Reset()：本方法是「读不全」的兜底提示，读全时由调用方自己复位。
        if (!complete)
        {
            var message = $"本轮工坊扫描不完整，未读到的库：{string.Join("；", skipped)}。对账只会补建影子，不会回收孤儿影子。";
            if (warningGate == null || warningGate.ShouldLog(message, DateTime.UtcNow))
                log.Warn(message);
        }

        return new WorkshopScan(result.Values.OrderBy(x => x.Id).ToList(), complete, skipped);
    }
}
