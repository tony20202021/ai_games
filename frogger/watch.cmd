@echo off
start "" powershell.exe -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch -Edge -TrackTraffic -Model "%~dp0results\river3.net"
