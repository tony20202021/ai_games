param([Parameter(Mandatory)][string]$Coverage,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
# Merge consecutive spawns with the same visible gems within one board.
# A changed set is not proof of collection. A bag can uncover a new gem.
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
        for($i=0;$i -lt $list.Count;){
            $from=[int]$list[$i].frame
            $cells=$list[$i].cells
            $opens=@()
            $j=$i
            while($j -lt $list.Count -and $list[$j].cells -eq $cells){
                $t=[int]$list[$j].frame
                $a=$log[1+[int]($t/3)].Split(',')
                if([int]$a[0] -ne $t -or [int]$a[3] -ne $cells.Split('-').Length){throw "Stale coverage at $series/$name/$t"}
                if($a[10] -like 'route_*'){$opens+="$($a[5])$([string]'RULD'[[int]$a[6]])"}
                $j++
            }
            $until=$stop
            $result=if($stage.cleared -eq '1'){'clear'}else{'end'}
            if($j -lt $list.Count){
                $until=[int]$list[$j].frame
                $result="change-$($list[$j].cells)"
            }
            $lost=@($events|Where-Object {[int]$_.grave -ge $from -and [int]$_.grave -lt $until})
            [pscustomobject]@{
                series=$series;run=$name;stage=$stage.stage;initial=$stage.initial;cells=$cells
                start=$from;until=$until;ticks=$until-$from;spawns=$j-$i;graves=$lost.Count
                repeats=@($lost|Where-Object {$_.flags -match 'repeat'}).Count
                routes=$opens -join '/';outcome=$result
            }
            $i=$j
        }
    }
    if($checked -ne $spawns.Count){throw "Unmatched board in $series/$name"}
}
if(!$records){throw 'Empty coverage'}
$rank=@($records|Sort-Object @{Expression='graves';Descending=$true},@{Expression='ticks';Descending=$true},series,run,start)
$rank|Export-Csv -LiteralPath $OutputFile -NoTypeInformation -Encoding ASCII
$rank|Select-Object -First 10 series,run,cells,ticks,graves,routes,outcome|Format-Table
