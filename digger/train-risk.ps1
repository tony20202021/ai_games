[CmdletBinding()]
param([switch]$Reflect,[switch]$Motion,[Parameter(Mandatory,ParameterSetName="live")][string]$Runs,[Parameter(Mandatory,ParameterSetName="saved")][string]$Data,[Parameter(Mandatory)][string]$Folder,[ValidateRange(1,500)][int]$Epochs=30,[ValidateRange(0,1)][double]$Margin=0.18)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
if($Data){Copy-Item -LiteralPath $Data -Destination "$root\outcomes.csv"}else{& "$PSScriptRoot\collect-cases.ps1" -Motion:$Motion -Runs $Runs -OutputFile "$root\outcomes.csv"}
Add-Type -Path "$PSScriptRoot\Risk.cs","$PSScriptRoot\..\shared\ActionValues.cs"
[Risk]::Train("$root\outcomes.csv",$root,$Epochs,$Margin,$Reflect.IsPresent)
