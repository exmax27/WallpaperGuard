# 生成 WallpaperGuard 单文件安装包（离线可跑：不需要联网还原任何 NuGet 包）
# 用法：powershell -NoProfile -ExecutionPolicy Bypass -File tools\Setup\build-installer.ps1
param([string]$Version = '1.1.21')
$ErrorActionPreference = 'Stop'

$setupDir = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $setupDir)
if (-not (Test-Path (Join-Path $root 'src\WallpaperGuard.App'))) {
  throw "找不到仓库根（当前推断为 $root）"
}
$dist = Join-Path $root 'dist'
$out  = Join-Path $root 'installer'

# 1) 找 Roslyn 编译器
$csc = Join-Path $env:ProgramFiles 'dotnet\sdk\8.0.417\Roslyn\bincore\csc.dll'
if (-not (Test-Path $csc)) {
  $sdkRoot = Join-Path $env:ProgramFiles 'dotnet\sdk'
  $csc = Get-ChildItem $sdkRoot -Directory | Sort-Object Name -Descending |
         ForEach-Object { Join-Path $_.FullName 'Roslyn\bincore\csc.dll' } |
         Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $csc) { throw '找不到 Roslyn 编译器 csc.dll（需要 .NET SDK）' }
Write-Host "编译器：$csc"

$refs = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (-not (Test-Path $refs)) { throw "找不到 .NET Framework 4.8 引用程序集：$refs" }

# 2) 发布主程序（framework-dependent，产物 7 个文件）
Write-Host '== 1/3 发布主程序到 dist =='
Push-Location $root
try {
  & dotnet publish 'src\WallpaperGuard.App\WallpaperGuard.App.csproj' -c Release -r win-x64 --self-contained false -o dist *> $null
  if ($LASTEXITCODE -ne 0) { throw '主程序发布失败' }
} finally { Pop-Location }

New-Item -ItemType Directory -Force -Path $out | Out-Null

# 3) 写 csc 响应文件：把 dist 与使用说明作为资源嵌进去
Write-Host '== 2/3 生成 csc.rsp =='
$exePath = Join-Path $out "WallpaperGuard-Setup-$Version.exe"
$rsp = Join-Path $out 'csc.rsp'
$icon = Join-Path $root 'assets\icon.ico'
$manifest = Join-Path $setupDir 'app.manifest'

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('-nologo')
$lines.Add('-noconfig')
$lines.Add('-nostdlib+')
$lines.Add('-langversion:latest')
$lines.Add('-target:winexe')
$lines.Add('-platform:anycpu')
$lines.Add('-optimize+')
$lines.Add('-deterministic+')
$lines.Add('/out:"' + $exePath + '"')
if (Test-Path $icon)     { $lines.Add('/win32icon:"' + $icon + '"') }
if (Test-Path $manifest) { $lines.Add('/win32manifest:"' + $manifest + '"') }

foreach ($name in @('mscorlib.dll','System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll')) {
  $lines.Add('/r:"' + (Join-Path $refs $name) + '"')
}

foreach ($file in Get-ChildItem $setupDir -Filter *.cs | Sort-Object Name) {
  $lines.Add('"' + $file.FullName + '"')
}

# 主程序产物：跳过 pdb（调试符号没有分发价值，还会让包体积翻倍）
foreach ($file in Get-ChildItem $dist -File | Where-Object { $_.Extension -ne '.pdb' } | Sort-Object Name) {
  $lines.Add('/resource:"' + $file.FullName + '",payload.' + $file.Name)
}

# 使用说明：先复制成 ASCII 文件名，资源名固定 payload.manual（中文资源名在 rsp 里容易被编码搞坏）
$manual = Join-Path $root '使用说明.md'
if (-not (Test-Path $manual)) { throw "找不到使用说明：$manual" }
$manualCopy = Join-Path $out 'manual.md'
Copy-Item $manual $manualCopy -Force
$lines.Add('/resource:"' + $manualCopy + '",payload.manual')

[System.IO.File]::WriteAllLines($rsp, $lines, (New-Object System.Text.UTF8Encoding($false)))

# 4) 编译
Write-Host '== 3/3 编译安装包 =='
& dotnet $csc "@$rsp"
if ($LASTEXITCODE -ne 0) { throw '安装包编译失败' }

$info = Get-Item $exePath
Write-Host ''
Write-Host '----------------------------------------'
Write-Host ('产物：' + $info.FullName)
Write-Host ('大小：' + [math]::Round($info.Length / 1MB, 2) + ' MB (' + $info.Length + ' 字节)')
Write-Host ('版本：' + $info.VersionInfo.FileVersion)
Write-Host '----------------------------------------'