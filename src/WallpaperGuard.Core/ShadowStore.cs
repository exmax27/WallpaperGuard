using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace WallpaperGuard.Core;

public sealed class ShadowEntry
{
    public uint Id { get; set; }
    public string ContentPath { get; set; } = "";
    public string? TimeUpdated { get; set; }
    public DateTime BuiltUtc { get; set; }
    public int FileCount { get; set; }
    public long TotalBytes { get; set; }
}

public sealed record BuildResult(bool Success, int FileCount, long TotalBytes, string? Error);

public enum BackupOutcome
{
    Moved,
    Copied,
    DestinationExists,
    ShadowMissing,
    Failed,
    /// <summary>备份目录所在卷剩余空间不够复制这张壁纸；影子原样保留，什么都没写。</summary>
    NotEnoughSpace
}

/// <summary>影子目录的体检结果：索引里记的与实际文件对不对得上。</summary>
public sealed record ShadowHealth(
    int Indexed,
    int Healthy,
    int Mismatched,
    int Missing,
    int Untracked)
{
    public bool Clean => Mismatched == 0 && Missing == 0 && Untracked == 0;

    public int Problems => Mismatched + Missing + Untracked;
}

public sealed class ShadowStore
{
    private readonly AppConfig _config;
    private readonly Logger _log;
    private readonly string _indexPath;
    private readonly object _indexLock = new();
    private readonly Dictionary<uint, ShadowEntry> _index = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public ShadowStore(AppConfig config, Logger log)
    {
        _config = config;
        _log = log;
        Directory.CreateDirectory(_config.ShadowRoot);
        _indexPath = Path.Combine(_config.ShadowRoot, "index.json");
        LoadIndex();
    }

    public string ShadowRoot => _config.ShadowRoot;

    public string ShadowItemPath(uint id) => Path.Combine(_config.ShadowRoot, id.ToString());

    public bool HasShadow(uint id) => Directory.Exists(ShadowItemPath(id));

    public ShadowEntry? GetEntry(uint id)
    {
        lock (_indexLock)
            return _index.TryGetValue(id, out var entry) ? entry : null;
    }

    /// <summary>
    /// 索引里的影子张数（O(1)）。用于状态刷新——以前每次 UpdateStatus 都调 ShadowIds()
    /// 枚举影子根并排序，而 UpdateStatus 有 21 个调用点（阶段一高危 #3）。
    /// 索引在每次 Build/Remove/Backup 时同步更新，与磁盘的偏差由 InspectHealth 兜底报告。
    /// </summary>
    public int IndexedCount
    {
        get
        {
            lock (_indexLock)
                return _index.Count;
        }
    }

    public List<uint> ShadowIds()
    {
        var result = new List<uint>();
        if (!Directory.Exists(_config.ShadowRoot))
            return result;

        foreach (var dir in Directory.EnumerateDirectories(_config.ShadowRoot))
        {
            if (uint.TryParse(Path.GetFileName(dir), out var id))
                result.Add(id);
        }

        result.Sort();
        return result;
    }

    public BuildResult Build(uint id, string contentPath, string? timeUpdated, CancellationToken ct)
    {
        var source = PathUtil.Normalize(contentPath);
        var final = ShadowItemPath(id);

        if (!Directory.Exists(source))
            return new BuildResult(false, 0, 0, "源目录不存在");

        if (!PathUtil.SameVolume(source, _config.ShadowRoot))
            return new BuildResult(false, 0, 0, "影子目录与源目录不在同一磁盘卷");

        var temp = Path.Combine(_config.ShadowRoot, $".{id}.building-{Guid.NewGuid():N}");
        var files = 0;
        long bytes = 0;

        try
        {
            Directory.CreateDirectory(temp);

            foreach (var file in EnumerateFilesSafe(source, ct))
            {
                ct.ThrowIfCancellationRequested();

                var relative = Path.GetRelativePath(source, file);
                var target = Path.Combine(temp, relative);
                var parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                CreateLinkWithRetry(target, file);
                files++;
                try
                {
                    bytes += new FileInfo(file).Length;
                }
                catch
                {
                    // 文件在链接后消失时，长度统计失败不影响链接本身。
                }
            }

            ct.ThrowIfCancellationRequested();

            if (Directory.Exists(final))
                Directory.Delete(final, true);
            Directory.Move(temp, final);

            var entry = new ShadowEntry
            {
                Id = id,
                ContentPath = source,
                TimeUpdated = timeUpdated,
                BuiltUtc = DateTime.UtcNow,
                FileCount = files,
                TotalBytes = bytes
            };

            lock (_indexLock)
            {
                _index[id] = entry;
                SaveIndexLocked();
            }

            _log.Info($"影子建立完成：{id}，{files} 个文件，{FormatBytes(bytes)}");
            return new BuildResult(true, files, bytes, null);
        }
        catch (Exception ex)
        {
            TryDeleteDirectory(temp);
            _log.Warn($"影子建立失败：{id}：{ex.Message}");
            return new BuildResult(false, files, bytes, ex.Message);
        }
    }

    public bool Remove(uint id)
    {
        var path = ShadowItemPath(id);
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);

            lock (_indexLock)
            {
                if (_index.Remove(id))
                    SaveIndexLocked();
            }

            _log.Info($"影子已清理：{id}");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error($"影子清理失败：{id}", ex);
            return false;
        }
    }

    public BackupOutcome Backup(
        uint id,
        string destRoot,
        out string destPath,
        out string? error,
        bool forceCopy = false,
        Func<string, DiskSpace?>? probe = null)
    {
        error = null;
        destPath = Path.Combine(destRoot, id.ToString());
        var shadow = ShadowItemPath(id);

        if (!Directory.Exists(shadow))
            return BackupOutcome.ShadowMissing;

        if (Directory.Exists(destPath))
            return BackupOutcome.DestinationExists;

        try
        {
            Directory.CreateDirectory(destRoot);
        }
        catch (Exception ex)
        {
            error = $"无法创建备份目录：{ex.Message}";
            return BackupOutcome.Failed;
        }

        if (!forceCopy && PathUtil.SameVolume(shadow, destRoot))
        {
            try
            {
                Directory.Move(shadow, destPath);
                RemoveIndex(id);
                _log.Info($"影子已移动到备份：{id} -> {destPath}");
                return BackupOutcome.Moved;
            }
            catch (Exception ex)
            {
                if (Directory.Exists(destPath))
                    return BackupOutcome.DestinationExists;

                _log.Warn($"直接移动备份失败，改为复制：{id}：{ex.Message}");
            }
        }

        // 跨卷复制会真实占用目标卷空间：先量一下这张壁纸，再挡一次空间不足。
        // 同卷 Move 在上面已经返回了，所以这里只可能是复制（或 Move 失败回退到复制）。
        Func<string, DiskSpace?> probeFn = probe ?? (path => DiskSpaceProbe.Check(path));
        var needed = MeasureDirectory(shadow).Bytes;
        if (probeFn(destRoot) is { } disk && !DiskSpaceProbe.HasRoom(disk.FreeBytes, needed))
        {
            error = string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"备份目录所在磁盘剩余空间不足：需要 {FormatBytes(needed)}，只剩 {FormatBytes(disk.FreeBytes)}");
            _log.Warn($"备份空间不足，已保留影子：{id}：{error}");
            return BackupOutcome.NotEnoughSpace;
        }

        var temp = Path.Combine(destRoot, $".{id}.copying-{Guid.NewGuid():N}");
        try
        {
            CopyDirectory(shadow, temp);
            var sourceMeasure = MeasureDirectory(shadow);
            var tempMeasure = MeasureDirectory(temp);

            if (sourceMeasure.Files != tempMeasure.Files || sourceMeasure.Bytes != tempMeasure.Bytes)
                throw new IOException($"复制校验失败：源 {sourceMeasure.Files} 文件/{sourceMeasure.Bytes} 字节，目标 {tempMeasure.Files} 文件/{tempMeasure.Bytes} 字节");

            if (Directory.Exists(destPath))
            {
                TryDeleteDirectory(temp);
                return BackupOutcome.DestinationExists;
            }

            Directory.Move(temp, destPath);
            TryDeleteDirectory(shadow);
            RemoveIndex(id);
            _log.Info($"影子已复制到备份：{id} -> {destPath}");
            return BackupOutcome.Copied;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            TryDeleteDirectory(temp);
            _log.Error($"备份失败：{id}", ex);
            return BackupOutcome.Failed;
        }
    }

    public bool IsDestinationComplete(uint id, string destPath)
    {
        var shadow = ShadowItemPath(id);
        if (!Directory.Exists(shadow) || !Directory.Exists(destPath))
            return false;

        try
        {
            var sourceMeasure = MeasureDirectory(shadow);
            var destMeasure = MeasureDirectory(destPath);
            return destMeasure.Files >= sourceMeasure.Files && destMeasure.Bytes >= sourceMeasure.Bytes;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 影子体检：把 index.json 里记的文件数/字节数与目录实测值对一遍。
    /// 只读，不修不删——真出问题由用户在备份目录里自行确认，避免误删唯一的副本。
    /// </summary>
    public ShadowHealth InspectHealth(CancellationToken ct = default)
    {
        var healthy = 0;
        var mismatched = 0;
        var missing = 0;
        var untracked = 0;

        List<ShadowEntry> entries;
        lock (_indexLock)
            entries = _index.Values.ToList();

        var indexed = entries.Count;

        // 先按索引查：目录没了算 missing，文件数/字节数对不上算 mismatched。
        var tracked = new HashSet<uint>();
        foreach (var entry in entries)
        {
            ct.ThrowIfCancellationRequested();
            tracked.Add(entry.Id);

            var dir = ShadowItemPath(entry.Id);
            if (!Directory.Exists(dir))
            {
                missing++;
                continue;
            }

            var (files, bytes) = MeasureTree(dir, ct);
            if (files == entry.FileCount && bytes == entry.TotalBytes)
                healthy++;
            else
                mismatched++;
        }

        // 再按磁盘查：目录在、索引里没有，说明 index.json 被删过或上次写入中断。
        foreach (var id in ShadowIds())
        {
            ct.ThrowIfCancellationRequested();
            if (!tracked.Contains(id))
                untracked++;
        }

        return new ShadowHealth(indexed, healthy, mismatched, missing, untracked);
    }

    public (int Files, long Bytes) MeasureDirectory(string path) => MeasureTree(path);

    /// <summary>只读统计目录内的文件数与字节数；静态版本供备份容量统计复用同一套安全遍历。</summary>
    public static (int Files, long Bytes) MeasureTree(string path, CancellationToken ct = default)
    {
        var files = 0;
        long bytes = 0;
        if (!Directory.Exists(path))
            return (0, 0);

        foreach (var file in EnumerateFilesSafe(path, ct))
        {
            files++;
            try
            {
                bytes += new FileInfo(file).Length;
            }
            catch
            {
                // 忽略瞬时消失。
            }
        }

        return (files, bytes);
    }

    private static void CreateLinkWithRetry(string target, string source)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            if (NativeMethods.CreateHardLink(PathUtil.Long(target), PathUtil.Long(source), IntPtr.Zero))
                return;

            var error = Marshal.GetLastWin32Error();
            if (attempt < 3 && (error == 32 || error == 33 || error == 5))
            {
                Thread.Sleep(100 * attempt);
                continue;
            }

            throw new Win32Exception(error, $"创建硬链接失败（Win32 {error}：{new Win32Exception(error).Message}）：{source} -> {target}");
        }
    }

    private static IEnumerable<string> EnumerateFilesSafe(string root, CancellationToken ct)
    {
        var stack = new Stack<string>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = stack.Pop();

            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(dir);
            }
            catch
            {
                continue;
            }

            foreach (var entry in entries)
            {
                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(entry);
                }
                catch
                {
                    continue;
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    if ((attributes & FileAttributes.ReparsePoint) == 0)
                        stack.Push(entry);
                }
                else if ((attributes & FileAttributes.ReparsePoint) == 0)
                {
                    yield return entry;
                }
            }
        }
    }

    private static void CopyDirectory(string source, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (var file in EnumerateFilesSafe(source, CancellationToken.None))
        {
            var relative = Path.GetRelativePath(source, file);
            var target = Path.Combine(dest, relative);
            var parent = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            File.Copy(file, target, overwrite: false);
        }
    }

    private void RemoveIndex(uint id)
    {
        lock (_indexLock)
        {
            if (_index.Remove(id))
                SaveIndexLocked();
        }
    }

    private void LoadIndex()
    {
        if (!File.Exists(_indexPath))
            return;

        try
        {
            var list = JsonSerializer.Deserialize<List<ShadowEntry>>(PathUtil.ReadAllTextLimited(_indexPath), JsonOptions);
            if (list == null)
                return;

            foreach (var entry in list)
            {
                if (entry.Id != 0)
                    _index[entry.Id] = entry;
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"影子索引损坏，将重建：{ex.Message}");
            try
            {
                File.Move(_indexPath, _indexPath + $".bad-{DateTime.Now:yyyyMMddHHmmss}", true);
            }
            catch
            {
                // 索引只用于优化刷新判断，损坏不阻断保护。
            }
        }
    }

    private void SaveIndexLocked()
    {
        try
        {
            var list = _index.Values.OrderBy(x => x.Id).ToList();
            var json = JsonSerializer.Serialize(list, JsonOptions);
            var tmp = _indexPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _indexPath, true);
        }
        catch (Exception ex)
        {
            _log.Warn($"影子索引保存失败：{ex.Message}");
        }
    }

    private void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // 清理失败不影响主流程；残留临时目录会被下次对账忽略。
        }
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }
}
