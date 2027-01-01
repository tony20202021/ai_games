param([Parameter(Mandatory)][string]$Coverage,[Parameter(Mandatory)][string]$OutputFile,[string]$AttemptsFile)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/route-start.ps1"
# Follow a spawn until the next spawn, board transition or recording limit.
# A changed set is only a visual observation, not proof of collection.
$records=foreach($game in Import-Csv -LiteralPath $Coverage|Group-Object series,run){
    $series=$game.Group[0].series
    $name=$game.Group[0].run
    if($series -notmatch '^[A-Za-z0-9_-]+$' -or $name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $dir="$PSScriptRoot/runs/$series"
    $events=@(Import-Csv "$dir/triage.csv"|Where-Object run -eq $name)
    $log=[IO.File]::ReadAllLines("$dir/$name/play.csv")
    $spawns=@($game.Group|Sort-Object {[int]$_.frame})
    $checked=0
    foreach($stage in Import-Csv "$dir/stages.csv"|Where-Object run -eq $name){
        $start=[int]$stage.start
        $stop=$start+[int]$stage.duration
        $list=@($spawns|Where-Object {[int]$_.frame -ge $start -and [int]$_.frame -lt $stop})
        $checked+=$list.Count
        $tries=0
        for($i=0;$i -lt $list.Count;$i++){
            $from=[int]$list[$i].frame
            $cells=$list[$i].cells
            if(!$i -or $cells -ne $list[$i-1].cells){$tries=0}
            $tries++
            $idx=1+[int]($from/3)
            $a=$log[$idx].Split(',')
            if([int]$a[0] -ne $from -or [int]$a[3] -ne $cells.Split('-').Length){throw "Stale coverage at $series/$name/$from"}
            $until=$stop
            $result=if($stage.cleared -eq '1'){'clear'}elseif($stage.gameOver -eq '1'){'game_over'}else{'end'}
            if($i+1 -lt $list.Count){
                $until=[int]$list[$i+1].frame
                $result=if($list[$i+1].cells -eq $cells){'same'}else{"change-$($list[$i+1].cells)"}
            }
            $lost=@($events|Where-Object {[int]$_.grave -ge $from -and [int]$_.grave -lt $until})
            $route=if(Test-DiggerRouteStart $a -99){$a[5]}else{-1}
            [pscustomobject]@{
                series=$series;run=$name;game=$stage.game;stage=$stage.stage;initial=$stage.initial;cells=$cells;attempt=$tries
                start=$from;ticks=$until-$from;route=$route;reason=$a[10];opening=[string]'RULD'[[int]$a[6]]
                repeats=@($lost|Where-Object {$_.flags -match 'repeat'}).Count;graves=$lost.Count;flags=$lost.flags -join '/';outcome=$result
            }
        }
    }
    if($checked -ne $spawns.Count){throw "Unmatched board in $series/$name"}
}
$records=@($records)
if(!$records.Count){throw 'Empty coverage'}
if($AttemptsFile){$records|Export-Csv -LiteralPath $AttemptsFile -NoTypeInformation -Encoding ASCII}
# Merge consecutive spawns with the same visible gems within one board.
$summary=for($i=0;$i -lt $records.Count;){
    $first=$records[$i]
    $opens=@()
    $graves=$repeats=0
    do{
        $last=$records[$i]
        $graves+=$last.graves
        $repeats+=$last.repeats
        if($last.route -ge 0){$opens+="$($last.route)$($last.opening)"}
        $i++
    }while($i -lt $records.Count -and $records[$i].attempt -gt 1)
    $until=$last.start+$last.ticks
    [pscustomobject]@{
        series=$first.series;run=$first.run;game=$first.game;stage=$first.stage;initial=$first.initial;cells=$first.cells
        start=$first.start;until=$until;ticks=$until-$first.start;spawns=$last.attempt;graves=$graves
        repeats=$repeats;routes=$opens -join '/';outcome=$last.outcome
    }
}
$rank=@($summary|Sort-Object @{Expression='graves';Descending=$true},@{Expression='ticks';Descending=$true},series,run,start)
$rank|Export-Csv -LiteralPath $OutputFile -NoTypeInformation -Encoding ASCII
$rank|Select-Object -First 10 series,run,cells,ticks,graves,routes,outcome|Format-Table
