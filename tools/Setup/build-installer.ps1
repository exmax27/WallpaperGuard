# 生成 WallpaperGuard 单文件安装包（离线可跑：不需要联网还原任何 NuGet 包）
# 用法：
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\Setup\build-installer.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\Setup\build-installer.ps1 -SelfContained
# -SelfContained：把 .NET 8 桌面运行时一起打进安装包（约 70 MB），目标机不需要预装 .NET。
# -RuntimeVersion：自包含包携带的运行时补丁号；默认留空，自动选择本机同时具备的 8.0.x。
param(
  [string]$Version = '1.3.0',
  [switch]$SelfContained,
  [string]$RuntimeVersion = '',
  [string]$SignCertPath = '',
  [string]$SignCertPassword = '',
  [string]$SignCertThumbprint = '',
  [string]$TimestampUrl = ''
)
$ErrorActionPreference = 'Stop'

$setupDir = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $setupDir)
if (-not (Test-Path (Join-Path $root 'src\WallpaperGuard.App'))) {
  throw "找不到仓库根（当前推断为 $root）"
}
$dist = Join-Path $root 'dist'
$out  = Join-Path $root 'installer'

# 版本号单一来源（v1.2.0）：主程序 csproj 的 <Version> 与这里的 -Version 必须一致，
# 否则会出现「exe 是 1.2.0、安装包文件名是 1.1.31」这种对不上的组合。
$csprojPath = Join-Path $root 'src\WallpaperGuard.App\WallpaperGuard.App.csproj'
$declaredVersion = ([xml](Get-Content $csprojPath -Raw)).Project.PropertyGroup.Version |
                   Where-Object { $_ } | Select-Object -First 1
if ($declaredVersion -ne $Version) {
  throw ('安装包版本 ' + $Version + ' 与主程序 csproj 的 <Version>' + $declaredVersion + '</Version> 不一致；先把两处统一再打包。')
}

# 代码签名（可选）：拿到受信任 CA 签发的代码签名证书后才传，否则产物保持未签名。
# PFX 与证书存储指纹二选一；密码/路径可走环境变量，避免出现在命令行历史里。
$signPfx = if ([string]::IsNullOrWhiteSpace($SignCertPath)) { $env:WALLPAPERGUARD_SIGN_CERT } else { $SignCertPath }
$signPwd = if ([string]::IsNullOrWhiteSpace($SignCertPassword)) { $env:WALLPAPERGUARD_SIGN_CERT_PASSWORD } else { $SignCertPassword }
$signThumb = if ([string]::IsNullOrWhiteSpace($SignCertThumbprint)) { $env:WALLPAPERGUARD_SIGN_CERT_THUMBPRINT } else { $SignCertThumbprint }
$signTimestamp = if ([string]::IsNullOrWhiteSpace($TimestampUrl)) { 'http://timestamp.digicert.com' } else { $TimestampUrl }
$signEnabled = $false
$signTool = $null

if (-not [string]::IsNullOrWhiteSpace($signPfx) -and -not [string]::IsNullOrWhiteSpace($signThumb)) {
  throw '代码签名：-SignCertPath 与 -SignCertThumbprint 只能二选一。'
}

if (-not [string]::IsNullOrWhiteSpace($signPfx) -or -not [string]::IsNullOrWhiteSpace($signThumb)) {
  if (-not [string]::IsNullOrWhiteSpace($signPfx) -and -not (Test-Path -LiteralPath $signPfx)) {
    throw ('代码签名证书不存在：' + $signPfx)
  }
  if (-not [string]::IsNullOrWhiteSpace($signThumb)) {
    $signThumb = ($signThumb -replace '\s', '').ToUpperInvariant()
    if (-not (Test-Path ('Cert:\CurrentUser\My\' + $signThumb))) {
      throw ('证书存储 CurrentUser\My 中找不到指纹为 ' + $signThumb + ' 的代码签名证书；请先导入证书或改用 -SignCertPath。')
    }
  }
  $signToolCmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
  if ($signToolCmd) {
    $signTool = $signToolCmd.Source
  } else {
    $kitsBin = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    if (Test-Path $kitsBin) {
      $signTool = Get-ChildItem $kitsBin -Directory |
        Sort-Object Name -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64\signtool.exe' } |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1
    }
  }
  if (-not $signTool) {
    throw '找不到 signtool.exe：请安装 Windows SDK（包含 Signing Tools for Desktop Apps）。'
  }
  $signEnabled = $true
  Write-Host ('代码签名：已启用（' + $signTool + '）')
} else {
  Write-Host '代码签名：未提供证书，产物保持未签名（SmartScreen 会提示未知发布者）。'
}

function Sign-Artifact([string]$file) {
  if (-not $signEnabled) { return }
  if (-not (Test-Path -LiteralPath $file)) { throw ('待签名文件不存在：' + $file) }
  $signArgs = @('sign', '/fd', 'SHA256', '/td', 'SHA256', '/tr', $signTimestamp)
  if (-not [string]::IsNullOrWhiteSpace($signPfx)) {
    $signArgs += @('/f', $signPfx)
    if (-not [string]::IsNullOrWhiteSpace($signPwd)) { $signArgs += @('/p', $signPwd) }
  } else {
    $signArgs += @('/sha1', $signThumb)
  }
  $signArgs += $file
  & $signTool @signArgs
  if ($LASTEXITCODE -ne 0) { throw ('代码签名失败：' + $file) }
  Write-Host ('已签名：' + (Split-Path -Leaf $file))
}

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

$refs = Join-Path ([Environment]::GetEnvironmentVariable('ProgramFiles(x86)')) 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (-not (Test-Path $refs)) { throw "找不到 .NET Framework 4.8 引用程序集：$refs" }

# 2) 发布主程序（framework-dependent，产物 7 个文件）
Write-Host '== 1/4 发布主程序到 dist =='
Push-Location $root
try {
  & dotnet publish 'src\WallpaperGuard.App\WallpaperGuard.App.csproj' -c Release -r win-x64 --self-contained false -o dist *> $null
  if ($LASTEXITCODE -ne 0) { throw '主程序发布失败' }
} finally { Pop-Location }

# 主程序 exe 必须先签名再打进安装包，否则装出来的程序仍带“未知发布者”。
Sign-Artifact (Join-Path $dist 'WallpaperGuard.exe')

New-Item -ItemType Directory -Force -Path $out | Out-Null

$suffix = ''
if ($SelfContained) { $suffix = '-selfcontained' }
$exePath = Join-Path $out "WallpaperGuard-Setup-$Version$suffix.exe"
$zip = Join-Path $out 'payload.zip'

# 递归拷贝目录，跳过指定文件名模式（自包含负载要把运行时语言子目录一起带上）
function Copy-TreeFiltered([string]$from, [string]$to, [string[]]$skipPatterns) {
  foreach ($item in Get-ChildItem $from -Force) {
    $skip = $false
    foreach ($pat in $skipPatterns) {
      if ($item.Name -like $pat) { $skip = $true; break }
    }
    if ($skip) { continue }
    $destPath = Join-Path $to $item.Name
    if ($item.PSIsContainer) {
      New-Item -ItemType Directory -Force -Path $destPath | Out-Null
      Copy-TreeFiltered $item.FullName $destPath $skipPatterns
    } else {
      Copy-Item $item.FullName $destPath -Force
    }
  }
}

# ConvertFrom-Json 得到的是 PSCustomObject，转成嵌套 Hashtable 才好合并/回写
function ConvertTo-Hashtable($obj) {
  if ($null -eq $obj) { return $null }
  if ($obj -is [System.Management.Automation.PSCustomObject]) {
    $table = @{}
    foreach ($prop in $obj.PSObject.Properties) { $table[$prop.Name] = ConvertTo-Hashtable $prop.Value }
    return $table
  }
  if (($obj -is [System.Collections.IEnumerable]) -and ($obj -isnot [string])) {
    $list = New-Object 'System.Collections.ArrayList'
    foreach ($item in $obj) { [void]$list.Add((ConvertTo-Hashtable $item)) }
    return ,$list
  }
  return $obj
}

function Read-JsonFile([string]$path) {
  return ConvertTo-Hashtable ((Get-Content $path -Raw -Encoding UTF8) | ConvertFrom-Json)
}

$resourceLines = New-Object 'System.Collections.Generic.List[string]'

if ($SelfContained) {
  # 运行时补丁号不能写死：CI 的 windows-latest 与开发机安装的 8.0.x 补丁版本未必一致。
  # 默认选择本机同时具备 core / windowsdesktop / hostfxr 的最高 8.0.x；显式传 -RuntimeVersion 时仍按传入值校验。
  if ([string]::IsNullOrWhiteSpace($RuntimeVersion)) {
    $dotnetRoot = Join-Path $env:ProgramFiles 'dotnet'
    $coreRoot = Join-Path $dotnetRoot 'shared\Microsoft.NETCore.App'
    $wdeRoot  = Join-Path $dotnetRoot 'shared\Microsoft.WindowsDesktop.App'
    $hostRoot = Join-Path $dotnetRoot 'host\fxr'
    if (Test-Path $coreRoot) {
      $RuntimeVersion = Get-ChildItem $coreRoot -Directory |
        ForEach-Object { $_.Name } |
        Where-Object { $_ -match '^8\.0\.\d+$' } |
        Where-Object { (Test-Path (Join-Path $wdeRoot $_)) -and (Test-Path (Join-Path $hostRoot $_)) } |
        Sort-Object { [version]$_ } -Descending |
        Select-Object -First 1
    }
    if (-not $RuntimeVersion) {
      throw '找不到可用的 .NET 8 桌面运行时（需要同一补丁版本的 Microsoft.NETCore.App、Microsoft.WindowsDesktop.App 与 host\fxr）。请安装 .NET 8 桌面运行时，或用 -RuntimeVersion 指定已安装的版本。'
    }
    Write-Host ("自包含运行时：自动选择 " + $RuntimeVersion)
  }

  # 3) 拼扁平自包含负载：主程序 + 共享框架（平铺）+ hostfxr，再生成自洽的 deps/runtimeconfig
  Write-Host '== 2/4 组装自包含负载 =='
  $sharedRoot = Join-Path $env:ProgramFiles 'dotnet\shared'
  $coreDir = Join-Path $sharedRoot ('Microsoft.NETCore.App\' + $RuntimeVersion)
  $wdeDir  = Join-Path $sharedRoot ('Microsoft.WindowsDesktop.App\' + $RuntimeVersion)
  $hostDir = Join-Path $env:ProgramFiles ('dotnet\host\fxr\' + $RuntimeVersion)
  foreach ($need in @($coreDir, $wdeDir, $hostDir)) {
    if (-not (Test-Path $need)) {
      throw ("找不到 .NET 运行时文件：$need" + [Environment]::NewLine + '请装好 .NET 8 桌面运行时（或改 -RuntimeVersion）后重试。')
    }
  }
  $hostfxr = Join-Path $hostDir 'hostfxr.dll'
  if (-not (Test-Path $hostfxr)) { throw "找不到 hostfxr.dll：$hostfxr" }

  $staging = Join-Path $root '.test-temp\sc-payload'
  if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
  New-Item -ItemType Directory -Force -Path $staging | Out-Null

  Copy-TreeFiltered $dist $staging @('*.pdb')
  Copy-TreeFiltered $coreDir $staging @('*.deps.json','*.runtimeconfig.json','.version')
  Copy-TreeFiltered $wdeDir  $staging @('*.deps.json','*.runtimeconfig.json','.version')
  Copy-Item $hostfxr (Join-Path $staging 'hostfxr.dll') -Force

  # 3a) 自包含 deps.json：把两份共享框架 deps 的 runtime/native/resources 并到主程序的 target 下
  $coreDeps = Read-JsonFile (Join-Path $coreDir 'Microsoft.NETCore.App.deps.json')
  $wdeDeps  = Read-JsonFile (Join-Path $wdeDir  'Microsoft.WindowsDesktop.App.deps.json')
  $appDeps  = Read-JsonFile (Join-Path $dist 'WallpaperGuard.deps.json')
  $targetName = $appDeps['runtimeTarget']['name']

  $mergedTarget = @{}
  foreach ($key in $appDeps['targets'][$targetName].Keys) { $mergedTarget[$key] = $appDeps['targets'][$targetName][$key] }
  $mergedLibs = @{}
  foreach ($key in $appDeps['libraries'].Keys) { $mergedLibs[$key] = $appDeps['libraries'][$key] }
  foreach ($source in @($coreDeps['targets'][$targetName], $wdeDeps['targets'][$targetName])) {
    foreach ($libName in $source.Keys) {
      $mergedTarget[$libName] = $source[$libName]
      $mergedLibs[$libName] = @{ type = 'package'; serviceable = $true; sha512 = ''; path = '' }
    }
  }

  $newDeps = @{
    runtimeTarget       = @{ name = $targetName; signature = '' }
    compilationOptions  = $appDeps['compilationOptions']
    targets             = @{ '.NETCoreApp,Version=v8.0' = @{}; $targetName = $mergedTarget }
    libraries           = $mergedLibs
  }
  $depsPath = Join-Path $staging 'WallpaperGuard.deps.json'
  [System.IO.File]::WriteAllText($depsPath, (ConvertTo-Json $newDeps -Depth 32), (New-Object System.Text.UTF8Encoding($false)))

  # 3b) runtimeconfig.json：includedFrameworks 表示「框架本体已随包带上」，不能再留 framework/frameworks
  $appConfig = Read-JsonFile (Join-Path $dist 'WallpaperGuard.runtimeconfig.json')
  $runtimeOptions = @{ tfm = $appConfig['runtimeOptions']['tfm'] }
  $included = New-Object 'System.Collections.ArrayList'
  [void]$included.Add(@{ name = 'Microsoft.NETCore.App'; version = $RuntimeVersion })
  [void]$included.Add(@{ name = 'Microsoft.WindowsDesktop.App'; version = $RuntimeVersion })
  $runtimeOptions['includedFrameworks'] = $included
  if ($appConfig['runtimeOptions'].ContainsKey('configProperties')) {
    $runtimeOptions['configProperties'] = $appConfig['runtimeOptions']['configProperties']
  }
  $configPath = Join-Path $staging 'WallpaperGuard.runtimeconfig.json'
  $newConfig = @{ runtimeOptions = $runtimeOptions }
  [System.IO.File]::WriteAllText($configPath, (ConvertTo-Json $newConfig -Depth 32), (New-Object System.Text.UTF8Encoding($false)))

  $payloadFiles = (Get-ChildItem $staging -Recurse -File).Count
  Write-Host ("负载文件：$payloadFiles 个（打包前的扁平清单）")

  # 3c) 收成单文件（v1.1.28）：用户抱怨「自包含包装完，安装目录里 250 个 dll 太杂乱」。
  # 离线环境跑不了 PublishSingleFile（那条路径要去 NuGet 取 runtime pack），
  # 但 SDK 里就有 publish 内部用的那套打包器（singlefilehost.exe + Microsoft.NET.HostModel），
  # tools\Bundler 只是把它调起来，等价于 publish 的打包步骤。
  Write-Host '== 3/4 打成单文件 =='
  $singlefileHost = Get-ChildItem (Join-Path $env:ProgramFiles 'dotnet\packs\Microsoft.NETCore.App.Host.win-x64') -Directory |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'runtimes\win-x64\native\singlefilehost.exe' } |
    Where-Object { Test-Path $_ } | Select-Object -First 1
  if (-not $singlefileHost) { throw '找不到 singlefilehost.exe（需要 .NET SDK 的 apphost 包）' }

  $hostModel = Get-ChildItem (Join-Path $env:ProgramFiles 'dotnet\sdk') -Directory |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'Microsoft.NET.HostModel.dll' } |
    Where-Object { Test-Path $_ } | Select-Object -First 1
  if (-not $hostModel) { throw '找不到 Microsoft.NET.HostModel.dll（需要 .NET SDK）' }
  Write-Host "打包器：$hostModel"

  Push-Location $root
  try {
    & dotnet build 'tools\Bundler\Bundler.csproj' -c Release "-p:HostModelPath=$hostModel" *> $null
    if ($LASTEXITCODE -ne 0) { throw '打包工具编译失败' }
  } finally { Pop-Location }

  $bundlerDll = Join-Path $root 'tools\Bundler\bin\Release\net8.0\win-x64\WallpaperGuard.Bundler.dll'
  if (-not (Test-Path $bundlerDll)) { throw "打包工具产物不存在：$bundlerDll" }
  $bundleDir = Join-Path $root '.test-temp\sc-bundle'
  if (Test-Path $bundleDir) { Remove-Item $bundleDir -Recurse -Force }

  Push-Location $root
  try {
    & dotnet $bundlerDll $staging $bundleDir $singlefileHost 'WallpaperGuard' compress
    if ($LASTEXITCODE -ne 0) { throw '单文件打包失败' }
  } finally { Pop-Location }

  $appBundle = Join-Path $bundleDir 'WallpaperGuard.exe'
  if (-not (Test-Path $appBundle)) { throw "单文件产物不存在：$appBundle" }
  Sign-Artifact $appBundle

  # 4) 装进 payload.bundle：一个 zip，但只放这一个条目——条目名就是安装相对路径，
  # 安装器原样解出来，安装目录里就只有 WallpaperGuard.exe（+ 卸载器 + 使用说明）。
  # 条目用 NoCompression：exe 内部已经是 LZ 压缩过的，再压一遍白等十几秒、省不了几 MB。
  if (Test-Path $zip) { Remove-Item $zip -Force }
  # 借一个只装着这一个 exe 的临时目录来建包：CreateFromDirectory 的条目名就是相对路径，
  # 正好是安装器需要的 "WallpaperGuard.exe"（不用手动开 ZipArchive，少一串类型依赖）。
  $zipSrc = Join-Path $root '.test-temp\sc-zipsrc'
  if (Test-Path $zipSrc) { Remove-Item $zipSrc -Recurse -Force }
  New-Item -ItemType Directory -Force -Path $zipSrc | Out-Null
  Copy-Item $appBundle (Join-Path $zipSrc 'WallpaperGuard.exe') -Force
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  [System.IO.Compression.ZipFile]::CreateFromDirectory($zipSrc, $zip, [System.IO.Compression.CompressionLevel]::NoCompression, $false)
  $zipInfo = Get-Item $zip
  Write-Host ("压缩包：" + [math]::Round($zipInfo.Length / 1MB, 2) + ' MB（单文件）')
  $resourceLines.Add('/resource:"' + $zip + '",payload.bundle')
} else {
  Write-Host '== 2/4 收集主程序文件 =='
  # 主程序产物：跳过 pdb（调试符号没有分发价值，还会让包体积翻倍）
  foreach ($file in Get-ChildItem $dist -File | Where-Object { $_.Extension -ne '.pdb' } | Sort-Object Name) {
    $resourceLines.Add('/resource:"' + $file.FullName + '",payload.' + $file.Name)
  }
}

# 5) 写 csc 响应文件
Write-Host '== 4/4 编译安装包 =='

# 版本号从 -Version 生成，别写死在 AssemblyInfo.cs 里（v1.1.22 曾出现脚本升了版本、安装包元数据仍是 1.1.21）
$versionProps = @(
  'using System.Reflection;'
  '[assembly: AssemblyVersion("' + $Version + '.0")]'
  '[assembly: AssemblyFileVersion("' + $Version + '.0")]'
)
$versionFile = Join-Path $out 'version.g.cs'
[System.IO.File]::WriteAllLines($versionFile, $versionProps, (New-Object System.Text.UTF8Encoding($false)))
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

# 压缩程序集两种包都要：Installer.cs 的 zip 读取路径在编译期就存在（框架依赖包只是没有 bundle 资源）。
foreach ($name in @('mscorlib.dll','System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll')) {
  $lines.Add('/r:"' + (Join-Path $refs $name) + '"')
}
foreach ($line in $resourceLines) { $lines.Add($line) }

foreach ($file in Get-ChildItem $setupDir -Filter *.cs | Sort-Object Name) {
  $lines.Add('"' + $file.FullName + '"')
}
$lines.Add('"' + $versionFile + '"')

# 使用说明：先复制成 ASCII 文件名，资源名固定 payload.manual（中文资源名在 rsp 里容易被编码搞坏）
$manual = Join-Path $root '使用说明.md'
if (-not (Test-Path $manual)) { throw "找不到使用说明：$manual" }
$manualCopy = Join-Path $out 'manual.md'
Copy-Item $manual $manualCopy -Force
$lines.Add('/resource:"' + $manualCopy + '",payload.manual')

[System.IO.File]::WriteAllLines($rsp, $lines, (New-Object System.Text.UTF8Encoding($false)))

# 6) 编译
& dotnet $csc "@$rsp"
if ($LASTEXITCODE -ne 0) { throw '安装包编译失败' }

# 最后签名安装包本身；安装器会把自己复制成 WallpaperGuard-Uninstall.exe，卸载器也随签名生效。
Sign-Artifact $exePath

$info = Get-Item $exePath
Write-Host ''
Write-Host '----------------------------------------'
Write-Host ('产物：' + $info.FullName)
Write-Host ('类型：' + $(if ($SelfContained) { '自包含（内含 .NET ' + $RuntimeVersion + ' 运行时）' } else { '框架依赖（目标机需装 .NET 8 桌面运行时）' }))
Write-Host ('大小：' + [math]::Round($info.Length / 1MB, 2) + ' MB (' + $info.Length + ' 字节)')
Write-Host ('版本：' + $info.VersionInfo.FileVersion)
Write-Host ('签名：' + $(if ($signEnabled) { '已签名（SHA256）' } else { '未签名（未提供证书）' }))
if ($info.VersionInfo.FileVersion -notlike ($Version + '*')) {
  throw ('安装包版本元数据是 ' + $info.VersionInfo.FileVersion + '，与 -Version ' + $Version + ' 不一致')
}
Write-Host '----------------------------------------'
