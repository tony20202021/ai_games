param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$rows=foreach($name in $Runs.Split(',')|Sort-Object -Unique){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Use local run names'}
    $path="$PSScriptRoot/runs/$name"
    if(!(Test-Path "$path/play-end.png")){throw "Not a finished run $name"}
    foreach($d in Get-ChildItem $path -Directory -Filter 'crossing-*'){
        $c=Import-Csv "$($d.FullName)/case.csv"
        $data=Import-Csv "$($d.FullName)/branches.csv"
        if($data.Count -ne 10 -or $c.type -ne 'crossing' -or $c.fire -ne '0' -or
           (Get-Content "$($d.FullName)/continuation.txt") -ne 21){throw "Invalid crossing $d"}
        foreach($r in 0,1){
            $pair=@($data|Where-Object {$_.repeat -eq $r -and $_.logged_direction -eq 1}|Sort-Object fire)
            if($pair.Count -ne 2 -or $pair[0].fire -ne 0 -or $pair[1].fire -ne 1 -or
                $pair[0].action -ne $pair[1].action){throw "Invalid controls $d"}
            $a,$b=$pair
            [pscustomobject]@{
                run=$name;frame=$c.frame;repeat=$r;x=$c.x;y=$c.y;direction=$a.action;aim=$c.aim
                enemies=$c.enemies;gems=$c.gems;noShotGrave=$a.first_grave;shotGrave=$b.first_grave
                saved=[int]$a.grave-[int]$b.grave;noShotGain=$a.gain;shotGain=$b.gain
                difference=[int]$b.gain-[int]$a.gain
            }
        }
    }
}
if(!$rows){throw 'No crossing opportunities'}
$rows|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$rows|Group-Object saved|Select-Object Count,Name
