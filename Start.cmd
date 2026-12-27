@echo off
setlocal
cd /d "%~dp0"
pwsh.exe -NoLogo -NoProfile -File "%~dp0Local.ps1" Start
if errorlevel 1 (
    pause
    exit /b 1
)
