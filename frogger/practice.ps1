param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name,
    [ValidateRange(0,100000)][int]$Rounds=1,
    [ValidateRange(1,100)][int]$Pairs=3,
    [ValidateRange(300,100000)][int]$Frames=10800,
    [ValidateRange(1,1000)][int]$ReserveGB=12,
    [string]$History='',
    [string]$Reference='',
    [switch]$Traffic
)
$ErrorActionPreference='Stop'
$root="$PSScriptRoot/runs"
$batch=(New-Item -ItemType Directory -Path "$root/$Name").FullName
if($Reference){$Reference=(Resolve-Path $Reference).Path}
$past=@()
if($History){$past=@($History.Split(','))}
function Save-Progress([string]$message){
    "$(Get-Date -Format s) $message"|Add-Content "$batch/progress.log" -Encoding ASCII
}
function Test-Stop {
    if(Test-Path "$batch/stop"){Save-Progress 'Stop requested';return $true}
    if((New-Object IO.DriveInfo ([IO.Path]::GetPathRoot($batch))).AvailableFreeSpace -lt ($ReserveGB*1GB)){
        Save-Progress 'Disk reserve reached';return $true
    }
    return $false
}
function Invoke-FrogTask([string]$script,[string]$job,[string[]]$options){
    Save-Progress "$script $job"
    # Native DOSBox status messages go to stderr even on success.
    $ErrorActionPreference='Continue'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/$script.ps1" @options *> "$batch/$job.log"
    $ErrorActionPreference='Stop'
    if($LASTEXITCODE){throw "Failed at $job. Check $batch/$job.log"}
}
function Invoke-FrogGame([string]$tag,[int]$delay,[string]$model,[bool]$sample){
    $run="$tag-$delay"
    if(Test-Path "$root/$run"){throw "Existing run $run"}
    $opts=@('-Series',$tag,'-Delay',$delay,'-Frames',$Frames,'-Edge')
    if($Traffic){$opts+='-TrackTraffic'}
    if($model){$opts+=@('-Model',$model)}
    if($sample){$opts+='-Samples'}else{$opts+='-SaveBoards'}
    Invoke-FrogTask run $run $opts
    if(!(Test-Path "$root/$run/end.png")){throw "Incomplete $run"}
    return $run
}
:loop for($round=1;!$Rounds -or $round -le $Rounds;$round++){
    if(Test-Stop){break}
    $id="$Name-$round"
    $source=Invoke-FrogGame "$id-data" (($round*23)%113) $Reference $true
    $past+=@($source)
    $past=@($past|Select-Object -Last 24)
    if(Test-Stop){break}
    $labeled=@(foreach($run in $past){Import-Csv "$root/$run/samples.csv"|Where-Object success -in 0,1})
    if(@($labeled|Where-Object success -eq 1).Count -lt 5 -or @($labeled|Where-Object success -eq 0).Count -lt 5){
        Save-Progress "$id gathering more samples";continue
    }
    $candidate="$batch/$id.net"
    $past|Set-Content "$batch/$id-sources.txt" -Encoding ASCII
    Invoke-FrogTask train "$id-fit" @('-Runs',($past -join ','),'-OutputFile',$candidate,'-Seed',(84+$round))
    $runs=@()
    for($i=0;$i -lt $Pairs;$i++){
        $delay=120+(($round*29+$i*43)%600)
        $order=if(($round+$i)%2){'old','new'}else{'new','old'}
        foreach($side in $order){
            if(Test-Stop){break loop}
            $model=if($side -eq 'old'){$Reference}else{$candidate}
            $runs+=Invoke-FrogGame "$id-$side" $delay $model $false
        }
    }
    & "$PSScriptRoot/summarize.ps1" -Names ($runs -join ',') -Prefix "$batch/$id"|Out-Null
    $results=Import-Csv "$batch/$id-summary.csv"
    foreach($side in 'old','new'){
        $group=@($results|Where-Object run -like "*-$side-*")
        $score=[pscustomobject]@{round=$round;variant=$side;pairs=$group.Count;model=if($side -eq 'old'){[IO.Path]::GetFileName($Reference)}else{"$id.net"};
            clears=($group|Measure-Object clears -Sum).Sum;best=($group|Measure-Object bestStage -Maximum).Maximum;
            homes=($group|Measure-Object home -Sum).Sum;gameOver=($group|Measure-Object gameOver -Sum).Sum;
            road=($group|Measure-Object road -Sum).Sum;water=($group|Measure-Object water -Sum).Sum;
            lastLog=($group|Measure-Object lastLog -Sum).Sum;timeout=($group|Measure-Object timeout -Sum).Sum}
        $score|Export-Csv "$batch/comparison.csv" -NoTypeInformation -Encoding ASCII -Append
        Save-Progress "$id $side cleared=$($score.clears) best=$($score.best) homes=$($score.homes)"
    }
}
Save-Progress 'Finished'
