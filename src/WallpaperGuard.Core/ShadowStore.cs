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

/// <param name="Incomplete">
/// 影子没建成是因为源目录里有读不到的文件（或一个文件都没有），不是"没有源目录"。
/// 调用方必须按失败处理：这种影子既不能顶掉旧影子，更不能搬进备份根当成"已备份"（v1.1.25 审计 P1 #2）。
/// </param>
public sealed record BuildResult(bool Success, int FileCount, long TotalBytes, string? Error, bool Incomplete = false);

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

/// <summary>
/// 影子自愈的统计（v1.2.0）：按当前内容重建了几张、因内容读不到跳过几张、重建失败几张。
/// 「跳过」不是失败——内容读不到时影子原样保留，交给体检继续告警。
/// </summary>
public sealed record ShadowRepairResult(int Repaired, int SkippedNoContent, int Failed);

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

    /// <summary>
    /// 影子根的归属标记文件名。影子目录是我们唯一会自动 Move/Delete 的地方
    /// （孤儿回收会把整个目录搬进备份），所以必须能证明"这个目录是 WallpaperGuard 建的"，
    /// 否则用户把影子根指到别的有内容的目录时，里面的 12345 之类目录会被当成孤儿影子搬走。
    /// </summary>
    public const string ShadowMarkerName = ".wallpaperguard-shadow";

    private readonly bool _rootOwned;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public ShadowStore(AppConfig config, Logger log)
    {
        _config = config;
        _log = log;
        var existedBefore = Directory.Exists(_config.ShadowRoot);
        Directory.CreateDirectory(_config.ShadowRoot);
        _indexPath = Path.Combine(_config.ShadowRoot, "index.json");
        _indexBackupPath = _indexPath + ".bak";
        _rootOwned = EnsureOwnership(existedBefore);
        LoadIndex();
    }

    public string ShadowRoot => _config.ShadowRoot;

    /// <summary>影子根是否确认属于本程序（有标记文件，或空目录/新建目录已被打上标记）。</summary>
    public bool RootOwned => _rootOwned;

    public string ShadowItemPath(uint id) => Path.Combine(PathUtil.Long(_config.ShadowRoot), id.ToString());

    public bool HasShadow(uint id) => Directory.Exists(ShadowItemPath(id));

    public static string ShadowMarkerPath(string root) => Path.Combine(PathUtil.Long(root), ShadowMarkerName);

    /// <summary>
    /// 判定并（必要时）建立影子根的归属标记：
    /// <list type="bullet">
    /// <item>已有标记 → 认。</item>
    /// <item>目录不存在或为空 → 可以直接认领（写标记）。</item>
    /// <item>非空且**没有任何 uint 命名的子目录** → 只能是用户自己的目录，认领。</item>
    /// <item>非空且有 uint 命名的子目录、又没有标记 → 老版本影子根（v1.1.23 及之前不写标记）
    /// 与"用户指错的目录"在文件系统上无法区分，按老影子根认领并补写标记，否则升级后会把
    /// 现存的影子全判成"不属于本程序"而弃用（等价于放弃保护）。</item>
    /// </list>
    /// </summary>
    private bool EnsureOwnership(bool existedBefore)
    {
        try
        {
            var marker = ShadowMarkerPath(_config.ShadowRoot);
            if (File.Exists(marker))
                return true;

            if (!LooksLikeShadowRoot(existedBefore))
            {
                // 目录里已经有用户自己的东西，而且一点影子的痕迹都没有（没有 uint 命名的子目录、
                // 没有 index.json）：几乎肯定是路径填错了。此时不认领、不写标记，更不往里写东西，
                // 免得把用户的目录当影子根去搬文件。向导会提示用户改路径。
                _log.Error($"影子目录看起来不是 WallpaperGuard 建的（缺少标记且已有其他内容），已按「不属于本程序」处理：{_config.ShadowRoot}");
                return false;
            }

            WriteMarkerFile(marker, "WallpaperGuard 影子目录。此文件用于确认目录归属，删除后本程序会视情况重新认领。");
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn($"影子目录标记写入失败：{_config.ShadowRoot}：{ex.Message}");
            // 写不进去（只读卷、权限不足）时不因此停摆：影子照样建，只是少了归属证明。
            return true;
        }
    }

    /// <summary>
    /// 目录看起来是不是**老版本**（v1.1.23 及之前不写归属标记）留下的影子根：有 `index.json`/`.bak`，
    /// 或者有若干个 uint 命名的子目录。实例侧认领与 `SetupProbe` 的向导检查必须共用这一处判据，
    /// 否则会出现「向导把老影子根判成陌生目录弹修复窗、引擎却照旧认领」的自相矛盾。
    /// 读不了按"不是"处理（宁可让用户重新选一次路径，也不能误搬用户目录）。
    /// </summary>
    internal static bool LooksLikeLegacyShadowRoot(string path)
    {
        try
        {
            var longRoot = PathUtil.Long(path);
            var index = Path.Combine(longRoot, "index.json");
            if (File.Exists(index) || File.Exists(index + ".bak"))
                return true;

            foreach (var dir in Directory.EnumerateDirectories(longRoot))
            {
                if (uint.TryParse(Path.GetFileName(dir), out _))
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
    /// 目录里是否有"这是影子根"的痕迹：本程序新建的（之前不存在就由 CreateDirectory 建出来）、
    /// 有 index.json（v1.1.23 及之前都会写），或者已经有若干 uint 命名的子目录（老影子）。
    /// </summary>
    private bool LooksLikeShadowRoot(bool existedBefore)
    {
        if (!existedBefore)
            return true;

        try
        {
            if (LooksLikeLegacyShadowRoot(_config.ShadowRoot))
                return true;

            // 没有 index.json、也没有 uint 命名的子目录：一个条目都没有就是用户手工建的空目录，
            // 与「刚刚新建」等价，可以认领。少了这一条会出现「向导放行（空目录算合法）、
            // 引擎却判成别人的目录（RootOwned=false）」的自相矛盾，后果是孤儿回收被永久关掉。
            // 有文件或只有别的名字的子目录，说明里面已经是别人的东西，不认领。
            using var entries = Directory.EnumerateFileSystemEntries(PathUtil.Long(_config.ShadowRoot)).GetEnumerator();
            return !entries.MoveNext();
        }
        catch (Exception ex)
        {
            // 读不了就按"不是影子根"处理：宁可让用户重新选一次路径，也不能误搬用户目录。
            _log.Warn($"无法检查影子目录内容，按「不属于本程序」处理：{_config.ShadowRoot}：{ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 运行期补写归属标记（v1.2.2）。<see cref="EnsureOwnership"/> 只在构造时跑一次，
    /// 影子根要是在运行期被外部删掉重建（2026-12-12 事故：根被整根删掉 → 全量重建 1120 张），
    /// 标记就永久缺失了，卸载清理会以「没有归属标记」为由跳过删除，用户以为没卸干净。
    /// 返回 true 表示这次真的补写了。
    /// </summary>
    public bool RestoreMarker()
    {
        try
        {
            if (!Directory.Exists(PathUtil.Long(_config.ShadowRoot)))
                return false;

            var marker = ShadowMarkerPath(_config.ShadowRoot);
            if (File.Exists(marker))
                return false;

            WriteMarkerFile(marker, "WallpaperGuard 影子目录。此文件用于确认目录归属，删除后本程序会视情况重新认领。");
            _log.Info($"影子目录归属标记已补写：{_config.ShadowRoot}");
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn($"影子目录标记补写失败：{_config.ShadowRoot}：{ex.Message}");
            return false;
        }
    }

    /// <summary>写归属标记；已存在则不动（绝不覆盖用户/其他实例已写的内容）。</summary>
    public static void WriteMarkerFile(string markerPath, string content)
    {
        if (File.Exists(markerPath))
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(markerPath)!);
        }
        catch
        {
            // 目录创建失败交给下游写入报错。
        }

        File.WriteAllText(markerPath, content, System.Text.Encoding.UTF8);
    }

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

    /// <summary>
    /// 清理历史残留的临时目录：影子根的 <c>.{id}.building-*</c>（建影子途中崩溃）与
    /// 备份根的 <c>.{id}.copying-*</c>（跨卷复制途中崩溃）。这些目录里的文件都是硬链接或
    /// 复制品，删掉不损失任何内容；长期留着只会占空间并被用户误认为正常备份。
    /// </summary>
    public void CleanupStaleTemporaries(CancellationToken ct = default)
    {
        CleanupStaleTemporaries(_config.ShadowRoot, ".building-", ct);
    }

    /// <summary>清理任意根目录下带指定中缀的临时目录（备份根的 <c>.copying-</c> 由引擎调用）。</summary>
    public void CleanupStaleTemporaries(string root, string marker, CancellationToken ct)
    {
        if (!Directory.Exists(root))
            return;

        var removed = 0;
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(PathUtil.Long(root), "*" + marker + "*", SearchOption.TopDirectoryOnly))
            {
                ct.ThrowIfCancellationRequested();
                var name = Path.GetFileName(dir);
                if (!name.StartsWith('.') || !name.Contains(marker, StringComparison.Ordinal))
                    continue;

                TryDeleteDirectory(dir);
                removed++;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Warn($"清理残留临时目录失败：{root}：{ex.Message}");
        }

        if (removed > 0)
            _log.Info($"已清理 {removed} 个残留临时目录：{root}");
    }

    public List<uint> ShadowIds()
    {
        var result = new List<uint>();
        if (!Directory.Exists(_config.ShadowRoot))
            return result;

        foreach (var dir in Directory.EnumerateDirectories(PathUtil.Long(_config.ShadowRoot)))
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

        // 临时目录必须与 final 用同一个（长路径）前缀：Directory.Move 要求两端根路径字符串一致，
        // final 走 PathUtil.Long 后 \?D:... 与 D:... 会被判成"跨卷"而抛异常（v1.1.24）。
        var temp = Path.Combine(PathUtil.Long(_config.ShadowRoot), $".{id}.building-{Guid.NewGuid():N}");
        var files = 0;
        long bytes = 0;

        try
        {
            Directory.CreateDirectory(temp);

            // 同目录下的文件共用一个父目录，只在目录变化时 CreateDirectory：
            // 以前每个文件都调一次（实测已存在目录再次创建 0.0553 ms，冷启 18,498 次白花 1 秒）。
            string? lastParent = null;
            var skipped = 0;
            foreach (var file in EnumerateFilesSafe(source, ct, (path, ex) =>
                     {
                         skipped++;
                         _log.Warn($"建影子时跳过不可读路径：{id}：{path}：{ex.Message}");
                     }))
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

            // v1.1.25 审计 P1 #2：不完整的影子绝不能当成功。
            // 以前只记一条 WARN 就继续往下走，结果是：残缺影子（甚至 0 个文件）顶掉了旧影子，
            // 之后内容消失时又把这份残缺品搬进备份根并报「壁纸已备份」——
            // 而备份根「绝不覆盖已存在目录」，这张壁纸从此永远只剩那残缺的一份。
            // 现在：临时目录直接删掉、旧影子原封不动、按失败返回（Incomplete=true 让调用方区分成因）。
            var incompleteReason = skipped > 0
                ? $"影子不完整：{files} 个文件已链接，{skipped} 个路径不可读"
                : files == 0
                    ? "影子不完整：源目录里没有可链接的文件"
                    : null;

            if (incompleteReason != null)
            {
                TryDeleteDirectory(temp);
                _log.Warn($"{incompleteReason}（{id}，源目录 {source}）。本次不替换现有影子，也不算成功；内容仍在，下次对账会重试。");
                return new BuildResult(false, files, bytes, incompleteReason, true);
            }

            // 替换旧影子时绝不"先删后改名"：删完再崩就没有影子也没有内容了。
            // 先把旧目录改名成 .old-<guid>（同一卷内 rename 是原子的），再改名新目录，最后才删旧的。
            if (Directory.Exists(final))
            {
                var old = Path.Combine(PathUtil.Long(_config.ShadowRoot), $".{id}.old-{Guid.NewGuid():N}");
                Directory.Move(final, old);
                try
                {
                    Directory.Move(temp, final);
                }
                catch
                {
                    // 新目录没换上去：把旧影子改回来，保证"至少还有一份"。
                    try
                    {
                        if (!Directory.Exists(final))
                            Directory.Move(old, final);
                    }
                    catch
                    {
                        // 回滚也失败时保留 .old- 目录（启动清理不会删它，因为名字不是 .building-）。
                    }

                    throw;
                }

                TryDeleteDirectory(old);
            }
            else
            {
                Directory.Move(temp, final);
            }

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
            return new BuildResult(true, files, bytes, null, false);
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
        // 对外的 destPath 用普通路径（会显示在界面与日志里），文件操作用长路径：
        // Directory.Move 要求两端根路径字符串完全一致，混用 \? 前缀会被判成"跨卷"而失败。
        destPath = Path.Combine(destRoot, id.ToString());
        var destFull = Path.Combine(PathUtil.Long(destRoot), id.ToString());
        var shadow = ShadowItemPath(id);

        if (!Directory.Exists(shadow))
            return BackupOutcome.ShadowMissing;

        if (Directory.Exists(destFull))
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
                Directory.Move(shadow, destFull);
                RemoveIndex(id);
                _log.Info($"影子已移动到备份：{id} -> {destPath}");
                return BackupOutcome.Moved;
            }
            catch (Exception ex)
            {
                if (Directory.Exists(destFull))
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

        var temp = Path.Combine(PathUtil.Long(destRoot), $".{id}.copying-{Guid.NewGuid():N}");
        try
        {
            CopyDirectory(shadow, temp);
            var sourceMeasure = MeasureDirectory(shadow);
            var tempMeasure = MeasureDirectory(temp);

            if (sourceMeasure.Files != tempMeasure.Files || sourceMeasure.Bytes != tempMeasure.Bytes)
                throw new IOException($"复制校验失败：源 {sourceMeasure.Files} 文件/{sourceMeasure.Bytes} 字节，目标 {tempMeasure.Files} 文件/{tempMeasure.Bytes} 字节");

            if (Directory.Exists(destFull))
            {
                TryDeleteDirectory(temp);
                return BackupOutcome.DestinationExists;
            }

            Directory.Move(temp, destFull);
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
            // 必须相等而不是 >=：备份目录里"多出文件"说明这不是我们那份完整的备份
            // （可能是别的同名目录、或上次复制被中途打断），此时删影子等于丢掉唯一干净的副本。
            return destMeasure.Files == sourceMeasure.Files && destMeasure.Bytes == sourceMeasure.Bytes;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 影子体检：把 index.json 里记的文件数/字节数与目录实测值对一遍。
    /// 本身只读；把 <paramref name="mismatchedIds"/> 传进来时会收集"文件数/字节数不符"的 id，
    /// 交给 <see cref="RepairMismatchedShadows"/> 自愈重建（v1.2.0）。缺失/无记录仍只报告、不修。
    /// </summary>
    public ShadowHealth InspectHealth(CancellationToken ct = default, ICollection<uint>? mismatchedIds = null)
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
            {
                healthy++;
            }
            else
            {
                mismatched++;
                mismatchedIds?.Add(entry.Id);
            }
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

    /// <summary>
    /// 影子自愈：把"索引与磁盘不符"的影子按当前内容重建一遍（v1.2.0）。
    /// 只处理"不符"——内容目录是唯一真相来源，按它重建不会丢任何数据；
    /// 内容目录读不到（作品真没了、库暂时离线）时原样跳过，影子与索引都不动，留给体检继续告警。
    /// 调用方负责串行（引擎在 _reconcileGate 内调用），本方法自身不加锁。
    /// </summary>
    public ShadowRepairResult RepairMismatchedShadows(
        IReadOnlyCollection<uint> ids,
        Func<uint, string?> findContent,
        Func<uint, string?> getAcfTime,
        CancellationToken ct = default)
    {
        var repaired = 0;
        var skipped = 0;
        var failed = 0;

        using var batch = BeginIndexBatch();
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();

            string? contentPath;
            try
            {
                contentPath = findContent(id);
            }
            catch (Exception ex)
            {
                _log.Warn($"影子自愈：查找 {id} 的内容目录失败：{ex.Message}");
                failed++;
                continue;
            }

            if (contentPath == null)
            {
                _log.Warn($"影子自愈跳过：{id} 的内容目录不存在，影子与索引原样保留。");
                skipped++;
                continue;
            }

            var build = Build(id, contentPath, getAcfTime(id), ct);
            if (!build.Success)
            {
                _log.Warn($"影子自愈失败：{id}：{build.Error}；原影子与索引保留。");
                failed++;
                continue;
            }

            repaired++;
        }

        return new ShadowRepairResult(repaired, skipped, failed);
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
    private static IEnumerable<FileInfo> EnumerateFilesSafe(
        string root,
        CancellationToken ct,
        Action<string, Exception>? onSkip = null)
    {
        var stack = new Stack<string>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = stack.Pop();

            List<string> entries;
            try
            {
                // 必须先物化：Directory.EnumerateFileSystemEntries 是延迟枚举，
                // 把异常推迟到 foreach 里抛时，外层的 try 已经出了作用域。
                entries = Directory.EnumerateFileSystemEntries(dir).ToList();
            }
            catch (Exception ex)
            {
                // 以前这里静默 continue，整棵子目录的文件既不进影子也不进备份，
                // 而调用方以为"建完了"。现在把跳过原因交给调用方记录。
                onSkip?.Invoke(dir, ex);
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
                catch (Exception ex)
                {
                    onSkip?.Invoke(entry, ex);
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
