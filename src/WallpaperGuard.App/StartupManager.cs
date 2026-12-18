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

            var desired = BuildCommand();
            var existing = key.GetValue(ValueName) as string;

            if (enabled)
            {
                // v1.1.25：不要无条件覆盖。测试脚本偶尔会从 dist / .test-temp 直接双击起一次，
                // 旧实现把 HKCU Run 改成那个临时副本，正式安装位从此开不了机自启（而且用户毫不知情）。
                // 只有在"指向同一个 exe（参数可能变）"或"旧指向的文件已经不存在（残留项）"时才改写。
                if (existing != null)
                {
                    var oldExe = ExtractExecutable(existing);
                    var newExe = ExtractExecutable(desired);
                    var sameExe = oldExe != null && newExe != null &&
                                  string.Equals(oldExe, newExe, StringComparison.OrdinalIgnoreCase);

                    if (!sameExe && oldExe != null && File.Exists(oldExe))
                    {
                        log.Warn($"开机自启动已指向 {oldExe}，本次从 {newExe ?? "未知路径"} 启动，保持原值；" +
                                 "如需改指向请在「路径设置」里重设。");
                        return;
                    }
                }

                if (string.Equals(existing, desired, StringComparison.Ordinal))
                {
                    log.Info("开机自启动已是当前命令，无需改写。");
                    return;
                }

                key.SetValue(ValueName, desired, RegistryValueKind.String);
                log.Info("已设置开机自启动。");
                return;
            }

            // 关闭同理：只删指向自己的那一项，别把别的安装位的自启动顺手删了。
            if (existing == null)
                return;

            var existingExe = ExtractExecutable(existing);
            var currentExe = ExtractExecutable(desired);
            var pointsToSelf = existingExe == null ||
                               (currentExe != null && string.Equals(existingExe, currentExe, StringComparison.OrdinalIgnoreCase)) ||
                               !File.Exists(existingExe);

            if (!pointsToSelf)
            {
                log.Warn($"开机自启动指向 {existingExe}，不是本次运行的实例，未删除；如需关闭请在对应安装位的「路径设置」里操作。");
                return;
            }

            key.DeleteValue(ValueName, false);
            log.Info("已关闭开机自启动。");
        }
        catch (Exception ex)
        {
            log.Error("更新开机自启动失败", ex);
        }
    }

    /// <summary>
    /// 从注册表里的命令行取出 exe 路径（"C:\a b\WallpaperGuard.exe" --minimized）。
    /// 取不到返回 null——此时宁可不动那一项。
    /// </summary>
    internal static string? ExtractExecutable(string command)
    {
        var text = command.Trim();
        if (text.Length == 0)
            return null;

        if (text[0] == '"')
        {
            var end = text.IndexOf('"', 1);
            return end > 1 ? text.Substring(1, end - 1) : null;
        }

        var space = text.IndexOf(' ');
        return space < 0 ? text : text.Substring(0, space);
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
