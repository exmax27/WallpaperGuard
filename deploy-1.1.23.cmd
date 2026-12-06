@echo off
cd /d "D:\Work place\DSH\wallpaper"
powershell -NoProfile -ExecutionPolicy Bypass -File ".test-temp\deploy-v1123.ps1" > ".test-temp\deploy-v1123.log" 2>&1
echo.
echo exit=%ERRORLEVEL%
type ".test-temp\deploy-v1123.log"
pause
