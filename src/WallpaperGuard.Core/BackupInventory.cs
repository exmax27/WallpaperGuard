namespace WallpaperGuard.Core;

/// <summary>
/// 备份目录的只读容量快照：备份了几张、占多少字节、最大的一张是谁。
/// 只统计形如作品 id 的子目录，忽略 <c>.copying-*</c> / <c>.building-*</c> 临时目录。
/// </summary>
public sealed record BackupInventory(
    int Items,
    int Files,
    long Bytes,
    uint? LargestItemId = null,
    long LargestBytes = 0)
{
    public static BackupInventory Empty { get; } = new(0, 0, 0);

    public bool HasItems => Items > 0;

    /// <summary>
    /// 扫描备份根目录。只读、不跟随重解析点；不可读的目录按 0 计，不抛异常。
    /// </summary>
    public static BackupInventory Scan(string backupRoot, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(backupRoot) || !Directory.Exists(backupRoot))
            return Empty;

        IEnumerable<string> dirs;
        try
        {
            dirs = Directory.EnumerateDirectories(PathUtil.Long(backupRoot));
        }
        catch
        {
            return Empty;
        }

        var items = 0;
        var files = 0;
        long bytes = 0;
        uint? largestId = null;
        long largestBytes = 0;

        foreach (var dir in dirs)
        {
            ct.ThrowIfCancellationRequested();
            if (!uint.TryParse(Path.GetFileName(dir), out var id))
                continue;

            var (dirFiles, dirBytes) = ShadowStore.MeasureTree(dir, ct);
            items++;
            files += dirFiles;
            bytes += dirBytes;
            if (dirBytes > largestBytes || largestId == null)
            {
                largestBytes = dirBytes;
                largestId = id;
            }
        }

        return new BackupInventory(items, files, bytes, largestId, largestBytes);
    }
}
