param([Parameter(Mandatory)][string[]]$Runs,[Parameter(Mandatory)][string]$OutputFile,[switch]$Flank)
$ErrorActionPreference='Stop'
$kind=if($Flank){'flank'}else{'descent'}
$rows=foreach($name in $Runs){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $path=Get-Item -LiteralPath "$PSScriptRoot/runs/$name"
    foreach($dir in Get-ChildItem -LiteralPath $path.FullName -Directory -Filter "$kind-*"){
        $c=Import-Csv "$($dir.FullName)/case.csv"
        $data=@(Import-Csv "$($dir.FullName)/branches.csv")
        if($data.Count -ne 10 -or $c.type -ne $kind){throw "Check case $dir"}
        foreach($row in $data){
            $move=[string]'RULD'[[int]$c.motion]
            $aim=[string]'RULD'[[int]$c.direction]
            if($Flank){
                $role=if($row.fire -eq '1'){'fire'}elseif($row.action -eq $move){'straight'}
                    elseif($row.action -eq $aim){'turn'}elseif($row.action -eq [string]'RULD'[([int]$c.motion+2)%4]){'reverse'}else{'away'}

            }
            $record=[pscustomobject]@{
                run=$name;start=$c.frame;x=$c.x;y=$c.y;points=$c.points;gems=$c.gems;planned=[string]'RULD'[[int]$c.direction]
                repeat=$row.repeat;order=$row.order;action=$row.action;fire=$row.fire
                gain=$row.gain;removed=$row.gems_removed;grave=$row.grave;first=$row.first_grave
            }
            if($Flank){$record|Add-Member -NotePropertyName role -NotePropertyValue $role;$record|Add-Member -NotePropertyName motion -NotePropertyValue $move}
            $record
        }
    }
}
if(!$rows){throw 'No $kind cases'}
$rows|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$groups=if($Flank){$rows|Group-Object role}else{$rows|Group-Object action,fire}
$groups|ForEach-Object {
    [pscustomobject]@{choice=$_.Name;trials=$_.Count;deaths=($_.Group|Measure-Object grave -Sum).Sum;gain=($_.Group|Measure-Object gain -Sum).Sum}
}
