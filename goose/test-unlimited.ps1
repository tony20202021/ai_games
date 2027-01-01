$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
. "$PSScriptRoot/unlimited.ps1"
$training=Initialize-GooseTraining $local
$base=[IO.File]::ReadAllBytes("$local/game/GOOSE.EXE")
$copy=[IO.File]::ReadAllBytes("$training/game/GOOSE.EXE")
if($base.Length -ne $copy.Length){throw 'Executable length changed'}
for($i=0;$i -lt $base.Length;$i++){
    if($i -ge 0x1015 -and $i -le 0x1017){
        if($copy[$i] -ne 0x90){throw 'Expected skipped call'}
    }elseif($base[$i] -ne $copy[$i]){throw "Unexpected byte at $i"}
}
$target=0x1018+[BitConverter]::ToInt16($base,0x1016)
if($target -ne 0x2529 -or [BitConverter]::ToString($base,$target,4) -ne 'FF-0E-34-95'){throw 'Wrong target'}
$dir="$PSScriptRoot/results/unlimited"
foreach($r in (Import-Csv "$dir/summary.csv")){
    $events=@(Import-Csv "$dir/$($r.series).csv")
    if($events.Count -ne [int]$r.respawns -or $events.Count -lt 5 -or $r.minReserve -ne '3' -or $r.lastReserve -ne '3'){throw $r.series}
    if(($events|Where-Object reserves -ne '3') -or [int]$events[-1].frame -ge [int]$r.lastFrame){throw 'Reserve trace'}
}
$e=Import-Csv "$dir/progress.csv"
$blue=$e|Where-Object event -eq 'pickup8'|Select-Object -First 1
if($blue.mask -ne '31' -or @($e|Where-Object {$_.event -eq 'respawn' -and [int]$_.t -lt [int]$blue.t}).Count -ne 8){throw 'Missing fifth pickup after eight respawns'}
'Unlimited training checks passed'
