$ErrorActionPreference='Stop'
$events=@(& "$PSScriptRoot/events.ps1")
if(@($events|Where-Object {$_.context -eq 'gate' -and $_.after -eq 6}).Count -ne 1){throw 'Missile gate'}
if(@($events|Where-Object {$_.context -eq 'tunnel' -and $_.resource -eq 'shieldBlue'}).Count -ne 3){throw 'Shield'}
if(@($events|Where-Object {$_.context -eq 'tunnel' -and $_.resource -eq 'ammoGreen'}).Count -ne 1){throw 'Ammo'}
if(@($events|Where-Object {$_.frame -ge 3084 -and $_.context -ne 'respawn'}).Count){throw 'Respawn'}
$hud=Import-Csv "$PSScriptRoot/results/focus-hud.csv"
foreach($key in 275,276){
    if(!($hud|Where-Object {$_.direction -eq $key -and [int]$_.tunnel -ge 36})){throw 'Missing swing'}
}
if($hud|Where-Object {[int]$_.tunnel -ge 36 -and $_.fire -eq 1}){throw 'Firing inside'}
if(!($hud|Where-Object {[int]$_.launchAttempts -gt 0})){throw 'No missile command'}
'Goose telemetry checks passed'
$trace=Import-Csv "$PSScriptRoot/results/level1-clear.csv"
$clear=$trace|Where-Object {$_.stage -eq 1 -and $_.mask -eq 63}|Select-Object -First 1
$next=$trace|Where-Object stage -eq 2|Select-Object -First 1
if(!$clear -or !$next -or [int]$clear.frame -ge [int]$next.frame -or $next.mask -ne 0 -or $next.lives -ne 3){throw 'Missing first level transition'}
if(!($trace|Where-Object {$_.stage -eq 2 -and $_.mask -eq 1 -and $_.lives -eq 3})){throw 'Missing second level yellow'}
foreach($id in 0,21){
    $forks=Import-Csv "$PSScriptRoot/results/approach-$id.csv"
    if(@($forks|Where-Object {$_.turn -like 'skip-*' -and [int]$_.death -gt 0}).Count -ne 2){throw 'AMMO comparison'}
}
'Route trace checks passed'
$bridge=Import-Csv "$PSScriptRoot/results/bridge.csv"
if($bridge.Count -ne 130 -or !($bridge|Where-Object {$_.trial -eq 56 -and $_.mask -eq 1 -and [int]$_.tube -gt 45})){throw 'Bridge study'}
foreach($session in 'second-three','second-fuel'){
    $level=Import-Csv "$PSScriptRoot/results/$session.csv"|Where-Object stage -eq 2
    if(!($level|Where-Object mask -eq 7)){throw "Missing third crystal in $session"}
}
$fuel=Import-Csv "$PSScriptRoot/results/second-fuel-hud.csv"
if(!($fuel|Where-Object {$_.frame -eq 9000 -and $_.fuelRed -eq 72 -and [int]$_.tunnel -gt 0})){throw 'Second fuel tunnel'}
'Second level checks passed'
