param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$stages=Import-Csv "$root/stages.csv"
$report=foreach($pair in Import-Csv "$root/pairs.csv"){
    $run="$($pair.start)-candidate"
    $commands=@(Select-String -LiteralPath "$root/$run/play.csv" -SimpleMatch ',finish_straight,')
    foreach($stage in $stages|Where-Object run -eq $run){
        $first=-1;$last=-1;$target=-1;$decisions=0;$approaches=0
        $start=[int]$stage.start
        $end=$start+[int]$stage.duration
        foreach($cmd in $commands){
            $r=$cmd.Line.Split(',')
            $t=[int]$r[0]
            if($t -lt $start -or $t -ge $end){continue}
            if($first -lt 0){$first=$t}
            if($last -lt 0 -or $t-$last -gt 12 -or $target -ne [int]$r[5]){$approaches++}
            $last=$t;$target=[int]$r[5];$decisions++
        }
        [pscustomobject]@{
            run=$run;stage=$stage.stage;initial=$stage.initial;first=$first;last=$last;target=$target
            approaches=$approaches;decisions=$decisions;nextBoard=if([int]$stage.cleared){$end}else{-1}
            stageDeaths=$stage.graves
        }
    }
}
$report|Export-Csv "$root/straight.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
