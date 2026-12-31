param([Parameter(Mandatory)][string]$Folder,[int]$Train=8,[int]$Tests=12)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$rows=@(Import-Csv "$root\contacts.csv")
$games=@(Import-Csv "$root\scores.csv")
if ($rows.Count -ne 5*$Train+2*$Tests -or (Get-Item "$root\contact.bin").Length -ne 192) {throw 'Incomplete contact batch'}
$groups=@($rows|Group-Object Seed)
if ($groups.Count -ne $Train+$Tests) {throw 'Invalid split'}
$pairs=for ($i=0;$i -lt $groups.Count;$i++){
    $g=$groups[$i].Group
    foreach ($key in 'Time','X','Y','VX','VY','Paddle','Target','Bricks','Reserves','Layout'){
        if (@($g | ForEach-Object {$_.$key} | Sort-Object -Unique).Count -ne 1) {throw "Decision mismatch in $key"}
    }
    foreach ($row in $g){
        $id=[int]$row.Episode
        $result=$games[$id-1]
        $shot=Import-Csv "$root\$id-shots.csv" | Select-Object -First 1
        $frames=Import-Csv "$root\$id-tracking.csv"
        $start=$frames[0]
        if ($frames.Count -ne [int]$result.Updates -or ($frames | Measure-Object reward -Sum).Sum -ne [int]$row.Reward) {throw "Reward mismatch $id"}
        if ($shot.ms -ne '0' -or $shot.offset -ne $row.Offset -or $shot.layout -ne $row.Layout -or
            $result.Reward -ne $row.Reward -or $result.Seed -ne $row.Seed -or $start.reward -ne '0' -or
            $start.x -ne $row.X -or $start.y -ne $row.Y -or $start.paddle -ne $row.Paddle -or $start.target -ne $row.Target) {throw "Invalid branch $id"}
    }
    if ($i -lt $Train){
        if (($g.Offset | ForEach-Object {[int]$_} | Sort-Object) -join ',' -ne '-15,-5,0,5,15' -or @($g|Where-Object Phase -ne train).Count) {throw 'Missing training action'}
        continue
    }
    $a=$g | Where-Object Phase -eq reference
    $b=$g | Where-Object Phase -eq candidate
    if (!$a -or !$b -or $g.Count -ne 2 -or (($a.Offset -eq $b.Offset) -ne ($a.Episode -eq $b.Episode))) {throw 'Invalid test pair'}
    [pscustomobject]@{
        Seed=$a.Seed; OldOffset=$a.Offset; NewOffset=$b.Offset
        Old=[int]$a.Reward; New=[int]$b.Reward; Delta=[int]$b.Reward-[int]$a.Reward
        OldLost=$games[([int]$a.Episode-1)].Lost; NewLost=$games[([int]$b.Episode-1)].Lost
    }
}
$pairs | Export-Csv "$root\paired.csv" -NoTypeInformation -Encoding UTF8
$pairs | Format-Table
foreach ($key in 'Old','New','OldLost','NewLost') { $pairs | Measure-Object $key -Sum | Select-Object Property,Sum }
