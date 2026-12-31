param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$output=foreach($d in Get-ChildItem "$root\*\play-end.png"){
    $start=-1;$goal=-1;$initial=0;$last=-1
    foreach($s in [IO.File]::ReadLines("$($d.DirectoryName)\play.csv")){
        $v=$s.Split(',')
        if($v[0] -eq 'frame'){continue}
        $t=[int]$v[0];$m=[int]$v[3];$spawns=[int]$v[14]
        if($v[1] -eq '-1'){continue}
        if($m -eq 1 -and $start -lt 0){$start=$t;$initial=$spawns}
        if($m -eq 1 -and $v[8] -eq 'Emerald'){$goal=$v[5]}
        if($start -ge 0 -and $m -ge 10 -and $t-$last -ge 30 -and [Math]::Abs([int]$v[1]-160) -le 6 -and [Math]::Abs([int]$v[2]-187) -le 5){
            [pscustomobject]@{series=$d.Directory.Parent.Name;run=$d.Directory.Name;start=$start;delay=$t-$start;gem=$goal;spawnDelta=$spawns-$initial;next=$m;complete=1}
            $start=-1;$goal=-1
        }
        $last=$t
    }
    if($start -ge 0){
        [pscustomobject]@{series=$d.Directory.Parent.Name;run=$d.Directory.Name;start=$start;delay=$t+3-$start;gem=$goal;spawnDelta=$spawns-$initial;next=-1;complete=0}
    }
}
$output|Export-Csv "$root\last-gem.csv" -NoTypeInformation -Encoding ASCII
$output|Sort-Object delay -Descending|Select-Object -First 10|Format-Table -AutoSize
