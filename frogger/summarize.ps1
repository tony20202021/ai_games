param([Parameter(Mandatory)][string]$Names,[Parameter(Mandatory)][string]$Prefix)
$ErrorActionPreference='Stop'
$attempts=@()
$stats=foreach($name in $Names.Split(',')){
    $dir="$PSScriptRoot/runs/$name"
    if(!(Test-Path "$dir/end.png") -and !(Test-Path "$dir/data.txt")){throw "Not finished: $name"}
    $a=@(& "$PSScriptRoot/analyze.ps1" -Logs "$dir/play.csv")
    $attempts+=$a
    $log=@(Import-Csv "$dir/play.csv")
    $levels=@($log|Where-Object lane -eq 12)
    $longest=0;$now=0
    foreach($r in $log){
        if($r.lane -eq '12'){$now++;$longest=[Math]::Max($longest,$now)}
        if($r.lane -eq '-1'){$now=0}
    }
    [pscustomobject]@{run=$name;lastFrame=$log[-1].frame;clears=$levels.Count;bestStage=1+$longest;
        gameOver=@($log|Where-Object lane -eq -1).Count;
        home=@($a|Where-Object result -in home,board).Count;
        road=@($a|Where-Object result -eq road).Count;water=@($a|Where-Object result -eq water).Count;
        lastLog=@($a|Where-Object result -eq finish).Count;timeout=@($a|Where-Object result -eq timeout).Count;
        leftFailures=@($a|Where-Object {$_.target -eq '96' -and $_.result -eq 'water'}).Count}
}
$stats|Export-Csv "$Prefix-summary.csv" -NoTypeInformation -Encoding ASCII
$attempts|Export-Csv "$Prefix-attempts.csv" -NoTypeInformation -Encoding ASCII
$stats|Measure-Object -Property clears,gameOver,home,road,water,lastLog,timeout,leftFailures -Sum|Select-Object Property,Sum
