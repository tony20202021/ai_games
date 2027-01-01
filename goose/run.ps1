param([switch]$Watch,[switch]$Straight,[ValidateRange(150,100000)][int]$Frames=1200)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
$dir=if($Straight){"$PSScriptRoot/runs/straight"}else{"$PSScriptRoot/runs/pilot"}
if(!$Watch){New-Item -ItemType Directory -Force $dir|Out-Null}
[Goose]::Run($local,$dir,$Frames,[bool]$Watch,[bool]$Straight)
