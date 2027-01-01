param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$States,
    [string]$Baseline,
    [string]$Challenger,
    [switch]$RetryColumn,
    [switch]$LeadColumn,
    [ValidateRange(60,200000)][int]$Frames=1530
)
$ErrorActionPreference='Stop'
if($Frames%3 -or ([int][bool]$Challenger+[int]$RetryColumn.IsPresent+[int]$LeadColumn.IsPresent) -ne 1){
    throw 'Use a multiple of 3 frames and one of Challenger, RetryColumn, LeadColumn'
}
if(!$Baseline){$Baseline="$PSScriptRoot/results/finish6.route"}
$cases=@(Get-Content -LiteralPath $States)
if(!$cases.Count){throw 'Empty list'}
foreach($state in $cases){
    if($state -notmatch '^[A-Za-z0-9_-]+/[0-9]{1,3}(-[0-9]{1,3}){0,4}$'){throw "Invalid saved ending $state"}
    $src,$id=$state.Split('/')
    if(!(Test-Path -LiteralPath "$PSScriptRoot/runs/$src/ending-$id.gz" -PathType Leaf)){throw "Missing state $state"}
}
$root=(New-Item $Folder -ItemType Directory).FullName
Copy-Item -LiteralPath $Baseline -Destination "$root/rules.route"
if(!$Challenger){$Challenger=$Baseline}
Copy-Item -LiteralPath $Challenger -Destination "$root/candidate.route"
$cases|Set-Content "$root/states.txt" -Encoding ASCII
'start,delay,order,variant,frames,points,shots'|Set-Content "$root/comparison.csv" -Encoding ASCII
for($i=0;$i -lt $cases.Count;$i++){
    $src,$id=$cases[$i].Split('/')
    foreach($order in 0,1){
        $v=($i+$order)%2
        $variant=@('rules','candidate')[$v]
        $p="$root/$i-$variant"
        $option=@()
        if($v -and $LeadColumn){$option+="-LeadColumn"}
        if($v -and $RetryColumn){$option+='-RetryColumn'}
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder $p -LoadBoard "$PSScriptRoot/runs/$src/ending-$id.gz" -Frames $Frames -Review -EarlyTurns -FallingPath -FinishCluster -RouteFile "$root/$variant.route" -Policy "$PSScriptRoot/results/memory1.plan" @option
        if($LASTEXITCODE){throw "Trial failed in $p"}
        $a=Import-Csv "$p/play.csv"
        if([int]$a[-1].frame -ne $Frames-3){throw "Short trial in $p"}
        $shots=@($a|Where-Object fire -eq 1).Count
        "$i,0,$order,$variant,$Frames,$($a[-1].points),$shots"|Add-Content "$root/comparison.csv" -Encoding ASCII
    }
}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/review-pairs.ps1" -Folder $root
if($LASTEXITCODE){throw 'Ending review failed'}
