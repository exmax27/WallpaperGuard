using System.Text;

namespace WallpaperGuard.Core;

/// <summary>
/// 按天滚动的文本日志。
/// <para>
/// 关于「常驻写句柄」的取舍（PROGRESS 一-中危 2）：实测每行 <c>File.AppendAllText</c> 约 0.171 ms，
/// 看起来可以靠整天握住一个 <see cref="StreamWriter"/> 省掉 CreateFile/CloseHandle。但写句柄一旦常驻，
/// 任何用 <c>FileShare.Read</c> 打开日志的读取方（<c>File.ReadAllText</c>、PowerShell <c>Get-Content</c>、
/// 大多数日志查看器）都会立刻拿到共享冲突——运行期间排障读不到日志，比每天几十毫秒的写入开销贵得多。
/// 所以这里保留逐行追加：文件平时是关闭的，谁都能读。
/// </para>
/// </summary>
public sealed class Logger : IDisposable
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
        var now = DateTime.Now;
        var line = $"[{now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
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

    /// <summary>
    /// 目前没有需要释放的句柄（不常驻写句柄，见类型注释）。
    /// 实现 <see cref="IDisposable"/> 是为了让调用方用 <c>using</c> 表达「这段作用域结束后不再写」，
    /// 将来真要换成常驻句柄时也不必再改调用点。
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            // 无句柄可释放。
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
