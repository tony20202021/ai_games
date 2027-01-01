param([switch]$TuneSecond,[switch]$TuneLate,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='campaign',[int]$Rounds=0)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$record=-1
$limit=if($TuneLate){12500}elseif($TuneSecond){10800}else{8700}
$winnerExit=352;$winnerPink=440;$winnerTurn=325;$winnerLane=432;$winnerFast=525
$random=New-Object Random 382
if($TuneLate){
    $seed=Get-Content routes/level2.csv|Where-Object {$_ -notmatch '^(cross|bank|returnAt|returnLane),'}
    $config=@{}
    foreach($line in $seed){$k,$v=$line.Split(',');$config[$k]=[int]$v}
    $winnerExit=$config.afterFuel;$winnerPink=$config.afterPink;$winnerTurn=$config.retryTurn
    $winnerLane=$config.retryLane;$winnerFast=$config.retryFast
    $bestCross=105;$bestBank=462;$bestReturn=210;$bestLane=330
}
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $delay=@(0,21,45,63,94)[$i%5]
    $wait=if($i -lt 5 -or $i%2 -eq 0){0}elseif($i%3 -or $record -lt 0){3*$random.Next(0,39)}else{[Math]::Max(0,$winner+3*$random.Next(-5,6))}
    $exitLane=$winnerExit;$pink=$winnerPink;$turn=$winnerTurn;$lane=$winnerLane;$fast=$winnerFast
    $plan='routes/level2.csv'
    if($TuneLate){
        $wait=0
        $cross=$bestCross;$bank=$bestBank;$returnAt=$bestReturn;$returnLane=$bestLane
        if($i%4 -eq 1){
            $cross=3*$random.Next(32,54);$bank=84+4*$random.Next(0,119)
            $returnAt=[Math]::Max($cross+12,3*$random.Next(52,104));$returnLane=84+4*$random.Next(0,119)
        }elseif($i%4){
            $cross=[Math]::Max(90,[Math]::Min(174,$cross+3*$random.Next(-5,6)))
            $bank=[Math]::Max(84,[Math]::Min(556,$bank+4*$random.Next(-10,11)))
            $returnAt=[Math]::Max($cross+12,$returnAt+3*$random.Next(-12,13))
            $returnLane=[Math]::Max(84,[Math]::Min(556,$returnLane+8*$random.Next(-10,11)))
        }
        $plan="$batch/level2.csv"
        $seed+@("cross,$cross","bank,$bank","returnAt,$returnAt","returnLane,$returnLane")|Set-Content $plan -Encoding ASCII
    }elseif($TuneSecond){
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
    $survived=0
    # Zero reserves: a game over cannot be timed from a further drop in lives.
    if($TuneLate -and $r.stage -eq 2 -and [int]$r.gems -ge 4 -and [int]$pickup.lives -gt 0){
        $end=$play|Where-Object {[int]$_.frame -gt [int]$pickup.frame -and [int]$_.lives -lt [int]$pickup.lives}|Select-Object -First 1
        if(!$end){$end=$play[-1]}
        $survived=[int]$end.frame-[int]$pickup.frame
        $score+=100*[Math]::Min(4000,$survived)
    }
    [pscustomobject]@{trial=$i;cross=$cross;bank=$bank;returnAt=$returnAt;returnLane=$returnLane;survived=$survived;afterPink=$pink;afterFuel=$exitLane;turn=$turn;lane=$lane;fast=$fast;pickupLives=$pickup.lives;delay=$delay;wait=$wait;stage=$r.stage;total=$r.total;mask=$r.mask;gems=$r.gems;lives=$r.lives;firstLoss=$loss;first=$r.first;score=$score}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($score -gt $record){
        if($TuneLate){$bestCross=$cross;$bestBank=$bank;$bestReturn=$returnAt;$bestLane=$returnLane}
        $record=$score;$winner=$wait;$winnerFast=$fast;$winnerExit=$exitLane;$winnerPink=$pink;$winnerTurn=$turn;$winnerLane=$lane
        $reference=(New-Item -ItemType Directory "$batch/best-$i").FullName
        Copy-Item routes/level1.csv,$plan,"$path/pilot.csv","$path/hud.csv","$path/result.csv","$path/end.png" -Destination $reference
        "delay=$delay wait=$wait"|Set-Content "$reference/settings.txt" -Encoding ASCII
    }
}
