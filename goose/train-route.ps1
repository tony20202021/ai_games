param([switch]$TuneSecond,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='campaign',[int]$Rounds=0)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$record=-1
$limit=if($TuneSecond){10800}else{8700}
$winnerExit=352;$winnerPink=440;$winnerTurn=325;$winnerLane=432;$winnerFast=525
$random=New-Object Random 382
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $delay=@(0,21,45,63,94)[$i%5]
    $wait=if($i -lt 5 -or $i%2 -eq 0){0}elseif($i%3 -or $record -lt 0){3*$random.Next(0,39)}else{[Math]::Max(0,$winner+3*$random.Next(-5,6))}
    $exitLane=$winnerExit;$pink=$winnerPink;$turn=$winnerTurn;$lane=$winnerLane;$fast=$winnerFast
    $plan='routes/level2.csv'
    if($TuneSecond){
        $wait=0
        if($i -ge 2 -and $i%4){
            $turn=[Math]::Max(300,[Math]::Min(375,$turn+3*$random.Next(-5,6)))
            $lane=[Math]::Max(380,[Math]::Min(518,$lane+4*$random.Next(-6,7)))
            $fast=[Math]::Max(420,[Math]::Min(715,$fast+15*$random.Next(-4,5)))
        }
        if($i -ge 2 -and $i%4){
            $exitLane=if($i%3){[Math]::Max(100,[Math]::Min(540,$exitLane+12*$random.Next(-5,6)))}else{100+12*$random.Next(0,37)}
            $pink=[Math]::Min(480,[Math]::Max(364,$pink+4*$random.Next(-5,6)))
        }
        $plan="$batch/level2.csv"
        '@0,440',"retryFast,$fast","retryLane,$lane","retryTurn,$turn","green,152","afterPink,$pink","afterFuel,$exitLane"|Set-Content $plan -Encoding ASCII
    }
    $path="runs/$trial"
    if(Test-Path "$path/result.csv"){Remove-Item -LiteralPath "$path/result.csv"}
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 -Map routes/level1.csv -Policy '320,320,200,320,320,320,320,3,80' -Delay $delay -Wait $wait -Series $trial -Frames $limit -Second $plan -Quiet 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(!(Test-Path "$path/result.csv")){throw "Missing result in trial $i"}
    $r=Import-Csv "$path/result.csv"
    $play=Import-Csv "$path/pilot.csv"
    $life=$play|Where-Object {[int]$_.lives -lt 3}|Select-Object -First 1
    $loss=if($life){[int]$life.frame}else{$limit}
    $pickup=$play|Where-Object {$_.stage -eq $r.stage -and $_.mask -eq $r.mask}|Select-Object -First 1
    $score=1000000*[int]$r.total+100000*[int]$pickup.lives+15000*[int]$r.lives+$loss
    [pscustomobject]@{trial=$i;afterPink=$pink;afterFuel=$exitLane;turn=$turn;lane=$lane;fast=$fast;pickupLives=$pickup.lives;delay=$delay;wait=$wait;stage=$r.stage;total=$r.total;mask=$r.mask;gems=$r.gems;lives=$r.lives;firstLoss=$loss;first=$r.first;score=$score}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($score -gt $record){
        $record=$score;$winner=$wait;$winnerFast=$fast;$winnerExit=$exitLane;$winnerPink=$pink;$winnerTurn=$turn;$winnerLane=$lane
        $reference=(New-Item -ItemType Directory "$batch/best-$i").FullName
        Copy-Item routes/level1.csv,$plan,"$path/pilot.csv","$path/hud.csv","$path/result.csv","$path/end.png" -Destination $reference
        "delay=$delay wait=$wait"|Set-Content "$reference/settings.txt" -Encoding ASCII
    }
}
