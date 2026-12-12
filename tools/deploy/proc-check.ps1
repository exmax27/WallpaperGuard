$ErrorActionPreference = "Continue"
$p = Get-Process -Name WallpaperGuard -ErrorAction SilentlyContinue
if ($p) { $p | ForEach-Object { "PID=" + $_.Id + " PATH=" + $_.Path + " START=" + $_.StartTime.ToString("HH:mm:ss") + " MEM=" + [int]($_.WorkingSet64/1MB) + "MB" } } else { "NO_PROCESS" }
"--- startup entry ---"
(Get-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name WallpaperGuard -ErrorAction SilentlyContinue).WallpaperGuard