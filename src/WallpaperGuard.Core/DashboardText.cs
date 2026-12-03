using System.Globalization;

namespace WallpaperGuard.Core;

/// <summary>
/// 主界面与托盘共用的纯文本格式化逻辑；不依赖 WinForms，便于自检。
/// </summary>
public static class DashboardText
{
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
}
