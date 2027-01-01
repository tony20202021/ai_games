param([Parameter(Mandatory)][string]$Manifest,[Parameter(Mandatory)][string]$OutputFile)
# Combine different targets for the same saved game into one training series.
$ErrorActionPreference='Stop'
$root=Split-Path (Resolve-Path -LiteralPath $Manifest).Path
$jobs=@(Import-Csv -LiteralPath $Manifest)
$groups=@($jobs|Group-Object snapshot)
if(!$groups.Count){throw 'Empty sweep manifest'}
$seen=@{}
$expected=$null
$rows=foreach($g in $groups){
    $targets=@($g.Group.target|Sort-Object -Unique)
    if(!$g.Name -or $g.Count -ne $targets.Count){throw 'Expected one sweep per target and snapshot'}
    if($null -eq $expected){$expected=$targets -join ','}
    if($expected -ne ($targets -join ',')){throw 'Missing target in snapshot'}
    foreach($job in $g.Group){
        if($job.series -notmatch '^[A-Za-z0-9_-]+$' -or $seen.ContainsKey($job.series)){throw 'Invalid or duplicate series'}
        $seen[$job.series]=$true
        $data=@(Import-Csv -LiteralPath (Join-Path $root "$($job.series)-moves.csv"))
        if(!$data.Count){throw 'Empty sweep'}
        foreach($row in $data){
            if($row.series -ne $job.series -or $row.target -ne $job.target){throw 'Wrong target or source'}
            $row.series=$g.Name
            $row
        }
    }
}
$rows|Export-Csv -LiteralPath $OutputFile -NoTypeInformation -Encoding ASCII
