param([Parameter(Mandatory)][string[]]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$rows=foreach($name in $Runs){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $path=Get-Item -LiteralPath "$PSScriptRoot/runs/$name"
    foreach($dir in Get-ChildItem -LiteralPath $path.FullName -Directory -Filter 'descent-*'){
        $c=Import-Csv "$($dir.FullName)/case.csv"
        $data=@(Import-Csv "$($dir.FullName)/branches.csv")
        if($data.Count -ne 10 -or $c.type -ne 'descent'){throw "Check case $dir"}
        foreach($row in $data){
            [pscustomobject]@{
                run=$name;start=$c.frame;x=$c.x;y=$c.y;points=$c.points;gems=$c.gems;planned=[string]'RULD'[[int]$c.direction]
                repeat=$row.repeat;order=$row.order;action=$row.action;fire=$row.fire
                gain=$row.gain;removed=$row.gems_removed;grave=$row.grave;first=$row.first_grave
            }
        }
    }
}
if(!$rows){throw 'No descent cases'}
$rows|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$rows|Group-Object action,fire|ForEach-Object {
    [pscustomobject]@{choice=$_.Name;trials=$_.Count;deaths=($_.Group|Measure-Object grave -Sum).Sum;gain=($_.Group|Measure-Object gain -Sum).Sum}
}
