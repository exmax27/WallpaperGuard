namespace WallpaperGuard.Core;

public enum NotificationLevel
{
    Info,
    Warning,
    Error
}

public interface INotifier
{
    void Notify(NotificationLevel level, string title, string message);
}

public sealed class NullNotifier : INotifier
{
    public static readonly NullNotifier Instance = new();

    public void Notify(NotificationLevel level, string title, string message)
    {
        // 自检和命令行模式不显示通知。
    }
}
