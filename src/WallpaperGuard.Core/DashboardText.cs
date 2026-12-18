using System.Globalization;

namespace WallpaperGuard.Core;

/// <summary>
/// 主界面与托盘共用的纯文本格式化逻辑；不依赖 WinForms，便于自检。
/// </summary>
public static class DashboardText
{
    // ===== 项目信息：版本号与 GitHub 仓库链接 =====

    /// <summary>项目 GitHub 仓库地址。</summary>
    public const string RepositoryUrl = "https://github.com/exmax27/WallpaperGuard";

    /// <summary>主界面页脚可点击的仓库链接文案。</summary>
    public const string RepositoryLinkText = "GitHub 仓库";

    /// <summary>仓库链接的悬停提示。</summary>
    public static string RepositoryTooltip => "在浏览器中打开 GitHub 仓库：" + RepositoryUrl;

    /// <summary>主界面标题栏文字；有版本号时附在标题后。</summary>
    public static string MainWindowTitle(string? version)
    {
        var label = VersionLabel(version);
        return label.Length == 0 ? "WallpaperGuard 壁纸保护" : "WallpaperGuard 壁纸保护 " + label;
    }

    /// <summary>版本号标签：去掉构建元数据（+提交号）并加 v 前缀；读不到时返回空串。</summary>
    public static string VersionLabel(string? version)
    {
        var trimmed = (version ?? string.Empty).Trim();
        if (trimmed.Length > 0)
        {
            var plus = trimmed.IndexOf('+');
            if (plus >= 0)
                trimmed = trimmed[..plus].TrimEnd();
        }

        if (trimmed.Length == 0)
            return string.Empty;
        if (trimmed[0] is 'v' or 'V')
            trimmed = trimmed[1..].TrimStart();
        return trimmed.Length == 0 ? string.Empty : "v" + trimmed;
    }

    /// <summary>打开仓库链接失败时显示在页脚的提示。</summary>
    public static string RepositoryOpenFailed(string? error)
    {
        var reason = string.IsNullOrWhiteSpace(error) ? "未知原因" : error!.Trim();
        return "打开 GitHub 仓库失败：" + reason;
    }

    public static string Phase(GuardStatus status) =>
        string.IsNullOrWhiteSpace(status.Phase) ? "未知" : status.Phase;

    public static string ProtectedSummary(GuardStatus status) =>
        string.Create(CultureInfo.InvariantCulture, $"已保护 {status.ProtectedCount:N0} 张壁纸");

    public static string LastBackup(GuardStatus status)
    {
        if (string.IsNullOrWhiteSpace(status.LastBackupPath))
            return "尚无备份";

        var trimmed = status.LastBackupPath.TrimEnd('\\', '/');
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? trimmed : name;
    }

    public static string LastError(GuardStatus status) =>
        string.IsNullOrWhiteSpace(status.LastError) ? string.Empty : status.LastError!;

    public static string RelativeTime(DateTime utc, DateTime nowUtc)
    {
        var seconds = (nowUtc - utc).TotalSeconds;
        if (seconds < 60)
            return "刚刚";
        if (seconds < 3600)
            return string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 60)} 分钟前");
        if (seconds < 86400)
            return string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 3600)} 小时前");
        return string.Create(CultureInfo.InvariantCulture, $"{(int)(seconds / 86400)} 天前");
    }

    public static string Updated(GuardStatus status, DateTime nowUtc) =>
        "更新于 " + RelativeTime(status.UpdatedUtc, nowUtc);

    /// <summary>触发来源：哪类事件、工坊日志的哪一行（没有日志记录时说明是启动对账发现的）。</summary>
    public static string BackupTrigger(BackupDetail detail)
    {
        var logName = string.IsNullOrWhiteSpace(detail.LogPath)
            ? "工坊日志"
            : Path.GetFileName(detail.LogPath.TrimEnd('\\', '/'));

        if (detail.Trigger is not { } trigger)
            return $"触发：启动对账发现内容消失（{logName} 无相关记录）";

        var kind = trigger.Kind switch
        {
            LogEventKind.RemovalUnknown => "下架/未知删除",
            LogEventKind.RemovalUnsubscribed => "取消订阅",
            LogEventKind.ChangedCached => "工坊更新",
            LogEventKind.DetailsFailed => "详情读取失败",
            _ => "工坊日志"
        };

        var location = string.Create(CultureInfo.InvariantCulture, $"{logName}:{trigger.LineNumber}");
        return trigger.Timestamp is { } time
            ? string.Create(CultureInfo.InvariantCulture, $"触发：{kind} {time:HH:mm:ss} · {location}")
            : $"触发：{kind} · {location}";
    }

    /// <summary>备份结果短语：成功或“失败：原因”。</summary>
    public static string BackupStatusWord(BackupDetail detail) =>
        detail.Success ? "备份成功" : "备份失败：" + (string.IsNullOrWhiteSpace(detail.Error) ? "未知原因" : detail.Error!);

    /// <summary>主界面“最近备份”卡里的补充说明。</summary>
    public static string BackupDetailText(BackupDetail detail) =>
        $"{BackupStatusWord(detail)}｜{BackupTrigger(detail)}";

    /// <summary>剩余时长短语：托盘菜单与主界面共用。</summary>
    public static string RemainingText(TimeSpan remaining)
    {
        if (remaining <= TimeSpan.Zero)
            return "已到点";

        var total = (int)Math.Ceiling(remaining.TotalSeconds);
        if (total < 60)
            return string.Create(CultureInfo.InvariantCulture, $"剩余 {total} 秒");

        var minutes = total / 60;
        var seconds = total % 60;
        return seconds == 0
            ? string.Create(CultureInfo.InvariantCulture, $"剩余 {minutes} 分钟")
            : string.Create(CultureInfo.InvariantCulture, $"剩余 {minutes} 分 {seconds} 秒");
    }

    /// <summary>暂停中的一句话说明（主界面错误区/托盘 tooltip 用）；未暂停返回空串。</summary>
    public static string PauseStatus(GuardStatus status)
    {
        if (status.PauseUntilUtc is not { } until)
            return string.Empty;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"已暂停监控，{until.ToLocalTime():HH:mm:ss} 自动恢复");
    }

    /// <summary>托盘菜单项文本：未暂停为“暂停监控”，暂停中显示剩余时间。</summary>
    public static string PauseMenuText(GuardStatus status, DateTime nowUtc)
    {
        if (status.PauseUntilUtc is not { } until)
            return "暂停监控";

        return "暂停中（" + RemainingText(until - nowUtc) + "）";
    }

    /// <summary>备份容量的一句话摘要；主界面“备份目录”行与托盘提示共用。</summary>
    public static string BackupUsage(BackupInventory? inventory)
    {
        if (inventory is null || !inventory.HasItems)
            return "尚无备份";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"备份 {inventory.Items} 张 · {ShadowStore.FormatBytes(inventory.Bytes)}");
    }

    /// <summary>备份容量的明细：张数、文件数、总占用、最大一张，用于 ToolTip 与气泡。</summary>
    public static string BackupUsageDetail(BackupInventory? inventory, string? root = null)
    {
        if (inventory is null || !inventory.HasItems)
            return string.IsNullOrWhiteSpace(root) ? "备份目录为空" : $"备份目录为空：{root}";

        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"备份 {inventory.Items} 张，共 {inventory.Files:N0} 个文件，占用 {ShadowStore.FormatBytes(inventory.Bytes)}");

        if (inventory.LargestItemId is { } id)
        {
            text += string.Create(
                CultureInfo.InvariantCulture,
                $"；最大一张 {id}（{ShadowStore.FormatBytes(inventory.LargestBytes)}）");
        }

        return text;
    }

    public static string ReconcileResult(ReconcileSummary summary) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"对账完成：建立 {summary.ShadowsBuilt}，刷新 {summary.ShadowsRefreshed}，备份 {summary.Backups}，清理 {summary.Cleaned}，目标已存在 {summary.DestinationExists}，无法恢复 {summary.Unrecoverable}，失败 {summary.Failed}。");

    // ===== 首次运行引导（SetupWizardForm 的全部文案） =====

    public static string SetupWindowTitle => "WallpaperGuard 首次运行设置";

    public const string SetupHeaderTitle = "首次运行设置";
    public const string SetupHeaderSubtitle = "硬链接影子 · 自动备份 · 状态监控";

    // v1.1.23：新手的第一个问题不是「三处路径是什么」，而是「装完怎么用」。
    // 所以这句话末尾带上了说明书的入口——安装器完成页也有一句同样的话。
    public const string SetupIntro =
        "首次运行需要确认三处路径。已按本机 Steam 安装位置预填，确认无误后点“保存并启动”。" +
        "第一次用先点主界面右上角的“使用说明”，三步就能上手。";

    public const string SetupSteamLabel = "Steam 根目录";
    public const string SetupShadowLabel = "影子目录";
    public const string SetupBackupLabel = "备份目录";

    public const string SetupSteamHint = "包含 steamapps 的那一级目录；只读，不会被改动";
    public const string SetupShadowHint = "必须与 Steam 同一磁盘卷；程序在这里建硬链接影子";
    public const string SetupBackupHint = "壁纸被下架后复制到这里，Wallpaper Engine 可直接导入";

    public const string SetupBrowseButton = "浏览…";
    public const string SetupDetectButton = "重新检测";
    public const string SetupSaveButton = "保存并启动";
    public const string SetupCancelButton = "稍后再说";

    public const string SetupNoSteamDetected = "未检测到 Steam 安装位置，请手动选择包含 steamapps 的目录。";

    public const string SetupTip =
        "影子目录与备份目录不存在时会自动创建；Steam 根目录只读取日志与清单，不会被改动。";

    public const string SetupSkipped = "已跳过引导，稍后可在配置文件里修改路径。";

    /// <summary>路径检查结论的一句话说明（标在对应输入框下方）。</summary>
    public static string SetupIssueText(SetupIssue issue) => issue switch
    {
        SetupIssue.None => "可用",
        SetupIssue.Empty => "路径不能为空",
        SetupIssue.Missing => "目录不存在",
        SetupIssue.NotSteamRoot => "不是 Steam 根目录（缺少 steamapps）",
        SetupIssue.CrossVolume => "与 Steam 不在同一磁盘卷，硬链接会失败",
        SetupIssue.InsideWorkshop => "不能放在工坊内容目录里，会被 Steam 一起删掉",
        SetupIssue.SameAsShadow => "不能与影子目录相同",
        SetupIssue.DriveRoot => "不能直接用磁盘根目录，请另建一个子目录",
        SetupIssue.ForeignDirectory => "目录里已有其他内容且没有本程序的标记，可能填错了路径",
        _ => "路径不可用"
    };

    /// <summary>字段下方提示行：有问题时替换成问题说明，正常情况下显示设计说明。</summary>
    public static string SetupFieldHint(string hint, SetupIssue issue) =>
        issue == SetupIssue.None ? hint : SetupIssueText(issue);

    /// <summary>引导页底部状态行：能继续时报告探测到的规模，否则要求先修正。</summary>
    public static string SetupSummary(SetupInspection inspection)
    {
        if (!inspection.Ok)
            return "请先修正上面标红的问题。";

        if (inspection.ItemCount <= 0)
            return "这个 Steam 里还没有已订阅的壁纸；启动后随时订阅，程序会自动补建影子。";

        var text = string.Create(CultureInfo.InvariantCulture, $"已检测到工坊内容 {inspection.ItemCount} 个作品");
        return inspection.HasManifest ? text : text + "（未找到工坊清单，可能还没订阅）";
    }

    public static string SetupSaved(string configPath) =>
        "已保存到 " + configPath + "，正在启动保护。";

    public static string SetupSaveFailed(string? error) =>
        "保存失败：" + (string.IsNullOrWhiteSpace(error) ? "未知原因" : error);

    // ===== 路径设置（运行中复用向导，改完需重启才生效） =====

    public static string SettingsWindowTitle => "WallpaperGuard 路径设置";

    public const string SettingsHeaderTitle = "路径设置";
    public const string SettingsHeaderSubtitle = "硬链接影子 · 自动备份 · 状态监控";

    public const string SettingsIntro =
        "改完路径点“保存”即可写回配置；影子和备份要在下次启动时按新路径重新对账，保存后请重启 WallpaperGuard。";

    public const string SettingsSaveButton = "保存";
    public const string SettingsCancelButton = "取消";

    public const string SettingsTip =
        "影子目录必须与 Steam 同卷；已有备份不会被移动或删除，换备份目录只影响之后的新备份。";

    public const string SettingsSkipped = "已取消路径设置，配置未改动。";

    public static string SettingsSaved(string configPath) =>
        "已保存到 " + configPath + "，重启 WallpaperGuard 后生效。";

    public const string SettingsSavedHint = "路径已保存，重启 WallpaperGuard 后生效。";

    public const string SettingsCancelledHint = "已取消路径设置，配置未改动。";

    // ===== 换机自愈、便携数据目录、多库提示（v1.1.15） =====

    /// <summary>启动时发现路径不成立，弹出自愈向导的窗口标题。</summary>
    public const string RepairWindowTitle = "WallpaperGuard 路径修复";

    /// <summary>自愈向导页头标题。</summary>
    public const string RepairHeaderTitle = "路径需要重新确认";

    /// <summary>自愈向导页头副标题：点出最常见的三种原因。</summary>
    public const string RepairHeaderSubtitle = "换机器 · 换盘符 · 目录被移动";

    public const string RepairSaveButton = "保存并继续";

    public const string RepairCancelButton = "先不修";

    public const string RepairSkipped = "已跳过路径修复，按原配置继续；影子可能建不起来。";

    /// <summary>自愈向导的说明文字：把三条路径的问题码翻译成一句话，用户才知道为什么要重设。</summary>
    public static string RepairReason(SetupInspection inspection)
    {
        var parts = new List<string>(3);
        if (inspection.SteamIssue != SetupIssue.None)
            parts.Add("Steam 根目录：" + SetupIssueText(inspection.SteamIssue));
        if (inspection.ShadowIssue != SetupIssue.None)
            parts.Add("影子目录：" + SetupIssueText(inspection.ShadowIssue));
        if (inspection.BackupIssue != SetupIssue.None)
            parts.Add("备份目录：" + SetupIssueText(inspection.BackupIssue));

        if (parts.Count == 0)
            return "三处路径都可用，不需要修复。";

        return "上次保存的路径在这台机器上不成立：" + string.Join("；", parts) +
               "。下面已按本机探测结果预填，确认后点“保存并继续”。";
    }

    /// <summary>单个 Steam 库的一行说明：作品数 + 能否建影子（硬链接要求同卷）。</summary>
    public static string LibraryLine(SteamLibrary library)
    {
        var count = library.ItemCount > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{library.ItemCount} 张壁纸")
            : library.HasContentDir ? "还没有壁纸" : "没有 Wallpaper Engine 内容";
        var shadow = library.CanHostShadow ? "可建影子" : "不在影子目录所在卷，建不了影子";
        return library.Path + "（" + count + " · " + shadow + "）";
    }

    /// <summary>多库摘要：没库、单库、多库三种说法；多库时逐条列出并标出哪个库能建影子。</summary>
    public static string LibrarySummary(IReadOnlyList<SteamLibrary> libraries)
    {
        if (libraries.Count == 0)
            return "未找到 Steam 库；确认 Steam 根目录后点“重新检测”。";

        if (libraries.Count == 1)
            return "检测到的 Steam 库：" + LibraryLine(libraries[0]);

        return string.Create(CultureInfo.InvariantCulture, $"检测到 {libraries.Count} 个 Steam 库：") +
               string.Join("；", libraries.Select(LibraryLine));
    }

    /// <summary>数据目录的一句话说明：便携模式与自定义 --data-dir 时用来告诉用户配置存哪。</summary>
    public static string DataDirSummary(string dataDir) => "数据目录：" + dataDir;

    // ===== 磁盘余量与影子体检（v1.1.11） =====

    /// <summary>备份盘余量的一句话摘要；主界面“磁盘”行标题与悬停提示共用。</summary>
    public static string DiskSummary(DiskSpace? disk)
    {
        if (disk is null || disk.Level == DiskSpaceLevel.Unknown)
            return "未知";

        return "剩余 " + ShadowStore.FormatBytes(disk.FreeBytes);
    }

    /// <summary>备份盘明细：盘符、剩余、总量、已用百分比。</summary>
    public static string DiskDetail(DiskSpace? disk)
    {
        if (disk is null || disk.Level == DiskSpaceLevel.Unknown)
            return "读不到备份目录所在磁盘的剩余空间";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{disk.Root.TrimEnd('\\')} 剩余 {ShadowStore.FormatBytes(disk.FreeBytes)} / 共 {ShadowStore.FormatBytes(disk.TotalBytes)}（已用 {disk.UsedPercent:0.#}%）");
    }

    /// <summary>空间告警条文案；正常或读不到时返回空串（不占地方）。</summary>
    public static string DiskWarning(DiskSpace? disk)
    {
        if (disk is null)
            return string.Empty;

        return disk.Level switch
        {
            DiskSpaceLevel.Critical => string.Create(
                CultureInfo.InvariantCulture,
                $"备份盘 {disk.Root.TrimEnd('\\')} 只剩 {ShadowStore.FormatBytes(disk.FreeBytes)}：新的备份会被拦下，请先清理空间"),
            DiskSpaceLevel.Low => string.Create(
                CultureInfo.InvariantCulture,
                $"备份盘 {disk.Root.TrimEnd('\\')} 只剩 {ShadowStore.FormatBytes(disk.FreeBytes)}，下架备份可能失败"),
            _ => string.Empty
        };
    }

    // ===== 自动对账与使用说明（v1.1.22） =====

    /// <summary>自动补建影子后的气泡标题。</summary>
    public const string AutoProtectTitle = "已自动保护新壁纸";

    /// <summary>自动补建影子后的气泡正文。</summary>
    public static string AutoProtectBody(int built) =>
        string.Create(CultureInfo.InvariantCulture, $"检测到 {built} 张新壁纸还没建影子，已自动补上。以后订阅新壁纸不用再手动对账。");

    /// <summary>托盘「使用说明…」菜单项。</summary>
    public const string HelpMenuText = "使用说明…";

    /// <summary>主界面「使用说明」按钮。</summary>
    public const string HelpButtonText = "使用说明";

    /// <summary>使用说明窗口标题。</summary>
    public const string HelpWindowTitle = "WallpaperGuard 使用说明";

    /// <summary>使用说明窗口页头标题。</summary>
    public const string HelpHeaderTitle = "使用说明";

    /// <summary>使用说明窗口页头副标题。</summary>
    public const string HelpHeaderSubtitle = "三步上手 · 日常操作 · 常见问题";

    /// <summary>目录里「全部内容」那一项。</summary>
    public const string HelpAllSections = "全部内容";

    /// <summary>说明正文读不到时的提示（内嵌资源与安装目录文件都失败）。</summary>
    public const string HelpMissingManual = "读不到说明正文：安装目录里的 使用说明.md 可能已被删除。程序核心功能不受影响。";

    /// <summary>说明正文来源的一句话说明，显示在窗口页脚。</summary>
    public static string HelpSource(bool fromResource) =>
        fromResource ? "说明随程序内嵌，离线也能看。" : "说明来自安装目录里的 使用说明.md。";

    /// <summary>搜索无结果时的提示。</summary>
    public static string HelpNoMatch(string keyword) => $"没有包含「{keyword}」的章节，换个词试试。";

    /// <summary>影子体检摘要（卡片详情行）：正常时说校验通过，异常时报张数。</summary>
    public static string ShadowHealthSummary(ShadowHealth? health)
    {
        if (health is null || health.Indexed == 0)
            return string.Empty;

        if (health.Clean)
            return string.Create(CultureInfo.InvariantCulture, $"影子 {health.Indexed} 张与索引一致");

        return string.Create(
            CultureInfo.InvariantCulture,
            $"影子 {health.Indexed} 张，{health.Problems} 张对不上索引");
    }

    // ===== 清理旧备份（v1.1.12） =====

    /// <summary>清理窗口标题。</summary>
    public const string CleanupWindowTitle = "清理旧备份";

    /// <summary>清理窗口页头标题。</summary>
    public const string CleanupHeaderTitle = "清理旧备份";

    /// <summary>清理窗口页头副标题。</summary>
    public const string CleanupHeaderSubtitle = "把备份目录里的旧备份移入回收站";

    /// <summary>清理窗口说明：强调只动备份、只进回收站。</summary>
    public const string CleanupIntro =
        "这里只处理备份目录里的副本，影子目录与 Steam 创意工坊里的文件都不受影响。删除一律送进 Windows 回收站，可随时还原；删除前后都会实测回收站，不确定能还原就一张也不删。";

    /// <summary>列表为空时的提示。</summary>
    public const string CleanupEmpty = "备份目录里还没有可清理的备份";

    /// <summary>清理按钮（真正执行）。</summary>
    public const string CleanupRecycleButton = "移入回收站";

    /// <summary>刷新列表按钮。</summary>
    public const string CleanupRefreshButton = "刷新列表";

    /// <summary>取消按钮。</summary>
    public const string CleanupCancelButton = "取消";

    /// <summary>全选按钮。</summary>
    public const string CleanupSelectAllButton = "全选";

    /// <summary>列标题：作品 id。</summary>
    public const string CleanupColumnId = "作品 ID";

    /// <summary>列标题：文件数。</summary>
    public const string CleanupColumnFiles = "文件数";

    /// <summary>列标题：占用空间。</summary>
    public const string CleanupColumnSize = "占用";

    /// <summary>列标题：最后修改时间。</summary>
    public const string CleanupColumnModified = "最后修改";

    /// <summary>托盘菜单与备份目录行上的入口文案。</summary>
    public const string CleanupMenuText = "清理旧备份…";

    /// <summary>主界面备份目录行上的次级按钮。</summary>
    public const string CleanupPathRowButton = "清理";

    /// <summary>确认对话框标题。</summary>
    public const string CleanupConfirmTitle = "确认清理";

    /// <summary>列表正在后台统计时占位（备份根大时统计要几十毫秒到几秒，不能卡住界面）。</summary>
    public const string CleanupLoading = "正在统计备份…";

    /// <summary>列表计数摘要：共几张、占多少。</summary>
    public static string CleanupSummary(int items, long bytes)
    {
        if (items <= 0)
            return CleanupEmpty;

        return string.Create(CultureInfo.InvariantCulture, $"共 {items} 张 · {ShadowStore.FormatBytes(bytes)}");
    }

    /// <summary>勾选摘要：选了 0 张时说“未选择”。</summary>
    public static string CleanupSelection(int items, long bytes)
    {
        if (items <= 0)
            return "未选择任何备份";

        return string.Create(CultureInfo.InvariantCulture, $"已选 {items} 张 · {ShadowStore.FormatBytes(bytes)}");
    }

    /// <summary>确认提示：说清会移入回收站、可还原。</summary>
    public static string CleanupConfirm(int items, long bytes) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"将把 {items} 张备份（{ShadowStore.FormatBytes(bytes)}）移入回收站，之后仍可从回收站还原。继续吗？");

    /// <summary>列表里一张备份的说明行：id、文件数、占用、最后修改时间。</summary>
    public static string CleanupItemCaption(BackupItem item) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"431960 · {item.Id} · {item.Files} 个文件 · {ShadowStore.FormatBytes(item.Bytes)} · {item.ModifiedUtc.ToLocalTime():yyyy-MM-dd HH:mm}");

    /// <summary>清理完成后的一句话结果。</summary>
    public static string CleanupResultText(CleanupResult result)
    {
        // 用户自己点了取消：不是错误，别吓人。
        if (result.Aborted && result.Recycled.Count == 0)
            return "已取消，没有清理任何备份。";

        if (result.Error != null && result.Recycled.Count == 0 && result.Failed.Count > 0)
            return "清理失败：" + result.Error;

        if (result.DryRun)
            return string.Create(
                CultureInfo.InvariantCulture,
                $"演练中：{result.Recycled.Count} 张备份（{ShadowStore.FormatBytes(result.Bytes)}）没有实际删除。");

        var done = string.Create(
            CultureInfo.InvariantCulture,
            $"已把 {result.Recycled.Count} 张备份（{ShadowStore.FormatBytes(result.Bytes)}）移入回收站。");

        if (result.Failed.Count > 0)
            return done + string.Create(CultureInfo.InvariantCulture, $"另有 {result.Failed.Count} 张没清理成功。");

        if (result.Skipped.Count > 0)
            return done + string.Create(CultureInfo.InvariantCulture, $"{result.Skipped.Count} 张已经不在磁盘上。");

        return done;
    }

    /// <summary>影子体检明细：四类计数，用于 ToolTip 与气泡。</summary>
    public static string ShadowHealthDetail(ShadowHealth? health)
    {
        if (health is null)
            return "影子体检尚未运行";

        if (health.Indexed == 0)
            return "还没有影子";

        if (health.Clean)
            return string.Create(CultureInfo.InvariantCulture, $"影子 {health.Indexed} 张，文件数与索引完全一致。");

        return string.Create(
            CultureInfo.InvariantCulture,
            $"影子 {health.Indexed} 张：校验通过 {health.Healthy}，与索引不符 {health.Mismatched}，目录缺失 {health.Missing}，索引无记录 {health.Untracked}。");
    }
}
