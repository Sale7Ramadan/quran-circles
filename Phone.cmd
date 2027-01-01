@echo off
setlocal
cd /d "%~dp0"
pwsh.exe -NoLogo -NoProfile -File "%~dp0frontend\mobile\Connect-Phone.ps1"
if errorlevel 1 (
    pause
    exit /b 1
)
