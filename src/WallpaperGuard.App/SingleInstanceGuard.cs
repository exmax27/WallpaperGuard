using System.Threading;

namespace WallpaperGuard.App;

/// <summary>
/// 单实例锁的作用域解析。默认 <c>Global\</c>：同一台机器换用户登录、或同用户开多个会话时也只跑一份，
/// 不会让两个会话同时写同一份 state.json / index.json / 日志。
/// v1.1.21 之前用 <c>Local\</c>（每个登录会话各跑一份）；拿不到 Global\ 时退回 Local\，行为与旧版一致。
/// </summary>
internal static class SingleInstanceGuard
{
    internal const string GlobalScope = @"Global\";
    internal const string LocalScope = @"Local\";
    internal const string MutexLeaf = "WallpaperGuard.SingleInstance";
    internal const string EventLeaf = "WallpaperGuard.ShowDashboard";

    /// <summary>按 scope 建（或打开）互斥量，语义与 <see cref="Mutex"/> 构造函数一致。测试可注入。</summary>
    internal delegate Mutex MutexFactory(string scope, out bool createdNew);

    internal static string ComposeName(string scope, string leaf) => scope + leaf;

    internal static string MutexName(string scope) => ComposeName(scope, MutexLeaf);

    internal static string EventName(string scope) => ComposeName(scope, EventLeaf);

    /// <summary>
    /// 先试 <c>Global\</c>，抛异常（其他用户会话已持有且 DACL 不允许、或缺少权限）时退回 <c>Local\</c>。
    /// 返回实际使用的 scope 前缀；<paramref name="fallback"/> 非空表示发生过回退，调用方拿到 logger 后写一条 WARN。
    /// </summary>
    internal static string Acquire(out Mutex mutex, out bool createdNew, out string? fallback) =>
        Acquire(Create, out mutex, out createdNew, out fallback);

    internal static string Acquire(MutexFactory factory, out Mutex mutex, out bool createdNew, out string? fallback)
    {
        try
        {
            mutex = factory(GlobalScope, out createdNew);
            fallback = null;
            return GlobalScope;
        }
        catch (Exception ex)
        {
            // 退回 Local 是数据安全与可用性的折中：宁可只覆盖单会话，也不要因为拿不到全局锁而完全起不来。
            fallback = FallbackWarning(GlobalScope, ex);
        }

        mutex = factory(LocalScope, out createdNew);
        return LocalScope;
    }

    private static Mutex Create(string scope, out bool createdNew) =>
        new(true, MutexName(scope), out createdNew);

    internal static string FallbackWarning(string scope, Exception ex) =>
        $"单实例锁 {MutexName(scope)} 不可用（{ex.GetType().Name}：{ex.Message}），" +
        $"已退回 {MutexName(LocalScope)}：同机其他会话可能各跑一份，请确认没有别的用户会话在运行。";
}
