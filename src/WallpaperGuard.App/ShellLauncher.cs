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
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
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
            var arguments = selectFile ? $"/select,\"{path}\"" : $"\"{path}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
