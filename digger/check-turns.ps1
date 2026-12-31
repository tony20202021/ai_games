param([Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
# Estimate the actual column only after the player moved up by half a cell.
$report=foreach($entry in Import-Csv $Data){
    $series=$entry.series
    $trial=[int]$entry.trial
    if($series -notmatch '^[a-zA-Z0-9_-]+$' -or $entry.sweep -ne '1'){throw 'Expected sweep search data'}
    $expected=20+20*[int]$entry.column
    $command=-1;$actual=-1;$cross=-1
    foreach($line in [IO.File]::ReadLines("$PSScriptRoot/runs/$series/trial-$trial.csv")){
        $a=$line.Split(',')
        if($a[0] -eq 'frame'){continue}
        if([int]$a[14] -gt 0){break}
        if($a[10] -eq 'unseen'){continue}
        if($a[10] -eq 'route_2'){$cross=[int]$a[2]}
        if($a[10] -ne 'route_3'){continue}
        if($command -lt 0){$command=[int]$a[1];$cross=[int]$a[2]}
        if([int]$a[2] -le $cross-9){$actual=[int]$a[1];break}
    }
    $status=if($actual -lt 0){'unknown'}elseif([Math]::Abs($actual-$expected) -lt 10){'hit'}elseif($actual -gt $expected){'right'}else{'left'}
    [pscustomobject]@{series=$series;trial=$trial;expected=$expected;commandX=$command;actualX=$actual;status=$status;cleared=[int]([int]$entry.next -gt 0 -and [int]$entry.beforeRespawns -eq 0)}
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object status|ForEach-Object {[pscustomobject]@{status=$_.Name;attempts=$_.Count;cleared=($_.Group|Measure-Object cleared -Sum).Sum}}
