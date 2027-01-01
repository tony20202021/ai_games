param([string]$Checkpoint='runs/endless0/level2.gz',[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='unlimited',[int]$Rounds=0,[ValidateRange(1500,100000)][int]$Frames=12500)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$Checkpoint=(Resolve-Path -LiteralPath $Checkpoint).Path
if(!(Test-Path -LiteralPath "$Checkpoint.unlimited")){throw 'An unlimited training checkpoint is required'}
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$path=(New-Item -ItemType Directory "runs/$trial").FullName
$base=Get-Content routes/level2.csv
$random=New-Object Random 937
$record=-1
$best=@(495,408,328,432,268)
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $fast,$lane,$turn,$pink,$fuel=$best
    if($i%4){
        $fast=[Math]::Max(420,[Math]::Min(660,$fast+15*$random.Next(-4,5)))
        $lane=[Math]::Max(380,[Math]::Min(492,$lane+4*$random.Next(-5,6)))
        $turn=[Math]::Max(300,[Math]::Min(360,$turn+3*$random.Next(-4,5)))
        $pink=[Math]::Max(412,[Math]::Min(480,$pink+4*$random.Next(-6,7)))
        $fuel=[Math]::Max(236,[Math]::Min(356,$fuel+4*$random.Next(-7,8)))
    }
    $candidate="$batch/level2.csv"
    @($base|Where-Object {$_ -notmatch '^(retryFast|retryLane|retryTurn|afterPink|afterFuel),'})+@("retryFast,$fast","retryLane,$lane","retryTurn,$turn","afterPink,$pink","afterFuel,$fuel")|Set-Content $candidate -Encoding ASCII
    $pair=if($i%3 -eq 1){'pair33'}else{'pair7'}
    if(Test-Path "$path/result.csv"){Remove-Item -LiteralPath "$path/result.csv"}
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 -Unlimited -LoadSecond $Checkpoint -Map routes/level1.csv -Second $candidate -SectionPlan "results/sections/$pair.csv" -LinkPlan results/sections/link.csv -Series $trial -Frames $Frames -Quiet -Policy '320,320,200,320,320,320,320,3,80' 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(!(Test-Path "$path/result.csv")){throw "Missing result in trial $i"}
    $r=Import-Csv "$path/result.csv"
    $events=@(Import-Csv "$path/respawns.csv")
    if($r.lives -ne 3 -or ($events|Where-Object reserves -ne 3)){throw 'Reserve count changed'}
    $points=1000000*[int]$r.total+($Frames-[int]$r.first)
    [pscustomobject]@{trial=$i;mode='unlimited';stage=$r.stage;gems=$r.gems;mask=$r.mask;first=$r.first;respawns=$events.Count;reserve=$r.lives;pair=$pair;fast=$fast;lane=$lane;turn=$turn;pink=$pink;fuel=$fuel}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($points -gt $record){
        $record=$points;$best=@($fast,$lane,$turn,$pink,$fuel)
        $dest=New-Item -ItemType Directory "$batch/best-$i"
        Copy-Item $candidate,"$path/result.csv","$path/respawns.csv","$path/chart.csv","$path/pilot.csv" -Destination $dest.FullName
    }
}
