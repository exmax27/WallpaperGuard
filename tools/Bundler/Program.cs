using System.Runtime.InteropServices;
using Microsoft.NET.HostModel.AppHost;
using Microsoft.NET.HostModel.Bundle;

namespace WallpaperGuard.Packaging;

/// <summary>
/// 把一个「扁平的自包含负载目录」收成一个 exe（v1.1.28）。
/// 为什么自己调 HostModel：离线环境跑不了 PublishSingleFile（要 NuGet 上的 runtime pack），
/// 而 SDK 里就有 singlefilehost.exe 与 Microsoft.NET.HostModel，等价于 publish 的打包步骤。
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 4)
        {
            Console.Error.WriteLine("用法：WallpaperGuard.Bundler <负载目录> <输出目录> <singlefilehost.exe> <应用名>");
            Console.Error.WriteLine("示例：WallpaperGuard.Bundler .test-temp\\sc-payload .test-temp\\sc-bundle <singlefilehost.exe> WallpaperGuard");
            return 2;
        }

        var staging = Path.GetFullPath(args[0]);
        var outputDir = Path.GetFullPath(args[1]);
        var singlefileHost = Path.GetFullPath(args[2]);
        var appName = args[3];
        var hostName = appName + ".exe";
        var appDll = Path.Combine(staging, appName + ".dll");

        if (!Directory.Exists(staging)) { Console.Error.WriteLine("负载目录不存在：" + staging); return 3; }
        if (!File.Exists(singlefileHost)) { Console.Error.WriteLine("singlefilehost 不存在：" + singlefileHost); return 3; }
        if (!File.Exists(appDll)) { Console.Error.WriteLine("负载目录里没有主程序集：" + appDll); return 3; }

        Directory.CreateDirectory(outputDir);
        // 宿主先写进输出目录的子目录：Bundler 会把最终 exe 写到 <输出目录>\<宿主名>，
        // 若宿主本身就在那儿，它会在复制时撞上自己（IOException：文件正被占用）。
        var hostDir = Path.Combine(outputDir, "_host");
        Directory.CreateDirectory(hostDir);
        var hostFile = Path.Combine(hostDir, hostName);
        if (File.Exists(hostFile)) File.Delete(hostFile);

        // 资源（图标 / 版本信息）从主程序集复制过去，装好的 exe 才有版本号与图标。
        HostWriter.CreateAppHost(singlefileHost, hostFile, appName + ".dll",
            windowsGraphicalUserInterface: true, assemblyToCopyResourcesFrom: appDll, enableMacOSCodeSign: false);

        var specs = new List<FileSpec> { new FileSpec(hostFile, hostName) };
        foreach (var file in Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(staging, file).Replace('\\', '/');
            if (string.Equals(relative, hostName, StringComparison.OrdinalIgnoreCase)) continue;
            if (relative.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)) continue;
            specs.Add(new FileSpec(file, relative));
        }

        // 默认「全部内容 + LZ 压缩」。诊断时可传第 5 个参数 none/all 分清压不压、包不包。
        var mode = args.Length > 4 ? args[4].ToLowerInvariant() : "compress";
        var options = mode switch
        {
            "none" => BundleOptions.None,
            "compress" => BundleOptions.EnableCompression,
            _ => BundleOptions.BundleAllContent | BundleOptions.EnableCompression,
        };
        var bundler = new Bundler(hostName, outputDir, options,
            OSPlatform.Windows, Architecture.X64, new Version(8, 0, 0),
            diagnosticOutput: false, appAssemblyName: appName, macosCodesign: false);

        var bundled = bundler.GenerateBundle(specs);
        var info = new FileInfo(bundled);
        if (!info.Exists || info.Length == 0)
        {
            Console.Error.WriteLine("打包没有产出文件：" + bundled);
            return 4;
        }

        Console.WriteLine("单文件：" + info.FullName);
        Console.WriteLine("  文件数：" + specs.Count + "（含宿主）");
        Console.WriteLine("  体积：" + (info.Length / 1024.0 / 1024.0).ToString("N1") + " MB");
        return 0;
    }
}
