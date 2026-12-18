using System.Reflection;

namespace WallpaperGuard.App;

/// <summary>
/// 程序集元数据里的版本号：单一来源是 WallpaperGuard.App.csproj 的 &lt;Version&gt;。
/// </summary>
internal static class AppInfo
{
    public static string Version { get; } = ResolveVersion();

    private static string ResolveVersion()
    {
        var assembly = typeof(AppInfo).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
            return informational.Trim();

        var version = assembly.GetName().Version;
        return version is null ? string.Empty : version.ToString(3);
    }
}
