param([ValidateRange(1,2147483647)][int]$Frames=2400,[string]$Folder,[ValidateRange(0,7)][int]$Level=0,[switch]$Watch,[string]$Model,[string]$Compare,[switch]$Dodge,[string]$RetryModel,[switch]$Campaign,[string]$Openings,[switch]$Neural,[switch]$Reverse,[string]$NetworkFolder,[switch]$CompareNeural,[switch]$Finish,[switch]$Prize,[switch]$Motion,[switch]$Launch,[ValidateSet("current","history")][string]$Correction,[switch]$VsCurrent,[string]$CompareNetworkFolder,[ValidateRange(0,100)][int]$Probes=0,[string]$PolicyFolder,[string]$RankWeights,[switch]$Fresh,[switch]$NeuralRetry,[string]$BonusModel,[string]$BonusDuel,[switch]$Unlimited,[switch]$Compact)
$ErrorActionPreference='Stop'
$motionLayout=0
if($PolicyFolder){
    if($Compare -or $Model -or $RetryModel -or $NetworkFolder -or $Motion -or $Correction -or $Probes -or $Neural -or $RankWeights){
        throw 'Use -PolicyFolder on its own with -Watch, -Campaign or -Level'
    }
    $NetworkFolder=(Resolve-Path $PolicyFolder).Path
    $Model="$NetworkFolder\policy.csv"
    $RetryModel="$NetworkFolder\retry.csv"
    if(Test-Path "$NetworkFolder\motion-layout.txt"){
        $motionLayout=[int](Get-Content "$NetworkFolder\motion-layout.txt" -Raw)
    }
}
if($RankWeights){
    if($Correction -or $CompareNeural -or $CompareNetworkFolder -or $VsCurrent -or $Probes -or $Neural -or $NetworkFolder){
        throw 'Rank weights use the fixed network from cycle 16'
    }
    $NetworkFolder="$PSScriptRoot\results\cycle16"
}
if($Probes -and (!$Level -or $Watch -or $Compare -or $Campaign -or $Motion -or $Launch -or $Correction -or $Dodge)){
    throw 'Probes require a headless practice level with a stateless agent'
}
if($Launch -and !$Level){throw 'Use -Launch with a practice level'}
if($Campaign -and ($Level -or $Compare -or $Watch)){throw 'Use -Campaign for headless full games only'}
if($Campaign -and !$PSBoundParameters.ContainsKey('Frames')){$Frames=90000}
if($Openings){$Openings=(Resolve-Path $Openings).Path}
if($Watch -and !$Model -and !$RetryModel){$RetryModel="$PSScriptRoot\results\reserve\candidate.csv"}
if($RetryModel){$RetryModel=(Resolve-Path $RetryModel).Path}
$shared=Join-Path $PSScriptRoot '..\shared'
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
if($Unlimited){
    if($Probes -or $Compare -or $BonusDuel -or $Level){throw 'Use unlimited cubes in a full game only'}
    $local=Join-Path $local 'unlimited'
    $source=Get-Item 'C:\games\Squarex'
    $expected='D3AC751AB62AC1668E5AED0B053D5F5B489AF0F3A454823AF471928BC74581E9'
    if((Get-FileHash "$source\SQUAREX.EXE").Hash -ne $expected){throw 'Expected the tested unlimited-cubes version in C:\games\Squarex'}
    if($Campaign -and !$PSBoundParameters.ContainsKey('Frames')){$Frames=[int]::MaxValue}
    if(!$RetryModel){$RetryModel="$PSScriptRoot\results\reserve\candidate.csv"}
}
$game="$local\game"
New-Item -ItemType Directory -Force $game | Out-Null
if(!$Unlimited){$source=Get-ChildItem "$HOME\D-Fend Reloaded\VirtualHD" -Directory -Filter 'Squarex*' -ErrorAction SilentlyContinue|Select-Object -First 1}
foreach($file in @('SQUAREX.EXE','SQUAREX.JFT')+@(1..3|ForEach-Object {"SQUAREX$_.JFT"})+@(1..8|ForEach-Object {"SQUAREX.OV$_"})){
    if(!(Test-Path "$game\$file")){
        if(!$source){throw "Missing $file in $game"}
        Copy-Item -LiteralPath (Join-Path $source.FullName $file) -Destination $game
    }
}
if($Unlimited -and (Get-FileHash "$game\SQUAREX.EXE").Hash -ne $expected){throw 'Unexpected local debug copy'}
if (!$Folder) {$Folder=Join-Path $PSScriptRoot ('runs\session-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\SquareAgent.cs","$PSScriptRoot\Runner.cs","$PSScriptRoot\BranchStudy.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
if(!$Model){$Model="$PSScriptRoot\results\watch.csv"}
if($NetworkFolder){$NetworkFolder=(Resolve-Path $NetworkFolder).Path}
elseif($Neural){$NetworkFolder="$PSScriptRoot\results\network"}
if($CompareNetworkFolder){
    if(!$Compare -or $Correction){throw 'Use -CompareNetworkFolder with -Compare and without -Correction'}
    $CompareNetworkFolder=(Resolve-Path $CompareNetworkFolder).Path
    $CompareNeural=$true
}else{$CompareNetworkFolder="$PSScriptRoot\results\network"}
if($Compare){$Compare=(Resolve-Path $Compare).Path}
if($NeuralRetry -and (!$RetryModel -or !$NetworkFolder -or $Compare -or $Probes)){
    throw 'Neural retries require a retry model and network in a multi-life game'
}
[Runner]::NeuralRetry=[bool]$NeuralRetry
[Runner]::Compact=[bool]$Compact
[Runner]::Unlimited=[bool]$Unlimited
[Runner]::Fresh=[bool]$Fresh
[Runner]::MotionLayout=$motionLayout
if($RankWeights){[Runner]::Correction=(Resolve-Path $RankWeights).Path}
[Runner]::Probes=$Probes
[Runner]::Motion=[bool]$Motion
[Runner]::Launch=[bool]$Launch
if($VsCurrent -and (!$Compare -or $Correction -ne 'history')){throw 'Use -VsCurrent with -Compare and -Correction history'}
if($Correction){
    if($CompareNeural -or $Neural){throw 'Correction requires the cycle 16 network'}
    if(!$NetworkFolder){$NetworkFolder="$PSScriptRoot\results\cycle16"}
    [Runner]::Correction="$PSScriptRoot\results\history\$Correction.txt"
    if($VsCurrent){[Runner]::Control="$PSScriptRoot\results\history\current.txt"}
}
if($BonusDuel){
    if(!$Campaign -or $BonusModel){throw 'Use -BonusDuel in a headless campaign without -BonusModel'}
    [Runner]::BonusDuel=(Resolve-Path $BonusDuel).Path
}
if(!$BonusModel){$BonusModel="$PSScriptRoot\results\extra\bonus.csv"}
[Runner]::Play($local,$dir.FullName,(Resolve-Path $Model).Path,$Frames,[bool]$Watch,$Level,$Compare,[bool]$Dodge,$RetryModel,[bool]$Campaign,(Resolve-Path $BonusModel).Path,$Openings,$NetworkFolder,[bool]$Reverse,[bool]$CompareNeural,$CompareNetworkFolder,[bool]$Finish,$(if($Prize){"$PSScriptRoot\results\prize\prize.csv"}))
