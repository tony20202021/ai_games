param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$rooms='cheese','bird','shelf','fishbowl','aquarium','dogs','hearts','room'
$results=foreach($run in $Runs.Split(',')){
    if($run -notmatch '^[A-Za-z0-9_-]+$'){throw 'Use local run names only'}
    $path=Join-Path $PSScriptRoot "runs\$run"
    if(!(Test-Path -LiteralPath "$path\end.png")){throw "Not a finished run: $run"}
    $row=[ordered]@{run=$run;frames=0;entries=0;tally=0;bonus=0;title_frames=0}
    foreach($name in $rooms){$row[$name]=0}
    $seen='';$last='';$streak=0;$prev=0;$priorScene=''
    foreach($line in [IO.File]::ReadLines("$path\play.csv")){
        if($line.StartsWith('frame,')){continue}
        $fields=$line.Split(',')
        $frame=[int]$fields[0];$scene=$fields[1]
        if($priorScene -eq 'title'){$row.title_frames+=($frame-$prev)}
        $priorScene=$scene;$prev=$frame
        if($scene -eq $last){$streak++}else{$streak=1;$last=$scene}
        if($streak -ne 4 -or $scene -eq $seen){continue}
        if($scene -eq 'street' -or $scene -eq 'title'){$seen=$scene;continue}
        if($scene -eq 'tally' -or $scene -eq 'bonus'){$row[$scene]++;$seen=$scene;continue}
        if($scene -in $rooms){
            if($seen -notin $rooms){$row.entries++}
            $row[$scene]++
            $seen=$scene
        }
    }
    $row.frames=$prev
    [PSCustomObject]$row
}
$results|Export-Csv -LiteralPath $OutputFile -NoTypeInformation -Encoding ASCII
foreach($field in 'frames','entries','tally','bonus','title_frames'){"$field $(($results|Measure-Object $field -Sum).Sum)"}
