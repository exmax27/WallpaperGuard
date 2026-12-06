@echo off
cd /d "D:\Work place\DSH\wallpaper"
set LOG=.test-temp\gate-1123.log
if not exist .test-temp mkdir .test-temp
echo ==== BUILD CORE ==== > "%LOG%"
dotnet build src\WallpaperGuard.Core\WallpaperGuard.Core.csproj -c Release >> "%LOG%" 2>&1
echo ==== BUILD APP ==== >> "%LOG%"
dotnet build src\WallpaperGuard.App\WallpaperGuard.App.csproj -c Release >> "%LOG%" 2>&1
echo ==== BUILD SELFTEST ==== >> "%LOG%"
dotnet build tests\WallpaperGuard.SelfTest\WallpaperGuard.SelfTest.csproj -c Release >> "%LOG%" 2>&1
echo ==== SELFTEST ALL ==== >> "%LOG%"
dotnet tests\WallpaperGuard.SelfTest\bin\Release\net8.0-windows\WallpaperGuard.SelfTest.dll --phase all >> "%LOG%" 2>&1
echo ==== EXITCODE=%ERRORLEVEL% ==== >> "%LOG%"
echo.
echo 跑完了，结果在 .test-temp\gate-1123.log，可以回聊天里说一声。
pause
