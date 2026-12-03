using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

internal sealed class WinNotifier : INotifier
{
    private readonly NotifyIcon _icon;
    private readonly SynchronizationContext _ui;

    public WinNotifier(NotifyIcon icon)
    {
        _icon = icon;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    }

    public void Notify(NotificationLevel level, string title, string message)
    {
        void Show()
        {
            try
            {
                _icon.BalloonTipTitle = UiText.Truncate(title, 63);
                _icon.BalloonTipText = UiText.Truncate(message, 255);
                _icon.BalloonTipIcon = level switch
                {
                    NotificationLevel.Error => ToolTipIcon.Error,
                    NotificationLevel.Warning => ToolTipIcon.Warning,
                    _ => ToolTipIcon.Info
                };
                _icon.ShowBalloonTip(5000);
            }
            catch
            {
                // 通知失败不影响保护逻辑。
            }
        }

        if (SynchronizationContext.Current == _ui)
            Show();
        else
            _ui.Post(_ => Show(), null);
    }
}

internal static class UiText
{
    public static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text ?? string.Empty;

        return maxLength <= 1 ? text[..maxLength] : text[..(maxLength - 1)] + "…";
    }
}
