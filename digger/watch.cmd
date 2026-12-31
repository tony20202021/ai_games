@echo off
start "" powershell.exe -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch -EarlyTurns -Policy "%~dp0results\memory1.plan"
