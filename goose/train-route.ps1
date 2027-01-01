param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='campaign',[int]$Rounds=0)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$record=-1
$random=New-Object Random 382
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $delay=@(0,21,45,63,94)[$i%5]
    $wait=if($i -lt 5 -or $i%2 -eq 0){0}elseif($i%3 -or $record -lt 0){3*$random.Next(0,39)}else{[Math]::Max(0,$winner+3*$random.Next(-5,6))}
    $path="runs/$trial"
    if(Test-Path "$path/result.csv"){Remove-Item -LiteralPath "$path/result.csv"}
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 -Map routes/level1.csv -Policy '320,320,200,320,320,320,320,3,80' -Delay $delay -Wait $wait -Series $trial -Frames 8700 -Quiet 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(!(Test-Path "$path/result.csv")){throw "Missing result in trial $i"}
    $r=Import-Csv "$path/result.csv"
    $play=Import-Csv "$path/pilot.csv"
    $life=$play|Where-Object {[int]$_.lives -lt 3}|Select-Object -First 1
    $loss=if($life){[int]$life.frame}else{8700}
    $score=100000*[int]$r.total+10000*[int]$r.lives+$loss
    [pscustomobject]@{trial=$i;delay=$delay;wait=$wait;stage=$r.stage;total=$r.total;mask=$r.mask;gems=$r.gems;lives=$r.lives;firstLoss=$loss;first=$r.first;score=$score}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($score -gt $record){
        $record=$score;$winner=$wait
        $reference=(New-Item -ItemType Directory "$batch/best-$i").FullName
        Copy-Item routes/level1.csv,routes/level2.csv,"$path/pilot.csv","$path/hud.csv","$path/result.csv","$path/end.png" -Destination $reference
        "delay=$delay wait=$wait"|Set-Content "$reference/settings.txt" -Encoding ASCII
    }
}
