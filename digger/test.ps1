$ErrorActionPreference='Stop'
foreach($scriptFile in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1' -File){
    $tokens=$issues=$null
    [void][Management.Automation.Language.Parser]::ParseFile($scriptFile.FullName,[ref]$tokens,[ref]$issues)
    if($issues.Count){throw "$($scriptFile.Name) $($issues[0].Message)"}
}
'PowerShell scripts parsed'
& "$PSScriptRoot/check-menu.ps1" -Log "$PSScriptRoot/results/menu-rescore.csv" -AutoStart -CheckScore|Out-Null
& "$PSScriptRoot/check-menu.ps1" -Log "$PSScriptRoot/results/localMenu.csv" -AutoStart -CheckScore|Out-Null
. "$PSScriptRoot/game-boundaries.ps1"
$games=@(Get-DiggerGames (Get-Content "$PSScriptRoot/results/recoveryMenu.csv"))
if($games.Count -ne 2 -or $games[0].points -ne 37450 -or $games[1].points -ge 37450 -or $games[0].gameOver -ne 66159 -or $games[1].starts[0] -ne 66405 -or $games[1].counts[0] -ne 30){throw 'Wrong game boundary'}
"Score after restart passed"
. "$PSScriptRoot/route-start.ps1"
$spawn="672,156,187,3,0,59,1,0,Emerald,Travel,route_1".Split(",")
$continued="912,300,143,2,2,59,1,0,Emerald,Travel,route_4".Split(",")
if(!(Test-DiggerRouteStart $spawn 639) -or (Test-DiggerRouteStart $spawn 642) -or (Test-DiggerRouteStart $continued 672)){
    throw "Count only genuine route starts"
}
$floorStart="0,156,187,3,0,42,0,0,Emerald,Travel,route_2".Split(",")
if(!(Test-DiggerRouteStart $floorStart -100)){throw "Bottom row route missing"}
"Route start counting passed"
# Replay the recorded late bag arrival without loading the game.
$caseDir=Join-Path $PSScriptRoot "runs/triage-check"
New-Item -ItemType Directory -Force "$caseDir/0-rules"|Out-Null
$traceDir=Join-Path $caseDir 'prior'
New-Item -ItemType Directory -Force $traceDir|Out-Null
'0,300,156,187,3,2000,ending-25-26-28.gz'|Set-Content "$traceDir/starts.csv" -Encoding ASCII
@('0,156,187,3,0,26,1,0,Emerald,Travel,route_1',
  '3,156,187,3,0,26,1,0,Emerald,Travel,route_1',
  '99,156,187,3,0,28,0,0,Emerald,Travel,route_0',
  '201,156,187,3,0,28,0,0,Emerald,Travel,route_0',
  '300,156,187,3,0,25,1,0,Emerald,Travel,start')|Set-Content "$traceDir/play.csv" -Encoding ASCII
if(((Get-DiggerPriorAttempts "$traceDir/ending-25-26-28.gz") -join ',') -ne '26,28,28'){throw 'Missing prior approaches'}
'0,600,156,187,2,2000,ending-28-43.gz'|Set-Content "$traceDir/starts.csv" -Encoding ASCII
@('0,156,187,4,0,28,0,0,Emerald,Travel,route_0',
  '99,156,187,4,0,28,0,0,Emerald,Travel,route_0',
  '201,156,187,4,0,48,1,0,Emerald,Travel,route_1',
  '300,156,187,2,0,43,0,0,Emerald,Travel,start',
  '399,156,187,2,0,28,0,0,Emerald,Travel,start',
  '501,156,187,2,0,43,0,0,Emerald,Travel,start',
  '600,156,187,2,0,28,1,0,Emerald,Travel,route_1')|Set-Content "$traceDir/play.csv" -Encoding ASCII
if(((Get-DiggerPriorAttempts "$traceDir/ending-28-43.gz") -join ',') -ne '28,28,-1,-1,-1'){throw 'Lost earlier approaches to surviving targets'}
$checks=@("$PSScriptRoot/results/edge29-moves.csv","$PSScriptRoot/results/edgeRecent-moves.csv")
$learned=@(& "$PSScriptRoot/learn-fallback.ps1" -Data $checks -Cells '29' -OutputFile "$caseDir/learned.route")
if(($learned -join '/') -ne '29,11,4,183,1|29|fallback/29,11,8,183,1|29|fallback'){throw 'Fallback training changed'}
$group=@(& "$PSScriptRoot/learn-fallback.ps1" -Data "$PSScriptRoot/results/group41Sweep-moves.csv" -Cells '25-26-28-41-43' -OutputFile "$caseDir/group.route")
if($group.Count -ne 2 -or $group[0] -ne '26,9,4,183,1|25-26-28-41-43|fallback'){throw 'Expected repeatable partial progress'}
& "$PSScriptRoot/merge-sweeps.ps1" -Manifest "$PSScriptRoot/results/pair-sweeps.csv" -OutputFile "$caseDir/pairs.csv"
$queue=@(& "$PSScriptRoot/learn-fallback.ps1" -Data "$caseDir/pairs.csv" -Cells '25-26' -Cover -OutputFile "$caseDir/queue.route")
if(($queue -join '/') -ne '26,9,5,159,1|25-26|fallback/26,9,6,183,1|25-26|fallback'){throw 'Missing alternate path for second snapshot'}
$failed=$false
try {
    & "$PSScriptRoot/learn-fallback.ps1" -Data "$caseDir/pairs.csv" -Cells '25-26' -Cover -Limit 1 -OutputFile "$caseDir/single.route"
}catch{
    if($_.Exception.Message -ne 'Insufficient route limit for all snapshots'){throw}
    $failed=$true
}
if(!$failed){throw 'Incomplete coverage accepted'}
"Fallback training passed"
Copy-Item "$PSScriptRoot/results/shaftEarly-rules.csv" "$caseDir/0-rules/play.csv"
foreach($part in 'stages','incidents','bag-traces'){
    Import-Csv "$PSScriptRoot/results/shaftEarly-$part.csv"|Where-Object {
        $_.run -eq '0-rules' -and ($part -eq 'stages' -or $_.grave -eq '252')
    }|Export-Csv "$caseDir/$part.csv" -NoTypeInformation -Encoding ASCII
}
& "$PSScriptRoot/triage.ps1" -Folder $caseDir|Out-Null
$eventRow=Import-Csv "$caseDir/triage.csv"
if($eventRow.lateArrival -ne '1' -or $eventRow.bagArrival -ne '201' -or
   $eventRow.bagEvidence -ne 'player_unseen' -or $eventRow.playerSeenAt -ne '198'){
    throw 'Do not infer contact from the previous observation'
}
'Late bag arrival passed'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Checks.cs","$PSScriptRoot\BagTrace.cs","$PSScriptRoot\RouteCoverage.cs","$PSScriptRoot\Incidents.cs","$PSScriptRoot\Review.cs","$PSScriptRoot\Probe.cs","$PSScriptRoot\GemReview.cs","$PSScriptRoot\PositionReview.cs","$PSScriptRoot\ShotReview.cs","$PSScriptRoot\EscapeStudy.cs","$PSScriptRoot\Risk.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
[Digger]::Checks($PSScriptRoot)
$rows=Import-Csv "$PSScriptRoot\results\scenes.csv"
if($rows.Count -ne 400 -or @($rows|Where-Object {$_.correct.Contains($_.network)}).Count -ne 388){throw 'Unexpected test results'}
'Scene results passed'
