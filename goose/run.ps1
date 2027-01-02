param([switch]$TraceLoss,[ValidateRange(0,100000)][int]$TraceAt=0,[switch]$ScanLabels,[switch]$FreezeFuel,[switch]$FreezeShield,[switch]$Labels,[switch]$Unlimited,[ValidateSet('pair','return','link','beyond','finish')][string]$Section,[string]$SectionPlan,[string]$LinkPlan,[string]$BeyondPlan,[string]$PracticeMap="results/atlas/map.csv",[ValidateRange(1,1000)][int]$Attempts=48,[int]$Seed=47,[string]$Guide,[switch]$Chart,[switch]$Bridge,[switch]$UntilLoss,[string]$Second,[switch]$SaveLevels,[string]$LoadSecond,[int]$Wait=0,[switch]$Survey,[string]$Map,[switch]$Manage,[int]$Swing=54,[int]$Launch=195,[switch]$Study,[int]$Sprint=0,[switch]$Supply,[int]$Boost=0,[string]$Policy,[int]$Delay=0,[switch]$Legacy,[switch]$Quiet,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Series,[switch]$Watch,[switch]$Straight,[ValidateRange(150,100000)][int]$Frames=1200)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
$dir=if($Straight){"$PSScriptRoot/runs/straight"}else{"$PSScriptRoot/runs/pilot"}
if($LoadSecond){
    $tag="$LoadSecond.unlimited"
    if((Test-Path -LiteralPath $tag) -ne [bool]$Unlimited){throw "Use a checkpoint from the same training mode"}
    if($Unlimited -and (Get-Content -LiteralPath $tag -Raw).Trim() -ne (Get-FileHash -LiteralPath $LoadSecond).Hash){throw "Training checkpoint changed"}
}
[Goose]::TraceLoss=[bool]$TraceLoss
[Goose]::TraceAt=$TraceAt
if($TraceLoss -or $TraceAt){$Labels=$true}
if($ScanLabels){$Labels=$true;[Goose]::ScanLabels=$true}
if($Labels -and ($Watch -or !$Series)){throw "Label collection needs a named headless run"}
[Goose]::Labels=[bool]$Labels
[Goose]::FreezeFuel=[bool]$FreezeFuel
if(($FreezeFuel -or $FreezeShield) -and ($Watch -or $LoadSecond -or $SaveLevels -or !$Series)){throw "Use a named resource experiment from the title screen"}
if($Unlimited -or $FreezeFuel -or $FreezeShield){
    if($UntilLoss -or $Section -or $Bridge -or $Study -or $Survey -or (!$Manage -and !$Map) -or (!$Watch -and !$Series)){throw "Unlimited requires managed viewing or a named training run"}
    . "$PSScriptRoot/unlimited.ps1"
    $local=Initialize-GooseTraining $local -FreezeFuel:$FreezeFuel -FreezeShield:$FreezeShield -NormalLives:(!$Unlimited)
    [Goose]::Unlimited=[bool]$Unlimited
    $Chart=$true
}
if($Policy){[Goose]::Policy=$Policy}
if($Series){$dir="$PSScriptRoot/runs/$Series"}
if($Section -or $SectionPlan -or $LinkPlan -or $BeyondPlan){
    if(!$Map -or $Watch -or $Survey -or $Guide -or ($Section -and $SectionPlan -and $Section -notin "link","beyond","finish") -or ($Section -and $LinkPlan -and $Section -notin "beyond","finish") -or ($Section -and $BeyondPlan)){throw "Section training needs one headless route"}
    if($BeyondPlan){[Goose]::BeyondPlan=(Resolve-Path -LiteralPath $BeyondPlan).Path}
    if($LinkPlan){[Goose]::LinkPlan=(Resolve-Path -LiteralPath $LinkPlan).Path}
    if($SectionPlan){[Goose]::SectionPlan=(Resolve-Path -LiteralPath $SectionPlan).Path}
    if($Section){
        [Goose]::Section=$Section
        [Goose]::PracticeMap=(Resolve-Path -LiteralPath $PracticeMap).Path
        [Goose]::Attempts=$Attempts
        [Goose]::Seed=$Seed
    }
}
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
if($SaveLevels -and (Test-Path "$dir/level2.gz") -and ((Test-Path "$dir/level2.gz.unlimited") -ne [bool]$Unlimited)){throw "Use a new series for level checkpoints"}
if(!$Watch){New-Item -ItemType Directory -Force $dir|Out-Null}
[Goose]::Run($local,$dir,$Frames,[bool]$Watch,[bool]$Straight)
