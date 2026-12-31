$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Tracker.cs" -ReferencedAssemblies System.Drawing
function Read-Sample($name,$tracker=(New-Object Tracker),$time=0) {
    $b=[Drawing.Bitmap]::FromFile("$PSScriptRoot\tests\$name.png")
    try {$tracker.Update($b,$time)} finally {$b.Dispose()}
    $tracker
}
foreach ($key in 'P','D','L','B','E','S','C') {
    if ((Read-Sample $key).Item -ne $key) {throw "Wrong item $key"}
}
if ((Read-Sample S).Width -lt 65) {throw 'Wide paddle'}
if (!(Read-Sample Laser).Fire) {throw 'Laser'}
if ((Read-Sample Multi).Balls -ne 3) {throw 'Multiball'}
$t=Read-Sample Exit
if (!$t.ExitOpen -or $t.Assist(-1) -ne 1 -or !(Read-Sample Blink $t 50).ExitOpen) {throw 'Exit'}
$t=Read-Sample Held
$t=Read-Sample Held $t 180
if (!$t.Attached) {throw 'Attachment'}
$t.Aim=360
if ($t.Assist(0) -ne 1) {throw 'Aim'}
if (!(Read-Sample Held $t 1100).Fire) {throw 'Release'}
'Tracker checks passed'

$t=Read-Sample Aim
$t=Read-Sample Aim $t 160
if (!$t.Attached -or $t.Fire -or $t.Assist(0) -ne -1) {throw 'Hold while aiming'}
$t=Read-Sample Release $t 420
if (!$t.Attached -or !$t.Fire) {throw 'Release on target'}
'Catch checks passed'
$t=Read-Sample Start
if (!$t.Active -or $t.Bricks -ne 66 -or $t.Reserves -ne 4) {throw 'Start board'}
'Board checks passed'
1..4 | ForEach-Object {$t=Read-Sample Round2 $t ($_*100)}
if (!$t.NextRound) {throw 'Round change'}
'Round transition passed'
if ($t.Round -ne 2 -or $t.Bricks -ne 66 -or $t.Removed -ne 0) {throw 'Round 2 layout'}
5..10 | ForEach-Object {
    $t=Read-Sample Round2 $t ($_*100)
    if ($t.NextRound -or $t.Round -ne 2 -or $t.Removed -ne 0) {throw 'Repeated transition'}
}
$t=Read-Sample Start
1..3 | ForEach-Object {$t=Read-Sample D $t ($_*100)}
if ($t.Removed -lt 1 -or $t.Bricks+$t.Removed -ne 66) {throw 'Brick accounting'}
$before=$t.Removed
4..8 | ForEach-Object {$t=Read-Sample Round2 $t ($_*100)}
if ($t.Round -ne 2 -or $t.Bricks -ne 66 -or $t.Removed -ne $before) {throw 'Reward on board reset'}
'Multiple round checks passed'
1..4 | ForEach-Object {$t=Read-Sample '..\results\multi' $t (1000+$_*100)}
if ($t.Round -ne 2 -or $t.Bricks -ne 54 -or $t.Removed -ne ($before+12)) {throw 'Round two accounting'}
$stats=@(& "$PSScriptRoot\report.ps1" -Path "$PSScriptRoot\results\multi.csv")
if ($stats.Count -ne 2 -or $stats[0].Removed -ne 31 -or $stats[1].Removed -ne 12 -or ($stats|Measure-Object -Property Reward -Sum).Sum -ne 43) {throw 'Multi-round report'}
'Live recording checks passed'
