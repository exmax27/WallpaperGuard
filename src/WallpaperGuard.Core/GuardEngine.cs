using System.Collections.Concurrent;
using System.Text.Json;

namespace WallpaperGuard.Core;

public sealed record GuardStatus(
    int ProtectedCount,
    string Phase,
    string? LastError,
    string? LastBackupPath,
    DateTime UpdatedUtc,
    BackupDetail? LastBackupDetail = null,
    DateTime? PauseUntilUtc = null,
    BackupInventory? BackupUsage = null,
    DiskSpace? Disk = null,
    ShadowHealth? Health = null);

/// <summary>最近一次备份的触发详情：谁触发的、触发的是哪条工坊日志、备份成功还是失败。</summary>
public sealed record BackupDetail(
    uint ItemId,
    string BackupPath,
    bool Success,
    string Reason,
    string? Error,
    WorkshopLogEvent? Trigger,
    DateTime Utc,
    string LogPath = "");

public sealed record ReconcileSummary(
    int ShadowsBuilt,
    int ShadowsRefreshed,
    int Backups,
    int Cleaned,
    int DestinationExists,
    int Unrecoverable,
    int Failed);

public sealed class GuardState
{
    public string LogPath { get; set; } = "";
    public long Offset { get; set; }
    public long CreationTimeUtcTicks { get; set; }
    public DateTime SavedUtc { get; set; }
}

internal sealed class StateStore
{
    private readonly string _path;
    private readonly Logger _log;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public StateStore(string path, Logger log)
    {
        _path = path;
        _log = log;
    }

    public GuardState? Load()
    {
        if (!File.Exists(_path))
            return null;

        try
        {
            return JsonSerializer.Deserialize<GuardState>(PathUtil.ReadAllTextLimited(_path, 4 * 1024 * 1024), JsonOptions);
        }
        catch (Exception ex)
        {
            _log.Warn($"偏移状态损坏，将从头读取日志：{ex.Message}");
            try
            {
                File.Move(_path, _path + $".bad-{DateTime.Now:yyyyMMddHHmmss}", true);
            }
            catch
            {
                // 状态损坏不阻断保护。
            }
            return null;
        }
    }

    public void Save(GuardState state)
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(tmp, _path, true);
        }
        catch (Exception ex)
        {
            _log.Warn($"偏移状态保存失败：{ex.Message}");
        }
    }
}

public sealed class GuardEngine
{
    private readonly AppConfig _config;
    private readonly Logger _log;
    private readonly INotifier _notifier;
    private readonly ShadowStore _shadows;
    private readonly WorkshopLogReader _reader;
    private readonly string _logPath;
    private readonly string _statePath;
    private readonly StateStore _stateStore;
    private readonly SemaphoreSlim _reconcileGate = new(1, 1);
    private readonly object _primeGate = new();
    private readonly object _statusGate = new();
    private readonly object _indexGate = new();
    private readonly ConcurrentDictionary<uint, object> _itemLocks = new();
    private readonly ConcurrentDictionary<uint, DateTime> _pendingUpdates = new();
    private readonly CancellationTokenSource _stop = new();
    private Dictionary<uint, WorkshopItem> _contentById = new();
    private Dictionary<uint, string?> _acfTimes = new();
    private GuardStatus _status;
    private string? _lastError;
    private string? _lastBackupPath;
    private BackupDetail? _lastBackupDetail;
    private long _offset;
    private long _logCreationTicks;
    private bool _primed;
    private bool _firstReconcile = true;
    private int _started;
    private Task? _loop;

    // v1.1.25 审计 P2 #7：建影子失败时不再逐条 UpdateStatus + 弹气泡。
    // 一千张壁纸同时失败会变成一千次 UI 投递和一千个气泡，界面直接卡死；改成只发首例、收尾汇总。
    private string? _buildErrorNotice;
    private int _buildErrorCount;

    // v1.1.25 审计 P2 #8：记住自动对账自己写下的错误，成功一轮后只清自己那条。
    private string? _autoReconcileError;

    // v1.1.25 审计 P2 #3：刷新失败的待办不再被摘掉，但要避免每轮都记一条同样的警告。
    private readonly HashSet<uint> _refreshWarned = new();

    // v1.2.1：刷新失败的待办按指数退避重排（延迟 × 2^次数，上限 5 分钟），同一个 id 只在第一次失败时记 WARN。
    // 旧实现每 PollSeconds（默认 2 秒）轮询都把失败条目重排成「10 秒后重试」，内容目录长期不存在的条目
    // （例如 Steam 早就删掉的 3087036699）于是每 10 秒刷一条同样的警告，一天上万行，把真正的告警埋掉。
    private readonly ConcurrentDictionary<uint, int> _refreshAttempts = new();
    private const int RefreshMaxBackoffSeconds = 300;

    // v1.2.1：同一组「读不到的库」只在变化时或每 30 分钟提示一次。
    // 三个闸分开：一条闸只认一条消息，否则两组提示会交替刷新闸门、退化成每轮都写。
    private readonly ScanWarningGate _scanWarnings = new();       // 传给 SteamWorkshop.Scan（库读不到）
    private readonly ScanWarningGate _acfWarnings = new();        // ACF 读取失败
    private readonly ScanWarningGate _reconcileWarnings = new();  // 跳过孤儿影子回收
    private volatile bool _paused;
    private DateTime? _pauseUntilUtc;
    private volatile bool _resumeReconcilePending;
    private BackupInventory? _backupUsage;
    private DiskSpace? _diskSpace;
    private ShadowHealth? _shadowHealth;
    private int _healthScanning;
    private readonly IRecycler _recycler;

    // ===== 自动对账（v1.1.22）=====
    // 工坊日志只报下架/更新/取消订阅，新订阅没有任何事件，因此靠周期性轻量扫描内容目录补建影子。
    // _autoScanned 是单飞标记（同 _healthScanning）：扫描本身不上锁，但与对账并跑没有意义。
    private int _autoScanned;
    private DateTime? _lastAutoScanUtc;

    public GuardEngine(
        AppConfig config,
        Logger log,
        INotifier? notifier = null,
        string? statePath = null,
        string? logPath = null,
        IRecycler? recycler = null)
    {
        _config = config;
        _recycler = recycler ?? ShellRecycler.Instance;
        // 调用方可能直接把配置对象传进来（含手改后为空的路径）：同样只逐项退回默认值，不让构造抛异常。
        var pathProblems = _config.NormalizePaths();
        if (pathProblems.Count > 0)
            log.Warn($"配置里的路径无效，已改用默认值：{string.Join("；", pathProblems)}");
        _log = log;
        _notifier = notifier ?? NullNotifier.Instance;
        _shadows = new ShadowStore(_config, log);
        _reader = new WorkshopLogReader(_config.AppId);
        _logPath = logPath ?? Path.Combine(_config.SteamPath, "logs", "workshop_log.txt");
        _statePath = statePath ?? Path.Combine(AppConfig.DataDir, "state.json");
        _stateStore = new StateStore(_statePath, log);
        _status = new GuardStatus(_shadows.ShadowIds().Count, "未启动", null, null, DateTime.UtcNow);
    }

    public string LogFilePath => _logPath;
    public string StateFilePath => _statePath;

    public GuardStatus Status
    {
        get
        {
            lock (_statusGate)
                return _status;
        }
    }

    public event Action<GuardStatus>? StatusChanged;

    /// <summary>是否处于“暂停监控”状态：暂停期间不读日志、不推进偏移，事件留到恢复后处理。</summary>
    public bool IsPaused
    {
        get
        {
            lock (_statusGate)
                return _paused;
        }
    }

    /// <summary>暂停结束时刻（UTC）；未暂停时为 null。</summary>
    public DateTime? PauseUntilUtc
    {
        get
        {
            lock (_statusGate)
                return _paused ? _pauseUntilUtc : null;
        }
    }

    /// <summary>暂停监控：到点自动恢复并补一次对账；重启后不保留暂停状态。</summary>
    public void Pause(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "暂停时长必须大于零。");

        DateTime until;
        lock (_statusGate)
        {
            _paused = true;
            until = DateTime.UtcNow + duration;
            _pauseUntilUtc = until;
        }

        _log.Info($"暂停监控：{duration.TotalMinutes:0.#} 分钟（到 {until.ToLocalTime():HH:mm:ss}）。");
        UpdateStatus("已暂停");
        Notify(NotificationLevel.Info, "已暂停监控", $"暂停 {duration.TotalMinutes:0.#} 分钟，恢复后会自动补一次对账。");
    }

    /// <summary>立即恢复监控；恢复后由轮询循环补一次对账，避免暂停期间漏掉的下架。</summary>
    public void Resume(string reason = "手动恢复")
    {
        lock (_statusGate)
        {
            if (!_paused)
                return;
            _paused = false;
            _pauseUntilUtc = null;
        }

        _resumeReconcilePending = true;
        _log.Info($"恢复监控：{reason}。");
        UpdateStatus("监控中");
        Notify(NotificationLevel.Info, "已恢复监控", reason);
    }

    /// <summary>剩余暂停时间；未暂停返回 null，已到点返回 <see cref="TimeSpan.Zero"/>。</summary>
    private TimeSpan? RemainingPause()
    {
        lock (_statusGate)
        {
            if (!_paused)
                return null;

            if (_pauseUntilUtc is { } until)
            {
                var left = until - DateTime.UtcNow;
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }

            return TimeSpan.Zero;
        }
    }

    /// <summary>结束暂停（到点或恢复）：回到监控中，并补一次对账。</summary>
    private async Task EndPauseAsync(string reason, CancellationToken ct)
    {
        lock (_statusGate)
        {
            _paused = false;
            _pauseUntilUtc = null;
        }

        _log.Info($"恢复监控：{reason}。");
        UpdateStatus("监控中");
        Notify(NotificationLevel.Info, "已恢复监控", reason);

        try
        {
            var summary = await ReconcileAsync(ct).ConfigureAwait(false);
            _log.Info($"恢复监控后对账：建 {summary.ShadowsBuilt}，刷新 {summary.ShadowsRefreshed}，备份 {summary.Backups}，清理 {summary.Cleaned}。");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("恢复监控后对账失败", ex);
        }
    }

    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
            return;

        UpdateStatus("启动对账", clearError: true);
        _loop = Task.Run(async () =>
        {
            try
            {
                await ReconcileAsync(_stop.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _log.Error("启动对账失败", ex);
                UpdateStatus("错误", error: ex.Message);
                Notify(NotificationLevel.Error, "WallpaperGuard 对账失败", ex.Message);
            }

            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    await PollOnceAsync(_stop.Token).ConfigureAwait(false);

                    // 手动恢复后补一次对账（暂停期间可能漏掉下架）。
                    if (_resumeReconcilePending)
                    {
                        _resumeReconcilePending = false;
                        await ReconcileAsync(_stop.Token).ConfigureAwait(false);
                    }

                    // 自动对账（v1.1.22）：新订阅的壁纸没有任何工坊日志事件，
                    // 这里按 AutoReconcileSeconds 做一次轻量内容扫描，发现新 id 就补建影子。
                    await AutoReconcileIfDueAsync(_stop.Token).ConfigureAwait(false);

                    await ProcessPendingUpdatesAsync(false, _stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _log.Error("日志监听失败", ex);
                    UpdateStatus("错误", error: ex.Message);
                }

                try
                {
                    // 兜底夹一下：配置由加载链 ApplyRuntimeLimits 钳位，但 Clone/手写配置仍可能给出 0，
                    // 而 Task.Delay(<=0 以外的负数) 会抛 ArgumentOutOfRange — 那会直接结束整个轮询循环。
                    await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, _config.PollSeconds)), _stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // 退避也不能让循环死掉：宁可慢一轮，也要继续监听。
                    _log.Warn($"轮询间隔无效（{_config.PollSeconds}s），本轮按 1s 继续：{ex.Message}");
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(1), _stop.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        });
    }

    public async Task StopAsync()
    {
        _stop.Cancel();
        if (_loop != null)
        {
            try
            {
                await _loop.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 正常停止。
            }
        }
    }

    /// <summary>
    /// 自动对账：按 <see cref="AppConfig.AutoReconcileSeconds"/> 定期轻量扫描内容目录，
    /// 发现「内容目录里有、影子目录里没有」的壁纸就补建影子。
    /// </summary>
    /// <remarks>
    /// 为什么不能只靠工坊日志：用户订阅新壁纸时 Steam 不写任何事件，日志里完全没有痕迹。
    /// 为什么扫描很便宜：<see cref="SteamWorkshop.ScanItems"/> 只枚举目录名，不读 ACF、不读 project.json，
    /// 1000 张约 1 毫秒，所以两分钟一次对磁盘没有可感知的负担。
    /// <para>
    /// 为什么不能顺手跑整轮对账（v1.1.23 修复）：<see cref="SteamWorkshop.ScanItems"/> 碰到读不了的库
    /// 只记一条 WARN 就跳过那一整个库，这时「影子有、内容不在」的条目会凭空变多。整轮对账会把它们
    /// 当孤儿回收，几秒内就把影子搬进备份——可源内容其实还躺在那个没被读到的库里，影子一旦搬走，
    /// 这张壁纸就再也不受保护了。所以自动对账只走 <see cref="BuildMissingShadowsAsync"/>：
    /// 「内容在、影子不在」有确定证据（内容目录就在那儿），「内容不在」没有。
    /// 删除侧仍由工坊日志事件与整轮对账负责，它们不靠这一轮枚举的完整性。
    /// </para>
    /// 暂停期间完全不扫：暂停的语义就是「别看磁盘」，恢复后由 EndPauseAsync 补一次整轮对账。
    /// </remarks>
    private async Task AutoReconcileIfDueAsync(CancellationToken ct)
    {
        if (IsPaused)
            return;

        var seconds = AutoReconcilePolicy.Clamp(_config.AutoReconcileSeconds);
        var now = DateTime.UtcNow;
        if (!AutoReconcilePolicy.IsDue(now, _lastAutoScanUtc, seconds))
            return;

        if (Interlocked.Exchange(ref _autoScanned, 1) != 0)
            return;

        try
        {
            _lastAutoScanUtc = now;

            // v1.1.24：扫描结果带完整性。这里只补建、不回收，所以不完整也不影响正确性；
            // 但仍要记一条日志，方便事后解释"为什么这张没被自动接管"。
            // v1.2.1：走去重闸——这条扫描每两分钟跑一次，读不到的库不变时不该每轮都写。
            var scan = SteamWorkshop.Scan(_config.AppId, _config.SteamPath, _log, default, _scanWarnings);
            if (scan.Complete)
                _scanWarnings.Reset();
            var scanned = scan.Items;
            var content = new Dictionary<uint, WorkshopItem>(scanned.Count);
            var contentIds = new List<uint>(scanned.Count);
            foreach (var item in scanned)
            {
                content[item.Id] = item;
                contentIds.Add(item.Id);
            }

            // v1.1.25 审计 P2 #8：这一轮扫得动，说明磁盘是好的，把自己上一轮留下的错误清掉。
            // 以前只有「有影子要补建」才会走到 UpdateStatus，没有待建时直接 return，
            // 于是卷一时不可用之后红色错误态会一直挂着，用户以为还在坏。
            ClearAutoReconcileError();

            var shadowIds = _shadows.ShadowIds();

            // v1.2.2：影子根被外部整根清空时，ShadowIds() 静默返回空列表，于是这一轮把全部壁纸
            // 判成「还没建影子」重建一遍。2026-12-12 就是这么丢了 1120 张（每跑一次自检丢一次），
            // 日志里只有一条普通的「发现 1120 张」，看不出是根被删了。这里显式点出来，并把归属
            // 标记补回去（标记只在构造时写，根被删掉后不会自己回来）。
            if (shadowIds.Count == 0 && _shadows.IndexedCount > 0)
            {
                _log.Error($"影子目录像是被外部清空了：索引里有 {_shadows.IndexedCount} 张，磁盘上一张都没有" +
                           $"（{_shadows.ShadowRoot}）。这一轮会把它们全部重建，请确认不是误删。");
                _shadows.RestoreMarker();
            }
            else if (shadowIds.Count > 0)
            {
                _shadows.RestoreMarker();
            }

            var missing = AutoReconcilePolicy.MissingShadows(contentIds, shadowIds, _config.IgnoreItemIds);
            if (missing.Count == 0)
                return;

            _log.Info($"自动对账：发现 {missing.Count} 张新壁纸还没建影子（{AutoReconcilePolicy.Describe(missing)}），开始补建。");
            ct.ThrowIfCancellationRequested();

            // 只补建，不回收（v1.1.23）：这一轮的枚举结果不能证明「没枚举到的就是被删了」。
            var summary = await BuildMissingShadowsAsync(missing, content, ct).ConfigureAwait(false);
            _log.Info($"自动对账完成：建 {summary.ShadowsBuilt}，失败 {summary.Failed}。");

            // 新订阅的壁纸第一次被接管时说一声：用户不必再去点「立即对账」确认有没有生效。
            if (summary.ShadowsBuilt > 0 && !_config.DryRun)
                Notify(NotificationLevel.Info, DashboardText.AutoProtectTitle, DashboardText.AutoProtectBody(summary.ShadowsBuilt));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 自动对账失败不能打断监控循环：记日志、记状态，下一轮还会再试。
            _log.Error("自动对账失败", ex);
            _autoReconcileError = ex.Message;
            UpdateStatus("监控中", error: ex.Message);
        }
        finally
        {
            Volatile.Write(ref _autoScanned, 0);
        }
    }

    /// <summary>
    /// 只补建这批缺失的影子，<b>不回收任何孤儿</b>——自动对账（v1.1.23 起）只走这条路。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="ReconcileCore"/> 的区别只有一处：它绝不调用 ProcessOrphanShadowLocked。
    /// 「内容在、影子不在」有确定证据（内容目录就在那儿），「影子在、内容不在」没有——
    /// 多库枚举少读一个库时，孤儿集合里就混着其实还在的壁纸，把它们备份等于白白丢掉这张影子的唯一价值。
    /// 删除侧不靠这一轮枚举：工坊日志事件与整轮对账各自都有更可靠的证据。
    /// </remarks>
    private async Task<ReconcileSummary> BuildMissingShadowsAsync(
        IReadOnlyList<uint> missing,
        IReadOnlyDictionary<uint, WorkshopItem> content,
        CancellationToken ct)
    {
        await _reconcileGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ct.ThrowIfCancellationRequested();

            var built = 0;
            var failed = 0;
            using var indexBatch = _shadows.BeginIndexBatch();
            var ignore = new HashSet<uint>(_config.IgnoreItemIds);

            foreach (var id in missing)
            {
                ct.ThrowIfCancellationRequested();
                if (ignore.Contains(id) || !content.TryGetValue(id, out var item))
                    continue;

                lock (GetItemLock(id))
                {
                    // 抢到锁时可能已被别的路径建好了（事件路径与这里并跑）。
                    if (_shadows.HasShadow(id))
                        continue;

                    if (_config.DryRun)
                    {
                        _log.Info($"演练：将建立影子 {id}（{item.ContentPath}）");
                        built++;
                        continue;
                    }

                    var build = _shadows.Build(id, item.ContentPath, GetAcfTime(id), ct);
                    if (build.Success)
                    {
                        // 内容回来了，上一次删除历史过期（v1.1.24）。
                        _reader.ClearRemoval(id);
                        built++;
                        continue;
                    }

                    failed++;
                    NoteBuildFailure(id, build.Error);
                }
            }

            FlushBuildFailures();

            // 与整轮对账一样刷新容量与磁盘余量；体检仍旧交给后台，别压在轮询循环上。
            RefreshEnvironment(includeHealth: false);
            UpdateStatus("监控中", clearError: failed == 0, error: failed > 0 ? _lastError : null);

            return new ReconcileSummary(built, 0, 0, 0, 0, 0, failed);
        }
        finally
        {
            _reconcileGate.Release();
        }
    }

    /// <param name="ct">取消令牌。</param>
    /// <param name="ignorePause">
    /// 用户在主界面/托盘亲手点了「立即对账」时传 true（v1.1.25 审计 P2 #9）。
    /// 否则暂停期间排队的对账（启动对账、恢复后补对账、自动对账）一律跳过：
    /// 暂停的语义是「这段时间别动影子」，而排队中的对账拿的是暂停前的快照。
    /// </param>
    public async Task<ReconcileSummary> ReconcileAsync(CancellationToken ct = default, bool ignorePause = false)
    {
        await _reconcileGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ct.ThrowIfCancellationRequested();

            if (!ignorePause && IsPaused)
            {
                _log.Info("已暂停监控，跳过本轮对账（暂停期间不动影子）。");
                return new ReconcileSummary(0, 0, 0, 0, 0, 0, 0);
            }

            // v1.1.25 审计 P1 #1：WaitAsync 在信号量空闲时是同步完成的，于是 ReconcileCore 会
            // 直接在调用线程上跑完整轮磁盘作业——「立即对账」的调用方正是 UI 线程
            // （DashboardForm.OnReconcile / 托盘菜单），上千张影子时界面会卡住好几秒甚至十几秒。
            // 这里统一切到线程池；等待期间 UI 线程仍然可以重绘、可以取消。
            return await Task.Run(() => ReconcileCore(ct), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("对账失败", ex);
            UpdateStatus("错误", error: ex.Message);
            Notify(NotificationLevel.Error, "WallpaperGuard 对账失败", ex.Message);
            throw;
        }
        finally
        {
            _reconcileGate.Release();
        }
    }

    /// <summary>列出备份目录里可清理的备份（只读，不碰影子）。</summary>
    public List<BackupItem> ListBackups(CancellationToken ct = default) =>
        BackupCleaner.List(_config.BackupRoot, ct);

    /// <summary>
    /// 把选中的备份移入回收站。与对账共用同一个信号量，避免删掉正在搬运的目录；
    /// 全部走回收站，绝不永久删除。<paramref name="dryRun"/> 为真（或配置里开了演练）时只统计。
    /// </summary>
    public async Task<CleanupResult> CleanupBackupsAsync(
        IReadOnlyCollection<uint> ids,
        bool dryRun = false,
        CancellationToken ct = default)
    {
        await _reconcileGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // 与 ReconcileAsync 同理（v1.1.25 审计 P1 #1）：清理要逐个目录走回收站并实测，
            // 几百张备份时耗时以秒计，绝不能压在 UI 线程上。
            var result = await Task.Run(
                () => BackupCleaner.Recycle(
                    _config.BackupRoot,
                    ids,
                    _recycler,
                    _log,
                    dryRun || _config.DryRun,
                    ct),
                ct).ConfigureAwait(false);

            if (!result.DryRun)
            {
                // 备份少了，容量与磁盘余量都要重算，界面数字才对得上。
                RefreshEnvironment(includeHealth: false);
                UpdateStatus("监控中");
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("清理备份失败", ex);
            UpdateStatus("错误", error: "清理备份失败：" + ex.Message);
            return new CleanupResult(
                ids.Count,
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                ids.ToArray(),
                0,
                false,
                false,
                "清理备份失败：" + ex.Message);
        }
        finally
        {
            _reconcileGate.Release();
        }
    }

    public async Task<int> PollOnceAsync(CancellationToken ct = default)
    {
        // 暂停中：不读日志、不推进偏移，事件留到恢复后统一处理。
        if (RemainingPause() is { } left)
        {
            if (left > TimeSpan.Zero)
                return 0;

            await EndPauseAsync("暂停结束", ct).ConfigureAwait(false);
            return 0;
        }

        EnsurePrimed();

        var (length, ticks, probeOk) = ProbeLog();
        if (probeOk &&
            (length < _offset ||
             (_logCreationTicks != 0 && ticks != 0 && ticks != _logCreationTicks)))
        {
            _reader.ResetHistory();
            _offset = 0;
        }

        var skippedBefore = _reader.SkippedOversizeLines;
        var result = _reader.ReadFrom(_logPath, _offset);
        if (result.Reset)
        {
            _reader.ResetHistory();
            _offset = 0;
            result = _reader.ReadFrom(_logPath, 0);
        }

        // 日志超过单次上限时只读了一段（v1.1.25 审计 P2 #6：原来只补读一轮，
        // 积压超过 16 MB 时剩下的要靠下一次轮询，而轮询一旦被暂停/退出打断就会把整段积压
        // 当成「已处理」推过去）。现在在轮次内把积压读完，最多 MaxDrainRounds 轮防止长任务卡住轮询。
        const int MaxDrainRounds = 16;
        for (var round = 0; round < MaxDrainRounds && _reader.LastReadTruncated; round++)
        {
            ct.ThrowIfCancellationRequested();
            var rest = _reader.ReadFrom(_logPath, result.NextOffset);
            if (rest.Events.Count > 0)
                result = new LogReadResult(result.Events.Concat(rest.Events).ToList(), rest.NextOffset, rest.FileLength, result.Reset);
            else
                result = result with { NextOffset = rest.NextOffset };
        }

        if (_reader.LastReadTruncated)
            _log.Warn($"工坊日志积压超过本轮读取上限（{WorkshopLogReader.MaxReadBytes} 字节 × {MaxDrainRounds}），剩余部分留到下一次轮询。");

        var skipped = _reader.SkippedOversizeLines - skippedBefore;
        if (skipped > 0)
            _log.Warn($"工坊日志里有 {skipped} 段超长行（超过 {WorkshopLogReader.MaxReadBytes} 字节且无换行）已跳过，可能漏掉其中的事件。");


        // v1.1.25 审计 P2 #4：取消点原来在事件循环里，退出时既不推进偏移也不 SaveState，
        // 重启后会从旧偏移把整批事件重放一遍——重放的 RemovalUnknown 在内容已消失时会显示「无法恢复」。
        // 现在的做法：取消时不再抛，而是把已经处理完的事件数对应的偏移先落盘，再退出循环。
        var handled = 0;
        var cancelled = false;
        foreach (var evt in result.Events)
        {
            if (ct.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }

            try
            {
                await HandleEventAsync(evt, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
                break;
            }
            catch (Exception ex)
            {
                _log.Error($"处理工坊日志事件失败：{evt.Kind} {evt.ItemId}", ex);
                UpdateStatus("错误", error: ex.Message);
            }

            handled++;
        }

        if (cancelled)
        {
            // 只把已处理的那部分事件推过去；剩下的事件留给下一次轮询重新读。
            var resumeOffset = AdvanceOffsetByEvents(result.Events, _offset, result.NextOffset, handled);
            if (resumeOffset != _offset)
            {
                _offset = resumeOffset;
                SaveState();
            }

            _log.Info($"读取工坊日志被取消：已处理 {handled} 条，偏移推进到 {_offset}，其余留到下次。");
            ct.ThrowIfCancellationRequested();
        }

        // 脏检查：没有新字节时偏移没变，不该每 2 秒重写一次 state.json（阶段一高危 #2：
        // 实测空转每 2.0 s 写 170 B，等于磁盘永不空闲）。
        var offsetChanged = result.NextOffset != _offset;
        // 探测失败时 ticks 是 0，不能拿它覆盖已知的创建时刻（否则下次探测成功会被判成「日志换了」）。
        var ticksChanged = probeOk && ticks != _logCreationTicks;
        _offset = result.NextOffset;
        if (probeOk)
            _logCreationTicks = ticks;
        if (offsetChanged || ticksChanged)
            SaveState();

        return result.Events.Count;
    }

    public async Task HandleEventAsync(WorkshopLogEvent evt, CancellationToken ct = default)
    {
        if (evt == null)
            return;

        ct.ThrowIfCancellationRequested();
        if (_config.IgnoreItemIds.Contains(evt.ItemId))
            return;

        switch (evt.Kind)
        {
            case LogEventKind.RemovalUnsubscribed:
                HandleUnsubscribedRemoval(evt.ItemId);
                break;

            case LogEventKind.RemovalUnknown:
                HandleUnknownRemoval(evt.ItemId, ct, evt);
                break;

            case LogEventKind.ChangedCached:
                ScheduleRefresh(evt.ItemId);
                break;

            case LogEventKind.Unsubscribed:
            case LogEventKind.DetailsFailed:
                break;
        }

        await Task.CompletedTask;
    }

    public async Task<int> ProcessPendingUpdatesAsync(bool force = false, CancellationToken ct = default)
    {
        // 暂停期间不重建影子，待恢复后由轮询自然处理。
        if (IsPaused)
        {
            await Task.CompletedTask;
            return 0;
        }

        var now = DateTime.UtcNow;
        var count = 0;

        foreach (var pair in _pendingUpdates)
        {
            if (!force && pair.Value > now)
                continue;

            ct.ThrowIfCancellationRequested();
            bool refreshed;
            lock (GetItemLock(pair.Key))
            {
                refreshed = RefreshItemLocked(pair.Key, ct);
            }

            // v1.1.25 审计 P2 #3：以前先 TryRemove 再刷新，刷新失败（内容目录一时读不到、
            // 文件被占用）这条待办就永久消失，影子会一直停在旧版本，直到下次整轮对账比较 ACF。
            // 现在只有真刷新成功才摘除；失败则留着重排，下一轮自动重试。
            if (refreshed)
            {
                _pendingUpdates.TryRemove(pair.Key, out _);
                _refreshWarned.Remove(pair.Key);
                _refreshAttempts.TryRemove(pair.Key, out _);
            }
            else if (!force)
            {
                // v1.2.1：失败次数决定重排延迟（指数退避），不再固定 UpdateRefreshDelaySeconds。
                var attempts = _refreshAttempts.AddOrUpdate(pair.Key, 1, (_, n) => n + 1);
                _pendingUpdates[pair.Key] = DateTime.UtcNow.AddSeconds(RefreshBackoffSeconds(_config.UpdateRefreshDelaySeconds, attempts));
            }

            count++;
        }

        await Task.CompletedTask;
        return count;
    }

    private ReconcileSummary ReconcileCore(CancellationToken ct)
    {
        EnsurePrimed();

        // 整轮对账的索引增删合并成一次落盘（阶段一合并计划第三步）。
        // 冷启建 1085 张原先要全量重写 index.json 1085 次（约 270 KB / 1.5 ms 一次）；
        // 作用域结束才写一次，途中被强杀只会丢本轮条目，下次对账按磁盘反查重建。
        using var indexBatch = _shadows.BeginIndexBatch();

        // 上一轮被强杀可能留下 .{id}.building-* / .{id}.copying-*：里面的文件都是硬链接或复制品，
        // 删掉不损失内容；留着会被用户当成正常备份，也会一直占空间。
        _shadows.CleanupStaleTemporaries(ct);
        _shadows.CleanupStaleTemporaries(_config.BackupRoot, ".copying-", ct);

        var (content, acf, scan) = RefreshIndex();
        UpdateStatus("对账中", clearError: true);

        var summary = new Counts();
        var ignore = new HashSet<uint>(_config.IgnoreItemIds);

        // 影子根不属于本程序（路径填成了用户的目录）时绝不回收任何东西。
        if (!_shadows.RootOwned)
        {
            _log.Error($"影子目录不属于本程序，本轮不回收任何影子：{_config.ShadowRoot}");
        }

        // 回收孤儿影子的前提是"这一轮真的读全了"（v1.1.24）。
        // 扫描不完整时（某个库读不到 / 库配置损坏 / 内容目录不见了），没被枚举到的作品可能只是"这次看不见"，
        // 它的影子绝不能搬进备份：影子一搬走，源内容还在也没人保护了。此时只补建、不回收。
        const string skipRecycleNotice = "本轮扫描不完整，跳过孤儿影子回收（只补建不回收），以免把读不到的库里的影子误备份。";
        if (!scan.Complete)
        {
            if (_reconcileWarnings.ShouldLog(skipRecycleNotice, DateTime.UtcNow))
                _log.Warn(skipRecycleNotice);
        }
        else
        {
            _reconcileWarnings.Reset();
        }

        // 本轮已经按「用户取消订阅」清掉的影子：ProcessOrphanShadowLocked 会顺手作废删除历史，
        // 后面按 id 遍历时 LastRemoval 已查不到，必须靠这个集合记住，否则会误报成「无法恢复」。
        var unsubscribedCleaned = new HashSet<uint>();

        if (scan.Complete && _shadows.RootOwned)
        {
            foreach (var id in _shadows.ShadowIds())
            {
                ct.ThrowIfCancellationRequested();
                if (ignore.Contains(id) || content.ContainsKey(id))
                    continue;

                lock (GetItemLock(id))
                {
                    if (ProcessOrphanShadowLocked(id, summary))
                        unsubscribedCleaned.Add(id);
                }
            }
        }

        var ids = new HashSet<uint>(content.Keys);
        ids.UnionWith(acf.Keys);

        foreach (var id in ids.OrderBy(x => x))
        {
            ct.ThrowIfCancellationRequested();
            if (ignore.Contains(id))
                continue;

            if (!content.TryGetValue(id, out var item))
            {
                if (!_shadows.HasShadow(id))
                {
                    if (unsubscribedCleaned.Contains(id) || _reader.LastRemoval(id) == LogEventKind.RemovalUnsubscribed)
                    {
                        continue;
                    }

                    var existingDest = Path.Combine(_config.BackupRoot, id.ToString());
                    if (Directory.Exists(existingDest))
                    {
                        try
                        {
                            // 只判「有没有文件」：以前用 MeasureDirectory 逐文件 stat 整个备份目录，
                            // 这里只需要区分“已备份”与“无法恢复”，first-file-wins 就够。
                            if (ShadowStore.HasAnyFile(existingDest))
                                continue;
                        }
                        catch
                        {
                            // 目录不可读时继续按无法恢复处理，避免误报已备份。
                        }
                    }

                    summary.Unrecoverable++;
                    _log.Warn($"无法恢复：{id} 既无内容也无影子（ACF 有记录或历史残留）。");
                }
                continue;
            }

            lock (GetItemLock(id))
            {
                var entry = _shadows.GetEntry(id);
                var acfTime = acf.TryGetValue(id, out var time) ? time : null;
                var hadShadow = _shadows.HasShadow(id);
                var needRefresh = !hadShadow ||
                    entry == null ||
                    (acfTime != null && !string.Equals(entry.TimeUpdated, acfTime, StringComparison.Ordinal));

                if (!needRefresh)
                    continue;

                if (_config.DryRun)
                {
                    _log.Info($"演练：将{(hadShadow ? "刷新" : "建立")}影子 {id}（{item.ContentPath}）");
                    if (hadShadow) summary.Refreshed++;
                    else summary.Built++;
                    continue;
                }

                var build = _shadows.Build(id, item.ContentPath, acfTime, ct);
                if (build.Success)
                {
                    // 内容已经回来（影子建/刷新成功），上一次删除的历史到此过期（v1.1.24）。
                    _reader.ClearRemoval(id);
                    if (hadShadow) summary.Refreshed++;
                    else summary.Built++;
                    if ((summary.Built + summary.Refreshed) % 10 == 0)
                        _log.Info($"首次对账进度：已处理 {summary.Built + summary.Refreshed} 张，当前 {id}。");
                }
                else
                {
                    summary.Failed++;
                    NoteBuildFailure(id, build.Error);
                }
            }
        }

        FlushBuildFailures();

        // 对账结束重算备份容量与磁盘余量（轻量），体检改到后台跑：
        // 实测 1085 张影子 / 18,498 文件要 1345 ms，压在启动关键路径上会让“监控中”迟到（阶段一高危 #4）。
        RefreshEnvironment(includeHealth: false);
        UpdateStatus("监控中", clearError: summary.Failed == 0, error: summary.Failed > 0 ? _lastError : null);
        ScheduleHealthScan();
        var result = new ReconcileSummary(
            summary.Built,
            summary.Refreshed,
            summary.Backups,
            summary.Cleaned,
            summary.DestinationExists,
            summary.Unrecoverable,
            summary.Failed);

        if (_firstReconcile)
        {
            _firstReconcile = false;
            if (!_config.DryRun)
            {
                var level = summary.Failed > 0 ? NotificationLevel.Warning : NotificationLevel.Info;
                Notify(level, "WallpaperGuard 已开始保护",
                    $"影子 {summary.Built + summary.Refreshed} 张，备份 {summary.Backups} 张，清理 {summary.Cleaned} 张。");
            }
        }
        else if (summary.Backups > 0 || summary.Cleaned > 0 || summary.Failed > 0)
        {
            Notify(summary.Failed > 0 ? NotificationLevel.Warning : NotificationLevel.Info,
                "WallpaperGuard 对账完成",
                $"备份 {summary.Backups} 张，清理 {summary.Cleaned} 张，失败 {summary.Failed} 张。");
        }

        return result;
    }

    /// <summary>回收一张孤儿影子。返回 true 表示这次是按「用户取消订阅」清掉的（调用方要记住，避免同一轮再判成无法恢复）。</summary>
    private bool ProcessOrphanShadowLocked(uint id, Counts summary)
    {
        var removal = _reader.LastRemoval(id);
        if (removal == LogEventKind.RemovalUnsubscribed)
        {
            if (_config.DryRun)
            {
                _log.Info($"演练：将清理用户取消订阅的影子 {id}。");
                summary.Cleaned++;
                return true;
            }

            // v1.1.25 审计 P2 #5：以前先 ClearRemoval 再 Remove，删除一失败删除历史就没了，
            // 下一轮这张影子会变成「内容消失且无日志记录」被搬进备份——把用户主动取消订阅的壁纸备份出来。
            // 现在只在真的删掉之后才作废历史，并回填计数。
            if (!_shadows.Remove(id))
                return true;

            summary.Cleaned++;

            // 删除历史用一次就作废（v1.1.24）：它描述的是"上一次内容怎么没的"，
            // 只能用来说明这一次影子为什么还在。若一直留着，同一张壁纸将来真的被作者下架时，
            // 会被这条陈旧记录判成"用户取消订阅"，于是只删影子、不备份——静默丢一张壁纸。
            _reader.ClearRemoval(id);
            Notify(NotificationLevel.Info, "已忽略取消订阅", $"{id} 为用户主动取消订阅，已清理影子，不备份。");
            return true;
        }

        BackupShadowLocked(
            id,
            summary,
            removal == LogEventKind.RemovalUnknown ? "作品被下架或删除" : "内容消失且无日志记录",
            _reader.LastRemovalEvent(id));
        return false;
    }

    private void BackupShadowLocked(uint id, Counts summary, string reason, WorkshopLogEvent? trigger = null)
    {
        var dest = Path.Combine(_config.BackupRoot, id.ToString());
        if (Directory.Exists(dest))
        {
            if (_shadows.IsDestinationComplete(id, dest))
            {
                if (!_config.DryRun)
                    _shadows.Remove(id);
                summary.Cleaned++;
                Notify(NotificationLevel.Info, "备份已存在", $"{id} 的目标目录已完整，清理影子。");
            }
            else
            {
                summary.DestinationExists++;
                Notify(NotificationLevel.Warning, "目标已存在，未覆盖",
                    $"{id} 的备份目录已存在且不完整；影子已保留，请人工检查。");
            }
            return;
        }

        if (_config.DryRun)
        {
            _log.Info($"演练：将备份 {id}（{reason}）到 {dest}。");
            summary.Backups++;
            return;
        }

        var outcome = _shadows.Backup(id, _config.BackupRoot, out var actualDest, out var error);
        switch (outcome)
        {
            case BackupOutcome.Moved:
            case BackupOutcome.Copied:
                summary.Backups++;
                var success = new BackupDetail(
                    id,
                    actualDest,
                    true,
                    reason,
                    null,
                    trigger,
                    DateTime.UtcNow,
                    _logPath);
                // 只累加这一张：备份根可能有好几 GB，整份重扫会让每次备份多付 33-69 ms。
                RefreshEnvironment(includeHealth: false, addedBackupId: id);
                UpdateStatus("监控中", backup: actualDest, detail: success);
                _log.Info($"备份成功：{id} -> {actualDest}（{reason}；{DashboardText.BackupTrigger(success)}）。");
                Notify(NotificationLevel.Info, "壁纸已备份",
                    $"{id} 已保存到 {actualDest}（{DashboardText.BackupTrigger(success)}）。");
                break;

            case BackupOutcome.DestinationExists:
                if (_shadows.IsDestinationComplete(id, actualDest))
                {
                    _shadows.Remove(id);
                    summary.Cleaned++;
                    Notify(NotificationLevel.Info, "备份已存在", $"{id} 的目标目录已完整，清理影子。");
                }
                else
                {
                    summary.DestinationExists++;
                    Notify(NotificationLevel.Warning, "目标已存在，未覆盖",
                        $"{id} 的备份目录已存在且不完整；影子已保留。");
                }
                break;

            case BackupOutcome.ShadowMissing:
                summary.Failed++;
                var missing = new BackupDetail(
                    id,
                    actualDest,
                    false,
                    reason,
                    "影子不存在，无法备份",
                    trigger,
                    DateTime.UtcNow,
                    _logPath);
                UpdateStatus("监控中", error: $"影子缺失：{id}", detail: missing);
                _log.Warn($"备份失败：{id} 的影子不存在，无法备份（{DashboardText.BackupTrigger(missing)}）。");
                Notify(NotificationLevel.Warning, "影子缺失，无法备份",
                    $"{id} 的影子已丢失，无法备份（{DashboardText.BackupTrigger(missing)}）。请检查影子目录。");
                break;

            case BackupOutcome.NotEnoughSpace:
                summary.Failed++;
                var noSpace = new BackupDetail(
                    id,
                    actualDest,
                    false,
                    reason,
                    error,
                    trigger,
                    DateTime.UtcNow,
                    _logPath);
                UpdateStatus("监控中", error: error ?? "备份目录空间不足", detail: noSpace);
                _log.Warn($"备份空间不足：{id} 的影子已保留（{DashboardText.BackupTrigger(noSpace)}）。");
                Notify(NotificationLevel.Error, "备份空间不足",
                    $"{id}：{error}。影子已保留，请清理磁盘后重试。");
                break;

            case BackupOutcome.Failed:
                summary.Failed++;
                var failure = new BackupDetail(
                    id,
                    actualDest,
                    false,
                    reason,
                    error,
                    trigger,
                    DateTime.UtcNow,
                    _logPath);
                UpdateStatus("监控中", error: error ?? "备份失败", detail: failure);
                _log.Warn($"备份失败：{id} -> {actualDest}（{error}；{DashboardText.BackupTrigger(failure)}）。");
                Notify(NotificationLevel.Error, "壁纸备份失败",
                    $"{id}：{error}（{DashboardText.BackupTrigger(failure)}）");
                break;
        }
    }

    private void HandleUnsubscribedRemoval(uint id)
    {
        lock (GetItemLock(id))
        {
            if (!_shadows.HasShadow(id))
            {
                _log.Info($"用户取消订阅：{id}，无影子需要清理。");
                return;
            }

            if (_config.DryRun)
            {
                _log.Info($"演练：将清理用户取消订阅的影子 {id}。");
                return;
            }

            if (_shadows.Remove(id))
                Notify(NotificationLevel.Info, "已忽略取消订阅", $"{id} 为用户主动取消订阅，已清理影子，不备份。");
        }
    }

    private void HandleUnknownRemoval(uint id, CancellationToken ct, WorkshopLogEvent? trigger = null)
    {
        lock (GetItemLock(id))
        {
            if (!_shadows.HasShadow(id))
            {
                var contentPath = FindContentPath(id);
                if (contentPath == null)
                {
                    _log.Warn($"下架事件无法备份：{id} 的内容与影子都不存在。");
                    UpdateStatus("监控中", error: $"无法恢复：{id}");
                    Notify(NotificationLevel.Warning, "壁纸无法恢复", $"{id} 的内容和影子都不存在，无法备份。");
                    return;
                }

                if (_config.DryRun)
                {
                    _log.Info($"演练：将从内容补建影子 {id} 后备份。");
                    return;
                }

                var acfTime = GetAcfTime(id);
                var build = _shadows.Build(id, contentPath, acfTime, ct);
                if (!build.Success)
                {
                    _log.Error($"下架事件补建影子失败：{id}：{build.Error}");
                    UpdateStatus("监控中", error: build.Error);
                    Notify(NotificationLevel.Error, "壁纸备份失败", $"{id}：{build.Error}");
                    return;
                }
            }

            var summary = new Counts();
            BackupShadowLocked(id, summary, "作品被下架或删除", trigger ?? _reader.LastRemovalEvent(id));
            if (summary.Failed > 0)
                UpdateStatus("监控中", error: _lastError);
        }
    }

    /// <summary>
    /// v1.2.1：刷新失败后的重排延迟 = 基础延迟 × 2^(失败次数-1)，上限 <see cref="RefreshMaxBackoffSeconds"/> 秒。
    /// 纯函数，便于自检直接断言。
    /// </summary>
    public static int RefreshBackoffSeconds(int baseSeconds, int attempts)
    {
        var seconds = Math.Max(1, baseSeconds);
        var steps = Math.Clamp(attempts - 1, 0, 16);
        var scaled = (long)seconds << steps;
        return (int)Math.Clamp(scaled, 1L, RefreshMaxBackoffSeconds);
    }

    private void ScheduleRefresh(uint id)
    {
        var delay = Math.Max(1, _config.UpdateRefreshDelaySeconds);
        _pendingUpdates[id] = DateTime.UtcNow.AddSeconds(delay);
        _log.Info($"工坊更新：{id}，将在 {delay} 秒后刷新影子。");
    }

    /// <summary>刷新一张作品的影子。返回 true 表示这条待办可以摘掉（成功，或本来就是演练/无需重试）。</summary>
    private bool RefreshItemLocked(uint id, CancellationToken ct)
    {
        var contentPath = FindContentPath(id);
        if (contentPath == null)
        {
            // 内容目录暂时读不到不等于永远没有：这条待办留着，等下一轮再试（v1.1.25 审计 P2 #3）。
            // v1.2.1：只在第一次失败时记 WARN，之后交给 ProcessPendingUpdatesAsync 的指数退避，
            // 否则内容已被 Steam 删掉的条目会每 10 秒刷一条同样的警告。
            if (_refreshWarned.Add(id))
                _log.Warn($"工坊更新无法刷新：{id} 的内容目录不存在，稍后按退避重试（同一张只提示一次）。");
            return false;
        }

        if (_config.DryRun)
        {
            _log.Info($"演练：将刷新影子 {id}。");
            return true;
        }

        var build = _shadows.Build(id, contentPath, GetAcfTime(id), ct);
        if (build.Success)
        {
            _log.Info($"工坊更新已刷新影子：{id}，{build.FileCount} 个文件。");
            UpdateStatus("监控中", clearError: true);
            return true;
        }

        _log.Warn($"工坊更新刷新失败：{id}：{build.Error}");
        UpdateStatus("监控中", error: build.Error);
        // 同一张反复失败也只提醒一次，避免每轮轮询都弹一个气泡。
        if (_refreshWarned.Add(id))
            Notify(NotificationLevel.Warning, "影子刷新失败", $"{id}：{build.Error}");
        return false;
    }

    private (Dictionary<uint, WorkshopItem> Content, Dictionary<uint, string?> Acf, WorkshopScan Scan) RefreshIndex()
    {
        var scan = SteamWorkshop.Scan(_config.AppId, _config.SteamPath, _log, default, _scanWarnings);
        var content = new Dictionary<uint, WorkshopItem>();
        foreach (var item in scan.Items)
            content[item.Id] = item;

        var acf = new Dictionary<uint, string?>();
        // v1.1.25：ACF 读不出来时这一轮的"内容是否有新版本"完全失效，
        // 必须把 scan 降级成不完整，否则对账会拿一份空时间表去比对，把影子当孤儿回收。
        var incomplete = new List<string>();
        foreach (var library in SteamWorkshop.FindLibraries(_config.SteamPath))
        {
            var acfPath = SteamWorkshop.FindAcfPath(library, _config.AppId);
            if (acfPath == null)
                continue;

            try
            {
                foreach (var pair in SteamWorkshop.ReadInstalledItems(acfPath))
                    acf[pair.Key] = pair.Value;
            }
            catch (Exception ex)
            {
                _log.Warn($"读取 ACF 失败：{acfPath}：{ex.Message}");
                incomplete.Add($"{library}（ACF 读取失败：{ex.Message}）");
            }
        }

        if (scan.Complete)
            _scanWarnings.Reset();

        if (incomplete.Count > 0 && scan.Complete)
        {
            scan = new WorkshopScan(scan.Items, false, scan.SkippedLibraries.Concat(incomplete).ToList());
            // v1.2.1：同样走去重闸，ACF 长期读不到时不再每轮刷一条。
            var message = $"本轮工坊扫描不完整（ACF 读取失败），只补建影子，不回收孤儿影子：{string.Join("；", incomplete)}";
            if (_acfWarnings.ShouldLog(message, DateTime.UtcNow))
                _log.Warn(message);
        }
        else
        {
            _acfWarnings.Reset();
        }

        lock (_indexGate)
        {
            _contentById = content;
            _acfTimes = acf;
        }

        return (content, acf, scan);
    }

    private string? FindContentPath(uint id)
    {
        lock (_indexGate)
        {
            if (_contentById.TryGetValue(id, out var item) && Directory.Exists(item.ContentPath))
                return item.ContentPath;
        }

        foreach (var item in SteamWorkshop.ScanItems(_config.AppId, _config.SteamPath, _log))
        {
            if (item.Id != id)
                continue;

            lock (_indexGate)
                _contentById[id] = item;

            return Directory.Exists(item.ContentPath) ? item.ContentPath : null;
        }

        return null;
    }

    private string? GetAcfTime(uint id)
    {
        lock (_indexGate)
            return _acfTimes.TryGetValue(id, out var time) ? time : null;
    }

    private void EnsurePrimed()
    {
        lock (_primeGate)
        {
            if (_primed)
                return;

            var state = _stateStore.Load();
            var (length, ticks, probeOk) = ProbeLog();
            var reset = false;

            if (state != null)
            {
                if (!string.IsNullOrEmpty(state.LogPath) &&
                    !string.Equals(state.LogPath, _logPath, StringComparison.OrdinalIgnoreCase))
                    reset = true;
                else if (state.CreationTimeUtcTicks != 0 && ticks != 0 &&
                         state.CreationTimeUtcTicks != ticks)
                    reset = true;
                else if (probeOk && state.Offset > length)
                    reset = true; // 探测失败时 length 是 0，不能据此判定「日志变短了」
            }

            if (reset)
            {
                _reader.ResetHistory();
                _offset = 0;
            }
            else if (state != null)
            {
                _offset = Math.Max(0, state.Offset);
            }
            else
            {
                _offset = 0;
            }

            if (File.Exists(_logPath))
            {
                try
                {
                    _reader.ReadFrom(_logPath, 0);
                }
                catch (Exception ex)
                {
                    _log.Warn($"读取历史日志失败：{ex.Message}");
                }
            }

            if (state == null)
                _offset = length;

            _logCreationTicks = ticks;
            _primed = true;
            SaveState();
        }
    }

    private void SaveState()
    {
        _stateStore.Save(new GuardState
        {
            LogPath = _logPath,
            Offset = _offset,
            CreationTimeUtcTicks = _logCreationTicks,
            SavedUtc = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 一次 stat 同时取长度与创建时刻。以前是 GetLogLength + GetLogCreationTicks 两次独立 FileInfo，
    /// 每轮轮询多付一次系统调用（阶段一高危 #1）。
    /// </summary>
    private (long Length, long Ticks, bool Ok) ProbeLog()
    {
        try
        {
            var info = new FileInfo(_logPath);
            if (info.Exists)
                return (info.Length, info.CreationTimeUtc.Ticks, true);

            // 文件不存在有两种含义，不能混为一谈（v1.1.25 审计 P2 #10）：
            //  ① Steam 把日志轮转掉了——日志目录还在，此时按「确知为空」处理，偏移该归零；
            //  ② 整个卷/目录读不到（移动硬盘拔了、网络盘离线）——目录也不存在，这时是「不知道」。
            // 旧实现直接用 File.Exists 一律当 ①，卷一离线就 ResetHistory() + 偏移归零，
            // 磁盘回来后把整份日志重放一遍：老的下架事件已经备份过，重放只会刷出「无法恢复」。
            var dir = Path.GetDirectoryName(_logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                return (0, 0, false);

            return (0, 0, true);
        }
        catch
        {
            // 读不到（被杀毒锁住、卷暂时不可用）是「不知道」，不是「没有」：Ok=false 让调用方
            // 跳过「长度变小 = 日志被轮转」的判断，否则一次瞬时读取失败会把已读偏移与全部
            // 删除历史一起清空，之后重读整个日志、把老事件当新事件再处理一遍。
            return (0, 0, false);
        }
    }

    /// <summary>
    /// 记一次建影子失败（v1.1.25 审计 P2 #7）。只把第一例写进状态与通知，
    /// 其余只计数——一轮里失败几百上千张时，逐条 UpdateStatus 会把 UI 消息队列灌满。
    /// </summary>
    private void NoteBuildFailure(uint id, string? error)
    {
        _buildErrorCount++;
        if (_buildErrorNotice != null)
            return;

        _buildErrorNotice = $"{id}：{error}";
        UpdateStatus("对账中", error: error);
        Notify(NotificationLevel.Warning, "影子建立失败", _buildErrorNotice);
        _log.Warn($"建影子失败：{_buildErrorNotice}（本轮后续同类失败只计数）");
    }

    /// <summary>收尾：把去抖掉的失败数量补一条汇总，并复位计数。</summary>
    private void FlushBuildFailures()
    {
        var count = _buildErrorCount;
        _buildErrorCount = 0;
        _buildErrorNotice = null;
        if (count > 1)
            _log.Warn($"本轮共 {count} 张影子建立失败，首例已单独记录。");
    }

    /// <summary>成功扫完一轮后，清掉自动对账自己写下的错误态（v1.1.25 审计 P2 #8）。</summary>
    private void ClearAutoReconcileError()
    {
        if (_autoReconcileError == null)
            return;

        _autoReconcileError = null;
        // 只清自己那条：别的路径（对账失败、清理失败）写下的错误不该被这里顺手抹掉。
        UpdateStatus("监控中", clearError: true);
    }

    /// <summary>
    /// 取消时算「已处理到哪」的偏移（v1.1.25 审计 P2 #4）：一条没处理就退回原偏移，
    /// 否则用最后一条已处理事件的 <see cref="WorkshopLogEvent.LineEnd"/>。
    /// 拿不到具体行号（LineEnd 为 0，理论上不会发生）时也退回原偏移，宁可重放也不跳事件。
    /// </summary>
    public static long AdvanceOffsetByEvents(
        IReadOnlyList<WorkshopLogEvent> events,
        long currentOffset,
        long nextOffset,
        int handled)
    {
        // 一条都没处理：偏移保持原样，下次从头再来（重放是安全的，跳过事件才是危险的）。
        if (handled <= 0)
            return currentOffset;

        // 全部处理完：直接用读取结果给的偏移（它包含末尾未成行的半行不进位的处理）。
        if (handled >= events.Count)
            return nextOffset;

        var lineEnd = events[handled - 1].LineEnd;
        return lineEnd > 0 ? lineEnd : currentOffset;
    }

    private object GetItemLock(uint id) => _itemLocks.GetOrAdd(id, _ => new object());

    /// <summary>
    /// 后台跑一次影子体检（逐目录实测文件数，影子多时要秒级）。同一时间只跑一次；
    /// 结果写进状态后 UI 下次刷新就能看到，不阻塞对账与轮询循环。
    /// v1.2.0 起体检兼做自愈：索引与磁盘不符、且内容目录还在时，按当前内容重建这张影子
    /// （只重建、不删任何东西）；内容读不到就原样保留，继续走下面的告警。
    /// </summary>
    private void ScheduleHealthScan()
    {
        if (Interlocked.Exchange(ref _healthScanning, 1) != 0)
            return;

        var token = _stop.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                var mismatchedIds = new List<uint>();
                var health = _shadows.InspectHealth(token, mismatchedIds);

                if (mismatchedIds.Count > 0)
                {
                    if (_config.DryRun)
                    {
                        _log.Info($"演练：影子与索引不符 {mismatchedIds.Count} 张，将按当前内容重建（本次不改索引）。");
                    }
                    else
                    {
                        // 重建会动影子目录，必须和对账/备份串行：同一把 _reconcileGate。
                        await _reconcileGate.WaitAsync(token).ConfigureAwait(false);
                        ShadowRepairResult repair;
                        try
                        {
                            repair = _shadows.RepairMismatchedShadows(mismatchedIds, FindContentPath, GetAcfTime, token);
                        }
                        finally
                        {
                            _reconcileGate.Release();
                        }

                        if (repair.Repaired > 0)
                        {
                            // 重建成功的这几张刚刚按内容写进索引，体检数字随之更新，不必再全量扫一遍。
                            health = health with
                            {
                                Healthy = health.Healthy + repair.Repaired,
                                Mismatched = health.Mismatched - repair.Repaired
                            };
                            _log.Info(
                                $"影子体检自愈：按当前内容重建 {repair.Repaired} 张（内容读不到跳过 {repair.SkippedNoContent}，重建失败 {repair.Failed}）。");
                        }
                    }
                }

                _shadowHealth = health;
                if (!health.Clean)
                {
                    _log.Warn(
                        $"影子体检发现异常：索引 {health.Indexed} 张，不符 {health.Mismatched}，缺失 {health.Missing}，无记录 {health.Untracked}");
                }

                UpdateStatus(Status.Phase);
            }
            catch (OperationCanceledException)
            {
                // 退出中，体检结果没有意义。
            }
            catch (Exception ex)
            {
                _log.Warn($"影子体检失败：{ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref _healthScanning, 0);
            }
        });
        // 不把 token 传给 Task.Run：任务若在开跑前就被取消，委托根本不会执行，
        // finally 也就不会复位 _healthScanning，之后的体检会被永久挡在门外。
        // 取消改由 InspectHealth(token) 自己观察（它在循环里 ThrowIfCancellationRequested）。
    }

    /// <summary>
    /// 重算备份容量与备份盘余量（都是轻量扫描），并可选地做一次影子体检
    /// （逐目录实测文件数，影子多时开销明显，所以只在需要同步结论时传 includeHealth: true）。
    /// </summary>
    /// <param name="addedBackupId">
    /// 刚备份成功的作品 id。给了就只实测这一张并累加到现有快照上（<see cref="BackupInventory.AddItem"/>）；
    /// 不给就整份重扫备份根。对账尾与清理后仍是整份重扫，外部删改带来的误差不会长期累积。
    /// </param>
    private void RefreshEnvironment(bool includeHealth = true, uint? addedBackupId = null)
    {
        if (addedBackupId is { } added && _backupUsage is { } current)
        {
            var (itemFiles, itemBytes) = ShadowStore.MeasureTree(Path.Combine(_config.BackupRoot, added.ToString()));
            _backupUsage = current.AddItem(added, itemFiles, itemBytes);
        }
        else
        {
            _backupUsage = BackupInventory.Scan(_config.BackupRoot);
        }

        _diskSpace = DiskSpaceProbe.Check(_config.BackupRoot);
        if (!includeHealth)
            return;

        try
        {
            _shadowHealth = _shadows.InspectHealth();
            if (_shadowHealth is { Clean: false })
            {
                _log.Warn(
                    $"影子体检发现异常：索引 {_shadowHealth.Indexed} 张，不符 {_shadowHealth.Mismatched}，缺失 {_shadowHealth.Missing}，无记录 {_shadowHealth.Untracked}");
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"影子体检失败：{ex.Message}");
        }
    }

    private void UpdateStatus(
        string phase,
        string? error = null,
        bool clearError = false,
        string? backup = null,
        BackupDetail? detail = null)
    {
        GuardStatus status;
        lock (_statusGate)
        {
            if (clearError)
                _lastError = null;
            else if (error != null)
                _lastError = error;

            if (backup != null)
                _lastBackupPath = backup;

            if (detail != null)
                _lastBackupDetail = detail;

            // 暂停期间后台动作仍可能刷状态，统一压回“已暂停”，避免药丸颜色乱跳。
            if (_paused && phase == "监控中")
                phase = "已暂停";

            status = new GuardStatus(
                _shadows.IndexedCount,
                phase,
                _lastError,
                _lastBackupPath,
                DateTime.UtcNow,
                _lastBackupDetail,
                _paused ? _pauseUntilUtc : null,
                _backupUsage,
                _diskSpace,
                _shadowHealth);
            _status = status;
        }

        try
        {
            StatusChanged?.Invoke(status);
        }
        catch (Exception ex)
        {
            _log.Warn($"状态通知失败：{ex.Message}");
        }
    }

    private void Notify(NotificationLevel level, string title, string message)
    {
        if (!_config.Notify)
            return;

        try
        {
            _notifier.Notify(level, title, message);
        }
        catch (Exception ex)
        {
            _log.Warn($"通知失败：{ex.Message}");
        }
    }

    private sealed class Counts
    {
        public int Built;
        public int Refreshed;
        public int Backups;
        public int Cleaned;
        public int DestinationExists;
        public int Unrecoverable;
        public int Failed;
    }
}
