param(
    [Parameter(Mandatory)][string]$Training,
    [Parameter(Mandatory)][string]$Validation,
    [Parameter(Mandatory)][string]$Folder
)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
$seen=@{}
$records=foreach($split in 'training','validation'){
    $names=if($split -eq 'training'){$Training.Split(',')}else{$Validation.Split(',')}
    foreach($name in $names){
        if($name -notmatch '^[a-zA-Z0-9_-]+$' -or $seen.ContainsKey($name)){throw "Invalid or repeated run $name"}
        $seen[$name]=$true
        $dir="$PSScriptRoot\runs\$name"
        if(!(Test-Path "$dir\play-end.png")){throw "Not a finished game $name"}
        if(!(Test-Path "$dir\starts.csv")){continue}
        $log=[IO.File]::ReadAllLines("$dir\play.csv")
        foreach($row in Get-Content "$dir\starts.csv"){
            $a=$row.Split(',')
            if($a.Count -ne 7 -or $a[6] -notmatch '^ending-([0-9]+(-[0-9]+)*)\.gz$'){continue}
            $key=$Matches[1];$cells=@($key.Split('-')|ForEach-Object {[int]$_})
            $target=$cells|Where-Object {$_%15 -ge 7 -and $_ -lt 105}|Sort-Object {($_%15)-($_/15)} -Descending|Select-Object -First 1
            if($null -eq $target){continue}
            $file="$dir\$($a[6])"
            if(!(Test-Path -LiteralPath $file)){throw "Missing checkpoint $name/$key"}
            $start=[int]$a[1];$index=1+[int]($start/3)
            $v=$log[$index].Split(',')
            if($v[0] -ne $a[1] -or $v[3] -ne $a[4] -or $cells.Count -ne [int]$a[4]){throw "Checkpoint mismatch $name/$key"}
            $wait=0;$resolved=0;$spawns=0
            # The held-out logs are not scored during selection.
            if($split -eq 'training'){
                $first=[int]$v[14];$streak=0
                for($i=$index;$i -lt $log.Length;$i++){
                    $t=$log[$i].Split(',')
                    $wait=[int]$t[0]-$start
                    if($t[1] -eq '-1'){continue}
                    $n=[int]$t[3]
                    if($n -gt $cells.Count+8){$resolved=1;break}
                    $spawns=[int]$t[14]-$first
                    if($n -gt 0 -and $n -lt $cells.Count){$streak++}else{$streak=0}
                    if($streak -ge 3){$resolved=1;break}
                }
            }
            [pscustomobject]@{run=$name;split=$split;cells=$key;target=$target;start=$start;wait=$wait;respawns=$spawns;progress=$resolved;checkpoint="$name/$($a[6])"}
        }
    }
}
$records|Export-Csv "$root\cases.csv" -NoTypeInformation -Encoding ASCII
$jobs=foreach($group in $records|Group-Object cells){
    $train=@($group.Group|Where-Object split -eq 'training'|Sort-Object wait -Descending)
    $test=@($group.Group|Where-Object split -eq 'validation')
    if(!$train.Count -or !$test.Count){continue}
    $pick=$train[0]
    [pscustomobject]@{cells=$pick.cells;target=$pick.target;wait=$pick.wait;respawns=$pick.respawns;training=$pick.checkpoint;validation=($test.checkpoint -join ',')}
}
$jobs|Sort-Object wait -Descending|Export-Csv "$root\jobs.csv" -NoTypeInformation -Encoding ASCII
$jobs|Sort-Object wait -Descending|Select-Object cells,target,wait,respawns,training|Format-Table -AutoSize
