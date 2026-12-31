param([Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
$samples=Import-Csv $Data
$pairs=foreach($group in $samples|Group-Object episode){
    $rows=@($group.Group|Sort-Object direction)
    if($rows.Count -ne 2){continue}
    $r=$rows[0];$l=$rows[1]
    if($r.direction -ne '0' -or $l.direction -ne '2' -or $r.split -ne $l.split -or ([int]$r.chosen+[int]$l.chosen) -ne 1){throw 'Invalid pair'}
    $diff=foreach($key in 'forward','gem','tunnel','nextBag','ahead','danger'){[int]$r.$key-[int]$l.$key}
    [pscustomobject]@{name=$group.Name;rows=$rows;split=$r.split;delta=$diff;baseline=[int]$l.chosen}
}
$train=@($pairs|Where-Object split -eq training)
if(!$train.Count -or $train.Count -eq $pairs.Count){throw 'Need both training and validation pairs'}
function Select-ExitIndex($pair,$weights){
    $v=0
    for($i=0;$i -lt 6;$i++){$v+=$weights[$i]*$pair.delta[$i]}
    if($v -ge 0){return 0}
    return 1
}
$rank=foreach($f in 0,15,30){foreach($g in 0,20,45){foreach($t in -15,0,15,45,85){foreach($b in 0,-50,-120){foreach($a in 0,-1,-3){
    $weights=@($f,$g,$t,$b,$a,-3)
    $loss=0;$gain=0
    foreach($p in $train){
        $index=Select-ExitIndex $p $weights
        $loss+=[int]$p.rows[$index].deaths
        $gain+=[int]$p.rows[$index].gain
    }
    [pscustomobject]@{weights=$weights -join ',';deaths=$loss;gain=$gain;distance=[Math]::Abs($f-30)+[Math]::Abs($g-20)+[Math]::Abs($t-85)-$b-$a}
}}}}}
$sorted=@($rank|Sort-Object deaths,@{Expression='gain';Descending=$true},distance,weights)
$sorted|Export-Csv "$root\rank.csv" -NoTypeInformation -Encoding ASCII
$best=$sorted[0].weights
$best|Set-Content "$root\exit.plan" -Encoding ASCII
$weights=[int[]]$best.Split(',')
$report=foreach($p in $pairs){
    $index=Select-ExitIndex $p $weights
    $current=$p.rows[$p.baseline];$new=$p.rows[$index]
    [pscustomobject]@{split=$p.split;episode=$p.name;original=$current.direction;selected=$new.direction;before=$current.deaths;after=$new.deaths;oldGain=$current.gain;newGain=$new.gain;leftDeaths=$p.rows[1].deaths;rightDeaths=$p.rows[0].deaths;leftGain=$p.rows[1].gain;rightGain=$p.rows[0].gain}
}
$report|Export-Csv "$root\choices.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
