# Find candidate mid-air rebounds using positions rather than filtered velocities.
param([string]$Path="$PSScriptRoot\..\tracking.csv")
$ErrorActionPreference='Stop'
$rows=@(Import-Csv $Path)
for ($i=2;$i -lt $rows.Count-2;$i++) {
    $b=$rows[$i]
    $y=[int]$b.y
    $x=[int]$b.x
    $bottom=switch ($b.round) {'1' {180} '2' {244} default {280}}
    if ($y -lt $bottom -or $y -gt 312 -or $x -lt 112 -or $x -gt 400) {continue}
    $a=$rows[$i-2]; $c=$rows[$i+2]
    if ([int]$c.ms-[int]$a.ms -gt 280) {continue}
    $ok=$true
    for ($j=$i-2;$j -le $i+2;$j++) {
        $r=$rows[$j]
        if ($r.balls -ne '1' -or [int]$r.y -lt $bottom -or [int]$r.y -gt 318 -or
            [int]$r.x -lt 100 -or [int]$r.x -gt 410 -or $r.round -ne $b.round) {$ok=$false;break}
    }
    if (!$ok) {continue}
    $dx1=$x-[int]$a.x; $dy1=$y-[int]$a.y
    $dx2=[int]$c.x-$x; $dy2=[int]$c.y-$y
    $length=[Math]::Sqrt(($dx1*$dx1+$dy1*$dy1)*($dx2*$dx2+$dy2*$dy2))
    if ($length -gt 80 -and ($dx1*$dx2+$dy1*$dy2)/$length -lt 0.4) {
        [pscustomobject]@{ms=$b.ms;Round=$b.round;X=$x;Y=$y;Before="$dx1,$dy1";After="$dx2,$dy2"}
    }
}
