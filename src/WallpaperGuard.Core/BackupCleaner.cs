using System.Globalization;
using System.Text;

namespace WallpaperGuard.Core;

/// <summary>备份目录里的一张备份：作品 id、目录、占用与最后修改时间。</summary>
public sealed record BackupItem(uint Id, string Path, int Files, long Bytes, DateTime ModifiedUtc);

/// <summary>
/// 一次清理的实测结果。<see cref="Recycled"/> 是确认已从磁盘消失的（演练模式下是“将被清理”的），
/// <see cref="Skipped"/> 是请求了但本来就不存在或不是合法备份目录的，<see cref="Failed"/> 是删不掉的。
/// </summary>
public sealed record CleanupResult(
    int Requested,
    IReadOnlyList<uint> Recycled,
    IReadOnlyList<uint> Skipped,
    IReadOnlyList<uint> Failed,
    long Bytes,
    bool Aborted,
    bool DryRun,
    string? Error)
{
    public static CleanupResult Empty { get; } =
        new(0, Array.Empty<uint>(), Array.Empty<uint>(), Array.Empty<uint>(), 0, false, false, null);

    /// <summary>全部按预期处理完（演练模式也算成功）。</summary>
    public bool Ok => !Aborted && Failed.Count == 0;
}

/// <summary>移入回收站的结果；失败时 <see cref="Error"/> 给用户看。</summary>
public sealed record RecycleResult(bool Ok, bool Aborted, string Error);

/// <summary>
/// 把路径送进回收站的可替换实现。**任何实现都不允许永久删除**：
/// 数据安全优先，用户必须能自己从回收站还原。
/// </summary>
public interface IRecycler
{
    RecycleResult Recycle(IReadOnlyList<string> paths);
}

/// <summary>
/// 走 Windows shell 的回收站（SHFileOperationW + FOF_ALLOWUNDO）。
/// <para>
/// v1.1.13 起不只是"调用并相信返回值"：删除前先确认目标卷的回收站**可查询**，查不到就一张都不动
/// （宁可清不掉，也不能在回收站不可用时把文件永久删掉）；删除后再实测回收站条目数有没有真的增加，
/// 没增加就如实报错，而不是报告成功。这条与"完整性靠实测，不信 bool 返回值"是同一条不变量。
/// </para>
/// </summary>
public sealed class ShellRecycler : IRecycler
{
    public static ShellRecycler Instance { get; } = new();

    private readonly Func<string, long?> _binProbe;

    public ShellRecycler()
        : this(NativeMethods.QueryRecycleBinItems)
    {
    }

    /// <summary>自检用的测试缝：可以注入假的回收站条目读数（null 表示读不到）。</summary>
    public ShellRecycler(Func<string, long?> binProbe)
    {
        _binProbe = binProbe ?? throw new ArgumentNullException(nameof(binProbe));
    }

    public RecycleResult Recycle(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
            return new RecycleResult(true, false, string.Empty);

        // 第一步：动任何文件之前，先确认每个目标卷的回收站读得到。
        // 读不到（被组策略关掉、卷不支持回收站）时**一个字节都不删**——删除不可逆，不能在
        // "可能会变成永久删除"的前提下继续。
        var volumes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var volume = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(volume))
                return new RecycleResult(false, false, "无法确定备份所在的磁盘，没有删除任何备份：" + path);

            if (volumes.ContainsKey(volume))
                continue;

            var items = _binProbe(volume);
            if (items == null)
                return new RecycleResult(
                    false,
                    false,
                    $"读不到磁盘 {volume} 的回收站，为安全起见没有删除任何备份（如果这张盘关闭了回收站，请在系统设置里打开后重试）。");

            volumes[volume] = items.Value;
        }

        // 按卷分批调用：SHFileOperation 是非事务 API，一次传多卷时只要最后一卷失败就返回
        // 错误码，前几卷其实已经删掉了，调用方却会把整批都当失败（备份"还在"的错觉）。
        // 分批后每卷的结果互不影响，实测判定也按卷独立。
        // 中断（用户点取消）时不再立刻返回：先把已经动过的目录记下来，增长校验跳过——
        // 取消不等于"可能被永久删除"，不该报成回收站异常。
        var aborted = false;
        var attempted = new List<string>();

        foreach (var path in paths)
        {
            var volume = Path.GetPathRoot(path) ?? string.Empty;
            attempted.Add(path);

            // SHFileOperation 不认 \\?\ 前缀，也不接受超过 MAX_PATH 的路径；
            // 调用方必须传普通绝对路径，失败也只报错，绝不改成永久删除。
            var op = new NativeMethods.SHFileOpStruct
            {
                wFunc = NativeMethods.FoDelete,
                pFrom = path + "\0\0",
                fFlags = NativeMethods.FofAllowUndo
                         | NativeMethods.FofNoConfirmation
                         | NativeMethods.FofNoConfirmMkDir
                         | NativeMethods.FofSilent
                         | NativeMethods.FofNoErrorUi
                         | NativeMethods.FofWantNukeWarning
            };

            int code;
            try
            {
                code = NativeMethods.SHFileOperation(ref op);
            }
            catch (Exception ex)
            {
                return new RecycleResult(false, false, "调用回收站失败：" + ex.Message);
            }

            if (op.fAnyOperationsAborted)
            {
                aborted = true;
                break;
            }

            if (code != 0)
                return new RecycleResult(false, false, $"Windows 回收站操作失败（代码 {code}，磁盘 {volume}）");
        }

        if (aborted)
        {
            // 取消也要看住"可能已被永久删除"：只对真正交给 shell 过的卷复查，
            // 且只有确有目录从盘上消失时才值得判——否则取消本身就会让条目数不变（误报）。
            if (attempted.Exists(p => !Directory.Exists(PathUtil.Long(p))))
            {
                var attemptedVolumes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                foreach (var path in attempted)
                {
                    var volume = Path.GetPathRoot(path);
                    if (volume != null && volumes.TryGetValue(volume, out var count))
                        attemptedVolumes[volume] = count;
                }

                var suspicious = VolumesWithoutGrowth(attemptedVolumes, _binProbe);
                if (suspicious.Count > 0)
                {
                    return new RecycleResult(
                        false,
                        true,
                        $"已取消；但实测磁盘 {string.Join("、", suspicious)} 的回收站条目没有增加，" +
                        "已消失的备份可能已被永久删除、无法还原。请立刻检查回收站。");
                }
            }

            return new RecycleResult(false, true, "已取消");
        }

        // 第二步：shell 说成功不算数，实测回收站条目有没有真的变多。
        // 这一步是 v1.1.13 的保险：实测到过"返回 0、文件消失、回收站却没多条目"的组合，
        // 那等于永久删除——绝不能在那种情况下对用户说"已移入回收站，可还原"。
        var notRecycled = VolumesWithoutGrowth(volumes, _binProbe);
        if (notRecycled.Count > 0)
        {
            return new RecycleResult(
                false,
                false,
                $"Windows 报告删除成功，但实测磁盘 {string.Join("、", notRecycled)} 的回收站条目没有增加，" +
                "这些备份可能已被永久删除、无法还原。请立刻检查回收站。");
        }

        return new RecycleResult(true, false, string.Empty);
    }

    /// <summary>
    /// 删除后实测：返回"回收站条目没有真的变多"的卷。
    /// 抽成纯函数是为了能在自检里验判定逻辑本身，而不必在测试机上真的删东西。
    /// </summary>
    /// <param name="before">删除前的每卷条目数。</param>
    /// <param name="binProbe">读当前条目数；返回 null 表示读不到。</param>
    public static IReadOnlyList<string> VolumesWithoutGrowth(
        IReadOnlyDictionary<string, long> before,
        Func<string, long?> binProbe)
    {
        var bad = new List<string>();
        foreach (var (volume, count) in before)
        {
            var after = binProbe(volume);
            if (after == null || after.Value <= count)
                bad.Add(volume);
        }

        return bad;
    }
}

/// <summary>
/// 备份目录的清理：只读列举 + 把选中的备份移入回收站。
/// 安全边界：只接受 <c>backupRoot</c> 下名字能 <see cref="uint.TryParse"/> 的直接子目录，
/// 不跟随重解析点，删除后逐目录实测确认真没了（不信 shell 的返回值）。
/// </summary>
public static class BackupCleaner
{
    /// <summary>列出可清理的备份，按最后修改时间从新到旧。</summary>
    public static List<BackupItem> List(string backupRoot, CancellationToken ct = default)
    {
        var items = new List<BackupItem>();
        if (string.IsNullOrWhiteSpace(backupRoot) || !Directory.Exists(backupRoot))
            return items;

        // 备份根被手改成卷根（D:\ 或 \\server\share）时，根下 2024 / 123 这类数字目录都会被当成备份，
        // 清一下就可能是用户自己的数据。直接不列、不处理。
        if (IsVolumeRoot(backupRoot))
            return items;

        List<string> dirs;
        try
        {
            // 物化，避免延迟枚举把异常抛到 foreach 里（那时已不在 catch 作用域）。
            dirs = Directory.EnumerateDirectories(PathUtil.Long(backupRoot)).ToList();
        }
        catch
        {
            return items;
        }

        foreach (var dir in dirs)
        {
            ct.ThrowIfCancellationRequested();
            if (!uint.TryParse(Path.GetFileName(dir), out var id))
                continue;

            try
            {
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                    continue;
            }
            catch
            {
                continue;
            }

            var (files, bytes) = ShadowStore.MeasureTree(dir, ct);
            DateTime modifiedUtc;
            try
            {
                modifiedUtc = Directory.GetLastWriteTimeUtc(dir);
            }
            catch
            {
                modifiedUtc = DateTime.MinValue;
            }

            items.Add(new BackupItem(id, dir, files, bytes, modifiedUtc));
        }

        items.Sort((a, b) => b.ModifiedUtc.CompareTo(a.ModifiedUtc));
        return items;
    }

    /// <summary>
    /// 去掉 \\?\ 长路径前缀，还原成 shell 认得的普通绝对路径；
    /// UNC 形式 \\?\UNC\server\share 要还原成 \\server\share。
    /// </summary>
    private static string StripLongPrefix(string path)
    {
        if (path.StartsWith(@"\\?\UNC\", StringComparison.Ordinal))
            return @"\\" + path.Substring(8);

        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
            return path.Substring(4);

        return path;
    }

    /// <summary>
    /// 是不是卷根（<c>D:\</c> 或 <c>\\server\share</c>）：去掉尾部分隔符后与自身卷根相同。
    /// 这种根下所有数字名目录都会被当成备份，清一下就可能删掉用户自己的数据，一律不处理。
    /// </summary>
    private static bool IsVolumeRoot(string path)
    {
        try
        {
            var full = StripLongPrefix(path.Trim());
            var volumeRoot = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(volumeRoot))
                return false;

            return string.Equals(
                Path.TrimEndingDirectorySeparator(full),
                Path.TrimEndingDirectorySeparator(volumeRoot),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 把指定作品的备份移入回收站。演练模式只统计不删除；
    /// 回收站操作失败时原样保留，返回失败原因。
    /// </summary>
    public static CleanupResult Recycle(
        string backupRoot,
        IEnumerable<uint> ids,
        IRecycler recycler,
        Logger? log = null,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        var requested = new List<uint>();
        foreach (var id in ids)
        {
            if (!requested.Contains(id))
                requested.Add(id);
        }

        if (requested.Count == 0)
            return CleanupResult.Empty;

        string root;
        try
        {
            // SHQueryRecycleBin / SHFileOperation 都不认 \\?\ 前缀，统一还原成普通绝对路径再做卷根探测；
            // 内部遍历仍然用 PathUtil.Long 现拼。
            root = StripLongPrefix(PathUtil.Normalize(backupRoot));
        }
        catch (Exception ex)
        {
            return new CleanupResult(requested.Count, Array.Empty<uint>(), Array.Empty<uint>(), requested.ToArray(), 0, false, dryRun,
                "备份目录路径无效：" + ex.Message);
        }

        // 卷根下任何数字名目录都会被当成备份，用户手改 config.json 写个 D:\ 就等于把整盘暴露给清理窗口。
        // 直接拒绝，一个都不删。
        if (IsVolumeRoot(root))
        {
            log?.Warn($"备份目录是磁盘根目录 {root}，为安全起见不处理。");
            return new CleanupResult(requested.Count, Array.Empty<uint>(), Array.Empty<uint>(), requested.ToArray(), 0, false, dryRun,
                "备份目录是磁盘根目录，为安全起见不处理");
        }

        var skipped = new List<uint>();
        var targets = new List<(uint Id, string Path, long Bytes)>();
        long bytes = 0;

        foreach (var id in requested)
        {
            ct.ThrowIfCancellationRequested();
            var name = id.ToString(CultureInfo.InvariantCulture);
            var path = Path.Combine(root, name);

            // 双重保险：名字必须是刚才拼的 id，父目录必须就是备份根（防止配置里带 .. 之类跑出去）。
            var parent = Path.GetDirectoryName(path) ?? string.Empty;
            if (!Directory.Exists(PathUtil.Long(path))
                || !string.Equals(Path.GetFileName(path), name, StringComparison.Ordinal)
                || !string.Equals(StripLongPrefix(PathUtil.Normalize(parent)), root, StringComparison.OrdinalIgnoreCase))
            {
                skipped.Add(id);
                continue;
            }

            try
            {
                // 重解析点可能指向备份目录以外的位置，一律不动。
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                {
                    skipped.Add(id);
                    continue;
                }
            }
            catch
            {
                skipped.Add(id);
                continue;
            }

            var (_, itemBytes) = ShadowStore.MeasureTree(path, ct);
            bytes += itemBytes;
            targets.Add((id, path, itemBytes));
        }

        if (targets.Count == 0)
        {
            return new CleanupResult(requested.Count, Array.Empty<uint>(), skipped, Array.Empty<uint>(), 0, false, dryRun, null);
        }

        if (dryRun)
        {
            log?.Info($"演练：将清理 {targets.Count} 张备份（{ShadowStore.FormatBytes(bytes)}），未实际删除。");
            return new CleanupResult(
                requested.Count,
                targets.Select(t => t.Id).ToArray(),
                skipped,
                Array.Empty<uint>(),
                bytes,
                false,
                true,
                null);
        }

        var outcome = recycler.Recycle(targets.Select(t => t.Path).ToList());
        if (!outcome.Ok && !outcome.Aborted)
        {
            var failedAll = targets.Select(t => t.Id).Concat(skipped).ToArray();
            log?.Warn($"清理备份未完成：{outcome.Error}（{string.Join(", ", failedAll)}）");
            return new CleanupResult(requested.Count, Array.Empty<uint>(), skipped, failedAll, 0, false, false, outcome.Error);
        }

        // 不信 shell 的返回值：逐目录实测，还在磁盘上的算失败。
        // 取消（fAnyOperationsAborted）也照这条实测走：用户点取消前可能已有几张进了回收站，
        // 直接当成"全部失败"会把它们误报成"没有清理任何备份"。
        var gone = new List<uint>();
        var stillThere = new List<uint>(skipped);
        long goneBytes = 0;
        foreach (var (id, path, itemBytes) in targets)
        {
            if (Directory.Exists(PathUtil.Long(path)))
            {
                stillThere.Add(id);
            }
            else
            {
                gone.Add(id);
                goneBytes += itemBytes;
            }
        }

        if (outcome.Aborted)
        {
            var detail = string.IsNullOrEmpty(outcome.Error) ? "已取消" : outcome.Error;
            log?.Warn($"清理备份被取消：已移入回收站 {gone.Count} 张，仍在磁盘上 {stillThere.Count - skipped.Count} 张。{detail}");
            return new CleanupResult(
                requested.Count,
                gone,
                skipped,
                stillThere.Except(skipped).ToArray(),
                goneBytes,
                true,
                false,
                detail);
        }

        var error = stillThere.Count == skipped.Count ? null : (stillThere.Count > 0 ? "部分备份仍在磁盘上" : null);
        log?.Info($"清理备份：移入回收站 {gone.Count} 张（{ShadowStore.FormatBytes(goneBytes)}），未清理 {stillThere.Count} 张。");

        return new CleanupResult(
            requested.Count,
            gone,
            skipped,
            stillThere.Except(skipped).ToArray(),
            bytes,
            false,
            false,
            error);
    }
}
