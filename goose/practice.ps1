param([switch]$Manage,[switch]$Supply,[ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='flight',[int]$Seed=77,[int]$Frames=4800,[int]$Rounds=0)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$rng=New-Object Random $Seed
$series=$Name+'-trial'
$best=-1
$parent=@(320,320,460,340,220,420,420,3,80)
if(!$Supply){$parent[0]=220;$parent[1]=420;$parent[2]=220;$parent[3]=420}
$duration=0
$period=54;$fireAt=195
if($Manage){$parent=@(320,320,200,320,320,320,320,3,80)}
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    $p=$parent.Clone()
    if($i -gt 1){
        $n=if($i%4){$rng.Next(1,4)}else{9}
        for($j=0;$j -lt $n;$j++){
            $k=if($n -eq 9){$j}else{$rng.Next(0,9)}
            $p[$k]=if($k -eq 7){$rng.Next(1,6)}elseif($k -eq 8){$rng.Next(3,14)*9}else{100+24*$rng.Next(0,19)}
        }
    }
    $boost=$duration
    if($Supply -and $i -gt 1){
        $boost=15*$rng.Next(0,21)
        $p[2]=100+24*$rng.Next(0,19)
    }
    $swing=$period;$launch=$fireAt
    if($Manage -and $i -gt 1){
        $swing=3*$rng.Next(7,38)
        $launch=3*$rng.Next(25,112)
        $boost=15*$rng.Next(0,12)
        $p[2]=196+24*$rng.Next(-2,6)
    }
    $policy=$p -join ','
    $opts=@('-Series',$series,'-Quiet','-Frames',$Frames,'-Policy',$policy)
    if($i -eq 0){$opts+='-Legacy'}
    if($i -gt 0 -and $Supply){$opts+=@('-Supply','-Boost',$boost)}
    if($Manage -and $i -gt 0){$opts+=@('-Manage','-Swing',$swing,'-Launch',$launch,'-Boost',$boost)}
    $path="runs/$series/result.csv"
    if(Test-Path $path){Remove-Item -LiteralPath $path}
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 @opts 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(!(Test-Path $path)){throw "No result at trial $i"}
    $r=Import-Csv $path
    $score=100000*[int]$r.gems+10000*[int]$r.lives-[int]$r.first
    [pscustomobject]@{trial=$i;legacy=($i -eq 0);policy=$policy;boost=$boost;swing=$swing;launch=$launch;gems=$r.gems;mask=$r.mask;lives=$r.lives;first=$r.first;score=$score}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    if($i -gt 0 -and $score -gt $best){
        $parent=$p;$best=$score;$duration=$boost
        $period=$swing;$fireAt=$launch
        if($Manage){Copy-Item "runs/$series/hud.csv" "$batch/best-hud.csv"}
        $duration|Set-Content "$batch/boost.txt" -Encoding ASCII
        $policy|Set-Content "$batch/best.txt" -Encoding ASCII
        Copy-Item "runs/$series/pilot.csv" "$batch/best.csv"
        Copy-Item "runs/$series/end.png" "$batch/best.png"
    }
}
