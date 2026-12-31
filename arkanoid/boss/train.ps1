param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs","$PSScriptRoot\BossDodge.cs","$PSScriptRoot\DodgeTrials.cs" -ReferencedAssemblies System.Drawing
[DodgeTrials]::Run($root,$out.FullName)
