param([switch]$Manage,[int]$Swing=54,[int]$Launch=195,[switch]$Study,[int]$Sprint=0,[switch]$Supply,[int]$Boost=0,[string]$Policy,[int]$Delay=0,[switch]$Legacy,[switch]$Quiet,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Series,[switch]$Watch,[switch]$Straight,[ValidateRange(150,100000)][int]$Frames=1200)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
$dir=if($Straight){"$PSScriptRoot/runs/straight"}else{"$PSScriptRoot/runs/pilot"}
if($Policy){[Goose]::Policy=$Policy}
if($Series){$dir="$PSScriptRoot/runs/$Series"}
[Goose]::Legacy=[bool]$Legacy
[Goose]::Manage=[bool]$Manage
[Goose]::Swing=$Swing
[Goose]::Launch=$Launch
[Goose]::Study=[bool]$Study
[Goose]::Supply=[bool]$Supply
[Goose]::Sprint=$Sprint
[Goose]::Boost=$Boost
[Goose]::Quiet=[bool]$Quiet
[Goose]::Delay=$Delay
if(!$Watch){New-Item -ItemType Directory -Force $dir|Out-Null}
[Goose]::Run($local,$dir,$Frames,[bool]$Watch,[bool]$Straight)
