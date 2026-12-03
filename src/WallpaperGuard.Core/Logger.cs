using System.Text;

namespace WallpaperGuard.Core;

public sealed class Logger
{
    private readonly object _gate = new();

    public string DirectoryPath { get; }
    public string CurrentLogPath => Path.Combine(DirectoryPath, $"guard-{DateTime.Now:yyyyMMdd}.log");

    public Logger(string? directory = null)
    {
        DirectoryPath = directory ?? Path.Combine(AppConfig.DataDir, "logs");
        Directory.CreateDirectory(DirectoryPath);
        Cleanup();
    }

    public void Info(string message) => Write("INFO", message, null);
    public void Warn(string message) => Write("WARN", message, null);
    public void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private void Write(string level, string message, Exception? ex)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
        if (ex != null)
            line += Environment.NewLine + ex;

        lock (_gate)
        {
            try
            {
                File.AppendAllText(CurrentLogPath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // 日志失败不能影响保护逻辑。
            }
        }
    }

    private void Cleanup()
    {
        try
        {
            var cutoff = DateTime.Now.AddDays(-30);
            foreach (var file in Directory.EnumerateFiles(DirectoryPath, "guard-*.log"))
            {
                try
                {
                    if (File.GetLastWriteTime(file) < cutoff)
                        File.Delete(file);
                }
                catch
                {
                    // 忽略单个文件的清理失败。
                }
            }
        }
        catch
        {
            // 忽略清理失败。
        }
    }
}
