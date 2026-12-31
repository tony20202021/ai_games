param([Parameter(Mandatory)][string]$Folder,[switch]$Timing)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$root\..\shared\PolicySearch.cs","$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs","$PSScriptRoot\BossDodge.cs","$PSScriptRoot\DodgeTrials.cs","$PSScriptRoot\Timing.cs" -ReferencedAssemblies System.Drawing
if ($Timing) {[DodgeTrials]::Timing($root,$out.FullName)}
else {[DodgeTrials]::Run($root,$out.FullName)}
