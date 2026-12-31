param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$report=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use local run names'}
    $path="$PSScriptRoot\runs\$name"
    if(!(Test-Path "$path\play-end.png")){throw "Not finished: $name"}
    foreach($d in Get-ChildItem "$path\advice-*" -Directory){
        $case=Import-Csv "$d\case.csv"
        $data=Import-Csv "$d\advice.csv"
        $results=Import-Csv "$d\branches.csv"
        $old=@($data|Where-Object prior -eq '1')
        $new=@($data|Where-Object selected -eq '1')
        if($old.Count -ne 1 -or $new.Count -ne 1 -or $old[0].action -eq $new[0].action){throw "Missing advice $d"}
        if($case.fire -ne '0' -or 'RULD'.Substring([int]$case.direction,1) -ne $new[0].action){throw 'Unexpected action'}
        $moves=foreach($option in $old[0],$new[0]){
            $rows=@($results|Where-Object {$_.action -eq $option.action -and $_.fire -eq '0'})
            if($rows.Count -ne 2 -or $rows[0].repeat -eq $rows[1].repeat){throw "Missing repeats in $d"}
            [pscustomobject]@{action=$option.action;score=[double]$option.utility;deaths=($rows|Measure-Object grave -Sum).Sum;gain=($rows|Measure-Object gain -Sum).Sum}
        }
        $a=$moves[0];$b=$moves[1]
        [pscustomobject]@{run=$name;frame=$case.frame;aim=$case.aim;x=$case.x;y=$case.y;gems=$case.gems;prior=$a.action;chosen=$b.action;
            margin=($b.score-$a.score).ToString('F4',[Globalization.CultureInfo]::InvariantCulture);
            priorDeaths=$a.deaths;deaths=$b.deaths;priorGain=$a.gain;gain=$b.gain}
    }
}
if(!$report){throw 'No recorded advice'}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object aim|ForEach-Object {
    [pscustomobject]@{aim=$_.Name;cases=$_.Count;before=($_.Group|Measure-Object priorDeaths -Sum).Sum;after=($_.Group|Measure-Object deaths -Sum).Sum;oldGain=($_.Group|Measure-Object priorGain -Sum).Sum;gain=($_.Group|Measure-Object gain -Sum).Sum}
}|Format-Table -AutoSize
