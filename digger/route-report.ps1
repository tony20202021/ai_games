param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
. "$PSScriptRoot/route-start.ps1"
$report=foreach($game in Import-Csv "$root\comparison.csv"){
    $name="$($game.start)-$($game.variant)"
    $first=-1;$active=0;$tries=0;$few=0;$base=-1;$finished=-1;$minimum=150
    $origin=-1;$prev=0;$targets=@();$openings=@()
    foreach($line in [IO.File]::ReadLines("$root\$name\play.csv")){
        $a=$line.Split(',')
        if($a[0] -eq 'frame'){continue}
        $t=[int]$a[0]
        if($base -lt 0 -and [int]$a[13] -ge 0){$base=[int]$a[13]}
        if($a[1] -eq '-1'){continue}
        $g=[int]$a[3]
        if($origin -lt 0){$origin=$g}
        if($finished -lt 0 -and $t-$prev -ge 30 -and $g -gt $minimum+8 -and [Math]::Abs([int]$a[1]-160) -le 6 -and [Math]::Abs([int]$a[2]-187) -le 5){$finished=$t}
        if($finished -lt 0 -and $g -gt 0){$minimum=[Math]::Min($minimum,$g)}
        $previousVisible=$prev;$prev=$t
        if($a[10] -notlike 'route_*'){continue}
        if(Test-DiggerRouteStart $a $previousVisible){
            if($first -lt 0){$first=$t}
            $tries++
            if($g -eq 2){$few++}
            $targets+=$a[5]
            $openings+='RULD'.Substring([int]$a[6],1)
        }
        $active++
    }
    [pscustomobject]@{run=$name;initial=$origin;startPoints=$base;gain=[int]$game.points-$base;firstRoute=$first;attempts=$tries;twoGems=$few;decisions=$active;nextBoard=$finished;minPositive=$minimum;targets=$targets -join '/';openings=$openings -join '/'}
}
$report|Export-Csv "$root\route-report.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
