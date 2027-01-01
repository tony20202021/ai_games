param([Parameter(Mandatory)][string]$Names,[Parameter(Mandatory)][string]$OutFile,[int]$StartStage=2)
$ErrorActionPreference='Stop'
$rows=foreach($name in $Names.Split(',')){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $dir="$PSScriptRoot/runs/$name"
    if(!(Test-Path "$dir/end.png")){throw "Not finished: $name"}
    $stage=$StartStage
    if(!(Test-Path "$dir/board-$stage.gz")){throw 'Expected SaveBoards with a late starting field'}
    $started=$null;$bank=0;$river=0;$last=0;$mask=0
    foreach($r in Import-Csv "$dir/play.csv"){
        $lane=[int]$r.lane
        if($lane -eq 0 -and $r.key -eq 97){$started=$r.frame;$mask=[int]$r.homes;$bank=$river=$last=0}
        if($lane -eq 6){$bank=1;if($r.key -eq 97){$river=1}}
        if($lane -eq 11){$last=1}
        if($lane -eq -1){break}
        if($null -ne $started -and ($lane -eq -2 -or $lane -eq 12 -or ($lane -eq 0 -and [int]$r.homes -ne $mask))){
            [pscustomobject]@{run=$name;stage=$stage;frame=$started;end=$r.frame;mask=$mask;bank=$bank;river=$river;lastLog=$last;restored=[int]($lane -eq -2);home=[int]($lane -ne -2);clear=[int]($lane -eq 12)}
            $started=$null
            if($lane -eq 12){$stage++}
        }
    }
}
$rows|Export-Csv "$OutFile" -NoTypeInformation -Encoding ASCII
foreach($g in $rows|Group-Object run,stage){
    $s=($g.Group|Measure-Object bank,river,lastLog,restored,home,clear -Sum).Sum
    "$($g.Name) attempts=$($g.Count) bank,river,log,retry,home,clear=$s"
}
