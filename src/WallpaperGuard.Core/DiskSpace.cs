namespace WallpaperGuard.Core;

/// <summary>磁盘剩余空间的紧张程度；Unknown 表示读不到（网络盘/未就绪/路径为空）。</summary>
public enum DiskSpaceLevel
{
    Unknown,
    Normal,
    Low,
    Critical
}

/// <summary>某一卷的剩余空间快照。备份目录所在卷才是真正会被写满的那个。</summary>
public sealed record DiskSpace(string Root, long FreeBytes, long TotalBytes, DiskSpaceLevel Level)
{
    public long UsedBytes => Math.Max(0, TotalBytes - FreeBytes);

    public double UsedPercent => TotalBytes <= 0 ? 0 : 100d * UsedBytes / TotalBytes;

    public bool NeedsAttention => Level is DiskSpaceLevel.Low or DiskSpaceLevel.Critical;
}

/// <summary>磁盘空间探测：只读，不缓存（一次 DriveInfo 调用而已，随时取最新值）。</summary>
public static class DiskSpaceProbe
{
    /// <summary>低于 10 GB 提示用户腾空间。</summary>
    public const long LowThresholdBytes = 10L * 1024 * 1024 * 1024;

    /// <summary>低于 2 GB 视为危险：连一次稍大的备份都可能写坏。</summary>
    public const long CriticalThresholdBytes = 2L * 1024 * 1024 * 1024;

    public static DiskSpaceLevel Level(long freeBytes)
    {
        if (freeBytes < 0)
            return DiskSpaceLevel.Unknown;
        if (freeBytes < CriticalThresholdBytes)
            return DiskSpaceLevel.Critical;
        if (freeBytes < LowThresholdBytes)
            return DiskSpaceLevel.Low;
        return DiskSpaceLevel.Normal;
    }

    /// <summary>
    /// 复制 neededBytes 之后是否仍留有至少 2 GB 余量。
    /// 纯函数，便于自检直接断言边界；实际复制前用它挡一次，避免写到一半把盘塞满。
    /// </summary>
    public static bool HasRoom(long freeBytes, long neededBytes)
    {
        if (freeBytes < 0 || neededBytes < 0)
            return false;
        if (neededBytes > freeBytes)
            return false;

        return freeBytes - neededBytes >= CriticalThresholdBytes;
    }

    /// <summary>取路径所在卷的根（"D:\"）；无法解析时返回空串。</summary>
    public static string RootOf(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        try
        {
            // 不能走 PathUtil.Normalize：它会 TrimEndingDirectorySeparator，把 "D:\\" 变成 "D:"
            // （盘符相对路径），DriveInfo 拿到的就不是卷根了。
            var full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim()));
            return Path.GetPathRoot(full) ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>探测路径所在卷；路径为空、盘不存在或未就绪时返回 null（不改任何状态）。</summary>
    public static DiskSpace? Check(string? path)
    {
        var root = RootOf(path);
        if (root.Length == 0)
            return null;

        try
        {
            var drive = new DriveInfo(root);
            if (!drive.IsReady)
                return null;

            var free = drive.AvailableFreeSpace;
            return new DiskSpace(root, free, drive.TotalSize, Level(free));
        }
        catch
        {
            // 盘符消失、网络盘断开、权限不足：都按“未知”处理，不阻断备份主流程。
            return null;
        }
    }
}
