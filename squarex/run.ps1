param([ValidateRange(1,10000000)][int]$Frames=2400,[string]$Folder,[ValidateRange(0,7)][int]$Level=0,[switch]$Watch,[string]$Model,[string]$Compare,[switch]$Dodge,[string]$RetryModel,[switch]$Campaign,[string]$Openings,[switch]$Neural,[switch]$Reverse,[string]$NetworkFolder,[switch]$CompareNeural,[switch]$Finish,[switch]$Prize,[switch]$Motion,[switch]$Launch,[ValidateSet("current","history")][string]$Correction,[switch]$VsCurrent,[string]$CompareNetworkFolder)
$ErrorActionPreference='Stop'
if($Launch -and !$Level){throw 'Use -Launch with a practice level'}
if($Campaign -and ($Level -or $Compare -or $Watch)){throw 'Use -Campaign for headless full games only'}
if($Campaign -and !$PSBoundParameters.ContainsKey('Frames')){$Frames=90000}
if($Openings){$Openings=(Resolve-Path $Openings).Path}
if($Watch -and !$Model -and !$RetryModel){$RetryModel="$PSScriptRoot\results\reserve\candidate.csv"}
if($RetryModel){$RetryModel=(Resolve-Path $RetryModel).Path}
$shared=Join-Path $PSScriptRoot '..\shared'
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
$game="$local\game"
New-Item -ItemType Directory -Force $game | Out-Null
$source=Get-ChildItem "$HOME\D-Fend Reloaded\VirtualHD" -Directory -Filter 'Squarex*' -ErrorAction SilentlyContinue|Select-Object -First 1
foreach($file in @('SQUAREX.EXE','SQUAREX.JFT')+@(1..3|ForEach-Object {"SQUAREX$_.JFT"})+@(1..8|ForEach-Object {"SQUAREX.OV$_"})){
    if(!(Test-Path "$game\$file")){
        if(!$source){throw "Missing $file in $game"}
        Copy-Item -LiteralPath (Join-Path $source.FullName $file) -Destination $game
    }
}
if (!$Folder) {$Folder=Join-Path $PSScriptRoot ('runs\session-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\SquareAgent.cs","$PSScriptRoot\Runner.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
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
[Runner]::Motion=[bool]$Motion
[Runner]::Launch=[bool]$Launch
if($VsCurrent -and (!$Compare -or $Correction -ne 'history')){throw 'Use -VsCurrent with -Compare and -Correction history'}
if($Correction){
    if($CompareNeural -or $Neural){throw 'Correction requires the cycle 16 network'}
    if(!$NetworkFolder){$NetworkFolder="$PSScriptRoot\results\cycle16"}
    [Runner]::Correction="$PSScriptRoot\results\history\$Correction.txt"
    if($VsCurrent){[Runner]::Control="$PSScriptRoot\results\history\current.txt"}
}
[Runner]::Play($local,$dir.FullName,(Resolve-Path $Model).Path,$Frames,[bool]$Watch,$Level,$Compare,[bool]$Dodge,$RetryModel,[bool]$Campaign,"$PSScriptRoot\results\extra\bonus.csv",$Openings,$NetworkFolder,[bool]$Reverse,[bool]$CompareNeural,$CompareNetworkFolder,[bool]$Finish,$(if($Prize){"$PSScriptRoot\results\prize\prize.csv"}))
