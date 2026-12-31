$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Add-Type -Path "$root\Tracker.cs","$PSScriptRoot\BossDodge.cs" -ReferencedAssemblies System.Drawing
$d=[BossDodge]::new("$root\results\boss\policy.csv")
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
    $a=$d.Choose($t,0)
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
'Boss frames, steering and other boards passed'
