function Measure-PolicyResults($Name,$Scores) {
    $values=@($Scores | ForEach-Object {[double]$_.Reward} | Sort-Object)
    if ($values.Count -lt 3) {throw 'At least three evaluation games required'}
    $middle=[int][Math]::Floor($values.Count/2)
    $median=($values[$middle]+$values[$values.Count-1-$middle])/2
    [pscustomobject]@{
        Name=$Name
        Games=$values.Count
        Mean=[Math]::Round(($values | Measure-Object -Average).Average,3)
        Median=$median
        Lost=($Scores | Measure-Object Lost -Sum).Sum
        Bricks=($Scores | Measure-Object Removed -Sum).Sum
        BestRound=($Scores | Measure-Object Round -Maximum).Maximum
    }
}
function Select-PolicyWinner($Rankings) {
    $base=@($Rankings | Where-Object Name -eq 'baseline')
    if ($base.Count -ne 1) {throw 'Expected one baseline'}
    $winner=$base[0]
    foreach ($row in $Rankings) {
        if ($row.Games -ne $base[0].Games) {throw 'Incomplete evaluation'}
        if ($row.Mean -gt $winner.Mean -and $row.Median -gt $base[0].Median -and $row.Lost -le $base[0].Lost) {
            $winner=$row
        }
    }
    $winner
}
