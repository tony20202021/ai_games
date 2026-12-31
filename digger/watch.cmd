@echo off
start "" powershell.exe -NoProfile -STA -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0run.ps1" -Watch -EarlyTurns -FallingPath -FinishCluster -RouteFile "%~dp0results\finish6.route" -RouteRows "0,6,6,6,6,6,6,6,10,0+0,10,9,9,10,9,9,9,12,0" -RiskModel "%~dp0results\feedback1.net" -CrowdRisk -HoldAdvice -EarlyRiskOnly -Policy "%~dp0results\memory1.plan"
