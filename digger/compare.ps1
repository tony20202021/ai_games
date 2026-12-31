[CmdletBinding()]
param(
    [switch]$BothExits,
    [string]$ExitCandidate,
    [switch]$OpenCandidate,
    [switch]$DodgeCandidate,
    [switch]$LootCandidate,
    [switch]$GoldCandidate,
    [switch]$VaryCandidate,
    [switch]$CheckCandidate,
    [switch]$BreakCandidate,
    [switch]$LeadCandidate,
    [switch]$CrossCandidate,
    [switch]$SideCandidate,
    [switch]$AvoidRepeatCandidate,
    [switch]$ClusterCandidate,
    [switch]$FewCandidate,
    [string]$RouteRows,
    [string]$BaselineRows,
    [string]$RouteBaseline,
    [string]$RouteCandidate,
    [ValidateRange(0,14)][int]$FinishCandidate,
    [string]$BoardFiles,
    [switch]$BothFalling,
    [switch]$CornerCandidate,
    [switch]$AimLast,
    [switch]$FallingPath,
    [switch]$HoldAdvice,
    [switch]$SafeCandidate,
    [switch]$LastCandidate,
    [switch]$RetryCandidate,
    [switch]$BothStraight,
    [switch]$StraightCandidate,
    [switch]$BothHobbins,
    [switch]$HobbinCandidate,
    [switch]$SweepCandidate,
    [switch]$DipCandidate,
    [switch]$PairCandidate,
    [switch]$ChainCandidate,
    [switch]$DelayCandidate,
    [switch]$BothEarlyRisk,
    [switch]$EarlyRiskOnly,
    [switch]$BagVetoCandidate,
    [switch]$CrowdRisk,
    [string]$RiskBaseline,
    [string]$RiskCandidate,
    [switch]$BothEarly,
    [switch]$ShaftCandidate,
    [switch]$GroupCandidate,
    [switch]$TurnCandidate,
    [switch]$BagCandidate,
    [switch]$GuardCandidate,
    [switch]$Review,
    [Parameter(Mandatory)][string]$Folder,
    [string]$Candidate,
    [string]$Baseline,
    [ValidateRange(500,100000)][int]$Frames=4500,
    [string]$Starts='0,7,19,33,48,64',
    [switch]$SkipNeural
)
$ErrorActionPreference='Stop'
if(!$Baseline){$Baseline="$PSScriptRoot\results\baseline.plan"}
$root=(New-Item $Folder -ItemType Directory).FullName
$delays=@($Starts.Split(',')|ForEach-Object {[int]$_})
if($BoardFiles){
    $files=@($BoardFiles.Split(',')|ForEach-Object {(Resolve-Path -LiteralPath $_).Path})
    $delays=@(foreach($file in $files){0})
}
$names=@('rules')
Copy-Item -LiteralPath $Baseline -Destination "$root\rules.plan"
if(!$SkipNeural){
    $names+='neural'
    Copy-Item -LiteralPath $Baseline -Destination "$root\neural.plan"
}
if($Candidate){
    $names+='candidate'
    Copy-Item -LiteralPath $Candidate -Destination "$root\candidate.plan"
}
if($names.Count -lt 2){throw 'Select two or more variants'}
'start,delay,order,variant,frames,points,shots'|Set-Content "$root\comparison.csv" -Encoding ASCII
for($i=0;$i -lt $delays.Count;$i++){
    for($order=0;$order -lt $names.Count;$order++){
        $name=$names[($i+$order)%$names.Count]
        $dir="$root\$i-$name"
        $options=@('-Folder',$dir,'-Policy',"$root\$name.plan",'-Frames',"$Frames",'-Delay',"$($delays[$i])")
        if($RouteCandidate -and $name -eq "candidate" -and $RouteRows){$options+=@("-RouteRows",$RouteRows)}
        if($RouteBaseline -and $name -eq "rules"){
            if($BaselineRows){$options+=@("-RouteRows",$BaselineRows)}
            elseif($RouteRows){$options+=@("-RouteRows",$RouteRows)}
        }
        if($RouteBaseline -and $name -eq "rules"){$options+=@("-RouteFile",$RouteBaseline)}
        if($ExitCandidate -and $name -eq "candidate"){$options+=@("-ExitModel",$ExitCandidate)}
        if($BothExits -or ($OpenCandidate -and $name -eq "candidate")){$options+="-OpenExit"}
        if($BothExits -or ($DodgeCandidate -and $name -eq "candidate")){$options+="-DodgeDrop"}
        if($LootCandidate -and $name -eq "candidate"){$options+="-TrackLoot"}
        if($GoldCandidate -and $name -eq "candidate"){$options+="-SettledGold"}
        if($VaryCandidate -and $name -eq "candidate"){$options+="-VaryStart"}
        if($CheckCandidate -and $name -eq "candidate"){$options+="-CheckExits"}
        if(($BreakCandidate -or $CheckCandidate) -and $name -eq "candidate"){$options+="-BreakAway"}
        if($LeadCandidate -and $name -eq "candidate"){$options+="-KeepLead"}
        if($CrossCandidate -and $name -eq "candidate"){$options+="-CrossSafe"}
        if($SideCandidate -and $name -eq "candidate"){$options+="-SideGem"}
        if($AvoidRepeatCandidate -and $name -eq "candidate"){$options+="-AvoidRepeat"}
        if($ClusterCandidate -and ($name -eq "candidate" -or ($RouteBaseline -and $name -eq "rules"))){$options+="-FinishCluster"}
        if($FewCandidate -and $name -eq "candidate"){$options+="-FinishFew"}
        if($RouteCandidate -and $name -eq "candidate"){$options+=@("-RouteFile",$RouteCandidate)}
        if($BoardFiles){$options+=@("-LoadBoard",$files[$i])}
        if($PSBoundParameters.ContainsKey('FinishCandidate') -and $name -eq "candidate"){$options+=@("-FinishColumn","$FinishCandidate")}
        if($CornerCandidate -and $name -eq "candidate"){$options+="-EarlyCorner"}
        if($AimLast -and $name -eq "candidate"){$options+="-AimLast"}
        if($BothFalling -or ($FallingPath -and $name -eq "candidate")){$options+="-FallingPath"}
        if($HoldAdvice -and ($name -eq "candidate" -or $RiskBaseline)){$options+="-HoldAdvice"}
        if($CrowdRisk -and (($RiskCandidate -and $name -eq "candidate") -or ($RiskBaseline -and $name -eq "rules"))){$options+="-CrowdRisk"}
        if($BothEarlyRisk -or ($EarlyRiskOnly -and $name -eq "candidate")){$options+="-EarlyRiskOnly"}
        if($BagVetoCandidate -and $name -eq "candidate"){$options+="-BagVeto"}
        if($LastCandidate -and $name -eq "candidate"){$options+="-LastGemFirst"}
        if($RetryCandidate -and $name -eq "candidate"){$options+="-RetryProgress"}
        if($BothStraight -or ($StraightCandidate -and $name -eq "candidate")){$options+="-FinishStraight"}
        if($BothHobbins -or ($HobbinCandidate -and $name -eq "candidate")){$options+="-DetectHobbins"}
        if($SweepCandidate -and $name -eq "candidate"){$options+="-LeadSweep"}
        if($DipCandidate -and $name -eq "candidate"){$options+="-DipFinish"}
        if($PairCandidate -and $name -eq "candidate"){$options+="-PairFinish"}
        if($ChainCandidate -and $name -eq "candidate"){$options+="-ChainGems"}
        if($DelayCandidate -and $name -eq "candidate"){$options+="-TurnDelay"}
        if($RiskBaseline -and $name -eq "rules"){$options+=@("-RiskModel",$RiskBaseline)}
        if($RiskCandidate -and $name -eq "candidate"){$options+=@("-RiskModel",$RiskCandidate)}
        if($SafeCandidate -and $name -eq "candidate"){$options+="-SafeDescent"}
        if($ShaftCandidate -and $name -eq "candidate"){$options+="-ShaftOnly"}
        if($GroupCandidate -and $name -eq "candidate"){$options+="-GroupEscape"}
        if($BothEarly -or ($TurnCandidate -and $name -eq "candidate")){$options+="-EarlyTurns"}
        if($BagCandidate -and $name -eq "candidate"){$options+="-PreciseBags"}
        if($Review){$options+="-Review"}
        if($GuardCandidate -and $name -eq "candidate"){$options+="-Guard"}
        if($name -eq "neural"){$options+='-Neural'}
        $output=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" @options
        if($LASTEXITCODE){throw "Failed $dir $output"}
        $data=@(Import-Csv "$dir\play.csv")
        if($data.Count -ne [Math]::Ceiling($Frames/3) -or [int]$data[-1].points -lt 0){throw "Incomplete $dir"}
        $shots=@($data|Where-Object fire -eq 1).Count
        $result="$i,$($delays[$i]),$order,$name,$Frames,$($data[-1].points),$shots"
        Add-Content "$root\comparison.csv" $result -Encoding ASCII
        Write-Output $result
    }
}
Import-Csv "$root\comparison.csv"|Group-Object variant|ForEach-Object {
    [pscustomobject]@{variant=$_.Name;games=$_.Count;mean=($_.Group|Measure-Object points -Average).Average}
}
