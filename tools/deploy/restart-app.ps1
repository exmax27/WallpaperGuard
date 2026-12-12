param([string]$Exe = "D:\WallpaperGuard\app\WallpaperGuard.exe")
$ErrorActionPreference = "Stop"
if (-not (Test-Path -LiteralPath $Exe)) { throw "not found: $Exe" }
$p = Start-Process -FilePath $Exe -ArgumentList "--minimized" -PassThru
Start-Sleep -Seconds 3
"STARTED PID=" + $p.Id
$alive = Get-Process -Id $p.Id -ErrorAction SilentlyContinue
if ($alive) { "ALIVE PID=" + $alive.Id + " PATH=" + $alive.Path } else { "DIED" }
$v = (Get-Item -LiteralPath $Exe).VersionInfo.FileVersion
"FILE_VERSION=" + $v