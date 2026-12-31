param([Parameter(Mandatory)][string]$Run)
$ErrorActionPreference='Stop'
if($Run -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
$folder="$PSScriptRoot/runs/$Run"
$rows=foreach($sample in Import-Csv "$folder/moves.csv"){
    if($sample.series -ne $Run -or [int]$sample.initialGems -lt 2){throw 'Use one cluster search'}
    $initial=[int]$sample.initialGems
    $trial=[int]$sample.trial
    $removed=-1;$tick=-1;$outcome='timeout'
    foreach($line in [IO.File]::ReadLines("$folder/trial-$trial.csv")){
        if($line.StartsWith('frame,')){continue}
        $r=$line.Split(',')
        if([int]$r[1] -lt 0){continue}
        if([int]$r[14] -eq 0 -and [int]$r[3] -lt 10){continue}
        if([math]::Abs([int]$r[1]-160) -gt 8 -or [math]::Abs([int]$r[2]-187) -gt 8){break}
        $tick=[int]$r[0]
        if([int]$r[3] -ge 10 -and $tick -eq [int]$sample.next -and [int]$sample.beforeRespawns -eq 0){
            $outcome='clear';$removed=$initial
        }elseif([int]$r[14] -eq 1 -and [int]$r[3] -ge 1 -and [int]$r[3] -le $initial){
            $outcome='respawn';$removed=$initial-[int]$r[3]
        }else{$outcome='uncertain'}
        break
    }
    [pscustomobject]@{
        trial=$trial;column=$sample.column;bend=$sample.bend;shotY=$sample.shotY;sweep=$sample.sweep
        outcome=$outcome;tick=$tick;initial=$initial;removed=$removed;estimated=$sample.removedBeforeRespawn
    }
}
$rank=foreach($g in $rows|Group-Object column,bend,shotY,sweep){
    if($g.Count -ne 2){throw 'Missing repeat'}
    $both=$g.Group
    $low=($both|Measure-Object removed -Minimum).Minimum
    [pscustomobject]@{
        column=$both[0].column;bend=$both[0].bend;shotY=$both[0].shotY;sweep=$both[0].sweep
        clears=@($both|Where-Object outcome -eq clear).Count
        minimum=$low;total=($both|Measure-Object removed -Sum).Sum
        slowest=($both|Measure-Object tick -Maximum).Maximum
    }
}
$rows|Export-Csv "$folder/progress.csv" -NoTypeInformation -Encoding ASCII
$rank|Sort-Object @{Expression='clears';Descending=$true},@{Expression='minimum';Descending=$true},@{Expression='total';Descending=$true},slowest|Export-Csv "$folder/progress-rank.csv" -NoTypeInformation -Encoding ASCII
$rows|Group-Object outcome,removed|Select-Object Count,Name
