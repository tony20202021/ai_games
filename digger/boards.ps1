param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
. "$PSScriptRoot/game-boundaries.ps1"
$report=foreach($game in Import-Csv "$root\comparison.csv"){
    $file="$root\$($game.start)-$($game.variant)\play.csv"
    # Paired experiments compare only the first game.
    $first=Get-DiggerGames ([IO.File]::ReadLines($file))|Select-Object -First 1
    $frames=$first.starts;$counts=$first.counts;$minimum=$first.minimum;$gameOver=$first.gameOver
    $points=if($gameOver -ge 0 -and $first.points -ge 0){$first.points}else{$game.points}
    [pscustomobject]@{delay=$game.delay;variant=$game.variant;points=$points;boards=$frames.Count;frames=$frames -join '/';gems=$counts -join '/';minimumLast=$minimum;gameOver=$gameOver}
}
$report|Export-Csv "$root\boards.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
