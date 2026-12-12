# deploy-app.ps1 — 把 dist\ 的构建产物覆盖到真实安装位（部署第 2–6 步，见 HANDOFF.md 第 2 节）
#
# 只做三件事，按顺序，任一步失败就 throw：
#   1. 停掉正在跑的 WallpaperGuard（循环 Kill + WaitForExit，最多 6 轮）
#   2. 把现有安装目录整份 Move 成备份目录，失败即停（不会动安装目录）
#   3. 把 dist\ 的 7 个文件复制进安装目录，核对 FileVersion / 字节数 / 图标 / SHA256，
#      再用 --minimized 重启，最后打印配置哈希与影子目录数（前后对比）
#
# 用法（必须先拿到用户在聊天里的「部署」授权）：
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy\deploy-app.ps1 -Target <安装目录> -Backup <备份目录> -ExpectVersion 1.2.0.0 -ExpectBefore 1.1.30.0 -ExpectBytes 533504
param(
  [Parameter(Mandatory=$true)][string]$Target,
  [Parameter(Mandatory=$true)][string]$Backup,
  [Parameter(Mandatory=$true)][string]$ExpectVersion,
  [Parameter(Mandatory=$true)][string]$ExpectBefore,
  [Parameter(Mandatory=$true)][int]$ExpectBytes
)

$ErrorActionPreference = "Stop"
$repo   = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$dist   = Join-Path $repo "dist"
$cfg    = Join-Path $env:APPDATA "WallpaperGuard\config.json"
$logDir = Join-Path $env:APPDATA "WallpaperGuard\logs"
$shadow = Join-Path (Split-Path -Parent $Target) "shadow"

if (-not (Test-Path (Join-Path $dist "WallpaperGuard.exe"))) { throw ("dist 里没有主程序: " + $dist) }
if (-not (Test-Path (Join-Path $Target "WallpaperGuard.exe"))) { throw ("目标目录不像安装位: " + $Target) }
if (Test-Path $Backup) { throw ("备份目录已存在，先人工确认: " + $Backup) }

"--- 0. precheck ---"
$DIST_VERSION = (Get-Item (Join-Path $dist "WallpaperGuard.exe")).VersionInfo.FileVersion
$APP_VERSION_BEFORE = (Get-Item (Join-Path $Target "WallpaperGuard.exe")).VersionInfo.FileVersion
"DIST_VERSION=" + $DIST_VERSION
"APP_VERSION_BEFORE=" + $APP_VERSION_BEFORE
if ($APP_VERSION_BEFORE -ne $ExpectBefore) { throw ("安装位当前版本不是预期值: " + $APP_VERSION_BEFORE) }
if ($DIST_VERSION -ne $ExpectVersion) { throw ("dist 版本不是预期值: " + $DIST_VERSION) }
if (Test-Path $cfg) { "CONFIG_SHA16_BEFORE=" + (Get-FileHash $cfg -Algorithm SHA256).Hash.Substring(0,16) }
"SHADOW_DIRS_BEFORE=" + @(Get-ChildItem -LiteralPath $shadow -Directory -ErrorAction SilentlyContinue).Count
$today = Join-Path $logDir ("guard-" + (Get-Date).ToString("yyyyMMdd") + ".log")

"--- 1. stop running instances ---"
$ps = Get-Process WallpaperGuard -ErrorAction SilentlyContinue
if ($ps) {
  foreach ($p in $ps) { "STOP PID=" + $p.Id + " PATH=" + $p.Path }
  $tries = 0
  while ((Get-Process WallpaperGuard -ErrorAction SilentlyContinue) -and $tries -lt 6) {
    $tries++
    foreach ($p in (Get-Process WallpaperGuard -ErrorAction SilentlyContinue)) {
      try { $p.Kill(); $p.WaitForExit(5000) | Out-Null } catch { }
    }
  }
  if (Get-Process WallpaperGuard -ErrorAction SilentlyContinue) { throw "进程没停掉，终止部署（安装目录未动）" }
  "STOPPED tries=" + $tries
} else { "NO_PROCESS" }

"--- 2. backup current app ---"
Move-Item -LiteralPath $Target -Destination $Backup
"BACKUP_OK " + @(Get-ChildItem -LiteralPath $Backup -File).Count + " files -> " + $Backup

"--- 3. copy dist ---"
New-Item -ItemType Directory -Path $Target | Out-Null
Copy-Item -Path (Join-Path $dist "*") -Destination $Target -Recurse -Force
"COPIED " + @(Get-ChildItem $Target -File).Count + " files"

"--- 4. verify ---"
$exe = Join-Path $Target "WallpaperGuard.exe"
$fi = Get-Item $exe
"NEW_VERSION=" + $fi.VersionInfo.FileVersion
if ($fi.VersionInfo.FileVersion -ne $ExpectVersion) { throw ("新版本号不对: " + $fi.VersionInfo.FileVersion) }
"NEW_BYTES=" + $fi.Length
if ($fi.Length -ne $ExpectBytes) { throw ("主程序字节数不对: " + $fi.Length) }
Add-Type -AssemblyName System.Drawing
$ic = [System.Drawing.Icon]::ExtractAssociatedIcon($exe)
"NEW_ICON=" + $ic.Width + "x" + $ic.Height
if (($ic.Width -ne 32) -or ($ic.Height -ne 32)) { throw "图标尺寸不对" }
$ic.Dispose()
foreach ($n in @("WallpaperGuard.exe","WallpaperGuard.dll","WallpaperGuard.Core.dll")) {
  $a = (Get-FileHash (Join-Path $Target $n) -Algorithm SHA256).Hash.Substring(0,16)
  $b = (Get-FileHash (Join-Path $dist   $n) -Algorithm SHA256).Hash.Substring(0,16)
  "HASH " + $n + " app=" + $a + " dist=" + $b + " same=" + ($a -eq $b)
  if ($a -ne $b) { throw ("哈希不一致: " + $n) }
}

"--- 5. restart (-minimized) ---"
$p = Start-Process -FilePath $exe -ArgumentList "--minimized" -PassThru
Start-Sleep -Seconds 12
$alive = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
if (-not $alive) { throw "重启后进程退出了，看日志" }
"RUN_PID=" + $alive.Id
"RUN_PATH=" + $alive.Path
"RUN_VERSION=" + $alive.MainModule.FileVersionInfo.FileVersion

"--- 6. post ---"
if (Test-Path $cfg) { "CONFIG_SHA16_AFTER=" + (Get-FileHash $cfg -Algorithm SHA256).Hash.Substring(0,16) }
"SHADOW_DIRS_AFTER=" + @(Get-ChildItem -LiteralPath $shadow -Directory -ErrorAction SilentlyContinue).Count
$after = if (Test-Path $today) { Get-Content $today } else { @() }
"--- log tail ---"
$after | Select-Object -Last 18 | ForEach-Object { "  |" + $_ }
"WARNERR_TAIL60=" + (($after | Select-Object -Last 60) | Where-Object { $_ -match "\[WARN\]|\[ERROR\]" }).Count
"DONE"
