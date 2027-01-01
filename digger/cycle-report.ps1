param([Parameter(Mandatory)][string[]]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
# Consecutive spawns with the same small gem count can be a stall.
# Goals and initial directions can have different periods. Count complete
# repetitions separately and retain the shortest period for each window.
function Get-OpeningPeriod([string[]]$Values){
    for($p=1;$p -le 6 -and 2*$p -le $Values.Count;$p++){
        if($p -eq 1 -and ($Values.Count -lt 3 -or $Values[-1] -ne $Values[-3])){continue}
        $same=$true
        for($j=1;$j -le $p;$j++){
            if($Values[-$j] -ne $Values[-($p+$j)]){$same=$false;break}
        }
        if($same){return $p}
    }
    return 0
}
$events=foreach($name in $Runs){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $path="$PSScriptRoot/runs/$name"
    foreach($game in Import-Csv "$path/comparison.csv"){
        $run="$($game.start)-$($game.variant)"
        if($run -notmatch '^\d+-(candidate|rules|watch)$'){throw "Unexpected game $run"}
        $last=-99;$history=@()
        foreach($line in [IO.File]::ReadLines("$path/$run/play.csv")){
            if($line.StartsWith('frame,')){continue}
            $a=$line.Split(',')
            if([int]$a[1] -lt 0){continue}
            $t=[int]$a[0];$gap=$t-$last;$last=$t
            if($gap -lt 33 -or [Math]::Abs([int]$a[1]-160) -gt 6 -or [Math]::Abs([int]$a[2]-187) -gt 5){continue}
            if($a[8] -ne 'Emerald' -or [int]$a[3] -gt 5 -or [int]$a[3] -lt 1){$history=@();continue}
            if($history.Count -and $a[3] -ne $history[-1].gems){$history=@()}
            $key="$($a[5])$([string]'RULD'[[int]$a[6]])"
            $keys=@($history|ForEach-Object {$_.key})+@($key)
            $goalPeriod=Get-OpeningPeriod @($keys|ForEach-Object {$_.Substring(0,$_.Length-1)})
            $directionPeriod=Get-OpeningPeriod @($keys|ForEach-Object {$_.Substring($_.Length-1)})
            $period=Get-OpeningPeriod $keys


            $e=[pscustomobject]@{series=$name;run=$run;frame=$t;gems=$a[3];key=$key;attempt=$history.Count+1;period=$period;goalPeriod=$goalPeriod;directionPeriod=$directionPeriod;penalties=$a[15];reason=$a[10]}
            $history+=$e
            $e
        }
    }
}
if(!$events){throw 'No spawns'}
$events|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$events|Where-Object period -ge 1|Group-Object series,period|Select-Object Count,Name
