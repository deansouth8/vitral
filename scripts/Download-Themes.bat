@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0download-stock-themes.ps1" %*
echo.
pause
