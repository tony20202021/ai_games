param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
$seen=@{}
$traces=New-Object 'System.Collections.Generic.List[object]'
$choices=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run'}
    $path="$PSScriptRoot\runs\$name"
    if(!(Test-Path "$path\play-end.png")){throw "Not finished: $name"}
    foreach($dir in Get-ChildItem "$path\crowd-*" -Directory){
        $case=Import-Csv "$dir\case.csv"
        $id=(Get-FileHash "$dir\fork.png").Hash
        if($seen.ContainsKey($id)){continue}
        $seen[$id]=$true
        $episode="$name-$($case.frame)"
        foreach($track in Import-Csv "$dir\tracks.csv"){
            $traces.Add(($track|Add-Member -NotePropertyName episode -NotePropertyValue $episode -PassThru))
        }
        $actions=Import-Csv "$dir\branches.csv"
        foreach($row in Import-Csv "$dir\forecast.csv"){
            $samples=@($actions|Where-Object {$_.action -eq $row.action -and $_.fire -eq '0'})
            if($samples.Count -ne 2 -or $samples[0].repeat -eq $samples[1].repeat){throw 'Missing repeat'}
            $deaths=($samples|Measure-Object grave -Sum).Sum
            $early=@($samples|Where-Object {[int]$_.first_grave -ge 0 -and [int]$_.first_grave -le 90}).Count
            [pscustomobject]@{episode=$episode;x=$case.x;y=$case.y;motion=$case.motion;aim=$case.aim;action=$row.action;selected=$samples[0].logged_direction;fire=$case.fire;static=[int]$row.staticDistance;projected=[int]$row.projectedDistance;early=$early;deaths=$deaths;gain=($samples|Measure-Object gain -Sum).Sum}
        }
    }
}
$choices|Export-Csv "$root\observations.csv" -NoTypeInformation -Encoding ASCII
$traces|Export-Csv "$root\tracks.csv" -NoTypeInformation -Encoding ASCII
$report=foreach($group in $choices|Group-Object episode){
    $valid=@($group.Group|Where-Object {$_.static -ge 0})
    if($valid.Count -lt 2){continue}
    $base=$valid|Sort-Object static,selected,action -Descending|Select-Object -First 1
    $forecast=$valid|Sort-Object projected,selected,action -Descending|Select-Object -First 1
    $pairs=0;$s=0;$p=0
    foreach($a in $valid){foreach($b in $valid){
        if($a.deaths -ge $b.deaths){continue}
        $pairs++
        $s+=[Math]::Sign($a.static-$b.static)
        $p+=[Math]::Sign($a.projected-$b.projected)
    }}
    [pscustomobject]@{episode=$group.Name;static=$base.action;forecast=$forecast.action;before=$base.deaths;after=$forecast.deaths;earlyBefore=$base.early;earlyAfter=$forecast.early;oldGain=$base.gain;newGain=$forecast.gain;pairs=$pairs;staticMargin=$s;forecastMargin=$p}
}
$report|Export-Csv "$root\report.csv" -NoTypeInformation -Encoding ASCII
$report|Measure-Object -Property before,after,earlyBefore,earlyAfter,oldGain,newGain,pairs,staticMargin,forecastMargin -Sum|Select-Object Count,Property,Sum
