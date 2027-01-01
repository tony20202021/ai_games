param([string]$Checkpoint='runs/bank2/level2.gz',[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='finishStudy',[int]$Rounds=0,[int]$Attempts=24)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$start=(Resolve-Path -LiteralPath $Checkpoint).Path
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$path=(New-Item -ItemType Directory "runs/$trial" -Force).FullName
$record=-1
$best=268
$rng=New-Object Random 668
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    foreach($file in 'search.csv','winner.csv','result.csv'){
        if(Test-Path "$path/$file"){Remove-Item -LiteralPath "$path/$file"}
    }
    $lane=if($i%4 -eq 0){276}elseif($i%4 -eq 1){268}elseif($i%4 -eq 2){$best}else{260+4*$rng.Next(0,10)}
    $pair=if($i%5 -eq 4){'pair33'}else{'pair7'}
    $delay=if($i%3){18}else{3*$rng.Next(3,10)}
    $duration=if($i%3){147}else{3*$rng.Next(40,70)}
    "fuel,blue,delay,duration","452,$lane,$delay,$duration"|Set-Content "$batch/link.csv" -Encoding ASCII
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 -Map routes/level1.csv -LoadSecond $start -SectionPlan "results/sections/$pair.csv" -LinkPlan "$batch/link.csv" -Section finish -Seed (6000+$i) -Attempts $Attempts -Series $trial -Frames 5100 -Quiet -Policy '320,320,200,320,320,320,320,3,80' 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    $hits=0;$exitHits=0;$score=0;$n=0;$after=0
    if(Test-Path "$path/winner.csv"){
        $data=@(Import-Csv "$path/search.csv")
        if($data.Count -ne $Attempts){throw "Incomplete study $i"}
        $n=$data.Count
        $hits=@($data|Where-Object mask -eq 63).Count
        $exitHits=@($data|Where-Object {[int]$_.exitAt -gt 0}).Count
        $r=Import-Csv "$path/winner.csv"
        $score=[int]$r.score
        if([int]$r.exitAt -gt 0){$after=[int]$r.elapsed-[int]$r.exitAt}
        if($score -gt $record){
            $record=$score;$best=$lane
            $dest=New-Item -ItemType Directory "$batch/best-$i"
            Copy-Item "$path/winner.csv","$path/search.csv","$batch/link.csv","$path/decision.png","$path/winner.png","results/sections/$pair.csv" -Destination $dest.FullName
        }
    }elseif(Test-Path "$path/result.csv"){
        $r=Import-Csv "$path/result.csv"
    }else{throw "Missing study $i"}
    [pscustomobject]@{trial=$i;pair=$pair;blue=$lane;delay=$delay;duration=$duration;mask=$r.mask;branches=$n;six=$hits;exits=$exitHits;afterExit=$after;score=$score}|Export-Csv "$batch/history.csv" -Append -NoTypeInformation -Encoding ASCII
}
