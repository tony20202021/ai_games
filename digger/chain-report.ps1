param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$report=foreach($game in Get-ChildItem $root -Directory){
    if(!(Test-Path "$($game.FullName)/play-end.png")){throw "Not finished: $game"}
    $rows=Import-Csv "$($game.FullName)/play.csv"
    $last=-100
    for($i=0;$i -lt $rows.Count;$i++){
        $r=$rows[$i]
        if($r.reason -ne 'chain_turn' -or [int]$r.points -lt 0){continue}
        if($last -eq $i-1 -and $rows[$last].goal -eq $r.goal){$last=$i;continue}
        $last=$i
        $target=[int]$r.goal+@(1,-15,-1,15)[[int]$r.direction]
        $next=$false
        $ticks=-1
        $gain=0
        for($j=$i+1;$j -lt $rows.Count -and $j -le $i+15;$j++){
            $q=$rows[$j]
            if($q.respawns -ne $r.respawns){break}
            if($q.strategy -eq 'Emerald' -and [int]$q.goal -eq $target){$next=$true}
            if([int]$q.x -lt 0 -or [int]$q.points -lt 0){continue}
            $gain=[int]$q.points-[int]$r.points
            if($gain -ge 50 -and ([int]$r.gems-[int]$q.gems) -ge 2 -and $next){
                $ticks=[int]$q.frame-[int]$r.frame
                break
            }
        }
        [pscustomobject]@{run=$game.Name;frame=$r.frame;goal=$r.goal;second=$target;selected=[int]$next;framesToPair=$ticks;gain=$gain}
    }
}
if(!$report){throw 'No chain turns'}
$report|Export-Csv "$root/chain.csv" -NoTypeInformation -Encoding ASCII
$report|Group-Object {$_.framesToPair -ge 0}|Select-Object Count,Name
