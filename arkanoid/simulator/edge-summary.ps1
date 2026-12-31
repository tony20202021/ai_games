param([string]$Root="$PSScriptRoot\..\results\edge26")
$ErrorActionPreference='Stop'
$n=@(Get-Content "$Root\approaches.csv").Count
$split=[Math]::Floor(2*$n/3)
foreach ($name in 'edgeA','edgePulse','edgeRecover','edgeReplay','edgeSustain'){
    $rows=Import-Csv "$Root\$name\trials.csv"
    $train=@($rows | Where-Object phase -eq train)
    $actions=switch($name){edgeA {5} edgePulse {2} edgeRecover {2} default {0}}
    if ($train.Count -ne $split*$actions -or @($train|Where-Object {[int]$_.id -ge $split}).Count){throw "Bad split $name"}
    $eval=@($rows|Where-Object phase -ne train)
    $groups=@($eval|Group-Object phase,fps)
    if ($groups.Count -ne $(if ($actions) {4} else {2})) {throw "Missing group $name"}
    foreach ($g in $groups){
        $trials=$g.Group
        if ($trials.Count -ne $n-$split -or @($trials.id|Sort-Object -Unique).Count -ne $trials.Count -or
            @($trials|Where-Object {[int]$_.id -lt $split -or [int]$_.id -ge $n}).Count){throw "Invalid test ids $name"}
        [pscustomobject]@{
            Run=$name; Phase=$trials[0].phase; FPS=$trials[0].fps; Cases=$trials.Count
            EscapedAndSurvived=@($trials|Where-Object {$_.escaped -eq '1' -and $_.miss -eq '0'}).Count
            Missed=($trials | Measure-Object miss -Sum).Sum
            Removed=($trials | Measure-Object removed -Sum).Sum
        }
    }
}
