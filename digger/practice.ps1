param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name,
    [ValidateRange(0,10000)][int]$Rounds=1,
    [ValidateRange(900,216000)][int]$Frames=108000,
    [ValidateRange(8,10000)][int]$ReserveGB=8,
    [string]$Validation=''
)
$ErrorActionPreference='Stop'
if($Frames%3){throw 'Use a multiple of three frames'}
$root="$PSScriptRoot/runs"
$batch=(New-Item -ItemType Directory -Path "$root/$Name").FullName
$past=@()
if($Validation){
    foreach($previous in $Validation.Split(',')){
        if($previous -notmatch '^[a-zA-Z0-9_-]+$' -or !(Test-Path "$root/$previous/play-end.png")){throw "Unknown game $previous"}
        $past+=$previous
    }
}
function Write-TrainingStatus([string]$message){
    "$(Get-Date -Format s) $message"|Add-Content "$batch/progress.log" -Encoding ASCII
}
function Invoke-TrainingStep([string]$script,[string[]]$options){
    Write-TrainingStatus "$id $script"
    # DOSBox writes normal diagnostics to stderr. Check the process exit code.
    $ErrorActionPreference='Continue'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/$script.ps1" @options *> "$batch/$id-$script.log"
    $ErrorActionPreference='Stop'
    if($LASTEXITCODE){throw "Failed at $script. See $batch/$id-$script.log"}
}
function Test-TrainingStop {
    if(Test-Path "$batch/stop"){Write-TrainingStatus 'Stop requested';return $true}
    if((New-Object IO.DriveInfo ([IO.Path]::GetPathRoot($batch))).AvailableFreeSpace -lt ($ReserveGB*1GB)){
        Write-TrainingStatus 'Low disk space';return $true
    }
    return $false
}
$book="$PSScriptRoot/results/boards.routes"
for($round=1;!$Rounds -or $round -le $Rounds;$round++){
    if(Test-TrainingStop){break}
    $id="$Name-$round"
    $game="$root/$id"
    $report="$root/$id-review"
    $delay=($round*7)%37
    Invoke-TrainingStep run @('-Folder',$game,'-Delay',$delay,'-Frames',$Frames,'-Review','-SaveBoards','-SaveStalls','-AutoStart',
        '-LocalPlayer','-EarlyTurns','-FallingPath','-FinishCluster','-RouteBook',$book,'-RiskModel',"$PSScriptRoot/results/keysCrowd.net",
        '-CrowdRisk','-HoldAdvice','-EarlyRiskOnly','-Policy',"$PSScriptRoot/results/memory1.plan")
    if(Test-TrainingStop){break}
    Invoke-TrainingStep review-session @('-Source',$game,'-Folder',$report,'-Delay',$delay)
    $stages=@(Import-Csv "$report/stages.csv")
    Write-TrainingStatus "$id boards $($stages.Count) graves $((Import-Csv "$report/triage.csv"|Measure-Object).Count)"
    if(Test-TrainingStop){break}
    $prior=@($past|Select-Object -Last 4)
    $past+=$id
    if(!$prior.Count){continue}
    $mined="$batch/$id-cases"
    Invoke-TrainingStep mine-endings @('-Training',$id,'-Validation',($prior -join ','),'-Folder',$mined)
    foreach($job in Import-Csv "$mined/jobs.csv"){
        $row=Get-Content $book|Where-Object {
            (($_.Split('|')[0].Split(',')|Measure-Object -Sum).Sum -eq [int]$job.boardGems)
        }|Select-Object -First 1
        if(!$row){continue}
        $parts=$row.Split('|')
        $baseline="$PSScriptRoot/results/$($parts[1])"
        if(Get-Content $baseline|Where-Object {$_.EndsWith("|$($job.cells)|fallback")}){continue}
        if(Test-TrainingStop){break}
        $options=@('-Jobs',"$mined/jobs.csv",'-Name',"$id-fit",'-Cells',$job.cells,'-BoardGems',$job.boardGems,
            '-Frames',570,'-TestFrames',2700,'-Fallback','-ResumeStall','-BaselineRoutes',$baseline)
        if($parts[2] -eq '1'){$options+='-FinishStraight'}
        Write-TrainingStatus "$id training $($job.cells)"
        try{Invoke-TrainingStep train-ending $options}
        catch{
            if(!(Select-String 'No route made repeatable progress' "$batch/$id-train-ending.log" -Quiet)){throw}
            Write-TrainingStatus "$id no repeatable progress"
        }
        break
    }
}
Write-TrainingStatus 'Finished'
