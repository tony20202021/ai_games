param([Parameter(Mandatory)][string[]]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$events=foreach($name in $Runs){
    if($name -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    $path="$PSScriptRoot/runs/$name"
    foreach($game in Import-Csv "$path/comparison.csv"){
        $run="$($game.start)-$($game.variant)"
        if($run -notmatch '^\d+-(candidate|rules)$'){throw "Unexpected game $run"}
        $a=$b=$null
        foreach($line in [IO.File]::ReadLines("$path/$run/play.csv")){
            if($line.StartsWith('frame,')){continue}
            $c=$line.Split(',')
            if([int]$c[1] -lt 0){continue}
            if($a -and [int]$c[0]-[int]$a[0] -le 12){
                $out=[Math]::Abs([int]$a[1]-[int]$b[1])+[Math]::Abs([int]$a[2]-[int]$b[2])
                $back=[Math]::Abs([int]$c[1]-[int]$b[1])+[Math]::Abs([int]$c[2]-[int]$b[2])
                $skip=[Math]::Abs([int]$c[1]-[int]$a[1])+[Math]::Abs([int]$c[2]-[int]$a[2])
                if($out -ge 48 -and $back -ge 48 -and $skip -le 20){
                    [pscustomobject]@{
                        series=$name;run=$run;before=$a[0];frame=$b[0];after=$c[0]
                        x=$a[1];y=$a[2];jumpX=$b[1];jumpY=$b[2];endX=$c[1];endY=$c[2]
                        commandChanged=[int]($a[6] -ne $b[6] -or $b[7] -eq '1')
                        goalChanged=[int]($a[5] -ne $b[5]);reason=$b[10];fire=$b[7]
                    }
                }
            }
            $a=$b;$b=$c
        }
    }
}
if($events){
    $events|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
    $events|Group-Object series|ForEach-Object {
        [pscustomobject]@{series=$_.Name;events=$_.Count;changed=($_.Group|Measure-Object commandChanged -Sum).Sum;goals=($_.Group|Measure-Object goalChanged -Sum).Sum}
    }
}else{'No isolated jumps'}
