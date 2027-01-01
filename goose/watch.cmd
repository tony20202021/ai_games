@echo off
start "" powershell.exe -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch -Unlimited -Delay 45 -Map "%~dp0routes\level1.csv" -Manage -Policy 320,320,200,320,320,320,320,3,80
