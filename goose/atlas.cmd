@echo off
setlocal
cd /d "%~dp0"
if exist "runs\atlas\index.html" (
  start "" "%~dp0runs\atlas\index.html"
  exit /b 0
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File atlas.ps1 -Snapshot -Output runs/view
if errorlevel 1 (
  pause
  exit /b 1
)
start "" "%~dp0runs\view\index.html"
