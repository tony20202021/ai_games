param([Parameter(Mandatory)][string[]]$Data,[Parameter(Mandatory)][string]$Cells,
      [Parameter(Mandatory)][string]$OutputFile,[ValidateRange(1,8)][int]$Limit=3)
$ErrorActionPreference='Stop'
$ids=@($Cells.Split('-')|ForEach-Object {[int]$_})
if($ids.Count -gt 5 -or (($ids|Sort-Object -Unique) -join '-') -ne $Cells){throw 'Expected sorted unique cells'}
$rows=@(Import-Csv -LiteralPath $Data)
if(!$rows.Count){throw 'Empty observations'}
$series=@($rows|Group-Object series)
foreach($r in $rows){
    if([int]$r.initialGems -ne $ids.Count -or [int]$r.target -notin $ids -or $r.sweep -ne '1' -or
       $null -eq $r.removedBeforeRespawn){throw 'Expected sweep trials with matching goals'}
}
# Require positive progress in both directions of the search. Prioritize
# complete clears, then the worst observed progress, then total pickups.
$rank=foreach($g in $rows|Group-Object target,column,bend,shotY){
    $repeats=@($g.Group|Group-Object series)
    if($repeats.Count -ne $series.Count -or @($repeats|Where-Object Count -ne 2).Count){throw "Missing repeats for $($g.Name)"}
    $progress=$g.Group|Measure-Object removedBeforeRespawn -Minimum -Sum
    if($progress.Minimum -le 0){continue}
    $r=$g.Group[0]
    $wins=@($g.Group|Where-Object {[int]$_.next -gt 0 -and [int]$_.beforeRespawns -eq 0})
    [pscustomobject]@{target=[int]$r.target;column=[int]$r.column;bend=[int]$r.bend;shotY=[int]$r.shotY;
        wins=$wins.Count;minimum=$progress.Minimum;total=$progress.Sum}
}
$sorted=@($rank|Sort-Object @{Expression='wins';Descending=$true},@{Expression='minimum';Descending=$true},@{Expression='total';Descending=$true},column,bend,@{Expression='shotY';Descending=$true})
if(!$sorted.Count){throw 'No route made repeatable progress'}
$seen=@{}
$routes=foreach($r in $sorted){
    $key="$($r.column)/$($r.bend)"
    if($seen.ContainsKey($key)){continue}
    $seen[$key]=$true
    ($r.target,$r.column,$r.bend,$r.shotY,1 -join ',')+"|$Cells|fallback"
    if($seen.Count -eq $Limit){break}
}
$routes|Set-Content -LiteralPath $OutputFile -Encoding ASCII
$routes
