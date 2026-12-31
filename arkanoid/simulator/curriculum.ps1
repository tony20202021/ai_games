param([ValidateRange(1,1000)][int]$Cases=16,[ValidateRange(1,1000)][int]$Tests=10,
      [ValidateRange(2,120)][int]$Seconds=6,[switch]$Barriers,[switch]$Stairs,[string]$Folder)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
if (!$Folder) {$Folder=Join-Path $root ('runs\curriculum-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$dir=New-Item -ItemType Directory -Path $Folder
"Results: $($dir.FullName)"
Add-Type -Path "$PSScriptRoot\World.cs","$PSScriptRoot\Curriculum.cs","$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs" -ReferencedAssemblies System.Drawing
[Curriculum]::Run($root,$dir.FullName,$Cases,$Tests,$Seconds,[bool]$Stairs,[bool]$Barriers)
