using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>
/// 调试用的 DPI 覆盖：非 0 时强制按该 DPI 缩放主界面，
/// 便于在一台机器上回归 96 / 120 / 144 三档（正常启动一律跟随系统）。
/// </summary>
internal sealed record CommandLineOptions(
    string ConfigPath,
    string? LogDirectory,
    string? StatePath,
    int SmokeMilliseconds,
    bool SkipStartup,
    bool Minimized,
    int DpiOverride,
    bool ForceSetup,
    bool NoWizard)
{
    /// <summary>
    /// 是否进入首次运行引导：只认默认配置位置，且排除冒烟与 DPI 回归这些自动化入口，
    /// 保证 .test-temp 下的脚本永不弹窗。--setup 可强制打开（配置已存在时用于改路径）。
    /// </summary>
    public bool ShouldRunSetup => ForceSetup || (!NoWizard && SmokeMilliseconds == 0 && DpiOverride == 0 &&
        string.Equals(Path.GetFullPath(ConfigPath), Path.GetFullPath(AppConfig.ConfigPath), StringComparison.OrdinalIgnoreCase));

    public static CommandLineOptions Parse(string[] args)
    {
        var configPath = AppConfig.ConfigPath;
        string? logDirectory = null;
        string? statePath = null;
        var smokeMilliseconds = 0;
        var skipStartup = false;
        var minimized = false;
        var dpiOverride = 0;
        var forceSetup = false;
        var noWizard = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--config" when i + 1 < args.Length:
                    configPath = args[++i];
                    break;
                case "--log-dir" when i + 1 < args.Length:
                    logDirectory = args[++i];
                    break;
                case "--state" when i + 1 < args.Length:
                    statePath = args[++i];
                    break;
                case "--smoke-ms" when i + 1 < args.Length && int.TryParse(args[++i], out var ms):
                    smokeMilliseconds = Math.Max(0, ms);
                    break;
                case "--skip-startup":
                    skipStartup = true;
                    break;
                case "--minimized":
                    minimized = true;
                    break;
                case "--dpi-override" when i + 1 < args.Length && int.TryParse(args[++i], out var dpi):
                    dpiOverride = dpi > 0 ? dpi : 0;
                    break;
                case "--setup":
                    forceSetup = true;
                    break;
                case "--no-wizard":
                    noWizard = true;
                    break;
            }
        }

        if (statePath == null && logDirectory != null)
            statePath = Path.Combine(logDirectory, "state.json");

        return new CommandLineOptions(
            configPath,
            logDirectory,
            statePath,
            smokeMilliseconds,
            skipStartup,
            minimized,
            dpiOverride,
            forceSetup,
            noWizard);
    }
}
