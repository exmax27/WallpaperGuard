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
    bool NoWizard,
    string? DataDir,
    bool UninstallCleanup = false,
    bool KeepData = false,
    string? CleanupReportPath = null,
    string? InstallDir = null)
{
    /// <summary>便携模式的数据目录名：与 exe 同级的 data 文件夹。</summary>
    internal const string PortableDataFolderName = "data";

    /// <summary>
    /// 是否进入首次运行引导：只认默认配置位置，且排除冒烟与 DPI 回归这些自动化入口，
    /// 保证 .test-temp 下的脚本永不弹窗。--setup 可强制打开（配置已存在时用于改路径）。
    /// </summary>
    public bool ShouldRunSetup => ForceSetup || (!NoWizard && SmokeMilliseconds == 0 && DpiOverride == 0 &&
        string.Equals(Path.GetFullPath(ConfigPath), Path.GetFullPath(AppConfig.ConfigPath), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 解析命令行。errors 里的项意味着“这个参数明确给了但没法用”（缺值/空路径/不是整数），
    /// 调用方应当报错退出，而不是带着默认值继续跑——否则 --smoke-ms 写错会让自动化脚本一直挂着等退出。
    /// warnings 只记录不认识的参数，行为与旧版一致（忽略）。
    /// </summary>
    public static CommandLineOptions Parse(string[] args, out IReadOnlyList<string> errors, out IReadOnlyList<string> warnings)
    {
        var problems = new List<string>();
        var unknown = new List<string>();
        // 便携模式：数据目录跟着 exe 走，换台机器整份文件夹拷过去就能跑。
        string? dataDir = null;
        string? configPath = null;
        string? logDirectory = null;
        string? statePath = null;
        var smokeMilliseconds = 0;
        var skipStartup = false;
        var minimized = false;
        var dpiOverride = 0;
        var forceSetup = false;
        var noWizard = false;
        // 只用来检测 --portable 与 --data-dir 的冲突（两者都写 dataDir，无法靠值区分）。
        var portable = false;
        var dataDirExplicit = false;
        // v1.1.27：卸载收尾（删影子目录 / 配置日志）由本程序自己跑——影子根的归属判据在 Core 里，
        // 安装包是 net48 单文件，复制一份判据迟早会和这里对不上。
        var uninstallCleanup = false;
        var keepData = false;
        string? cleanupReportPath = null;
        // v1.1.27：卸载收尾要判断「这次清的是不是本机登记的那份安装」，卸载器把安装目录原样传进来。
        string? installDir = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--portable":
                    // v1.1.25：--portable 与 --data-dir 是同一件事的两种写法，同时给时旧实现后一个静默覆盖前一个，
                    // 用户以为在数据目录 A，实际落在 B。现在当参数错误处理。
                    portable = true;
                    dataDir = PathUtil.Normalize(Path.Combine(AppContext.BaseDirectory, PortableDataFolderName));
                    break;
                case "--data-dir":
                    dataDirExplicit = true;
                    dataDir = ReadPath("--data-dir", args, ref i, problems);
                    break;
                case "--config":
                    configPath = ReadPath("--config", args, ref i, problems);
                    break;
                case "--log-dir":
                    logDirectory = ReadPath("--log-dir", args, ref i, problems);
                    break;
                case "--state":
                    statePath = ReadPath("--state", args, ref i, problems);
                    break;
                case "--smoke-ms":
                    var smoke = ReadInt("--smoke-ms", args, ref i, problems);
                    if (smoke is < 0)
                        problems.Add("--smoke-ms 不能是负数");
                    else if (smoke is > 0)
                        smokeMilliseconds = smoke.Value;
                    break;
                case "--skip-startup":
                    skipStartup = true;
                    break;
                case "--minimized":
                    minimized = true;
                    break;
                case "--dpi-override":
                    // 旧版把 0 / 负数静默当成"不覆盖"，脚本写错时表现成"看起来生效了其实没生效"。
                    var dpi = ReadInt("--dpi-override", args, ref i, problems);
                    if (dpi is null)
                        break; // 缺值/非整数已经记进 problems
                    if (dpi <= 0)
                        problems.Add("--dpi-override 必须是正整数（如 96 / 120 / 144）");
                    else
                        dpiOverride = dpi.Value;
                    break;
                case "--setup":
                    forceSetup = true;
                    break;
                case "--no-wizard":
                    noWizard = true;
                    break;
                case "--uninstall-cleanup":
                    uninstallCleanup = true;
                    break;
                case "--keep-data":
                    keepData = true;
                    break;
                case "--cleanup-report":
                    cleanupReportPath = ReadPath("--cleanup-report", args, ref i, problems);
                    break;
                case "--install-dir":
                    installDir = ReadPath("--install-dir", args, ref i, problems);
                    break;
                default:
                    // 旧版静默忽略：启动脚本打错一个字会被当成“正常启动”，排查时毫无线索。
                    unknown.Add(args[i]);
                    break;
            }
        }

        // 顺序无关的冲突检测：不管 --portable 和 --data-dir 谁先出现都要报错。
        if (portable && dataDirExplicit)
            problems.Add("--portable 不能与 --data-dir 同时使用");

        if (statePath == null && logDirectory != null)
            statePath = Path.Combine(logDirectory, "state.json");

        if (problems.Count > 0)
            dataDir = null; // 数据目录本身不可用时不要落盘到别处，交给调用方报错

        // 先把数据目录落到 AppConfig 上，配置/状态/日志的默认位置才会跟着走；
        // 之后 Program 再调一次 UseDataDir 是幂等的。
        AppConfig.UseDataDir(dataDir);
        configPath ??= AppConfig.ConfigPath;

        errors = problems;
        warnings = unknown;

        return new CommandLineOptions(
            configPath,
            logDirectory,
            statePath,
            smokeMilliseconds,
            skipStartup,
            minimized,
            dpiOverride,
            forceSetup,
            noWizard,
            dataDir,
            uninstallCleanup,
            keepData,
            cleanupReportPath,
            installDir);
    }

    /// <summary>
    /// 读一个路径参数：缺值、空串、带引号残留都算错误并返回 null（该项退回默认值）。
    /// 归一化交给 PathUtil.Normalize，相对路径会按当前目录展开成绝对路径。
    /// </summary>
    private static string? ReadPath(string name, string[] args, ref int i, List<string> problems)
    {
        if (i + 1 >= args.Length)
        {
            problems.Add($"{name} 缺少路径");
            return null;
        }

        var value = args[++i];
        // 值本身是另一个参数（"--config --minimized"）说明这里缺值：不能把它当路径吞掉，
        // 否则会写出一份叫 "--minimized" 的配置文件，而那个开关悄悄失效。
        if (value.StartsWith("--", StringComparison.Ordinal))
        {
            i--;
            problems.Add($"{name} 缺少路径");
            return null;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            problems.Add($"{name} 的路径为空");
            return null;
        }

        try
        {
            return PathUtil.Normalize(value);
        }
        catch (Exception ex)
        {
            problems.Add($"{name} 的路径无效：{ex.Message}");
            return null;
        }
    }

    /// <summary>读一个整数参数：缺值或不是整数都算错误并返回 null。</summary>
    private static int? ReadInt(string name, string[] args, ref int i, List<string> problems)
    {
        if (i + 1 >= args.Length)
        {
            problems.Add($"{name} 缺少数值");
            return null;
        }

        var value = args[++i];
        if (value.StartsWith("--", StringComparison.Ordinal))
        {
            i--;
            problems.Add($"{name} 缺少数值");
            return null;
        }

        if (!int.TryParse(value, out var parsed))
        {
            problems.Add($"{name} 的数值无效：{value}");
            return null;
        }

        return parsed;
    }
}
