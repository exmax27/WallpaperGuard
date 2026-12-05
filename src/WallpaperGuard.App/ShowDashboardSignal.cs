using System.Threading;

namespace WallpaperGuard.App;

/// <summary>
/// 第二个实例通过命名事件请求已运行实例显示主界面。
/// 事件名与单实例互斥量共用同一 scope（见 <see cref="SingleInstanceGuard"/>），否则跨会话唤醒不到。
/// </summary>
internal static class ShowDashboardSignal
{
    public static EventWaitHandle CreateListener(string scope) =>
        new(false, EventResetMode.AutoReset, SingleInstanceGuard.EventName(scope));

    public static void RequestShow(string scope)
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(SingleInstanceGuard.EventName(scope));
            handle.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            // 已运行实例尚未创建监听事件。
        }
        catch (UnauthorizedAccessException)
        {
            // 无法访问事件时保持静默，不阻断启动。
        }
    }
}
