param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$summary=foreach($game in Import-Csv "$root\comparison.csv"){
    $name="$($game.start)-$($game.variant)"
    $graves=@(Import-Csv "$root\$name\play-events.csv"|ForEach-Object {[int]$_.frame})
    $moves=0;$targets=0;$down=0;$last=-100;$id=-1;$chain=-1
    $following=@{};$after=@{};$first=-1
    foreach($row in [IO.File]::ReadLines("$root\$name\play.csv")){
        if(!$row.Contains(',Gold,')){continue}
        $a=$row.Split(',')
        if($a[10] -eq 'unseen'){continue}
        $t=[int]$a[0];$next=[int]$a[5];$moves++
        if($next -ne $id -or $t-$last -gt 12){$targets++}
        if($next -eq $id+15 -and $t-$last -le 12){
            if($first -lt 0){$first=$last}
            $down++;$chain=$t
        }
        foreach($g in $graves){
            if($g -lt $t+30){continue}
            if($g -le $t+120){
                $after[$g]=$true
                if($chain -eq $t){$following[$g]=$true}
            }
            break
        }
        $last=$t;$id=$next
    }
    [pscustomobject]@{run=$name;delay=$game.delay;decisions=$moves;targets=$targets;downSteps=$down;firstDrop=$first;gravesAfterGold=$after.Count;gravesAfterDrop=$following.Count;graves=$graves.Count;points=$game.points}
}
$summary|Export-Csv "$root\gold.csv" -NoTypeInformation -Encoding ASCII
$summary|Format-Table -AutoSize
