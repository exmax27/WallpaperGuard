using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WallpaperGuard.Core;

public enum LogEventKind
{
    Unsubscribed,
    RemovalUnsubscribed,
    RemovalUnknown,
    ChangedCached,
    DetailsFailed
}

public sealed record WorkshopLogEvent(
    LogEventKind Kind,
    uint ItemId,
    DateTime? Timestamp,
    string Message,
    long LineNumber,
    string? Detail)
{
    /// <summary>
    /// 这一行在日志文件里的结束偏移（v1.1.25 审计 P2 #4）。取消时靠它把偏移推进到
    /// 「已处理事件」的边界，重启后不必整批重放；0 表示未知（旧构造点不填）。
    /// </summary>
    public long LineEnd { get; init; }
}

public sealed record LogReadResult(
    IReadOnlyList<WorkshopLogEvent> Events,
    long NextOffset,
    long FileLength,
    bool Reset);

public sealed class WorkshopLogReader
{
    private static readonly Regex LineRegex = new(
        @"^\[(?<ts>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\]\s*(?:\[AppID\s+(?<app>\d+)\]\s*)?(?<msg>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex UnsubscribedRegex = new(
        @"^Unsubscribed from item (?<id>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex RemoveUnsubscribedRegex = new(
        @"^Detected workshop change\s*:\s*removing unsubscribed item (?<id>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex RemoveUnknownRegex = new(
        @"^Detected workshop change\s*:\s*removing unknown item (?<id>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ChangedRegex = new(
        @"^Detected workshop change\s*:\s*changed cached item (?<id>\d+)(?:,\s*new manifest (?<manifest>\S+))?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex DetailsFailedRegex = new(
        @"^Get details for item (?<id>\d+) failed\s*:\s*(?<reason>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly uint _appId;
    private readonly Dictionary<uint, string> _lastFailure = new();
    private readonly Dictionary<uint, long> _lastUnsubscribeLine = new();
    private readonly Dictionary<uint, LogEventKind> _lastRemoval = new();
    private readonly Dictionary<uint, WorkshopLogEvent> _lastRemovalEvent = new();
    private long _lastAppId;
    private long _lineNumber;

    public WorkshopLogReader(uint appId)
    {
        _appId = appId;
    }

    /// <summary>该 id 最近一次删除事件的类型（只读，不影响后续判定）。</summary>
    public LogEventKind? LastRemoval(uint id)
    {
        // v1.1.25：这两张表由轮询线程写、对账线程读，必须和写侧同一把锁，
        // 否则 Dictionary 在扩容瞬间被读会抛 InvalidOperationException（"集合已修改"）。
        lock (_historyLock)
            return _lastRemoval.TryGetValue(id, out var kind) ? kind : null;
    }

    /// <summary>最后一次删除事件的完整记录（行号/时间/原因），用于备份触发详情。</summary>
    public WorkshopLogEvent? LastRemovalEvent(uint id)
    {
        lock (_historyLock)
            return _lastRemovalEvent.TryGetValue(id, out var evt) ? evt : null;
    }

    /// <summary>
    /// 忘掉该 id 的删除历史（v1.1.24）。
    /// </summary>
    /// <remarks>
    /// 删除记录代表"上一次内容是怎么消失的"，它只在内容**还没有回来**时有意义。
    /// 一旦内容重新出现（影子建成、收到工坊更新），旧记录就过期了：
    /// 若还留着，下一次内容真的消失时会被当成"用户当初取消过订阅"，
    /// 于是只删影子、不备份——这是本项目唯一会静默丢一张壁纸的路径。
    /// </remarks>
    public void ClearRemoval(uint id)
    {
        lock (_historyLock)
        {
            _lastRemoval.Remove(id);
            _lastRemovalEvent.Remove(id);
        }
    }

    public void ClearRemovalHistory()
    {
        lock (_historyLock)
        {
            _lastRemoval.Clear();
            _lastRemovalEvent.Clear();
        }
    }

    /// <summary>删除历史的互斥锁：读日志在轮询线程，清理在事件/对账线程，两个都可能碰到这几张表。</summary>
    private readonly object _historyLock = new();

    /// <summary>清空全部日志历史（重新读日志 / 日志被截断重写时调用）；与读写侧共用同一把锁。</summary>
    public void ResetHistory()
    {
        lock (_historyLock)
        {
            _lastFailure.Clear();
            _lastUnsubscribeLine.Clear();
            _lastRemoval.Clear();
            _lastRemovalEvent.Clear();
            _lastAppId = 0;
            _lineNumber = 0;
        }
    }

    /// <summary>单次读取的上限：一次启动最多读这么多字节，超出的部分从该位置继续（工坊日志正常只有几 MB）。</summary>
    public const int MaxReadBytes = 8 * 1024 * 1024;

    /// <summary>被上限截断时为 true：调用方应当尽快再读一次，把剩余部分补齐。</summary>
    public bool LastReadTruncated { get; private set; }

    /// <summary>累计跳过的“超长且无换行”的字节数（只可能是日志损坏；跳过是为了不卡死在这一行）。</summary>
    public long SkippedOversizeLines { get; private set; }

    public LogReadResult ReadFrom(string path, long offset)
    {
        LastReadTruncated = false;
        if (!File.Exists(path))
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, 0, false);

        // 先只取长度：轮询绝大多数时候没有新内容，这时不该开句柄（阶段一高危 #1：空转也白开一次流）。
        long length;
        try
        {
            length = new FileInfo(path).Length;
        }
        catch (FileNotFoundException)
        {
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, 0, false);
        }
        catch (DirectoryNotFoundException)
        {
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, 0, false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 文件正被 Steam 独占/卷暂时不可用：这一轮当作"没有新内容"，保持偏移不动。
            // 旧实现会把异常一路抛到轮询循环，把状态刷成"错误"并停止推进。
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, offset, false);
        }

        var reset = false;

        if (offset < 0 || offset > length)
        {
            offset = 0;
            reset = true;
        }

        if (offset == length)
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), length, length, reset);

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        // stat 与 open 之间文件可能被截断，以开流后的长度为准再判一次。
        length = stream.Length;
        if (offset > length)
        {
            offset = 0;
            reset = true;
        }

        if (offset == length)
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), length, length, reset);

        // 一次最多读 MaxReadBytes：日志涨到 GB 级时，按剩余长度整块 new 会直接 OOM（阶段二 #4）。
        var available = length - offset;
        var limit = (int)Math.Min(available, MaxReadBytes);
        LastReadTruncated = available > MaxReadBytes;

        stream.Seek(offset, SeekOrigin.Begin);
        var buffer = new byte[limit];
        var read = 0;
        while (read < buffer.Length)
        {
            var n = stream.Read(buffer, read, buffer.Length - read);
            if (n <= 0)
                break;
            read += n;
        }

        if (read <= 0)
            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, length, reset);

        var lastNewline = Array.LastIndexOf(buffer, (byte)'\n', read - 1, read);
        if (lastNewline < 0)
        {
            // v1.1.25：判据从 LastReadTruncated 改成"窗口本身是满的"。
            // 旧写法漏掉一种情况：文件正好在 MaxReadBytes 处结束且没有换行，
            // 此时 available == MaxReadBytes，LastReadTruncated 为 false，但这一行确实超长，
            // 于是每一轮都从同一偏移重读 8MB、永远不推进（空转 IO，日志永久卡住）。
            // 反过来不能只写 read == limit：文件末尾的短半行也满足 read == limit
            // （limit = available < MaxReadBytes），那种必须不推进偏移（RunP3 有断言）。
            if (read == limit && limit == MaxReadBytes)
            {
                SkippedOversizeLines++;
                return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset + read, length, reset);
            }

            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, length, reset);
        }

        // v1.1.25 审计 P2 #4：改成按字节扫换行，这样每个事件都带上"这一行在文件里的结束偏移"，
        // 取消时才能把偏移推进到已处理事件之后，而不是整批回退重放。
        var events = new List<WorkshopLogEvent>();
        var lineStart = 0;
        for (var i = 0; i <= lastNewline; i++)
        {
            if (buffer[i] != (byte)'\n')
                continue;

            var lineEnd = i + 1;
            var line = Encoding.UTF8.GetString(buffer, lineStart, lineEnd - lineStart);
            if (offset == 0 && lineStart == 0 && line.Length > 0 && line[0] == '\uFEFF')
                line = line[1..];

            line = line.TrimEnd('\r', '\n');
            lineStart = lineEnd;

            _lineNumber++;
            var parsed = ParseLine(line);
            if (parsed != null)
                events.Add(parsed with { LineEnd = offset + lineEnd });
        }

        return new LogReadResult(events, offset + lastNewline + 1, length, reset);
    }

    // 删除历史的读写都在 _historyLock 内：轮询线程解析新行、
    // 对账/事件线程清理过期历史，两边可能同时碰到这几张表。
    private WorkshopLogEvent? ParseLine(string line)
    {
        lock (_historyLock)
            return ParseLineLocked(line);
    }

    private WorkshopLogEvent? ParseLineLocked(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        var match = LineRegex.Match(line);
        if (!match.Success)
            return null;

        var appText = match.Groups["app"].Value;
        if (!string.IsNullOrEmpty(appText))
        {
            if (!long.TryParse(appText, out _lastAppId))
                return null;
        }

        if (_lastAppId != _appId)
            return null;

        DateTime? timestamp = null;
        if (DateTime.TryParseExact(
                match.Groups["ts"].Value,
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedTime))
        {
            timestamp = parsedTime;
        }

        var message = match.Groups["msg"].Value.TrimEnd();
        var lineNumber = _lineNumber;

        var details = DetailsFailedRegex.Match(message);
        if (details.Success && uint.TryParse(details.Groups["id"].Value, out var failedId))
        {
            _lastFailure[failedId] = details.Groups["reason"].Value.Trim();
            return new WorkshopLogEvent(LogEventKind.DetailsFailed, failedId, timestamp, message, lineNumber, _lastFailure[failedId]);
        }

        var unsubscribed = UnsubscribedRegex.Match(message);
        if (unsubscribed.Success && uint.TryParse(unsubscribed.Groups["id"].Value, out var unsubId))
        {
            _lastUnsubscribeLine[unsubId] = lineNumber;
            return new WorkshopLogEvent(LogEventKind.Unsubscribed, unsubId, timestamp, message, lineNumber, null);
        }

        var removeUnsubscribed = RemoveUnsubscribedRegex.Match(message);
        if (removeUnsubscribed.Success && uint.TryParse(removeUnsubscribed.Groups["id"].Value, out var removeUnsubId))
        {
            // v1.1.30：用户决定把 Steam 发出的所有删除指令都当"可能还有唯一副本"处理：
            // removing unsubscribed item 也归入 RemovalUnknown 走备份，不再只删影子。
            // 主动退订的副本由用户自己在备份目录删除；程序绝不因订阅列表变化静默丢一张。
            var reason = _lastUnsubscribeLine.Remove(removeUnsubId)
                ? "用户取消订阅（统一备份，由用户自行删除备份）"
                : "订阅列表移除（统一备份，由用户自行删除备份）";
            var removalEvent = new WorkshopLogEvent(LogEventKind.RemovalUnknown, removeUnsubId, timestamp, message, lineNumber, reason);
            _lastRemoval[removeUnsubId] = LogEventKind.RemovalUnknown;
            _lastRemovalEvent[removeUnsubId] = removalEvent;
            return removalEvent;
        }

        var removeUnknown = RemoveUnknownRegex.Match(message);
        if (removeUnknown.Success && uint.TryParse(removeUnknown.Groups["id"].Value, out var removeUnknownId))
        {
            var reason = _lastFailure.TryGetValue(removeUnknownId, out var failure)
                ? failure
                : "作品不可用（作者删除或下架）";
            _lastRemoval[removeUnknownId] = LogEventKind.RemovalUnknown;
            var unknownEvent = new WorkshopLogEvent(LogEventKind.RemovalUnknown, removeUnknownId, timestamp, message, lineNumber, reason);
            _lastRemovalEvent[removeUnknownId] = unknownEvent;
            return unknownEvent;
        }

        var changed = ChangedRegex.Match(message);
        if (changed.Success && uint.TryParse(changed.Groups["id"].Value, out var changedId))
        {
            // 内容又回来了（工坊更新）：上一次"内容消失"的历史到此过期。
            // 留着它会让未来的真实下架被误判成取消订阅，从而不备份、直接删影子。
            _lastRemoval.Remove(changedId);
            _lastRemovalEvent.Remove(changedId);
            _lastFailure.Remove(changedId);
            return new WorkshopLogEvent(LogEventKind.ChangedCached, changedId, timestamp, message, lineNumber, changed.Groups["manifest"].Value);
        }

        return null;
    }
}
