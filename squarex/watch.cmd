@echo off
setlocal
powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch %*
if errorlevel 1 (
    echo Squarex failed. See the message above.
    pause
    exit /b 1
)
