param([Parameter(Mandatory)][string]$Folder,[switch]$Search)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
# Measure the first upward turn after the horizontal crossing.
# The planned lane is known for a search trial. For ordinary games this
# report is only valid for routes whose lane equals the target column.
$inputs=if($Search){
    foreach($row in Import-Csv "$root/lanes.csv"){
        [pscustomobject]@{name="trial-$($row.trial)";lane=[int]$row.column;target=[int]$row.target;file="$root/trial-$($row.trial).csv"}
    }
}else{
    foreach($row in Import-Csv "$root/comparison.csv"){
        $name="$($row.start)-$($row.variant)"
        [pscustomobject]@{name=$name;lane=-1;target=-1;file="$root/$name/play.csv"}
    }
}
$rows=foreach($inputRow in $inputs){
    $previous=$null
    $first=$null
    $actual=$null
    foreach($line in [IO.File]::ReadLines($inputRow.file)){
        $a=$line.Split(',')
        if($a[0] -eq 'frame' -or [int]$a[1] -lt 0){continue}
        if(!$first){
            if($a[10] -eq 'route_2'){$previous=$a;continue}
            if(!$previous){continue}
            if($a[10] -ne 'route_3' -or $a[14] -ne $previous[14]){break}
            $first=$a
            continue
        }
        if([int]$a[0]-[int]$first[0] -gt 36 -or $a[14] -ne $first[14]){break}
        if([int]$a[2] -le [int]$first[2]-7){$actual=[int]$a[1];break}
    }
    if(!$first){continue}
    $lane=if($Search){$inputRow.lane}else{[int]$first[5]%15}
    $x=20+20*$lane
    $errorX=if($null -ne $actual){$actual-$x}
    $status=if($null -eq $actual){'unseen'}elseif([Math]::Abs($errorX) -le 6){'on'}else{'off'}
    [pscustomobject]@{run=$inputRow.name;frame=$first[0];goal=$first[5];lane=$lane;priorX=$previous[1];turnX=$first[1];delta=[int]$first[1]-$x;actualX=$actual;errorX=$errorX;status=$status}
}
if(!$rows){throw 'No recorded route turns'}
$rows|Export-Csv "$root/columns.csv" -NoTypeInformation -Encoding ASCII
$rows|Group-Object status|Select-Object Count,Name
