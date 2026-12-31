param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$report=foreach($game in Import-Csv "$root\comparison.csv"){
    $file="$root\$($game.start)-$($game.variant)\play.csv"
    $prev=-1;$frames=@();$counts=@();$last=-1;$minimum=150;$gameOver=-1
    foreach($s in [IO.File]::ReadLines($file)){
        $v=$s.Split(',')
        # Count only the first game, even if auto-start subsequently restarts it.
        if($v[8] -eq "Menu" -and $v[9] -in "score_draw","initials","title"){$gameOver=[int]$v[0];break}
        if($v[0] -eq 'frame' -or $v[1] -eq '-1'){continue}
        $t=[int]$v[0];$gems=[int]$v[3]
        $spawn=[Math]::Abs([int]$v[1]-160) -le 6 -and [Math]::Abs([int]$v[2]-187) -le 5
        if($spawn -and $gems -ge 10 -and ($prev -lt 0 -or ($t-$last -ge 30 -and $gems -gt $prev+8))){
            $frames+=$t;$counts+=$gems;$minimum=$gems
        }
        $minimum=[Math]::Min($minimum,$gems)
        $prev=$gems;$last=$t
    }
    [pscustomobject]@{delay=$game.delay;variant=$game.variant;points=$game.points;boards=$frames.Count;frames=$frames -join '/';gems=$counts -join '/';minimumLast=$minimum;gameOver=$gameOver}
}
$report|Export-Csv "$root\boards.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
