$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\ShotPolicy.cs"
Add-Type -Path "$PSScriptRoot\..\Tracker.cs" -ReferencedAssemblies System.Drawing
$t=New-Object Tracker
foreach ($name in 'Start','Round2','Round2','Round2','Round2') {
    $b=[Drawing.Bitmap]::FromFile("$PSScriptRoot\..\tests\$name.png")
    try {$t.Update($b,0)} finally {$b.Dispose()}
}
$map=$t.Layout
if ($map.Length -ne 165 -or $map[10+12*11] -ne '1' -or ($map -replace '(.{10})(.)','$2').Replace('0','') -ne '1') {throw 'Expected one brick in rightmost column'}
$tmp=Join-Path $env:TEMP ([guid]::NewGuid().ToString())
$policy=[ShotPolicy]::new("$tmp.bin",$true,42)
$policy.Observe(0,2,0,240,$false)
[void]$policy.Steer(0,0,300,240,100,310,311,48,335,$map,$true)
[void]$policy.Steer(40,0,305,250,100,310,313,48,335,$map,$true)
if ($policy.Decisions -ne 1) {throw 'More than one choice per approach'}
$policy.Observe(20000,2,4,50,$false)
$policy.Observe(20100,3,0,50,$true)
$policy.Observe(20200,3,100,50,$false)
$policy.Finish("$tmp.bin","$tmp.csv")
$record=Import-Csv "$tmp.csv"
if ($record.discountedReward -ne '2.0000') {throw 'Wrong delayed credit or crossing rounds'}
$hash=(Get-FileHash "$tmp.bin").Hash
$probe=[ShotPolicy]::new("$tmp.bin",$false,42)
$probe.Finish("$tmp.bin","$tmp.csv")
if ((Get-FileHash "$tmp.bin").Hash -ne $hash) {throw 'Evaluation modified policy'}
Remove-Item -LiteralPath "$tmp.bin","$tmp.csv"
'Shot policy checks passed'
