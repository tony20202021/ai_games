[CmdletBinding()]
param(
    [ValidateRange(0,119)][int]$SearchTarget,
    [ValidateRange(1,20)][int]$BridgePairs,
    [ValidateRange(1,20)][int]$TwinPairs,
    [switch]$FlankCases,
    [switch]$DescentCases,
    [switch]$ExitCases,
    [switch]$CrossCases,
    [switch]$CrossFire,
    [ValidateRange(1,20)][int]$InterceptPairs,
    [switch]$BridgeTurn,
    [switch]$OuterSweep,
    [switch]$LeftSearch,
    [switch]$SweepSearch,
    [string]$ExitModel,
    [switch]$OpenExit,
    [switch]$DodgeDrop,
    [switch]$TrackLoot,
    [switch]$SettledGold,
    [switch]$VaryStart,
    [switch]$CheckExits,
    [switch]$BreakAway,
    [switch]$KeepLead,
    [switch]$CrossSafe,
    [switch]$SideGem,
    [switch]$AvoidRepeat,
    [switch]$FinishCluster,
    [switch]$WideSearch,
    [switch]$FinishFew,
    [string]$RouteRows,
    [string]$PairBaseline,
    [string]$RouteBook,
    [string]$RouteFile,
    [switch]$RouteSearch,
    [switch]$ShotTest,
    [switch]$BendTest,
    [ValidateRange(0,14)][int]$FinishColumn,
    [switch]$LaneTest,
    [ValidateSet(800,1000,1500)][int]$PracticeCycles=800,
    [switch]$SaveRetries,
    [switch]$SaveStalls,
    [switch]$ResumeStall,
    [switch]$SaveEndings,
    [switch]$EarlyCorner,
    [switch]$SaveBoards,
    [string]$LoadBoard,
    [switch]$AimLast,
    [switch]$FallingPath,
    [switch]$AdviceCases,
    [switch]$LeadCases,
    [switch]$CrowdCases,
    [switch]$DropCases,
    [switch]$ContinueCases,
    [switch]$HoldAdvice,
    [switch]$SafeDescent,
    [switch]$LastGemFirst,
    [switch]$RetryProgress,
    [switch]$RetryColumn,
    [ValidateRange(1,100)][int]$FinishCases,
    [ValidateRange(1,20)][int]$StraightPairs,
    [ValidateRange(1,20)][int]$RoutePairs,
    [switch]$SkipAimLast,
    [int]$TimeShot=-1,
    [switch]$SideShot,
    [switch]$RetreatTest,
    [switch]$ShotControls,
    [switch]$ApproachCases,
    [switch]$FinishStraight,
    [switch]$DetectHobbins,
    [switch]$LeadSweep,
    [switch]$LeadColumn,
    [switch]$BridgeColumn,
    [switch]$DipFinish,
    [switch]$PairFinish,
    [switch]$ChainGems,
    [switch]$TurnDelay,
    [switch]$ClearanceRisk,
    [switch]$ClearancePair,
    [switch]$JunctionRisk,
    [switch]$JunctionPair,
    [switch]$EarlyRiskOnly,
    [switch]$BagVeto,
    [switch]$CrowdRisk,
    [string]$RiskModel,
    [string]$RiskChallenger,
    [switch]$ChallengerFirst,
    [switch]$FollowShaft,
    [switch]$ShaftPair,
    [switch]$BagColumnPair,
    [switch]$CyclePair,
    [switch]$LocalPlayer,
    [switch]$LocalPair,
    [switch]$MinePair,
    [switch]$EscapePair,
    [switch]$TurnShotPair,
    [ValidateRange(0,1)][double]$RiskThreshold=0.18,
    [switch]$AutoStart,
    [ValidateRange(0,200)][int]$Cases=0,
    [switch]$ShaftOnly,
    [switch]$GroupEscape,
    [switch]$EarlyTurns,
    [switch]$PreciseBags,
    [switch]$Guard,
    [switch]$Review,
    [ValidateRange(0,600)][int]$Delay=0,
    [switch]$Direct,
    [switch]$Neural,
    [switch]$Watch,
    [ValidateRange(1,1000000)][int]$Frames=2200,
    [ValidateRange(0,200)][int]$Trials=0,
    [int]$Seed=391,
    [string]$Folder,
    [string]$Policy
)
$ErrorActionPreference='Stop'
if($Watch -and $Trials){throw 'Choose training or watch mode'}
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
$game="$local\game"
New-Item -ItemType Directory -Force $game|Out-Null
if(!(Test-Path "$game\DIGGER.COM")){
    Copy-Item -LiteralPath 'C:\games\Digger\DIGGER.COM' -Destination $game
}
if(!$Folder){$Folder="$PSScriptRoot\runs\$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=if($Watch){Get-Item $local}else{New-Item -ItemType Directory $Folder}
if(!$Policy){$Policy=if($Direct){"$PSScriptRoot\results\policy.txt"}else{"$PSScriptRoot\results\baseline.plan"}}
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Risk.cs","$PSScriptRoot\Probe.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
if($Watch -and $Review){throw "Review is for headless runs"}
[Digger]::LastGemFirst=[bool]$LastGemFirst
[Digger]::RetryProgress=[bool]$RetryProgress
[Digger]::RetryColumn=[bool]$RetryColumn
[Digger]::FinishStraight=[bool]$FinishStraight
if($LocalPlayer -and $LocalPair){throw 'LocalPair toggles LocalPlayer itself'}
[Digger]::LocalPlayer=[bool]$LocalPlayer
[Digger]::DetectHobbins=[bool]$DetectHobbins
[Digger]::BridgeTurn=[bool]$BridgeTurn
[Digger]::LeadSweep=[bool]$LeadSweep
[Digger]::LeadColumn=[bool]$LeadColumn
[Digger]::BridgeColumn=[bool]$BridgeColumn
[Digger]::DipFinish=[bool]$DipFinish
[Digger]::PairFinish=[bool]$PairFinish
[Digger]::ChainGems=[bool]$ChainGems
if($RiskModel){
    [Digger]::MotionRisk=[Risk]::UsesMotion((Resolve-Path $RiskModel).Path)
    [Digger]::Forecast=[Digger]::MotionRisk
    [Digger]::TurnDelay=[bool]$TurnDelay
[Digger]::ClearanceRisk=[bool]$ClearanceRisk
[Digger]::JunctionRisk=[bool]$JunctionRisk
    [Digger]::EarlyRiskOnly=[bool]$EarlyRiskOnly
    [Digger]::BagVeto=[bool]$BagVeto
    [Digger]::CrowdRisk=[bool]$CrowdRisk
    [Digger]::RiskEstimate=[Risk]::FromFile((Resolve-Path $RiskModel).Path)
    [Digger]::RiskThreshold=$RiskThreshold
}
[Digger]::AutoStart=[bool]$AutoStart
[Digger]::EarlyTurns=[bool]$EarlyTurns
if($SaveStalls){$SaveEndings=$true}
[Digger]::SaveStalls=[bool]$SaveStalls
if(($SaveRetries -or $SaveEndings -or $SaveBoards -or $LoadBoard) -and ($Watch -or $Trials)){throw 'Use practice boards in a single headless run'}
[Digger]::EarlyCorner=[bool]$EarlyCorner
if($OuterSweep){
    if($LeftSearch -or $SweepSearch -or $WideSearch){throw "Choose a single search direction"}
    $SweepSearch=$true;[Digger]::OuterSweep=$true
}
if($LeftSearch){
    if($SweepSearch -or $WideSearch){throw 'Choose a single search direction'}
    $SweepSearch=$true;[Digger]::LeftSearch=$true
}
if($SweepSearch){
    if($WideSearch){throw 'Choose a single search direction'}
    $RouteSearch=$true;[Digger]::SweepSearch=$true
}
if($WideSearch){$RouteSearch=$true;[Digger]::WideSearch=$true}
if($PSBoundParameters.ContainsKey('SearchTarget')){
    if(!$RouteSearch){throw 'SearchTarget needs RouteSearch'}
    [Digger]::SearchTarget=$SearchTarget
}
if($RouteSearch){
    if($ShotTest -or $BendTest -or $RiskModel){throw 'Use RouteSearch separately'}
    $LaneTest=$true;[Digger]::RouteSearch=$true;[Digger]::EarlyTurns=$true
}
if($ShotTest -and $BendTest){throw 'Choose one route experiment'}
if($ShotTest){$LaneTest=$true;[Digger]::ShotTest=$true}
if($BendTest){$LaneTest=$true;[Digger]::BendTest=$true}
if($LaneTest -and (!$LoadBoard -or $Cases -or $Direct -or $SaveEndings -or $SaveBoards)){throw 'Lane test needs a single ending checkpoint'}
if($ExitModel){
    if(!$DodgeDrop){throw 'Use -DodgeDrop with -ExitModel'}
    $line=(Get-Content -LiteralPath $ExitModel -Raw).Trim()
    if($line -notmatch '^-?\d{1,3}(,-?\d{1,3}){5}$'){throw 'Invalid exit model'}
    [Digger]::ExitWeights=[int[]]$line.Split(',')
}
[Digger]::OpenExit=[bool]$OpenExit
[Digger]::DodgeDrop=[bool]$DodgeDrop
[Digger]::TrackLoot=[bool]$TrackLoot
[Digger]::SettledGold=[bool]$SettledGold
[Digger]::VaryStart=[bool]$VaryStart
[Digger]::CheckExits=[bool]$CheckExits
[Digger]::BreakAway=[bool]$BreakAway
[Digger]::KeepLead=[bool]$KeepLead
[Digger]::CrossSafe=[bool]$CrossSafe
[Digger]::SideGem=[bool]$SideGem
[Digger]::AvoidRepeat=[bool]$AvoidRepeat
[Digger]::FinishCluster=[bool]$FinishCluster
if($RouteBook){
    if($RouteFile -or $RouteRows -or $RoutePairs -or $StraightPairs -or $Direct -or $LaneTest -or $Trials -or $FinishStraight){throw 'Use a single route book with the layered strategy'}
    [Digger]::LoadBook((Resolve-Path -LiteralPath $RouteBook).Path)
}
if(($FinishFew -or $FinishCluster) -and !$RouteFile -and !$RouteBook){throw 'Endgame selection requires a route file'}
[Digger]::FinishFew=[bool]$FinishFew
if($RouteRows){
    if(!$RouteFile){throw 'Use RouteRows with RouteFile'}
    $profiles=foreach($profile in $RouteRows.Split('+')){
        if($profile -notmatch '^[0-9]+(,[0-9]+){9}$'){throw 'Use ten row counts per layout'}
        $counts=[int[]]$profile.Split(',')
        if(@($counts|Where-Object {$_ -gt 15}).Count){throw 'At most 15 gems per row'}
        $counts
    }
    [Digger]::RouteRows=[int[]]$profiles
}
if($RouteFile){
    if($LaneTest -or $Direct){throw 'Use a route file with a layered game'}
    [Digger]::LoadRoutes((Resolve-Path $RouteFile).Path)
}
[Digger]::LaneTest=[bool]$LaneTest
if($PSBoundParameters.ContainsKey('FinishColumn')){[Digger]::FinishColumn=$FinishColumn}
if($SaveRetries -and (!$RouteFile -or $LaneTest -or $Direct)){throw 'Use SaveRetries with RouteFile in a layered game'}
[Digger]::PracticeCycles=$PracticeCycles
[Digger]::SaveRetries=[bool]$SaveRetries
[Digger]::SaveEndings=[bool]$SaveEndings
[Digger]::SaveBoards=[bool]$SaveBoards
if($LoadBoard){[Digger]::LoadBoard=(Resolve-Path -LiteralPath $LoadBoard).Path}
if($ResumeStall){
    if(!$LoadBoard -or !$RouteFile -or !$FinishCluster -or $LaneTest){throw 'Use ResumeStall with an ending snapshot and route table'}
    . "$PSScriptRoot/route-start.ps1"
    [Digger]::PriorAttempts=[int[]]@(Get-DiggerPriorAttempts ([Digger]::LoadBoard))
}
[Digger]::AimLast=[bool]$AimLast
[Digger]::FallingPath=[bool]$FallingPath
[Digger]::HoldAdvice=[bool]$HoldAdvice
[Digger]::SafeDescent=[bool]$SafeDescent
[Digger]::ShaftOnly=[bool]$ShaftOnly
[Digger]::GroupEscape=[bool]$GroupEscape
[Digger]::PreciseBags=[bool]($PreciseBags -or $ShaftOnly)
[Digger]::Guard=[bool]$Guard
[Digger]::RecordDecisions=[bool]$Review
if($AdviceCases){
    if(!$Cases -or !$RiskModel -or !$ContinueCases -or $CrowdCases -or $LeadCases -or $DropCases){throw 'Use -AdviceCases with -RiskModel -ContinueCases -Cases'}
    [Digger]::AdviceCases=$true
}
if($LeadCases){
    if(!$Cases -or !$KeepLead -or $CrowdCases -or $DropCases){throw 'Use -LeadCases with -Cases and -KeepLead only'}
    [Digger]::LeadCases=$true
}
if($CrowdCases){
    if(!$Cases -or $DropCases){throw 'Use -CrowdCases with -Cases and without -DropCases'}
    [Digger]::CrowdCases=$true
    [Digger]::Forecast=$true
}
if($DropCases){
    if(!$Cases -or !$DodgeDrop){throw 'Use -DropCases with -Cases and -DodgeDrop'}
    [Digger]::DropCases=$true
}
if($SideShot -and $TimeShot -lt 0){throw "SideShot needs TimeShot"}
if($RetreatTest -and $TimeShot -ge 0){throw "Choose one experiment"}
if($RetreatTest -or $TimeShot -ge 0){
    if($Watch -or $Cases -or $FinishCases -or $LaneTest -or $Trials -or $Direct -or (!$RetreatTest -and $TimeShot%3) -or $TimeShot -ge $Frames -or $StraightPairs -or $RoutePairs -or $BridgePairs -or $InterceptPairs){
        throw 'TimeShot needs one headless run and a valid observation tick'
    }
    if($RetreatTest){[Digger]::RetreatTest()}else{[Digger]::TimeShots($TimeShot,[bool]$SideShot)}
}
if($ShotControls -and !$ApproachCases){throw "Use ShotControls with ApproachCases"}
[Digger]::SkipAimLast=[bool]$SkipAimLast
[Digger]::ShotControls=[bool]$ShotControls
if($ApproachCases){
    if(!$Cases -or !$EarlyTurns -or !$ContinueCases -or $LeadCases -or $DropCases -or $AdviceCases -or $CrowdCases){
        throw 'ApproachCases needs Cases, EarlyTurns and ContinueCases alone'
    }
    [Digger]::ApproachCases=$true
}
if($PairBaseline){
    if(!$RoutePairs){throw "PairBaseline needs RoutePairs"}
    [Digger]::PairBaseline=(Resolve-Path -LiteralPath $PairBaseline).Path
}
if($RoutePairs){
    if(!$RouteFile -or $StraightPairs -or !$EarlyTurns){throw 'Use RoutePairs with RouteFile and EarlyTurns alone'}
    [Digger]::PairRoute=(Resolve-Path $RouteFile).Path
    [Digger]::ChallengerFirst=[bool]$ChallengerFirst
}
if($BridgePairs){
    if(!$RouteFile -or $StraightPairs -or $RoutePairs -or $BridgeTurn){throw "Use BridgePairs with RouteFile"}
    [Digger]::TestBridge=$true
}
if(($FlankCases -and ($ExitCases -or $CrossCases -or $DescentCases)) -or ($ExitCases -and $CrossCases) -or ($DescentCases -and ($ExitCases -or $CrossCases -or !$FallingPath))){throw "Choose one case type"}
if($ExitCases -or $CrossCases -or $DescentCases -or $FlankCases){
    if(!$Cases -or !$ContinueCases -or $CrowdCases -or $AdviceCases -or $DropCases -or $ApproachCases -or $LeadCases){throw "Use one case type with Cases and ContinueCases"}
    [Digger]::CrossCases=[bool]$CrossCases
    [Digger]::FlankCases=[bool]$FlankCases
    [Digger]::DescentCases=[bool]$DescentCases
    [Digger]::ExitCases=[bool]$ExitCases
}
if($CrossFire -and !$InterceptPairs){throw "Use CrossFire with InterceptPairs"}
[Digger]::CrossFire=[bool]$CrossFire
if($InterceptPairs){
    if((!$RouteFile -and !$CrossFire) -or $StraightPairs -or $RoutePairs -or $BridgePairs){throw "Use InterceptPairs with RouteFile or CrossFire"}
    [Digger]::TestIntercept=$true
}
if($FollowShaft -and !$ShaftPair){throw "FollowShaft requires ShaftPair"}
if(([int]$ClearancePair.IsPresent+[int]$JunctionPair.IsPresent+[int]$CyclePair.IsPresent+[int]$BagColumnPair.IsPresent+[int]$LocalPair.IsPresent+[int]$ShaftPair.IsPresent+[int]$MinePair.IsPresent+[int]$EscapePair.IsPresent+[int]$TurnShotPair.IsPresent) -gt 1 -or ($ShaftPair -and (!$FallingPath -or $DodgeDrop))){throw "Choose one paired test"}
$testPolicy=$ClearancePair -or $JunctionPair -or $EscapePair -or $TurnShotPair -or $MinePair -or $ShaftPair -or $LocalPair -or $BagColumnPair -or $CyclePair
if($testPolicy){
    if(!$RiskModel -or ![Digger]::MotionRisk -or !$CrowdRisk -or !$HoldAdvice -or $StraightPairs -or $RoutePairs -or $BridgePairs -or $InterceptPairs -or $TwinPairs -or $RetreatTest -or $TimeShot -ge 0 -or $RiskChallenger){throw "Use paired tactics with a motion risk model, CrowdRisk and HoldAdvice"}
    [Digger]::FollowShaft=[bool]$FollowShaft
    [Digger]::TestShaft=[bool]$ShaftPair
    [Digger]::TestBagColumn=[bool]$BagColumnPair
    [Digger]::TestCycle=[bool]$CyclePair
    [Digger]::TestLocal=[bool]$LocalPair
    [Digger]::TestMine=[bool]$MinePair
    [Digger]::TestClearance=[bool]$ClearancePair
    [Digger]::TestJunction=[bool]$JunctionPair
    [Digger]::TestEscape=[bool]$EscapePair
    [Digger]::TestTurnShot=[bool]$TurnShotPair
    [Digger]::ChallengerFirst=[bool]$ChallengerFirst
}
if($ChallengerFirst -and !$RiskChallenger -and !$testPolicy -and !$RoutePairs){throw "ChallengerFirst requires a paired route, risk or tactical test"}
if($RiskChallenger){
    [Digger]::ChallengerFirst=[bool]$ChallengerFirst
    if(!$RiskModel -or $StraightPairs -or $RoutePairs -or $BridgePairs -or $InterceptPairs -or $TwinPairs -or $RetreatTest -or $TimeShot -ge 0){throw "Compare two risk models alone"}
    $other=(Resolve-Path -LiteralPath $RiskChallenger).Path
    if([Risk]::UsesMotion($other) -ne [Digger]::MotionRisk){throw "Both risk models need the same feature set"}
    [Digger]::RiskChallenger=[Risk]::FromFile($other)
}
if($TwinPairs){
    if($StraightPairs -or $RoutePairs -or $BridgePairs -or $InterceptPairs -or $RetreatTest -or $TimeShot -ge 0){throw "Use TwinPairs by itself"}
    [Digger]::TestTwin=$true
}
if($StraightPairs -or $RoutePairs -or $BridgePairs -or $InterceptPairs -or $TwinPairs -or $RiskChallenger -or $testPolicy){
    if($Watch -or $Trials -or $LaneTest -or $Cases -or $FinishCases -or $Neural -or $Direct -or ($StraightPairs -and $FinishStraight) -or
       $SaveBoards -or $SaveEndings -or $SaveRetries -or !$Review -or $Frames%3){
        throw 'Use pairs with Review and a multiple of three frames in a headless strategy run'
    }
    [Digger]::PairedTrials=$StraightPairs+$RoutePairs+$BridgePairs+$InterceptPairs+$TwinPairs+[int][bool]$RiskChallenger+[int]$testPolicy
}
if($FinishCases){
    if($Cases -or $FinishStraight -or !$EarlyTurns -or $Watch -or $Direct -or $LaneTest -or $Trials){
        throw 'Use FinishCases on a single headless baseline with EarlyTurns'
    }
    [Digger]::CollectFinishes($FinishCases)
}
if($Cases){
    [Digger]::ContinueCases=[bool]$ContinueCases
    if($Watch -or $Trials -or $Direct){throw "Collect situations in a single headless layered game"}
    [Digger]::Collect($Cases,120,2)
}
Initialize-GameCore
$model=if($Neural){"$PSScriptRoot\results\scenes.net"}else{""}
[Digger]::Run($local,$dir.FullName,[bool]$Watch,$Frames,$Trials,$Seed,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Policy),$model,(!$Direct),$Delay)
if(($RetreatTest -or $TimeShot -ge 0) -and ![Digger]::TimingComplete){throw "Requested observation was never reached"}
