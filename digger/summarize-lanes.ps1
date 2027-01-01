param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$report=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw "Invalid run name"}
    $folder="$PSScriptRoot\runs\$name"
    $entries=@(Import-Csv "$folder\lanes.csv")
    $bent=$entries.Count -gt 0 -and $null -ne $entries[0].bend -and [int]$entries[0].bend -ge 0
    $timed=$entries.Count -gt 0 -and $null -ne $entries[0].follow -and !$bent -and [int]$entries[0].column -eq -1 -and $entries.Count -ne 18
    $search=$bent -and [int]$entries[0].shotY -gt 0
    if(($timed -and $entries.Count -ne 88) -or ($search -and $entries.Count -notin 12,24,36,48,60,72,84,96,120,144,168) -or ($bent -and !$search -and $entries.Count -notin 10,20,30,40,50) -or (!$timed -and !$bent -and $entries.Count -ne 18)){throw "Incomplete lane test $name"}
    for($i=0;$i -lt $entries.Count;$i++){
        $mirror=$entries[$entries.Count-1-$i]
        if([int]$entries[$i].trial -ne $i -or $mirror.column -ne $entries[$i].column -or $mirror.bend -ne $entries[$i].bend -or $mirror.follow -ne $entries[$i].follow -or $mirror.shotY -ne $entries[$i].shotY -or $mirror.sweep -ne $entries[$i].sweep){
            throw "Check lane pair $name/$i"
        }
    }
    foreach($row in $entries){
        $trial=[int]$row.trial
        $expected=if($row.initialGems){[int]$row.initialGems}else{1}
        $oneAt=-1;$minimum=$expected;$lastTime=-100;$g1=$g2=$g3=150
        $start=-1;$next=-1;$respawns=0;$shots=0;$moves=0;$routes=0;$followed=0
        foreach($line in [IO.File]::ReadLines("$folder\trial-$trial.csv")){
            $a=$line.Split(',')
            if($a[0] -eq 'frame' -or $a[1] -eq '-1'){continue}
            if($start -lt 0){
                if([int]$a[3] -ne $expected -or [Math]::Abs([int]$a[1]-160) -gt 8 -or [Math]::Abs([int]$a[2]-187) -gt 8){throw "Unexpected start $name/$trial"}
                $start=[int]$a[0]
            }
            if([int]$a[3] -ge 10 -and [Math]::Abs([int]$a[1]-160) -le 8 -and [Math]::Abs([int]$a[2]-187) -le 8){$next=[int]$a[0];break}
            # Avoid counting a gem briefly hidden by another sprite.
            if([int]$a[14] -eq 0){
                $g=[int]$a[3]
                if([int]$a[0]-$lastTime -gt 3){$g1=$g2=$g3=150}
                $lastTime=[int]$a[0]
                if($g -gt 0){
                    $visible=[Math]::Max([Math]::Max($g,$g1),[Math]::Max($g2,$g3))
                    $minimum=[Math]::Min($minimum,$visible)
                    if($oneAt -lt 0 -and $visible -eq 1){$oneAt=$lastTime-9}
                }else{$g=150}
                $g3=$g2;$g2=$g1;$g1=$g
            }
            if($a[10].StartsWith('route_')){$routes++}
            if($a[10] -eq 'finish_lane'){$moves++}
            $respawns=[int]$a[14]
            if($a[10] -eq "follow_shot"){$followed++}
            $shots+=[int]$a[7]
        }
        if($start -lt 0){throw "No observations $name/$trial"}
        [pscustomobject]@{series=$name;trial=$trial;column=$row.column;bend=if($bent){$row.bend}else{-1};first=$start;next=$next;beforeRespawns=$respawns;shots=$shots;laneDecisions=$moves;routeDecisions=$routes;target=$row.target;initialGems=$expected;shotY=$row.shotY;sweep=[int]$row.sweep;follow=$row.follow;followDecisions=$followed;points=$row.points;oneAt=$oneAt;removedBeforeRespawn=if($next -gt 0 -and $respawns -eq 0){$expected}else{$expected-$minimum}}
    }
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object column,bend|ForEach-Object {
    $ok=@($_.Group|Where-Object next -ge 0)
    [pscustomobject]@{route=$_.Name;attempts=$_.Count;clears=$ok.Count;firstTry=@($ok|Where-Object beforeRespawns -eq 0).Count;meanIfCleared=($ok|Measure-Object next -Average).Average}
}|Format-Table -AutoSize
