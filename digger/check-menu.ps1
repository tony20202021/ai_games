param([Parameter(Mandatory)][string]$Folder,[switch]$AutoStart)
$ErrorActionPreference='Stop'
$rows=Import-Csv -LiteralPath (Join-Path $Folder 'play.csv')
$first=$rows|Where-Object {$_.strategy -eq 'Menu' -and $_.phase -eq 'initials'}|Select-Object -First 1
if(!$first){throw 'Initials screen not reached'}
$keys=@()
$phase='initials'
$title=-1
$started=-1
$playing=-1
foreach($r in $rows){
    $t=[int]$r.frame
    if($r.phase -eq "score_draw" -and ($r.strategy -ne "Menu" -or $r.reason -ne "0")){throw "Input before prompt at $t"}
    if($t -lt [int]$first.frame){continue}
    if($r.strategy -ne 'Menu'){
        if($title -lt 0){throw "Unclassified menu frame $t"}
        if([int]$r.gems -ge 10 -and [int]$r.x -ge 0 -and [int]$r.y -ge 0){
            if($started -lt 0){$started=$t;$x=$r.x;$y=$r.y}
            elseif($r.x -ne $x -or $r.y -ne $y){$playing=$t;break}
        }
        continue
    }
    if($r.direction -ne '-1' -or $r.fire -ne '0'){throw "Gameplay action in menu at $t"}
    $key=[int]$r.reason
    if(!$AutoStart -and $key){throw "Unexpected input at $t"}
    if($r.phase -eq 'initials' -and $key){$keys+=$key}
    if($r.phase -eq 'transition' -and $key){throw "Input during redraw at $t"}
    if($r.phase -eq 'title'){
        if($title -lt 0){$title=$t}
        if($AutoStart -and $phase -ne 'title' -and $key -ne 32){throw 'Missing start key'}
    }
    $phase=$r.phase
}
if($title -lt 0){throw 'Title not reached'}
if($AutoStart -and (($keys -join ',') -notin '98,111,116','98,111,116,13' -or $playing -lt 0)){
    throw 'Expected BOT followed by a moving player'
}
if(!$AutoStart -and $started -ge 0){throw 'Unexpected restart'}
[pscustomobject]@{auto=[bool]$AutoStart;initials=$first.frame;keys=$keys -join '-';title=$title;player=$started;moving=$playing}
