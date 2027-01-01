param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='fifth',[int]$Rounds=0,[int]$Attempts=24)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
$trial="$Name-test"
$path=(New-Item -ItemType Directory "runs/$trial").FullName
$record=-1
$bestBranch=-1;$recordBranch=-1
$base='results/sections'
for($i=0;!$Rounds -or $i -lt $Rounds;$i++){
    if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){break}
    foreach($out in 'result.csv','search.csv','winner.csv','chart.csv'){
        if(Test-Path "$path/$out"){Remove-Item -LiteralPath "$path/$out"}
    }
    $delay=@(45,45,0,63,21,94,45)[$i%7]
    $search=($i%2 -eq 1)
    $plan=if($i%6 -eq 4){'pair33'}else{'pair7'}
    $options=@('-Map','routes/level1.csv','-Delay',$delay,'-SectionPlan',"$base/$plan.csv",'-LinkPlan',"$base/link.csv",'-Series',$trial,'-Frames',12200,'-Policy','320,320,200,320,320,320,320,3,80','-Quiet')
    $variant='base'
    if($search){
        $options+=@('-Section','beyond','-Attempts',$Attempts,'-Seed',(500+$i))
        if(Test-Path runs/atlas/map.csv){$options+=@('-PracticeMap','runs/atlas/map.csv')}
    }elseif($bestBranch -ge 0 -and $i%6){
        $variant="branch-$bestBranch"
        $options+=@('-BeyondPlan',"$batch/$variant.csv")
    }
    $ErrorActionPreference='Continue'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 @options 2> "$batch/last.log"
    $ErrorActionPreference='Stop'
    if(Test-Path "$path/search.csv"){
        $all=@(Import-Csv "$path/search.csv")
        if($all.Count -ne $Attempts){throw "Incomplete checkpoint study $i"}
        $r=Import-Csv "$path/winner.csv"
        $initial=[int]$r.reserve
        $kind='checkpoint'
        $count=$all.Count
        $elapsed=[int]$r.elapsed
        $mask=$r.mask
        $stage=2
        if($initial -gt 0 -and [int]$r.score -gt $recordBranch -and [int]$r.trial -gt 0){
            $bestBranch=$i;$recordBranch=[int]$r.score
            Copy-Item "$path/winner.csv" "$batch/branch-$i.csv"
            Copy-Item "$path/search.csv" "$batch/study-$i.csv"
        }
    }else{
        if(!(Test-Path "$path/result.csv")){throw "Missing run $i"}
        $r=Import-Csv "$path/result.csv"
        $stage=$r.stage;$mask=$r.mask
        $kind='full';$count=1
        $data=Import-Csv "$path/chart.csv"
        $pickup=$data|Where-Object {$_.level -eq $stage -and $_.mask -eq $mask -and $_.event -like '*pickup*'}|Select-Object -First 1
        $initial=[int]$pickup.life
        $end=$data|Where-Object {$_.event -eq 'loss' -and [int]$_.t -gt [int]$pickup.t}|Select-Object -First 1
        $elapsed=if($end -and $pickup){[int]$end.t-[int]$pickup.t}else{0}
        $score=100000*[int]$r.total+10000*$initial+$elapsed
        if($score -gt $record){
            $record=$score
            $dest=New-Item -ItemType Directory "$batch/full-$i"
            Copy-Item "$path/result.csv","$path/pilot.csv","$path/chart.csv","$path/hud.csv" -Destination $dest.FullName
        }
    }
    [pscustomobject]@{trial=$i;kind=$kind;plan=$plan;variant=$variant;delay=$delay;stage=$stage;mask=$mask;reserve=$initial;elapsed=$elapsed;attempts=$count}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
}
