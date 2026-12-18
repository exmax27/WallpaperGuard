using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace WallpaperGuard.App;

/// <summary>
/// 从程序集嵌入资源加载应用与托盘图标，资源缺失时回退到系统盾牌图标。
/// </summary>
internal static class AppIcon
{
    private const string AppIconResource = "WallpaperGuard.App.icon.ico";
    private const string TrayIconResource = "WallpaperGuard.App.tray.ico";
    private const string TrayRunningResource = "WallpaperGuard.App.tray-running.ico";
    private const string TrayStoppedResource = "WallpaperGuard.App.tray-stopped.ico";
    private const string AppImageResource = "WallpaperGuard.App.icon.png";

    private static Icon? _app;
    private static Icon? _tray;
    private static Icon? _trayRunning;
    private static Icon? _trayStopped;
    private static Image? _appImage;

    public static Icon App => _app ??= LoadIcon(AppIconResource) ?? SystemIcons.Shield;

    /// <summary>中性（黑色）托盘图标：启动中、对账中、异常等未归类状态。</summary>
    public static Icon Tray => _tray ??= LoadIcon(TrayIconResource) ?? SystemIcons.Shield;

    /// <summary>运行中（绿色）托盘图标。</summary>
    public static Icon TrayRunning => _trayRunning ??= LoadIcon(TrayRunningResource) ?? Tray;

    /// <summary>已停止（灰色）托盘图标。</summary>
    public static Icon TrayStopped => _trayStopped ??= LoadIcon(TrayStoppedResource) ?? Tray;

    public static Image AppImage => _appImage ??= LoadImage(AppImageResource) ?? App.ToBitmap();

    private static Icon? LoadIcon(string name)
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream(name);
        if (stream is null)
            return null;

        try
        {
            using var icon = new Icon(stream);
            return (Icon)icon.Clone();
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static Image? LoadImage(string name)
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream(name);
        if (stream is null)
            return null;

        try
        {
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
