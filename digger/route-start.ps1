# Match the controller's spawn check. One observation every three ticks,
# with at least ten missing observations before a respawn.
function Test-DiggerRouteStart([string[]]$Row,[int]$PreviousVisible){
    $t=[int]$Row[0]
    return ($Row[10] -in 'route_0','route_1','route_2','route_3') -and ($t -eq 0 -or $t-$PreviousVisible -ge 33) -and
        [Math]::Abs([int]$Row[1]-160) -le 8 -and [Math]::Abs([int]$Row[2]-187) -le 8
}
function Get-DiggerPriorAttempts([string]$Snapshot){
    $dir=Split-Path -Parent $Snapshot
    $file=Split-Path -Leaf $Snapshot
    $start=@(Get-Content -LiteralPath "$dir/starts.csv"|ForEach-Object {$a=$_.Split(',');if($a[6] -eq $file){[int]$a[1]}})
    if($start.Count -ne 1 -or $file -notmatch '^ending-([0-9-]+)\.gz$'){throw "Missing stall metadata for $file"}
    $count=$Matches[1].Split('-').Length
    $previous=-99;$history=@();$found=$false
    foreach($line in [IO.File]::ReadLines("$dir/play.csv")){
        $a=$line.Split(',')
        if($a[0] -eq 'frame' -or [int]$a[1] -lt 0){continue}
        $t=[int]$a[0]
        if($t -gt $start[0]){break}
        if($t-$previous -ge 33){
            $spawn=[Math]::Abs([int]$a[1]-160) -le 8 -and [Math]::Abs([int]$a[2]-187) -le 8
            if(!$spawn -or [int]$a[3] -ne $count){$history=@()}
            elseif($t -eq $start[0]){$found=$true;break}
            elseif(Test-DiggerRouteStart $a $previous){$history+=[int]$a[5]}
            else{$history+=-1}
        }
        $previous=$t
    }
    if(!$found -or $history.Count -lt 3){throw "Expected three prior starts for $file"}
    $history[-3..-1]
}
