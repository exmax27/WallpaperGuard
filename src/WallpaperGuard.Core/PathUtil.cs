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

    public static void EnsureDirectory(string path) => Directory.CreateDirectory(path);

    public static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
