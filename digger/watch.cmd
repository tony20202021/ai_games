@echo off
start "" powershell.exe -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch -LocalPlayer -EarlyTurns -FallingPath -FinishCluster -RouteBook "%~dp0results\boards.routes" -RiskModel "%~dp0results\keysCrowd.net" -CrowdRisk -HoldAdvice -EarlyRiskOnly -Policy "%~dp0results\memory1.plan"
