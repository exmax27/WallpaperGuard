namespace WallpaperGuard.Core;

/// <summary>
/// 「订阅了新壁纸，但还没建影子」的自动补建策略。全部是纯函数，便于自检断言。
/// </summary>
/// <remarks>
/// 工坊日志只记录下架 / 更新 / 取消订阅这几类事件，用户新订阅一张壁纸时压根没有对应事件，
/// 所以启动对账之后新出现的壁纸只能靠周期性轻量扫描发现：只枚举内容目录（不读 ACF、不读 project.json），
/// 1000 张也就几毫秒，因此可以每两分钟做一次。
///
/// 扫描只看「多了什么」，不判断「少了什么」：单个 Steam 库临时读不到时（盘符掉线、Steam 正在卸载）
/// 枚举会返回空集合，那种时刻把它当成「全部下架」会触发大批误备份。删除侧仍由工坊日志事件与
/// 启动/手动对账负责——那里是用户明确操作或整轮对账，语义不同。
/// </remarks>
public static class AutoReconcilePolicy
{
    /// <summary>默认扫描间隔（秒）。两分钟内新订阅的壁纸就会被接管。</summary>
    public const int DefaultSeconds = 120;

    /// <summary>下限：低于这个值就变成了每轮轮询都扫盘，不如直接关掉。</summary>
    public const int MinimumSeconds = 5;

    /// <summary>上限：一天扫一次也能接受，再大等于关闭。</summary>
    public const int MaximumSeconds = 86400;

    /// <summary>0 表示关闭自动对账；其余夹到 [MinimumSeconds, MaximumSeconds]。</summary>
    public static int Clamp(int seconds)
    {
        if (seconds <= 0)
            return 0;

        if (seconds < MinimumSeconds)
            return MinimumSeconds;

        return seconds > MaximumSeconds ? MaximumSeconds : seconds;
    }

    /// <summary>
    /// 到点了吗。从未扫过（null）时立刻到点——启动对账刚跑完，先扫一次也无害；
    /// 关闭（seconds &lt;= 0）时永远不到点。
    /// </summary>
    public static bool IsDue(DateTime nowUtc, DateTime? lastScanUtc, int seconds)
    {
        if (seconds <= 0)
            return false;

        if (lastScanUtc is not { } last)
            return true;

        // v1.1.25：系统时间被往回调时 (now - last) 是负数，永远到不了点，
        // 自动对账会静默停摆（界面照旧显示"监控中"）。时间倒退一律按"该扫一次"处理：
        // 多扫一次只是重算一遍缺失影子，不会动已有数据。
        if (last > nowUtc)
            return true;

        return (nowUtc - last).TotalSeconds >= seconds;
    }

    /// <summary>
    /// 内容目录里有、影子目录里没有的作品 id（升序）。ignore 里的是用户明确要求不处理的。
    /// </summary>
    public static List<uint> MissingShadows(
        IEnumerable<uint> contentIds,
        IReadOnlyCollection<uint> shadowIds,
        IReadOnlyCollection<uint> ignoreIds)
    {
        var shadows = new HashSet<uint>(shadowIds);
        var ignore = new HashSet<uint>(ignoreIds);
        var missing = new List<uint>();

        foreach (var id in contentIds)
        {
            if (shadows.Contains(id) || ignore.Contains(id))
                continue;

            missing.Add(id);
        }

        missing.Sort();
        return missing;
    }

    /// <summary>日志与提示里的一句话摘要：最多点 10 个 id，其余说「等 N 张」。</summary>
    public static string Describe(IReadOnlyList<uint> missing)
    {
        if (missing.Count == 0)
            return "没有需要补建影子的壁纸";

        var head = string.Join("、", missing.Take(10));
        return missing.Count <= 10 ? head : head + $" 等 {missing.Count} 张";
    }
}
