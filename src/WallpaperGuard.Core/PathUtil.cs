namespace WallpaperGuard.Core;

public static class PathUtil
{
    public static string Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("路径为空", nameof(path));

        var expanded = Environment.ExpandEnvironmentVariables(path.Trim());
        if (expanded.StartsWith(@"\\?\", StringComparison.Ordinal))
            return Path.TrimEndingDirectorySeparator(expanded);

        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(expanded));
    }

    public static string Long(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
            return path;

        if (path.StartsWith(@"\\", StringComparison.Ordinal))
            return @"\\?\UNC\" + path.Substring(2);

        return @"\\?\" + path;
    }

    public static bool SameVolume(string a, string b)
    {
        try
        {
            var ra = Path.GetPathRoot(Normalize(a));
            var rb = Path.GetPathRoot(Normalize(b));
            return !string.IsNullOrEmpty(ra) && string.Equals(ra, rb, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 把路径包成命令行里的单个参数：去掉双引号与换行，末尾不带反斜杠。
    /// 用户路径里出现一个引号就能给 explorer / 开机启动项追加参数（阶段二 #6）。
    /// </summary>
    public static string QuotedArgument(string? value)
    {
        var cleaned = (value ?? string.Empty)
            .Replace("\"", string.Empty)
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty)
            .Trim()
            .TrimEnd('\\');
        return "\"" + cleaned + "\"";
    }

    /// <summary>
    /// 读取文本文件，超过上限抛异常而不是整块读进内存（防 GB 级文件把进程撑爆）。
    /// 文件不存在时返回空串：调用方（状态/索引）都按“没有内容就用默认值”处理，
    /// 不能让它以 FileNotFoundException 冒出去——那会被外层当成“文件损坏”。
    /// </summary>
    public static string ReadAllTextLimited(string path, long maxBytes = 16L * 1024 * 1024)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
            return string.Empty;
        if (info.Length > maxBytes)
            throw new InvalidDataException($"文件过大（{info.Length} 字节，上限 {maxBytes}）：{path}");
        return File.ReadAllText(path);
    }

    public static void EnsureDirectory(string path) => Directory.CreateDirectory(path);

    public static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
