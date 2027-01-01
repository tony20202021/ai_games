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
