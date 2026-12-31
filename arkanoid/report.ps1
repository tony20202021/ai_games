param([string]$Path="$PSScriptRoot\tracking.csv")
$ErrorActionPreference='Stop'
$rows=Import-Csv -LiteralPath $Path | Where-Object {$_.round -and [int]$_.round -gt 0}
if (!$rows) {throw 'No round data in this log'}
$removed=0
$hits=0
$previousLives=4
$start=0
foreach ($group in ($rows | Group-Object round)) {
    $end=$group.Group[-1]
    $lost=0
    foreach ($row in $group.Group) {
        $lost+=[Math]::Max(0,($previousLives-[int]$row.reserves))
        $previousLives=[int]$row.reserves
    }
    [pscustomobject]@{
        Round=[int]$group.Name
        Seconds=[Math]::Round(([int]$end.ms-$start)/1000,2)
        Removed=[int]$end.removed-$removed
        Remaining=[int]$end.bricks
        Returns=[int]$end.hits-$hits
        Lost=$lost
        EntryBonus=if ([int]$group.Name -gt 1) {10} else {0}
        Reward=($group.Group | Measure-Object -Property reward -Sum).Sum
    }
    $start=[int]$end.ms
    $removed=[int]$end.removed
    $hits=[int]$end.hits
}
