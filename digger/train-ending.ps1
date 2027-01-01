param(
    [Parameter(Mandatory)][string]$Jobs,
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name,
    [ValidatePattern('^[0-9]+(-[0-9]+)*$')][string]$Cells,
    [ValidateRange(1,150)][int]$BoardGems,
    [ValidateSet('Right','Wide','Center')][string]$Approach='Right',
    [switch]$Fallback,
    [switch]$ResumeStall,
    [string]$BaselineRoutes,
    [switch]$FinishStraight,
    [ValidateRange(500,5000)][int]$Frames=810,
    [ValidateRange(500,15000)][int]$TestFrames=2400
)
$ErrorActionPreference='Stop'
if($Fallback){
    if($TestFrames%3){throw 'Use a multiple of three test frames'}
    if($PSBoundParameters.ContainsKey('Approach') -and $Approach -ne 'Center'){throw 'Fallback training requires Center'}
    $Approach='Center'
    if($BaselineRoutes){$BaselineRoutes=(Resolve-Path -LiteralPath $BaselineRoutes).Path}
}elseif($BaselineRoutes -or $FinishStraight -or $ResumeStall){throw 'BaselineRoutes, FinishStraight and ResumeStall require Fallback'}
$selected=@(Import-Csv $Jobs|Where-Object {(!$Cells -or $_.cells -eq $Cells) -and (!$BoardGems -or $_.boardGems -eq $BoardGems)})
if(!$selected.Count){throw 'No matching training job'}
if($Cells -and $selected.Count -gt 1){throw 'Ambiguous cells. Specify -BoardGems or use a unique job.'}
$job=$selected[0]
if($job.cells -notmatch '^[0-9]+(-[0-9]+)*$' -or $job.target -notin $job.cells.Split('-')){throw 'Invalid target'}
$paths=@{}
$files=foreach($relative in (@($job.training)+$job.validation.Split(','))){
    if($relative -notmatch '^[a-zA-Z0-9_-]+/ending-[0-9-]+\.gz$' -or !$relative.EndsWith("/ending-$($job.cells).gz")){throw 'Unexpected checkpoint name'}
    $file=(Resolve-Path -LiteralPath "$PSScriptRoot\runs\$relative").Path
    $digest=(Get-FileHash -LiteralPath $file).Hash
    if($paths.ContainsKey($digest)){throw 'Duplicate checkpoint in training or validation'}
    $paths[$digest]=$true
    $file
}
if($files.Count -lt 2){throw 'Provide separate training and validation games'}
$folder="$PSScriptRoot\runs\$Name"
$policy="$PSScriptRoot\results\memory1.plan"
$search=@{Right='-RouteSearch';Wide='-WideSearch';Center='-SweepSearch'}[$Approach]
$choice=@($search,'-SearchTarget',$job.target)
if($Fallback){$choice+='-LocalPlayer'}
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Folder $folder -LoadBoard $files[0] -Frames $Frames -Policy $policy -EarlyTurns -FallingPath @choice
if($LASTEXITCODE){throw 'Route search failed'}
$job|Export-Csv "$folder\job.csv" -NoTypeInformation -Encoding ASCII
& "$PSScriptRoot\summarize-lanes.ps1" -Runs $Name -OutputFile "$folder\moves.csv"|Out-Null
if($Fallback){
    $alternative="$folder/fallback.route"
    & "$PSScriptRoot/learn-fallback.ps1" -Data "$folder/moves.csv" -Cells $job.cells -OutputFile $alternative
    $argsForTest=@{Folder="$folder/validation";States="$folder/held.txt";Challenger="$folder/selected.route";
        Frames=$TestFrames;SharedStart=$true;LocalPlayer=$true;FinishStraight=$FinishStraight.IsPresent;ResumeStall=$ResumeStall.IsPresent}
    if($BaselineRoutes){
        $argsForTest.Baseline=$BaselineRoutes
        # Replace this set only. Appending it after an old queue could
        # leave all newly trained approaches unused in the test window.
        $suffix="|$($job.cells)|fallback"
        $keep=@(Get-Content -LiteralPath $BaselineRoutes|Where-Object {!$_.EndsWith($suffix)})
        ($keep+@(Get-Content -LiteralPath $alternative))|Set-Content "$folder/selected.route" -Encoding ASCII
    }else{
        $argsForTest.EmptyBaseline=$true
        Copy-Item -LiteralPath $alternative -Destination "$folder/selected.route"
    }
    $job.validation.Split(',')|ForEach-Object {$_.Replace('/ending-','/').Replace('.gz','')}|Set-Content "$folder/held.txt" -Encoding ASCII
    & "$PSScriptRoot/compare-endings.ps1" @argsForTest
    return
}
& "$PSScriptRoot\learn-routes.ps1" -Data "$folder\moves.csv" -Target ([int]$job.target) -Folder "$folder\fit" -Alternative
$held=$files[1..($files.Count-1)] -join ','
& "$PSScriptRoot\compare.ps1" -Folder "$folder\validation" -BoardFiles $held -Baseline $policy -Candidate $policy -BothFalling -BothEarly -SkipNeural -Frames $TestFrames -RouteCandidate "$folder\fit\selected.route" -ClusterCandidate -Review
& "$PSScriptRoot\route-report.ps1" -Folder "$folder\validation"
