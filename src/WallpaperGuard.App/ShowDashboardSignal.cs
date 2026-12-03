using System.Threading;

namespace WallpaperGuard.App;

/// <summary>
/// 第二个实例通过命名事件请求已运行实例显示主界面。
/// </summary>
internal static class ShowDashboardSignal
{
    internal const string EventName = @"Local\WallpaperGuard.ShowDashboard";

    public static EventWaitHandle CreateListener() =>
        new(false, EventResetMode.AutoReset, EventName);

    public static void RequestShow()
    {
        try
        {
            using var handle = EventWaitHandle.OpenExisting(EventName);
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
