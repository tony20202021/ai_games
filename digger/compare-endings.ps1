param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$States,
    [string]$Baseline,
    [string]$Challenger,
    [switch]$LocalPlayer,
    [switch]$EmptyBaseline,
    [ValidatePattern('^([0-9]{1,2},){9}[0-9]{1,2}$')][string]$BoardRows,
    [switch]$SharedStart,
    [switch]$ResumeStall,
    [switch]$FinishStraight,
    [switch]$RetryColumn,
    [switch]$LeadColumn,
    [switch]$BridgeColumn,
    [ValidateRange(60,200000)][int]$Frames=1530
)
$ErrorActionPreference='Stop'
if($Frames%3 -or ([int][bool]$Challenger+[int]$RetryColumn.IsPresent+[int]$LeadColumn.IsPresent+[int]$BridgeColumn.IsPresent) -ne 1){
    throw 'Use a multiple of 3 frames and one of Challenger, RetryColumn, LeadColumn, BridgeColumn'
}
if($ResumeStall -and (!$SharedStart -or $BoardRows)){throw 'ResumeStall requires paired endings'}
if($SharedStart -and !$Challenger){throw "SharedStart requires two route files"}
if($EmptyBaseline -and $Baseline){throw 'Choose either Baseline or EmptyBaseline'}
if($BoardRows -and !$SharedStart){throw 'BoardRows requires SharedStart'}
$kind=if($BoardRows){'board'}else{'ending'}
if(!$Baseline){$Baseline="$PSScriptRoot/results/finish6.route"}
$cases=@(Get-Content -LiteralPath $States)
if(!$cases.Count){throw 'Empty list'}
foreach($state in $cases){
    if($BoardRows -and $state -notmatch '^[A-Za-z0-9_-]+/[0-9]+$'){throw "Invalid board $state"}
    if($state -notmatch '^[A-Za-z0-9_-]+/[0-9]{1,3}(-[0-9]{1,3}){0,4}$'){throw "Invalid saved ending $state"}
    $src,$id=$state.Split('/')
    if(!(Test-Path -LiteralPath "$PSScriptRoot/runs/$src/$kind-$id.gz" -PathType Leaf)){throw "Missing state $state"}
}
$root=(New-Item $Folder -ItemType Directory).FullName
if($EmptyBaseline){New-Item "$root/rules.route" -ItemType File|Out-Null}else{Copy-Item -LiteralPath $Baseline -Destination "$root/rules.route"}
if(!$Challenger){$Challenger="$root/rules.route"}
Copy-Item -LiteralPath $Challenger -Destination "$root/candidate.route"
$cases|Set-Content "$root/states.txt" -Encoding ASCII
'start,delay,order,variant,frames,points,shots'|Set-Content "$root/comparison.csv" -Encoding ASCII
for($i=0;$i -lt $cases.Count;$i++){
    $src,$id=$cases[$i].Split('/')
    if($SharedStart){
        $options=@();if($ResumeStall){$options+="-ResumeStall"};if($LocalPlayer){$options+="-LocalPlayer"}
        if($BoardRows){$options+="-RouteRows",$BoardRows}
        if($FinishStraight){$options+="-FinishStraight"}
        if($i%2){$options+="-ChallengerFirst"}
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder "$root/pair-$i" -LoadBoard "$PSScriptRoot/runs/$src/$kind-$id.gz" -Frames $Frames -Review -EarlyTurns -FallingPath -FinishCluster -RoutePairs 1 -RouteFile "$root/candidate.route" -PairBaseline "$root/rules.route" -Policy "$PSScriptRoot/results/memory1.plan" @options
        if($LASTEXITCODE){throw "Trial failed on $($cases[$i])"}
        & "$PSScriptRoot/join-pair.ps1" -Root $root -Index $i -Frames $Frames
        continue
    }
    foreach($order in 0,1){
        $v=($i+$order)%2
        $variant=@('rules','candidate')[$v]
        $p="$root/$i-$variant"
        $option=@();if($LocalPlayer){$option+="-LocalPlayer"}
        if($FinishStraight){$option+="-FinishStraight"}
        if($BridgeColumn){$option+="-LeadColumn";if($v){$option+="-BridgeColumn"}}
        if($v -and $LeadColumn){$option+="-LeadColumn"}
        if($v -and $RetryColumn){$option+='-RetryColumn'}
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder $p -LoadBoard "$PSScriptRoot/runs/$src/$kind-$id.gz" -Frames $Frames -Review -EarlyTurns -FallingPath -FinishCluster -RouteFile "$root/$variant.route" -Policy "$PSScriptRoot/results/memory1.plan" @option
        if($LASTEXITCODE){throw "Trial failed in $p"}
        $a=Import-Csv "$p/play.csv"
        if([int]$a[-1].frame -ne $Frames-3){throw "Short trial in $p"}
        $shots=@($a|Where-Object fire -eq 1).Count
        "$i,0,$order,$variant,$Frames,$($a[-1].points),$shots"|Add-Content "$root/comparison.csv" -Encoding ASCII
    }
}
& "$PSScriptRoot/compare-prefix.ps1" -Folder $root -Pixels
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/review-pairs.ps1" -Folder $root -TraceBags
if($LASTEXITCODE){throw 'Ending review failed'}
