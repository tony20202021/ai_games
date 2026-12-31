param([Parameter(Mandatory)][string]$Folder,[string]$Model,[ValidateRange(1,312)][int]$Cases=64,[switch]$Once)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$data="$root\results\edge26\approaches.csv"
$offset=0
if($Model){
    $data="$root\results\follow\later.csv"
    $offset=[int](Get-Content $Model -Raw)
}
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$PSScriptRoot\World.cs","$PSScriptRoot\EdgeTrials.cs","$PSScriptRoot\Follow.cs","$root\Tracker.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs" -ReferencedAssemblies System.Drawing
[EdgeTrials]::Search($root,$dir.FullName,$data,$Cases,[bool]$Model,$offset,[bool]$Once)
