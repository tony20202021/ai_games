param([string]$Guide,[switch]$Chart,[switch]$Bridge,[switch]$UntilLoss,[string]$Second,[switch]$SaveLevels,[string]$LoadSecond,[int]$Wait=0,[switch]$Survey,[string]$Map,[switch]$Manage,[int]$Swing=54,[int]$Launch=195,[switch]$Study,[int]$Sprint=0,[switch]$Supply,[int]$Boost=0,[string]$Policy,[int]$Delay=0,[switch]$Legacy,[switch]$Quiet,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Series,[switch]$Watch,[switch]$Straight,[ValidateRange(150,100000)][int]$Frames=1200)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
$dir=if($Straight){"$PSScriptRoot/runs/straight"}else{"$PSScriptRoot/runs/pilot"}
if($Policy){[Goose]::Policy=$Policy}
if($Series){$dir="$PSScriptRoot/runs/$Series"}
if($Guide){
    if($Watch -or !$Map){throw "Guide needs a headless route trial"}
    [Goose]::Guide=(Resolve-Path -LiteralPath $Guide).Path
    $Chart=$true
}
[Goose]::Chart=($Chart -or ($Quiet -and $Series -like "*-test"))
[Goose]::Legacy=[bool]$Legacy
if($Survey -and $Watch){throw "Survey requires headless mode"}
if($Watch -and ($SaveLevels -or $LoadSecond)){throw "Practice only"}
if($UntilLoss -and !$LoadSecond){throw "Use a full-life second level practice state"}
if($Bridge -and (!$LoadSecond -or $Watch)){throw "Bridge study requires a practice checkpoint"}
[Goose]::Bridge=[bool]$Bridge
[Goose]::UntilLoss=[bool]$UntilLoss
[Goose]::SaveLevels=[bool]$SaveLevels
if($LoadSecond){[Goose]::LoadSecond=(Resolve-Path -LiteralPath $LoadSecond).Path}
if($Second){[Goose]::Second=(Resolve-Path -LiteralPath $Second).Path}
[Goose]::Wait=$Wait
[Goose]::Survey=[bool]$Survey
if($Map){[Goose]::Map=(Resolve-Path -LiteralPath $Map).Path}
if($Map -or $Survey){$Manage=$true}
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
