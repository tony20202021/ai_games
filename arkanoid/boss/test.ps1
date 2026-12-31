$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path "$root\Tracker.cs","$PSScriptRoot\BossDodge.cs" -ReferencedAssemblies System.Drawing
$d=[BossDodge]::new("$root\results\boss-timing\policy.csv")
function Read-BoardFrame($file){
    $t=[Tracker]::new()
    $t.Resume=$true
    $b=[Drawing.Bitmap]::FromFile($file)
    try {$t.Update($b,0)} finally {$b.Dispose()}
    $t
}
$counts=@{2=2;4=2;14=3;16=2;24=1;28=3;31=1;36=0}
foreach($n in $counts.Keys){
    $t=Read-BoardFrame "$PSScriptRoot\frames\$n.png"
    $a=$d.Choose($t,0,1000)
    if (!$t.Boss -or $t.Round -ne 33 -or $d.Count -ne $counts[$n]) {throw "Detector mismatch on $n"}
    if ($n -in 2,14 -and $a -ne -1) {throw "Expected left on $n"}
    if ($n -eq 28 -and $a -ne 1) {throw 'Expected right'}
    if ($n -eq 36 -and $d.Choose($t,1) -ne 1) {throw 'Changed action without threat'}
    if ($n -eq 28){
        if ($t.X -ne 301 -or $d.X[2] -lt 270 -or $d.X[2] -gt 280) {throw 'Confused ball and projectile'}
        $t.Attached=$true
        if ($d.Choose($t,-1) -ne -1) {throw 'Intercepted serve'}
    }
}
foreach($sample in (Get-ChildItem "$root\tests\*.png")){
    $t=Read-BoardFrame $sample.FullName
    if ($t.Boss -or $d.Choose($t,-1) -ne -1) {throw "False detection on $sample"}
}
# A fast descending ball outside the paddle must be recovered even as the last shot disappears.
$t=Read-BoardFrame "$PSScriptRoot\frames\36.png"
$t.Attached=$false
$t.Y=322
$t.VY=400
$t.Target=$t.Paddle+40
if ($d.Choose($t,-1,1500) -ne 1) {throw 'Late catch override'}
$prior=[BossDodge]::new("$root\results\boss\policy.csv")
if ($prior.Choose($t,-1,1500) -ne -1) {throw 'Legacy policy changed'}
foreach ($prefix in '','jitter-'){
    $dir="$root\results\boss-timing"
    $scores=Import-Csv "$dir\${prefix}test.csv"
    $pairs=Import-Csv "$dir\${prefix}paired.csv"
    if (($pairs|Measure-Object cases -Sum).Sum -ne 20000) {throw 'Missing pair'}
    foreach ($i in 0,1){
        $key=@('oldSafe','newSafe')[$i]
        $sum=($pairs|Where-Object {$_.$key -eq '1'}|Measure-Object cases -Sum).Sum
        if ($sum -ne [int]$scores[$i].safe) {throw 'Incorrect paired total'}
    }
}
'Boss frames, steering, late catches, legacy mode and paired totals passed'
