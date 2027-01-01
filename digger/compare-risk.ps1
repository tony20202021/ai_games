param(
    [Parameter(Mandatory)][string]$Folder,
    [string]$Challenger,
    [switch]$EscapePair,
    [switch]$TurnShotPair,
    [switch]$ClearancePair,
    [switch]$JunctionPair,
    [string]$Baseline,
    [string]$Starts='4,9,14,19,24,29',
    [ValidateRange(60,200000)][int]$Frames=5400
)
$ErrorActionPreference='Stop'
if(!$Baseline){$Baseline="$PSScriptRoot/results/feedback1.net"}
$base=(Resolve-Path -LiteralPath $Baseline).Path
if(([int]$TurnShotPair.IsPresent+[int]$JunctionPair.IsPresent+[int]$EscapePair.IsPresent+[int]$ClearancePair.IsPresent) -gt 1){throw "Choose one paired test"}
$testPolicy=$ClearancePair -or $JunctionPair -or $EscapePair -or $TurnShotPair
if($testPolicy -and $Challenger){throw "Use one challenger"}
$new=if($testPolicy){$base}else{(Resolve-Path -LiteralPath $Challenger).Path}
$delays=@($Starts.Split(',')|ForEach-Object {[int]$_})
if($Frames%3 -or ($delays|Where-Object {$_ -lt 0 -or $_ -gt 600})){throw 'Invalid length or start delay'}
$root=(New-Item $Folder -ItemType Directory).FullName
Copy-Item -LiteralPath $base -Destination "$root/baseline.net"
Copy-Item -LiteralPath $new -Destination "$root/challenger.net"
'start,delay,order,variant,frames,points,shots'|Set-Content "$root/comparison.csv" -Encoding ASCII
for($i=0;$i -lt $delays.Count;$i++){
    $pair="$root/pair-$i"
    $order=@();if($ClearancePair){$order+="-ClearancePair"}elseif($JunctionPair){$order+="-JunctionPair"}elseif($TurnShotPair){$order+="-TurnShotPair"}elseif($EscapePair){$order+="-EscapePair"}else{$order+=@("-RiskChallenger","$root/challenger.net")};if($i%2){$order+='-ChallengerFirst'}
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder $pair -Delay $delays[$i] -Frames $Frames -Review -LocalPlayer -EarlyTurns -FallingPath -FinishCluster -RouteBook "$PSScriptRoot/results/boards.routes" -RiskModel "$root/baseline.net" -CrowdRisk -HoldAdvice -EarlyRiskOnly -Policy "$PSScriptRoot/results/memory1.plan" @order
    if($LASTEXITCODE){throw "Failed game pair $i"}
    & "$PSScriptRoot/join-pair.ps1" -Root $root -Index $i -Frames $Frames
}
& "$PSScriptRoot/compare-prefix.ps1" -Folder $root -Pixels
& "$PSScriptRoot/review-pairs.ps1" -Folder $root -TraceBags
