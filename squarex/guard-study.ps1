param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Output,
    [ValidateRange(14,100000)][int]$Through=21,
    [ValidateRange(2,99999)][int]$Split=13,[string]$NetworkFolder,[string]$RankWeights,[switch]$AllActions
)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs"
$out=New-Item -ItemType Directory -Path $Output
if($Split -ge $Through){throw 'Need at least one held-out probe'}
if($NetworkFolder){
    $net=[RiskNet]::Load((Resolve-Path "$NetworkFolder\risk.txt").Path)
    $rank=$null
}else{
    $net=[RiskNet]::Load("$PSScriptRoot\results\cycle16\risk.txt")
    $rank=[TurnHistory]::Load("$PSScriptRoot\results\choices\ranked.txt")
}
if($RankWeights){$rank=[TurnHistory]::Load((Resolve-Path $RankWeights).Path)}
$all=foreach($i in 2..$Through){
    $rows=Import-Csv "$Folder\probe$i\probes.csv"
    foreach($group in ($rows|Group-Object turn)){
        $valid=@($group.Group|Where-Object {$AllActions -or $_.first -eq $_.expected})
        $played=$valid|Where-Object {$_.choice -eq $_.dir}
        if(!$played -or $valid.Count -lt 2){continue}
        foreach($row in $valid){
            $x=[double[]]::new(16)
            foreach($j in 0..15){$x[$j]=[double]::Parse($row."x$j",[cultureinfo]::InvariantCulture)}
            $p=$net.Predict($x)
            if($rank){$p=$rank.Predict($p,$x)}
            $row|Add-Member -NotePropertyName predicted -NotePropertyValue $p
        }
        $min=$played
        foreach($option in $valid){if($option.predicted -lt $min.predicted){$min=$option}}
        [pscustomobject]@{
            run=$i;level=$played.level;turn=$played.turn;choice=$played.dir;alternative=$min.dir
            original=[int]($played.result -eq 'loss');alternate=[int]($min.result -eq 'loss')
            gain=$played.predicted-$min.predicted;progress=[int]$min.green-[int]$played.green
        }
    }
}
$all|Export-Csv "$out\turns.csv" -NoTypeInformation -Encoding ASCII
function Measure-Guard($rows,$threshold,$split){
    $changed=0;$saved=0;$cost=0;$cells=0;$losses=0
    foreach($s in $rows){
        $losses+=$s.original
        if($s.gain -le $threshold){continue}
        $changed++;$cells+=$s.progress
        if($s.original -gt $s.alternate){$saved++}
        if($s.original -lt $s.alternate){$cost++}
    }
    [pscustomobject]@{
        split=$split;threshold=$threshold.ToString('F2',[cultureinfo]::InvariantCulture);junctions=$rows.Count
        changed=$changed;before=$losses;saved=$saved;cost=$cost;after=$losses-$saved+$cost;cells=$cells
    }
}
$train=@($all|Where-Object run -le $Split)
$test=@($all|Where-Object run -gt $Split)
if(!$train -or !$test){throw 'Missing decisions'}
# Favor a smaller number of interventions when survival and progress tie.
$fit=foreach($t in 0.0,0.05,0.1,0.2,0.3,0.4,0.5,1.0){Measure-Guard $train $t 'fit'}
$best=$fit|Sort-Object after,@{e='cells';Descending=$true},changed|Select-Object -First 1
$cut=[double]::Parse($best.threshold,[cultureinfo]::InvariantCulture)
$report=@($fit)+@(Measure-Guard $test 0.0 'always')+@(Measure-Guard $test $cut 'test')
$report|Export-Csv "$out\metrics.csv" -NoTypeInformation -Encoding ASCII
Get-Content "$out\metrics.csv"
