param([ValidateRange(1,10000)][int]$Episodes=100,[ValidateRange(1,600)][int]$Seconds=6,
      [int]$Seed=1,[string]$ModelPath,[switch]$TrainStrategy,[string]$Scenario,[string]$Folder)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
if (!$Folder) {$Folder=Join-Path $root ('runs\drills-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$dir=New-Item -ItemType Directory -Path $Folder
"Results: $($dir.FullName)"
Add-Type -Path "$PSScriptRoot\World.cs","$PSScriptRoot\Drills.cs","$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs" -ReferencedAssemblies System.Drawing
$world=$null
if ($Scenario) {
    $s=Get-Content -LiteralPath $Scenario -Raw |ConvertFrom-Json
    if ($s.rows.Count -ne 15 -or @($s.rows|Where-Object {$_ -notmatch '^[012]{11}$'}).Count) {throw 'Expected fifteen rows of eleven cells'}
    $world=[PracticeWorld]::new(($s.rows -join ''),$s.x,$s.y,$s.vx,$s.vy,$s.paddle,[bool]$s.obstacle)
    if (!$TrainStrategy) {$Episodes=1}
    if (!$ModelPath) {$ModelPath="$root\rl.bin"}
}
if ($TrainStrategy -and !$ModelPath) {$ModelPath="$root\rl.bin"}
if ($ModelPath) {$ModelPath=(Resolve-Path $ModelPath).Path}
[Drills]::Run($dir.FullName,$Episodes,$Seed,$Seconds,$ModelPath,$world,[bool]$TrainStrategy)
