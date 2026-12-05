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
    private readonly string _indexBackupPath;
    private readonly object _indexLock = new();
    private readonly Dictionary<uint, ShadowEntry> _index = new();
    private bool _indexDirty;
    private int _indexBatchDepth;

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
        _indexBackupPath = _indexPath + ".bak";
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

    /// <summary>
    /// 索引落盘批量化（PERF 阶段一合并计划第三步）：一次对账可能增删几十到上千条，
    /// 而每条都全量重写 index.json（1085 条约 270 KB / 1.5 ms）。批量作用域内只置脏标记，
    /// 作用域结束写一次；作用域外（事件路径的单条增删）行为不变，仍立即落盘。
    /// 代价：对账途中进程被强杀会丢掉本轮尚未落盘的条目——下次对账按磁盘反查会重建，
    /// 只是多一次硬链接，不会丢内容。
    /// </summary>
    public IDisposable BeginIndexBatch() => new IndexBatchScope(this);

    private void MarkIndexDirtyLocked()
    {
        if (_indexBatchDepth > 0)
        {
            _indexDirty = true;
            return;
        }

        SaveIndexLocked();
    }

    private void EndIndexBatch()
    {
        bool last;
        lock (_indexLock)
        {
            if (_indexBatchDepth > 0)
                _indexBatchDepth--;
            last = _indexBatchDepth == 0;
        }

        if (!last)
            return;

        lock (_indexLock)
        {
            if (!_indexDirty)
                return;
            _indexDirty = false;
            SaveIndexLocked();
        }
    }

    private sealed class IndexBatchScope : IDisposable
    {
        private ShadowStore? _owner;

        public IndexBatchScope(ShadowStore owner)
        {
            _owner = owner;
            lock (owner._indexLock)
                owner._indexBatchDepth++;
        }

        public void Dispose()
        {
            var owner = _owner;
            _owner = null;
            owner?.EndIndexBatch();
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

            // 同目录下的文件共用一个父目录，只在目录变化时 CreateDirectory：
            // 以前每个文件都调一次（实测已存在目录再次创建 0.0553 ms，冷启 18,498 次白花 1 秒）。
            string? lastParent = null;
            foreach (var file in EnumerateFilesSafe(source, ct))
            {
                ct.ThrowIfCancellationRequested();

                var relative = Path.GetRelativePath(source, file.FullName);
                var target = Path.Combine(temp, relative);
                var parent = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(parent) && !string.Equals(parent, lastParent, StringComparison.OrdinalIgnoreCase))
                {
                    Directory.CreateDirectory(parent);
                    lastParent = parent;
                }

                CreateLinkWithRetry(target, file.FullName);
                files++;
                try
                {
                    bytes += file.Length;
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
                MarkIndexDirtyLocked();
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
                    MarkIndexDirtyLocked();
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

    /// <summary>
    /// 目录里是否至少有一个普通文件：找到第一个就返回，不把整棵目录统计完。
    /// 「备份已存在」这类判断只关心有/没有，逐文件 stat 整个备份目录纯属浪费。
    /// </summary>
    public static bool HasAnyFile(string path, CancellationToken ct = default)
    {
        if (!Directory.Exists(path))
            return false;

        foreach (var item in EnumerateFilesSafe(path, ct))
        {
            _ = item;
            return true;
        }

        return false;
    }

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
                bytes += file.Length;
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

    /// <summary>
    /// 安全遍历文件，一次 stat 同时拿到“是否目录/重解析点”和文件长度。
    /// 以前用 File.GetAttributes(entry) 判类型、再 new FileInfo(file).Length 量长度，
    /// 每个文件打两次 stat（实测 0.0495 ms 一次，影子体检 18,498 个文件就是多花一倍）。
    /// </summary>
    private static IEnumerable<FileInfo> EnumerateFilesSafe(string root, CancellationToken ct)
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
                var info = new FileInfo(entry);
                FileAttributes attributes;
                try
                {
                    attributes = info.Attributes;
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
                    yield return info;
                }
            }
        }
    }

    private static void CopyDirectory(string source, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (var file in EnumerateFilesSafe(source, CancellationToken.None))
        {
            var relative = Path.GetRelativePath(source, file.FullName);
            var target = Path.Combine(dest, relative);
            var parent = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            File.Copy(file.FullName, target, overwrite: false);
        }
    }

    private void RemoveIndex(uint id)
    {
        lock (_indexLock)
        {
            if (_index.Remove(id))
                MarkIndexDirtyLocked();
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

            LoadEntries(list);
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

            // 优先回退到最近一次成功落盘的副本：索引一坏就当“全都没影子”，
            // 1085 张会全部重建（每张一次硬链接），代价远大于读一份 270 KB 的备份。
            TryLoadBackupIndex();
        }
    }

    private void TryLoadBackupIndex()
    {
        if (!File.Exists(_indexBackupPath))
            return;

        try
        {
            var list = JsonSerializer.Deserialize<List<ShadowEntry>>(PathUtil.ReadAllTextLimited(_indexBackupPath), JsonOptions);
            if (list == null || list.Count == 0)
                return;

            LoadEntries(list);
            _log.Warn($"影子索引已从备份 {Path.GetFileName(_indexBackupPath)} 恢复 {_index.Count} 条。");
        }
        catch (Exception ex)
        {
            _log.Warn($"影子索引备份也不可用，按空索引重建：{ex.Message}");
        }
    }

    private void LoadEntries(List<ShadowEntry> list)
    {
        foreach (var entry in list)
        {
            if (entry.Id != 0)
                _index[entry.Id] = entry;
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
            if (File.Exists(_indexPath))
            {
                // 顺手把上一份成功落盘的索引留成 .bak（rename，不复制内容），
                // 供 LoadIndex 在损坏时回退。
                try
                {
                    File.Replace(tmp, _indexPath, _indexBackupPath, ignoreMetadataErrors: true);
                    return;
                }
                catch (IOException)
                {
                    // 个别文件系统不支持 File.Replace，退回普通覆盖。
                }
                catch (PlatformNotSupportedException)
                {
                }
            }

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
