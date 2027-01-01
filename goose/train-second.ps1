param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='secondSpeed',[string]$Checkpoint='runs/bank2/level2.gz',[int]$Rounds=0,[int]$Seed=2027)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$Checkpoint=(Resolve-Path -LiteralPath $Checkpoint).Path
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$path="runs/$trial"
$random=New-Object Random $Seed
$times=0,150,360,540,705,888,951,999,1200,1350,1500,1650,1800,1950,2100,2250,2400,2550,2700,2850,3000,3150,3300,3450,3600,3750
$best=@($times|ForEach-Object {440})
$best[5]=368;$best[6]=336;for($i=7;$i -lt $best.Count;$i++){$best[$i]=320}
$duration=45;$record=-1;$front=7
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $p=$best.Clone()
    $boost=$duration
    if($i){
        $n=$random.Next(1,5)
        for($j=0;$j -lt $n;$j++){
            $k=if($i%4){$random.Next([Math]::Max(0,$front-5),$front+1)}else{$random.Next(0,$front+1)}
            if($k -ne 4){$p[$k]=100+24*$random.Next(0,19)}
        }
        if($i%4){$p[5]=368+$random.Next(-4,5)*4;$p[6]=336+$random.Next(-3,4)*4;$p[7]=320}
        $boost=3*$random.Next(5,24)
    }
    $route=for($k=0;$k -lt $times.Count;$k++){"@$($times[$k]),$($p[$k])"}
    $route+=@("boost,888","duration,$boost")
    $route|Set-Content "$batch/candidate.csv" -Encoding ASCII
    if(Test-Path "$path/result.csv"){Remove-Item -LiteralPath "$path/result.csv"}
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 -Map routes/level1.csv -LoadSecond $Checkpoint -Second "$batch/candidate.csv" -Series $trial -Frames 3950 -Quiet -UntilLoss 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(!(Test-Path "$path/result.csv")){throw "Missing result in trial $i"}
    $r=Import-Csv "$path/result.csv"
    $end=Import-Csv "$path/pilot.csv"|Select-Object -Last 1
    $loss=[int]$end.frame
    $score=10000*[int]$r.gems+$loss
    [pscustomobject]@{trial=$i;gems=$r.gems;mask=$r.mask;last=$loss;score=$score;boost=$boost;lanes=$p -join '/'}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($score -gt $record){
        $duration=$boost;$record=$score;$best=$p;$front=[Math]::Min($times.Count-1,@($times|Where-Object {$_ -lt $loss}).Count-1)
        $reference=(New-Item -ItemType Directory "$batch/best-$i").FullName
        Copy-Item "$batch/candidate.csv","$path/pilot.csv","$path/hud.csv","$path/result.csv","$path/end.png" -Destination $reference
    }
}
