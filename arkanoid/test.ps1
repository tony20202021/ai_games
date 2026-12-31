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
