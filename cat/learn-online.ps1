param(
    [Parameter(Mandatory)][string]$Validation,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Session="learning-$(Get-Date -Format yyyyMMdd-HHmmss)",
    [ValidateRange(1,1000000)][int]$Frames=46000,
    [ValidateRange(0,10000)][int]$Batches=1,
    [ValidateRange(1,50)][int]$Repeats=2,
    [int]$Seed=723,
    [string]$Initial
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\window-pairs.ps1"
$root=Join-Path $PSScriptRoot "runs\$Session"
$sets=@($Validation.Split(',')|Sort-Object -Unique)
foreach($set in $sets){
    if($set -notmatch '^[a-zA-Z0-9_-]+$'){throw "Expected local validation run names"}
    $dir="$PSScriptRoot\runs\$set"
    if(!(Test-Path "$dir\end.png") -or !(Get-ChildItem "$dir\window-*.gz" -File)){throw "No complete validation run $set"}
}
if(!$Initial){$Initial="$PSScriptRoot\results\window-net-v2\tuned.net"}
$initialPath=(Resolve-Path -LiteralPath $Initial).Path
New-Item -ItemType Directory $root|Out-Null
$best="$root\best.net"
Copy-Item -LiteralPath $initialPath -Destination $best
"batch,validation,updates,explore,entered,pairs,baseline,candidate,accepted"|Set-Content "$root\history.csv" -Encoding ASCII
function Invoke-CatTrial([string[]]$Options){
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" @Options
    if($LASTEXITCODE){throw "Alley Cat exited with $LASTEXITCODE"}
}
Write-Output "Session $root"
for($i=0;$Batches -eq 0 -or $i -lt $Batches;$i++){
    if(Test-Path "$root\STOP"){break}
    $label='game-{0:d4}' -f $i
    $game="$root\$label"
    $set=$sets[$i%$sets.Count]
    $test="$root\test-$i"
    Invoke-CatTrial @('-OnlineWindows','-Compact','-Frames',"$Frames",'-Seed',"$($Seed+$i)",'-Folder',$game,'-CandidateNet',$best)
    $samples=@(Import-Csv "$game\online.csv")
    if(!$samples.Count){throw "No window decisions in $label"}
    if(Test-Path "$root\STOP"){break}
    $model="$game\online.net"
    Invoke-CatTrial @('-CompareRoom','-WindowBatch',"$PSScriptRoot\runs\$set",'-Rounds',"$($Repeats*2)",'-Folder',$test,'-BaselineNet',$best,'-CandidateNet',$model)
    $old=0;$new=0;$pairs=0
    $files=@(Get-ChildItem "$test\window-*\windows.csv" -File)
    if($files.Count -ne @(Get-ChildItem "$PSScriptRoot\runs\$set\window-*.gz" -File).Count){throw "Incomplete validation"}
    foreach($f in $files){
        $check=Measure-CatWindowPair $f $set
        if($check.pairs -ne $Repeats){throw "Incomplete trials $f"}
        $old+=$check.old
        $new+=$check.new
        $pairs+=$check.pairs
    }
    $accept=[int]($new -gt $old)
    if($accept){
        Copy-Item $model "$root\next.net"
        [IO.File]::Replace("$root\next.net",$best,"$root\previous-$i.net")
    }
    $explore=@($samples|Where-Object explore -eq 1).Count
    $entered=@($samples|Where-Object win -eq 1).Count
    "$i,$set,$($samples.Count),$explore,$entered,$pairs,$old,$new,$accept"|Tee-Object -Variable result
    Add-Content "$root\history.csv" $result -Encoding ASCII
}
