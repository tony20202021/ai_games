param([switch]$PlannerBaseline,[switch]$Motion,[Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$mode=$null
$rows=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use local run names'}
    $path="$PSScriptRoot\runs\$name"
    if(!(Test-Path "$path\play-end.png")){throw "Not a finished run $name"}
    foreach($d in Get-ChildItem $path -Directory|Sort-Object Name){
        if(!(Test-Path "$($d.FullName)\case.csv")){continue}
        $marker="$($d.FullName)\continuation.txt"
        $duration=if(Test-Path $marker){[int](Get-Content $marker)}else{120}
        if($null -ne $mode -and $duration -ne $mode){throw "Different action durations in the same training set"}
        $mode=$duration
        $origin=Import-Csv "$($d.FullName)\case.csv"
        $results=@(Import-Csv "$($d.FullName)\branches.csv")
        $features=@(Import-Csv "$($d.FullName)\features.csv")
        if($features.Count -ne 4 -or $results.Count -ne 10){throw "Incomplete case $d"}
        if($PlannerBaseline -and $origin.type -eq "advice"){
            # The logged direction already includes the neural intervention.
            $audit=Import-Csv "$($d.FullName)/advice.csv"
            $prior=@($audit|Where-Object prior -eq 1)
            $chosen=@($audit|Where-Object selected -eq 1)
            if($prior.Count -ne 1 -or $chosen.Count -ne 1 -or $chosen[0].action -ne 'RULD'[[int]$origin.direction]){
                throw "Invalid advice $d"
            }
            foreach($f in $features){$f.selected=[int]($f.direction -eq $prior[0].action)}
        }
        if($Motion){$predictions=Import-Csv "$($d.FullName)\forecast.csv"}
        foreach($f in $features){
            $attempts=@($results|Where-Object {$_.action -eq $f.direction -and $_.fire -eq '0'})
            if($attempts.Count -ne 2 -or $attempts[0].repeat -eq $attempts[1].repeat){throw "Incomplete direction $d"}
            $row=[ordered]@{run=$name;frame=$origin.frame;type=$origin.type}
            foreach($prop in $f.PSObject.Properties){$row.Add($prop.Name,$prop.Value)}
            $row.deaths=($attempts|Measure-Object -Property grave -Sum).Sum
            $row.points=($attempts|Measure-Object -Property gain -Sum).Sum
            if($Motion){
                $pred=@($predictions|Where-Object action -eq $f.direction)
                if($pred.Count -ne 1){throw "Missing forecast $d"}
                $row.staticDistance=$pred[0].staticDistance
                $row.projectedDistance=$pred[0].projectedDistance
            }
            [pscustomobject]$row
        }
    }
}
if(!$rows){throw "No cases"}
$rows|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$rows|Where-Object selected -eq '1'|Group-Object type|ForEach-Object {
    "$($_.Name) cases=$($_.Count) deaths=$(($_.Group|Measure-Object deaths -Sum).Sum) points=$(($_.Group|Measure-Object points -Sum).Sum)"
}
