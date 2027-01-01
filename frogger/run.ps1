param([switch]$Watch,[switch]$Edge,[switch]$Samples,[switch]$ExploreStart,[switch]$Ride,[switch]$Margin,[switch]$Snake,[switch]$Later,[switch]$Rhythm,[switch]$Diversify,[switch]$Recover,[switch]$WaitTraffic,[ValidateRange(1,1000)][int]$StartStage=2,[switch]$TrackTraffic,[switch]$SaveBoards,[string]$LoadBoard,[switch]$Precision,[string]$Model,[ValidateRange(0,1)][double]$Cutoff=0.65,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Series='trial',[ValidateRange(1,1000000)][int]$Frames=3600,[ValidateRange(0,2000)][int]$Delay=0,[string]$Game='C:\games\frogger\FROGGER.COM')
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
Add-Type -Path "$shared\Core.cs","$shared\ActionValues.cs","$PSScriptRoot\River.cs","$shared\FrameWindow.cs","$PSScriptRoot\Frog.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
$local="$PSScriptRoot\local"
$dir="$PSScriptRoot\runs\$Series-$Delay"
New-Item -ItemType Directory -Force "$local\game",$dir|Out-Null
if(!(Test-Path "$local\game\FROGGER.COM")){
    Copy-Item -LiteralPath $Game -Destination "$local\game\FROGGER.COM"
}
if($Watch -and $Samples){throw 'Forked trials need a headless run'}
if($Model){[Frog]::Model=(Resolve-Path -LiteralPath $Model).Path}
[Frog]::Samples=[bool]$Samples
[Frog]::Cutoff=$Cutoff
[Frog]::Precision=[bool]$Precision
if($Recover -and ($Watch -or $Samples)){throw 'Checkpoint retries are for offline practice alone'}
[Frog]::Recover=[bool]$Recover
[Frog]::WaitTraffic=[bool]$WaitTraffic
[Frog]::StartStage=$StartStage
if($LoadBoard){[Frog]::LoadBoard=(Resolve-Path -LiteralPath $LoadBoard).Path}
[Frog]::SaveBoards=[bool]$SaveBoards
[Frog]::TrackTraffic=[bool]$TrackTraffic
if($Samples -and $Rhythm){throw 'Use the same timing in training and testing'}
[Frog]::Rhythm=[bool]$Rhythm
[Frog]::Diversify=[bool]$Diversify
[Frog]::Later=[bool]$Later
[Frog]::Snake=[bool]$Snake
[Frog]::Margin=[bool]$Margin
[Frog]::Ride=[bool]$Ride
if($ExploreStart -and !$Recover){throw 'Use ExploreStart only for checkpoint retries'}
[Frog]::ExploreStart=[bool]$ExploreStart
[Frog]::Edge=[bool]$Edge
[Frog]::Run($local,$dir,[bool]$Watch,$Frames,$Delay)
