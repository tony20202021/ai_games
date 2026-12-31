param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$report=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw "Invalid run name"}
    $folder="$PSScriptRoot\runs\$name"
    $entries=@(Import-Csv "$folder\lanes.csv")
    if($entries.Count -ne 18){throw "Incomplete lane test $name"}
    foreach($row in $entries){
        $trial=[int]$row.trial
        $start=-1;$next=-1;$respawns=0;$shots=0;$moves=0
        foreach($line in [IO.File]::ReadLines("$folder\trial-$trial.csv")){
            $a=$line.Split(',')
            if($a[0] -eq 'frame' -or $a[1] -eq '-1'){continue}
            if($start -lt 0){
                if([int]$a[3] -ne 1 -or [Math]::Abs([int]$a[1]-160) -gt 8 -or [Math]::Abs([int]$a[2]-187) -gt 8){throw "Unexpected start $name/$trial"}
                $start=[int]$a[0]
            }
            if([int]$a[3] -ge 10){$next=[int]$a[0];break}
            if($a[10] -eq 'finish_lane'){$moves++}
            $respawns=[int]$a[14]
            $shots+=[int]$a[7]
        }
        if($start -lt 0){throw "No observations $name/$trial"}
        [pscustomobject]@{series=$name;trial=$trial;column=$row.column;first=$start;next=$next;beforeRespawns=$respawns;shots=$shots;laneDecisions=$moves;points=$row.points}
    }
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object column|ForEach-Object {
    $ok=@($_.Group|Where-Object next -ge 0)
    [pscustomobject]@{column=$_.Name;attempts=$_.Count;clears=$ok.Count;firstTry=@($ok|Where-Object beforeRespawns -eq 0).Count;meanIfCleared=($ok|Measure-Object next -Average).Average}
}|Format-Table -AutoSize
