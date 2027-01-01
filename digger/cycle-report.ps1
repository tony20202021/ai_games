param([Parameter(Mandatory)][string[]]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
# Consecutive spawns with the same small gem count can be a stall.
# Require repeated targets and opening directions to flag a two-cycle.
$events=foreach($name in $Runs){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $path="$PSScriptRoot/runs/$name"
    foreach($game in Import-Csv "$path/comparison.csv"){
        $run="$($game.start)-$($game.variant)"
        if($run -notmatch '^\d+-(candidate|rules)$'){throw "Unexpected game $run"}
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
            $period=0
            if($history.Count -ge 2 -and $history[-1].key -eq $key -and $history[-2].key -eq $key){$period=1}
            elseif($history.Count -ge 3 -and $history[-2].key -eq $key -and $history[-1].key -eq $history[-3].key){$period=2}
            $e=[pscustomobject]@{series=$name;run=$run;frame=$t;gems=$a[3];key=$key;attempt=$history.Count+1;period=$period;penalties=$a[15];reason=$a[10]}
            $history+=$e
            $e
        }
    }
}
if(!$events){throw 'No spawns'}
$events|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$events|Where-Object period -ge 1|Group-Object series,period|Select-Object Count,Name
