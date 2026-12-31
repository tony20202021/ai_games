@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0watch.ps1" %*
if errorlevel 1 (
    echo Unable to run the demo. Check the message above.
    pause
    exit /b 1
)
