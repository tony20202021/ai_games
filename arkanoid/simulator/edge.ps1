param([Parameter(Mandatory)][string]$InputFile,[Parameter(Mandatory)][string]$Folder,[switch]$Pulse,[switch]$Recover,[string]$Replay,[switch]$Sustained)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$PSScriptRoot\World.cs","$PSScriptRoot\EdgeTrials.cs","$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs" -ReferencedAssemblies System.Drawing
$data=(Resolve-Path $InputFile).Path
if ($Replay) {[EdgeTrials]::Replay($root,$dir.FullName,$data,(Resolve-Path $Replay).Path,[bool]$Sustained)}
elseif ($Pulse -or $Recover) {[EdgeTrials]::LearnPulse($root,$dir.FullName,$data,[bool]$Recover)}
else {[EdgeTrials]::Run($root,$dir.FullName,$data)}
