param([Parameter(Mandatory)][string]$Folder,[switch]$TraceBags,[switch]$GemVisits)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$scores=Import-Csv "$root/comparison.csv"
if(!$scores){throw 'Empty comparison'}
foreach($pair in $scores|Group-Object start){
    if(($pair.Group.variant|Sort-Object) -join ',' -ne 'candidate,rules'){throw "Expected two variants for start $($pair.Name)"}
    foreach($game in $pair.Group){
        $run="$root/$($game.start)-$($game.variant)"
        if(!(Test-Path "$run/play-end.png") -or !(Test-Path "$run/play.frames.gz")){throw "Missing recording for $run. Compare with -Review"}
    }
}
$steps=@('boards','route-report','analyze','incidents','stage-report')
if($TraceBags){$steps+='bag-trace'}
$steps+=@('triage','paired-report')
if($GemVisits){$steps+='gem-review'}
foreach($step in $steps){
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/$step.ps1" -Folder $root | Out-Null
    if($LASTEXITCODE){throw "Failed step $step"}
}
$events=@(Import-Csv "$root/triage.csv")
$stages=Import-Csv "$root/stages.csv"
$pairs=Import-Csv "$root/pairs.csv"
$summary=foreach($variant in 'rules','candidate'){
    $graves=@($events|Where-Object run -Like "*-$variant")
    $total=($pairs|Measure-Object ($variant+'Deaths') -Sum).Sum
    if($graves.Count -ne $total){throw "Inconsistent grave counts for $variant"}
    $row=[ordered]@{
        variant=$variant
        starts=@($pairs).Count
        gain=($pairs|Measure-Object ($variant+'Gain') -Sum).Sum
        cleared=($pairs|Measure-Object ($variant+'Clears') -Sum).Sum
        deaths=$total
        routeAttempts=($stages|Where-Object run -Like "*-$variant"|Measure-Object attempts -Sum).Sum
    }
    foreach($flag in 'bag','crowd','repeat','gem','turns','route','other'){
        $row[$flag]=@($graves|Where-Object {$flag -in $_.flags.Split('+')}).Count
    }
    [pscustomobject]$row
}
$summary|Export-Csv "$root/summary.csv" -NoTypeInformation -Encoding ASCII
$summary
