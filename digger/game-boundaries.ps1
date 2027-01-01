# Separate complete games at the first menu frame. A partial practice board
# may start with fewer than ten gems and is added by stage-report.
function Get-DiggerGames($Lines) {
    $prev=-1;$frames=@();$counts=@();$last=-1;$minimum=150;$menu=$false;$points=-1
    foreach($s in $Lines){
        $v=$s.Split(',')
        if($v[0] -eq 'frame'){continue}
        if($v[8] -eq "Menu" -and $v[9] -in "score_draw","initials","title"){
            if(!$menu){
                $points=[Math]::Max($points,[int]$v[13])
                [pscustomobject]@{points=$points;starts=$frames;counts=$counts;minimum=$minimum;gameOver=[int]$v[0]}
                $menu=$true;$points=-1;$prev=-1;$frames=@();$counts=@();$last=-1;$minimum=150
            }
            continue
        }
        if($v[1] -eq '-1'){continue}
        $t=[int]$v[0];$gems=[int]$v[3]
        $spawn=[Math]::Abs([int]$v[1]-160) -le 6 -and [Math]::Abs([int]$v[2]-187) -le 5
        if($spawn -and $gems -ge 10 -and ($prev -lt 0 -or ($t-$last -ge 30 -and $gems -gt $prev+8))){
            $frames+=$t;$counts+=$gems;$minimum=$gems;$menu=$false
        }
        if(!$menu){
            $points=[Math]::Max($points,[int]$v[13])
            $minimum=[Math]::Min($minimum,$gems)
            $prev=$gems;$last=$t
        }
    }
    if(!$menu){[pscustomobject]@{points=$points;starts=$frames;counts=$counts;minimum=$minimum;gameOver=-1}}
}
