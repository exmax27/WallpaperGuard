@echo off
setlocal
set LOG=%~dp0.test-temp\deploy-v1122.log
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0.test-temp\deploy-v1122.ps1" > "%LOG%" 2>&1
set RC=%ERRORLEVEL%
echo.
type "%LOG%"
echo.
echo DEPLOY_EXIT=%RC%
echo.
pause
