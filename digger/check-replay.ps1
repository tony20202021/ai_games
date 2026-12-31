param([Parameter(Mandatory)][string]$Folder,[int]$Frames=600,[ValidateSet(800,1000,1500)][int]$PracticeCycles=800)
$ErrorActionPreference='Stop'
if($Frames -lt 6 -or $Frames%3){throw 'Use a multiple of three frames'}
$root=(New-Item $Folder -ItemType Directory).FullName
$common=@('-PracticeCycles',$PracticeCycles,'-Review','-EarlyTurns','-FallingPath','-Policy',"$PSScriptRoot/results/memory1.plan",'-Frames',$Frames)
function Invoke-Recording([string]$Name,[string[]]$Options){
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/run.ps1" -Folder "$root/$Name" @common @Options|Out-Null
    if($LASTEXITCODE){throw "Recording failed for $Name"}
}
Invoke-Recording 'origin' @('-SaveBoards')
$snapshot="$root/origin/board-1.gz"
if(!(Test-Path "$snapshot.png")){throw 'Missing checkpoint image'}
$log=Get-Content "$root/origin/play.csv"
if($log.Count -ne 1+$Frames/3){throw 'Incomplete reference'}
$hash=(Get-FileHash "$root/origin/play.frames.gz").Hash
$rows=foreach($name in 'restore1','restore2','legacy'){
    $state=$snapshot
    if($name -eq 'legacy'){
        $state="$root/legacy.gz"
        Copy-Item $snapshot $state
    }
    Invoke-Recording $name @('-LoadBoard',$state)
    $replay=Get-Content "$root/$name/play.csv"
    if($replay.Count -ne $log.Count){throw 'Incomplete replay'}
    $first=-1
    $different=0
    for($i=1;$i -lt $log.Count;$i++){
        if($log[$i] -ne $replay[$i]){
            if($first -lt 0){$first=($i-1)*3}
            $different++
        }
    }
    [pscustomobject]@{run=$name;cycles=$PracticeCycles;frames=$Frames;observations=$log.Count-1;firstDifference=$first;changedRows=$different;identicalRecording=($hash -eq (Get-FileHash "$root/$name/play.frames.gz").Hash)}
}
$rows|Export-Csv "$root/replay.csv" -NoTypeInformation -Encoding ASCII
$rows
