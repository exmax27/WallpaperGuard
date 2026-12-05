using Microsoft.Win32;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

internal static class StartupManager
{
    internal const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "WallpaperGuard";

    public static void Apply(bool enabled, Logger log)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (key == null)
            {
                log.Warn("无法打开 HKCU Run 注册表项，自启动未更新。");
                return;
            }

            if (enabled)
            {
                key.SetValue(ValueName, BuildCommand(), RegistryValueKind.String);
                log.Info("已设置开机自启动。");
                return;
            }

            var existing = key.GetValue(ValueName) as string;
            if (existing != null && existing.Contains(ValueName, StringComparison.OrdinalIgnoreCase))
            {
                key.DeleteValue(ValueName, false);
                log.Info("已关闭开机自启动。");
            }
        }
        catch (Exception ex)
        {
            log.Error("更新开机自启动失败", ex);
        }
    }

    internal static string BuildCommand() => BuildCommand(AppConfig.UsesCustomDataDir ? AppConfig.DataDir : null);

    /// <summary>
    /// 生成自启动命令行。便携模式（--portable / --data-dir）必须把数据目录一起写进去，
    /// 否则开机自启动会退回 %APPDATA%，读到的是另一份配置甚至凭空的默认配置。
    /// </summary>
    internal static string BuildCommand(string? dataDir)
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executable) ||
            string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            var appHost = Path.Combine(AppContext.BaseDirectory, "WallpaperGuard.exe");
            if (File.Exists(appHost))
                executable = appHost;
        }

        if (string.IsNullOrEmpty(executable))
            throw new InvalidOperationException("无法确定当前可执行文件路径。");

        var command = $"\"{executable}\" --minimized";
        if (!string.IsNullOrWhiteSpace(dataDir))
        {
            // 注册表里的命令行会被 Windows 重新解析：数据目录来自用户输入，
            // 去掉其中的双引号与换行，避免把额外参数写进开机启动项（阶段二 #6）。
            command += " --data-dir " + PathUtil.QuotedArgument(dataDir.Trim());
        }

        return command;
    }
}
