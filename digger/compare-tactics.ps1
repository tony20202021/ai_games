param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateSet('Mine','Shaft','Follow','Local','BagColumn','Cycle')][string]$Mode='Follow',
    [ValidateRange(60,200000)][int]$Frames=5400,
    [string]$States,
    [ValidateRange(0,600)][int[]]$Delays=@(0,3,6,9,12,15)
)
$ErrorActionPreference='Stop'
if($Frames%3){throw 'Use a multiple of three ticks'}
if($States -and $PSBoundParameters.ContainsKey('Delays')){throw 'Use board states or delays'}
$cases=if($States){Get-Content -LiteralPath $States}else{$Delays}
$cases=@($cases)
if(!$cases.Count){throw 'No starts'}
if($States){
    foreach($case in $cases){
        if($case -notmatch '^[A-Za-z0-9_-]+/(board-[0-9]+|ending-[0-9]+(-[0-9]+){0,4})$' -or
           !(Test-Path -LiteralPath "$PSScriptRoot/runs/$case.gz" -PathType Leaf)){throw "Bad board $case"}
    }
}
$root=(New-Item $Folder -ItemType Directory).FullName
$cases|Set-Content "$root/states.txt" -Encoding ASCII
$Mode|Set-Content "$root/mode.txt" -Encoding ASCII
'start,delay,order,variant,frames,points,shots'|Set-Content "$root/comparison.csv" -Encoding ASCII
for($i=0;$i -lt $cases.Count;$i++){
    $options=@()
    if($Mode -ne 'Local'){$options+='-LocalPlayer'}
    if($States){$options+='-LoadBoard',"$PSScriptRoot/runs/$($cases[$i]).gz"}
    else{$options+='-Delay',$cases[$i]}
    if($Mode -eq 'Cycle'){$options+='-CyclePair'}elseif($Mode -eq 'BagColumn'){$options+='-BagColumnPair'}elseif($Mode -eq 'Local'){$options+='-LocalPair'}elseif($Mode -eq 'Mine'){$options+='-MinePair'}else{$options+='-ShaftPair'}
    if($Mode -eq 'Follow'){$options+='-FollowShaft'}
    if($i%2){$options+='-ChallengerFirst'}
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder "$root/pair-$i" -Frames $Frames -Review -EarlyTurns -FallingPath -FinishCluster -RouteBook "$PSScriptRoot/results/boards.routes" -RiskModel "$PSScriptRoot/results/keysCrowd.net" -CrowdRisk -HoldAdvice -EarlyRiskOnly -Policy "$PSScriptRoot/results/memory1.plan" @options
    if($LASTEXITCODE){throw "Failed pair $i"}
    & "$PSScriptRoot/join-pair.ps1" -Root $root -Index $i -Frames $Frames
}
& "$PSScriptRoot/tactics-report.ps1" -Folder $root
& "$PSScriptRoot/compare-prefix.ps1" -Folder $root -Pixels
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/review-pairs.ps1" -Folder $root -TraceBags
if($LASTEXITCODE){throw 'Comparison failed'}
if($Mode -in 'Follow','Shaft'){& "$PSScriptRoot/exit-effect.ps1" -Folder $root}
