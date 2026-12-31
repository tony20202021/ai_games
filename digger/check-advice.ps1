param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$base=@{}
foreach($row in Import-Csv "$root\outcomes.csv"){
    if($row.selected -eq '1'){$base["$($row.run)/$($row.frame)"]=$row}
}
$games=@{}
$rows=foreach($r in Import-Csv "$root\held-out.csv"){
    $v=$base[$r.position]
    if(!$v -or $v.run -notmatch '^[A-Za-z0-9_-]+$'){throw "Missing source $($r.position)"}
    if(!$games.ContainsKey($v.run)){
        $games[$v.run]=Import-Csv "$PSScriptRoot\runs\$($v.run)\play.csv"
    }
    $p=$games[$v.run][([int]$v.frame/3)]
    if($p.frame -ne $v.frame -or 'RULD'[[int]$p.direction] -ne $r.old){throw "Action mismatch $($r.position)"}
    $eligible=$p.fire -eq '0' -and $p.strategy -notin 'Shoot','Mine','Trap' -and $p.reason -notin 'early_turn','falling_bag' -and ([int]$v.group -gt 0 -or $v.bagAbove -eq '1')
    $changed=$eligible -and $r.old -ne $r.new
    [pscustomobject]@{position=$r.position;strategy=$p.strategy;reason=$p.reason;eligible=$eligible;changed=$changed;before=$r.old_deaths;after=if($eligible){$r.new_deaths}else{$r.old_deaths};pointsBefore=$r.old_points;pointsAfter=if($eligible){$r.new_points}else{$r.old_points}}
}
$rows|Export-Csv "$root\eligible.csv" -NoTypeInformation -Encoding ASCII
"eligible=$(@($rows|Where-Object eligible).Count) changed=$(@($rows|Where-Object changed).Count)"
foreach($k in 'before','after','pointsBefore','pointsAfter'){"$k=$(($rows|Measure-Object $k -Sum).Sum)"}
