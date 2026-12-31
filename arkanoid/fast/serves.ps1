param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$scores=@(Import-Csv "$root\scores.csv")
$aims=@(Import-Csv "$root\aims.csv" -Header Episode,Aim)
if (!$scores.Count -or $scores.Count -ne $aims.Count) {throw 'Incomplete serve run'}
$rows=for ($i=0;$i -lt $scores.Count;$i++){
    $score=$scores[$i]
    $id=$score.Episode
    $aim=$aims[$i].Aim
    if ($id -ne $aims[$i].Episode) {throw 'Episode mismatch'}
    $frames=Import-Csv "$root\$id-tracking.csv" | Select-Object -First 60
    $start=$frames[0]
    $launch=$frames | Where-Object fire -eq 1 | Select-Object -First 1
    if (!$launch -or $launch.aim -ne $aim -or $launch.attached -ne 1 -or $start.round -ne 3 -or $start.bricks -ne 42) {throw "Invalid serve $id"}
    [pscustomobject]@{
        Episode=$id; Seed=$score.Seed; Aim=$aim
        Start="$($start.x)/$($start.y)/$($start.paddle)/$($start.reserves)"
        Paddle=$launch.paddle; Ball=$launch.x; LaunchMs=$launch.ms
        Reward=[int]$score.Reward; Lost=[int]$score.Lost; Removed=[int]$score.Removed
        Round=$score.Round; AboveMs=$score.AboveMs
    }
}
$rows | Export-Csv "$root\serves.csv" -Encoding UTF8 -NoTypeInformation
$targets=@($rows.Aim|Sort-Object -Unique)
$valid=foreach ($group in ($rows | Group-Object Seed)){
    if ($group.Count -ne $targets.Count -or @($group.Group.Aim | Sort-Object -Unique).Count -ne $targets.Count) {throw 'Unbalanced targets'}
    if (@($group.Group.Start | Sort-Object -Unique).Count -eq 1) {$group.Group}
}
if (!$valid) {throw 'No matching starts'}
. "$PSScriptRoot\..\ranking.ps1"
$stats=foreach ($group in ($valid | Group-Object Aim)) {
    $label=if ($group.Name -eq '129') {'baseline'} else {$group.Name}
    Measure-PolicyResults $label $group.Group
}
$winner=Select-PolicyWinner $stats
$target=if ($winner.Name -eq 'baseline') {129} else {[int]$winner.Name}
Set-Content "$root\target.txt" $target -Encoding ASCII
$stats | Format-Table
"Selected aim $target"
