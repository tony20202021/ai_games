param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$scores=Import-Csv "$root/comparison.csv"
$stages=Import-Csv "$root/stages.csv"
$rows=foreach($pair in $scores|Group-Object start){
    $result=[ordered]@{start=$pair.Name;delay=$pair.Group[0].delay}
    foreach($variant in 'rules','candidate'){
        $one=@($pair.Group|Where-Object variant -eq $variant)
        if($one.Count -ne 1){throw "Missing or duplicate $variant in pair $($pair.Name)"}
        $run="$($pair.Name)-$variant"
        $boards=@($stages|Where-Object run -eq $run)
        if(!$boards.Count){throw "Missing stages for $run"}
        $data=@(Get-Content "$root/$run/play.csv" -TotalCount 6|ConvertFrom-Csv|Where-Object {[int]$_.points -ge 0})
        if(!$data.Count){throw "Unknown starting score for $run"}
        if($variant -eq 'rules'){
            $result.initial=[int]$data[0].points
            $result.gems=[int]$boards[0].initial
            $result.frames=[int]$one[0].frames
        }elseif($result.initial -ne [int]$data[0].points -or $result.gems -ne [int]$boards[0].initial -or $result.frames -ne [int]$one[0].frames){throw "Mismatched pair $run"}
        $result[$variant+'Gain']=[int]$one[0].points-$result.initial
        $result[$variant+'Deaths']=($boards|Measure-Object graves -Sum).Sum
        $result[$variant+'Clears']=($boards|Measure-Object cleared -Sum).Sum
    }
    [pscustomobject]$result
}
$rows|Export-Csv "$root/pairs.csv" -NoTypeInformation -Encoding ASCII
$rows|Measure-Object rulesGain,candidateGain,rulesDeaths,candidateDeaths,rulesClears,candidateClears -Sum|Select-Object Count,Property,Sum
