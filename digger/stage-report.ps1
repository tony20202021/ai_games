param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$incidents=@(Import-Csv "$root\incidents.csv")
$games=@(Import-Csv "$root\comparison.csv")
$boards=@(Import-Csv "$root\boards.csv")
if($games.Count -ne $boards.Count){throw 'Regenerate boards.csv for the completed comparison'}
. "$PSScriptRoot/game-boundaries.ps1"
. "$PSScriptRoot/route-start.ps1"
$report=for($i=0;$i -lt $games.Count;$i++){
    $game=$games[$i];$board=$boards[$i]
    if($board.delay -ne $game.delay -or $board.variant -ne $game.variant){throw 'Mismatched board report'}
    $name="$($game.start)-$($game.variant)"
    $lastCells=[Digger]::GemCells("$root\$name\play-end.png")
    $lines=[IO.File]::ReadAllLines("$root\$name\play.csv")
    $starts=@($board.frames.Split('/')|ForEach-Object {[int]$_})
    $initial=$board.gems.Split('/')
    # A practice snapshot may already have fewer than ten gems.
    if([int]$board.boards -eq 0){$starts=@();$initial=@()}
    if(!$starts.Count -or $starts[0] -gt 0){
        $starts=@(0)+$starts
        $initial=@($lines[1].Split(',')[3])+$initial
    }
    $deaths=@($incidents|Where-Object run -eq $name)
    if($deaths.Count -ne @(Import-Csv "$root\$name\play-events.csv").Count){throw "Incomplete death report for $name"}
    $parts=@([pscustomobject]@{starts=$starts;counts=$initial;gameOver=$board.gameOver})
    if([int]$board.gameOver -ge 0 -and $null -ne $board.gameOver){
        $parts+=@(Get-DiggerGames $lines|Select-Object -Skip 1)
    }
    $number=0
    foreach($part in $parts){
        $number++
        $starts=$part.starts;$initial=$part.counts
        for($j=0;$j -lt $starts.Count;$j++){
            $begin=$starts[$j];$cleared=($j+1 -lt $starts.Count)
            $lost=!$cleared -and $null -ne $part.gameOver -and [int]$part.gameOver -ge 0
            $end=if($cleared){$starts[$j+1]}elseif($lost){[int]$part.gameOver}else{[int]$game.frames}
            $first=-1;$goal=-1;$uses=0;$last=-100;$gems=-1
            for($t=$begin;$t -lt $end;$t+=3){
                $a=$lines[1+[int]($t/3)].Split(',')
                if([int]$a[0] -ne $t){throw "Missing decision in $name at $t"}
                if([int]$a[1] -lt 0){continue}
                $previousVisible=$last;$last=$t
                if($a[10] -notlike "route_*" -or !(Test-DiggerRouteStart $a $previousVisible)){continue}
                if($first -lt 0){$first=$t;$goal=[int]$a[5];$gems=[int]$a[3]}
                $uses++
            }
            $here=@($deaths|Where-Object {[int]$_.grave -ge $begin -and [int]$_.grave -lt $end})
            $after=@($here|Where-Object {$first -ge 0 -and [int]$_.grave -ge $first})
            $visible=if($cleared -or $lost){''}else{$lastCells -join '-'}
            [pscustomobject]@{run=$name;delay=$game.delay;game=$number;stage=$j+1;initial=$initial[$j];start=$begin;duration=$end-$begin;gameOver=[int]$lost;cleared=[int]$cleared;firstRoute=$first;target=$goal;remaining=$gems;attempts=$uses;graves=$here.Count;afterRoute=$after.Count;endVisible=$visible;repeats=@($here|Where-Object {[int]$_.repeatCount -gt 0}).Count}
        }
    }
}
$report|Export-Csv "$root\stages.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
