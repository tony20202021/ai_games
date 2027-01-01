param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$out=foreach($game in Import-Csv "$root/comparison.csv"){
    $name="$($game.start)-$($game.variant)"
    $first=-1
    $last=-100
    $exits=$mines=$recoveries=0
    $recovering=$false
    foreach($line in [IO.File]::ReadLines("$root/$name/play.csv")){
        if($line.StartsWith('frame,')){continue}
        $a=$line.Split(',')
        if($a[10] -eq 'open_shaft'){$mines++}
        if($a[10] -eq 'drop_dodge'){
            $t=[int]$a[0]
            if($first -lt 0){$first=$t}
            if($t-$last -gt 27){$exits++}
            $last=$t
        }
        if($a[1] -eq '-1'){continue}
        $taking=$a[8] -eq 'Mine' -and $a[9] -eq 'Recover'
        if($taking -and !$recovering){$recoveries++}
        $recovering=$taking
    }
    [pscustomobject]@{run=$name;mines=$mines;recoveryPlans=$recoveries;firstExit=$first;exits=$exits}
}
$out|Export-Csv "$root/tactics.csv" -NoTypeInformation -Encoding ASCII
$out
