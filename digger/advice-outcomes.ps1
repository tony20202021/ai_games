param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$rows=foreach($name in $Runs.Split(',')|Sort-Object -Unique){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Expected local run name'}
    $path="$PSScriptRoot/runs/$name"
    if(!(Test-Path "$path/play-end.png")){throw "Not a finished run $name"}
    foreach($d in Get-ChildItem -LiteralPath $path -Directory -Filter 'advice-*'){
        $case=Import-Csv "$($d.FullName)/case.csv"
        $choices=Import-Csv "$($d.FullName)/advice.csv"
        $features=Import-Csv "$($d.FullName)/features.csv"
        $forecast=Import-Csv "$($d.FullName)/forecast.csv"
        $attempts=Import-Csv "$($d.FullName)/branches.csv"
        $before=($choices|Where-Object prior -eq 1).action
        $after=($choices|Where-Object selected -eq 1).action
        if(!$before -or !$after -or $before -eq $after -or $case.type -ne 'advice' -or
           (Get-Content "$($d.FullName)/continuation.txt") -ne 21){throw "Invalid choices $d"}
        $a=$features|Where-Object direction -eq $before
        $b=$features|Where-Object direction -eq $after
        $p=($forecast|Where-Object action -eq $before).projectedDistance
        $q=($forecast|Where-Object action -eq $after).projectedDistance
        if($null -eq $p -or $null -eq $q){throw "Missing motion features $d"}
        $stay=$a.forward -eq 1 -and $a.tunnel -eq 1 -and $b.tunnel -eq 0 -and [int]$p -ge 0 -and [int]$q -le [int]$p
        $results=[ordered]@{
            run=$name;frame=$case.frame;aim=$case.aim;prior=$before;advice=$after
            straight=$a.forward;fromTunnel=$a.tunnel;toTunnel=$b.tunnel;priorGap=$p;adviceGap=$q;stay=[int]$stay
        }
        foreach($key in 'prior','advice'){
            $action=$results[$key]
            $sample=@($attempts|Where-Object {$_.action -eq $action -and $_.fire -eq 0})
            if($sample.Count -ne 2 -or $sample[0].repeat -eq $sample[1].repeat){throw "Missing repeats $d"}
            $results[$key+'Deaths']=($sample|Measure-Object grave -Sum).Sum
            $results[$key+'Gain']=($sample|Measure-Object gain -Sum).Sum
        }
        [pscustomobject]$results
    }
}
if(!$rows){throw 'No interventions'}
$rows|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$rows|Measure-Object priorDeaths,adviceDeaths,priorGain,adviceGain,stay -Sum|Select-Object Count,Property,Sum
