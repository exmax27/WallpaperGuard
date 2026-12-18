using System.Text;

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
            // 取根必须用普通路径：Path.GetPathRoot 对 \\?\D:\a 只返回 "\\?\D:\"，
            // 与另一侧的 "D:\" 字面不同，会把同一张盘判成两个卷（备份从 Move 退化成整目录 Copy）。
            var ra = Path.GetPathRoot(Normalize(a));
            var rb = Path.GetPathRoot(Normalize(b));
            if (string.IsNullOrEmpty(ra) || string.IsNullOrEmpty(rb))
                return false;

            return string.Equals(Uncify(ra), Uncify(rb), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    // 卷根统一成 "X:\" / "\\主机\共享" 形式再比较，免得一侧带 \\?\ 前缀被判成两个卷。
    private static string Uncify(string root)
    {
        if (root.StartsWith(@"\\?\UNC\", StringComparison.Ordinal))
            return @"\\" + root.Substring(8);

        if (root.StartsWith(@"\\?\", StringComparison.Ordinal))
            return root.Substring(4);

        return root;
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
            .TrimEnd('\\', '/');

        // 盘符根（"C:\\"）与 UNC 根不能被 TrimEnd 吃掉尾巴：
        // "C:" 在命令行里表示"该盘当前目录"，不是根目录，会让开机启动项指向别处。
        if (cleaned.Length == 2 && char.IsLetter(cleaned[0]) && cleaned[1] == ':')
            cleaned += '\\';
        else if (cleaned.StartsWith("\\\\", StringComparison.Ordinal) && cleaned.Length == 2)
            cleaned += '\\';

        return "\"" + cleaned + "\"";
    }

    /// <summary>
    /// 读取文本文件，超过上限抛异常而不是整块读进内存（防 GB 级文件把进程撑爆）。
    /// 文件不存在时返回空串：调用方（状态/索引）都按“没有内容就用默认值”处理，
    /// 不能让它以 FileNotFoundException 冒出去——那会被外层当成“文件损坏”。
    /// </summary>
    public static string ReadAllTextLimited(string path, long maxBytes = 16L * 1024 * 1024)
    {
        // 一次开流同时拿到长度与内容：以前是 FileInfo 一次 stat + File.ReadAllText 再开一次句柄。
        FileStream stream;
        try
        {
            stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }
        catch (FileNotFoundException)
        {
            return string.Empty;
        }
        catch (DirectoryNotFoundException)
        {
            return string.Empty;
        }

        using (stream)
        {
            var length = stream.Length;
            if (length > maxBytes)
                throw new InvalidDataException($"文件过大（{length} 字节，上限 {maxBytes}）：{path}");

            // 文件可能正在被写入：读到多少算多少，短读的部分由上层按“内容不完整”处理。
            var buffer = new byte[length];
            var read = 0;
            while (read < buffer.Length)
            {
                var got = stream.Read(buffer, read, buffer.Length - read);
                if (got <= 0)
                    break;
                read += got;
            }

            var text = Encoding.UTF8.GetString(buffer, 0, read);
            return text.Length > 0 && text[0] == '\uFEFF' ? text[1..] : text;
        }
    }

    public static void EnsureDirectory(string path) => Directory.CreateDirectory(path);

    public static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
