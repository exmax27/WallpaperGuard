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
    string? Detail);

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

    public LogEventKind? LastRemoval(uint id) => _lastRemoval.TryGetValue(id, out var kind) ? kind : null;

    /// <summary>最后一次删除事件的完整记录（行号/时间/原因），用于备份触发详情。</summary>
    public WorkshopLogEvent? LastRemovalEvent(uint id) =>
        _lastRemovalEvent.TryGetValue(id, out var evt) ? evt : null;

    public void ResetHistory()
    {
        _lastFailure.Clear();
        _lastUnsubscribeLine.Clear();
        _lastRemoval.Clear();
        _lastRemovalEvent.Clear();
        _lastAppId = 0;
        _lineNumber = 0;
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
            if (read == limit && LastReadTruncated)
            {
                // 读满一整块仍没有换行（超长单行）：跳过，否则下一轮会从同一位置无限重读。
                // 注意必须同时满足“还有剩余未读”：文件末尾的半行不该推进偏移（RunP3 有断言）。
                SkippedOversizeLines++;
                return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset + read, length, reset);
            }

            return new LogReadResult(Array.Empty<WorkshopLogEvent>(), offset, length, reset);
        }

        var text = Encoding.UTF8.GetString(buffer, 0, lastNewline + 1);
        if (offset == 0 && text.Length > 0 && text[0] == '\uFEFF')
            text = text[1..];

        var events = new List<WorkshopLogEvent>();
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            _lineNumber++;
            var parsed = ParseLine(line);
            if (parsed != null)
                events.Add(parsed);
        }

        return new LogReadResult(events, offset + lastNewline + 1, length, reset);
    }

    private WorkshopLogEvent? ParseLine(string line)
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
            var reason = _lastUnsubscribeLine.ContainsKey(removeUnsubId)
                ? "用户取消订阅"
                : "取消订阅记录";
            _lastRemoval[removeUnsubId] = LogEventKind.RemovalUnsubscribed;
            var unsubscribeEvent = new WorkshopLogEvent(LogEventKind.RemovalUnsubscribed, removeUnsubId, timestamp, message, lineNumber, reason);
            _lastRemovalEvent[removeUnsubId] = unsubscribeEvent;
            return unsubscribeEvent;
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
            return new WorkshopLogEvent(LogEventKind.ChangedCached, changedId, timestamp, message, lineNumber, changed.Groups["manifest"].Value);
        }

        return null;
    }
}
