@echo off
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\bootstrap.ps1" %*
set "install_code=%errorlevel%"
if not "%install_code%"=="0" pause
exit /b %install_code%
