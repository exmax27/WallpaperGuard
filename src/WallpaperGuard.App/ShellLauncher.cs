using System.Diagnostics;

namespace WallpaperGuard.App;

internal static class ShellLauncher
{
    public static (bool Ok, string Error) OpenDirectory(string path)
    {
        if (!Directory.Exists(path))
            return (false, "目录不存在：" + path);

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", ArgumentsFor(path)) { UseShellExecute = true });
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static (bool Ok, string Error) OpenFile(string path, bool selectFile)
    {
        if (!File.Exists(path))
            return (false, "文件不存在：" + path);

        try
        {
            var arguments = selectFile ? "/select," + ArgumentsFor(path) : ArgumentsFor(path);
            Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// 把路径包成 explorer 能接受的一个参数：双引号转义、去掉会被命令行当分隔符的字符。
    /// 配置里的路径来自用户输入，直接插值拼接时一个引号就能追加额外参数（阶段二 #6）。
    /// </summary>
    internal static string ArgumentsFor(string path) => WallpaperGuard.Core.PathUtil.QuotedArgument(path);
}
