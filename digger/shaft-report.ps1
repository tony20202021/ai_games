param([Parameter(Mandatory)][string[]]$Series,[Parameter(Mandatory)][string]$OutputFile,
      [int]$Target=42)
$ErrorActionPreference='Stop'
# Inspect the first life after a saved spawn. Crossing one row above
# the starting row distinguishes the chosen shaft from the intended one.
$tx=20+20*($Target%15)
$report=foreach($name in $Series){
    $root=Join-Path "$PSScriptRoot/runs" $name
    foreach($game in Import-Csv "$root/comparison.csv"){
        $run="$($game.start)-$($game.variant)"
        $turn=-1;$turnX=-1;$entered=-1;$shaft=-1;$shot=-1;$min=150;$last=-1;$initial=-1;$seen=0
        foreach($line in [IO.File]::ReadLines("$root/$run/play.csv")){
            $a=$line.Split(',')
            if($a[0] -eq 'frame'){continue}
            $t=[int]$a[0]
            if([int]$a[14] -gt 0 -or $a[8] -eq 'Menu'){break}
            if([int]$a[1] -lt 0){continue}
            if($initial -lt 0){$initial=[int]$a[3]}
            if([int]$a[3] -gt $initial+8){break}
            if($turn -lt 0 -and $a[6] -eq '1'){$turn=$t;$turnX=[int]$a[1]}
            if($shot -lt 0 -and $a[7] -eq '1'){$shot=$t}
            if($entered -lt 0 -and [int]$a[2] -le 173){
                $entered=$t;$shaft=[int][Math]::Round(([int]$a[1]-20)/20.0)
            }
            if([Math]::Abs([int]$a[1]-$tx) -le 8 -and [Math]::Abs([int]$a[2]-(25+18*[Math]::Floor($Target/15))) -le 10){$seen=1}
            $last=$t;$min=[Math]::Min($min,[int]$a[3])
        }
        [pscustomobject]@{series=$name;run=$run;variant=$game.variant;turn=$turn;turnX=$turnX;
            entered=$entered;shaft=$shaft;target=$Target;nearTarget=$seen;firstShot=$shot;lastVisible=$last;minVisible=$min}
    }
}
$report|Export-Csv -NoTypeInformation -Encoding ASCII -Path $OutputFile
$report|Group-Object series,variant,shaft,nearTarget|Select-Object Count,Name
