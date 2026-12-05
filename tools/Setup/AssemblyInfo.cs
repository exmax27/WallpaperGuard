using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("WallpaperGuard 安装程序")]
[assembly: AssemblyDescription("安装 / 卸载 WallpaperGuard（Steam 创意工坊壁纸保护）")]
[assembly: AssemblyCompany("WallpaperGuard")]
[assembly: AssemblyProduct("WallpaperGuard Setup")]
[assembly: AssemblyCopyright("WallpaperGuard")]
[assembly: ComVisible(false)]
// 版本号不写在这里：build-installer.ps1 会把 -Version 生成成 installer\version.g.cs 一起编译，
// 避免「脚本升了版本、安装包元数据还是旧版」这种漂移（v1.1.22 踩过）。
