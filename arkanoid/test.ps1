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
. "$PSScriptRoot\ranking.ps1"
function New-TestScore($name,$rewards,$losses=0) {
    $rows=foreach ($value in $rewards) {
        [pscustomobject]@{Reward=$value;Lost=$losses;Removed=10;Round=1}
    }
    Measure-PolicyResults $name $rows
}
$base=New-TestScore baseline @(5,10,15) 1
$lucky=New-TestScore lucky @(1,2,100)
$risky=New-TestScore risky @(20,25,30) 2
$better=New-TestScore better @(7,11,16)
$tie=New-TestScore tie @(5,10,15)
if ((Select-PolicyWinner @($base,$lucky,$risky,$tie)).Name -ne 'baseline') {throw 'Rejected policies'}
if ((Select-PolicyWinner @($base,$better,$risky)).Name -ne 'better') {throw 'Better policy'}
$even=New-TestScore even @(14,1,6,9)
if ($even.Median -ne 7.5) {throw 'Median'}
'Selection checks passed'
$t=New-Object Tracker
$t.Resume=$true
$t=Read-Sample Round3 $t
if ($t.Round -ne 3 -or $t.Bricks -ne 42 -or $t.Permanent -ne 24) {throw 'Round three wall map'}
if ($t.CanShoot(350) -or !$t.CanShoot(113)) {throw 'Blocked right or missing left opening'}
if (($t.Layout -replace '[^2]','').Length -ne 24) {throw 'Wall labels'}
$t=Read-Sample Round3 $t 200
if ($t.Aim -ge 178) {throw 'Opening serve should aim left'}
# The transition frame has no ball. Supply the attached ball and paddle from Held.
$board=[Drawing.Bitmap]::FromFile("$PSScriptRoot\tests\Round3.png")
$held=[Drawing.Bitmap]::FromFile("$PSScriptRoot\tests\Held.png")
$graphics=[Drawing.Graphics]::FromImage($board)
try {
    $graphics.DrawImage($held,[Drawing.Rectangle]::new(78,330,355,50),78,330,355,50,[Drawing.GraphicsUnit]::Pixel)
    $t.Update($board,400)
    $t.Update($board,600)
    if (!$t.Attached -or $t.Aim -ne 129) {throw 'Default third round serve'}
    $t.OpeningAim=193
    $t.Update($board,800)
    if ($t.Aim -ne 193) {throw 'Experimental serve target ignored'}
} finally {$graphics.Dispose();$held.Dispose();$board.Dispose()}
function Test-LaserLine([int]$column,[bool]$blocked) {
    $b=[Drawing.Bitmap]::FromFile("$PSScriptRoot\tests\Laser.png")
    $g=[Drawing.Graphics]::FromImage($b)
    try {
        $g.FillRectangle([Drawing.Brushes]::Black,78,14,356,200)
        $g.FillRectangle([Drawing.Brushes]::White,(82+32*$column),82,30,14)
        if ($blocked) {
            $third=[Drawing.Bitmap]::FromFile("$PSScriptRoot\tests\Round3.png")
            try {$g.DrawImage($third,[Drawing.Rectangle]::new(500,320,40,32),500,320,40,32,[Drawing.GraphicsUnit]::Pixel)}
            finally {$third.Dispose()}
        }
        $t=New-Object Tracker
        $t.Resume=$true
        $t.Update($b,0)
        if (!$t.Laser -or $t.Bricks -ne 1) {throw 'Laser scenario setup'}
        if ($blocked) {
            if ($t.Fire -or $t.HasLaserTarget) {throw 'Should not fire through walls'}
        } elseif (!$t.HasLaserTarget -or !$t.CanShoot($t.Aim) -or $t.Fire -ne $t.CanShoot($t.Paddle)) {throw 'Incorrect gun alignment'}
    } finally {$g.Dispose();$b.Dispose()}
}
0..10 | ForEach-Object {Test-LaserLine $_ $false}
Test-LaserLine 8 $true
'Wall and laser checks passed'
if (!(Read-Sample Title).Title -or (Read-Sample Start).Title) {throw 'Title recognition'}
'Title check passed'
