param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$dx=1,0,-1,0
$dy=0,-1,0,1
$data=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run'}
    foreach($dir in Get-ChildItem "$PSScriptRoot/runs/$name" -Directory | Where-Object Name -Match '^(crowd|advice)-[0-9]+$'){
        $case=Import-Csv "$($dir.FullName)/case.csv"
        $m=[int]$case.motion
        if($m -lt 0){continue}
        $x=[int]$case.x
        $y=[int]$case.y
        $gap=if($m%2 -eq 0){(400-$dx[$m]*$x)%20}else{(360-$dy[$m]*($y-25))%18}
        $lag=if($gap -le 3 -or $gap -ge 16){0}else{$gap}
        $features=Import-Csv "$($dir.FullName)/features.csv"
        foreach($row in Import-Csv "$($dir.FullName)/branches.csv"){
            $d='RULD'.IndexOf([string]$row.action)
            if($row.fire -ne '0' -or ($m+$d)%2 -eq 0 -or $features[$d].available -ne '1'){continue}
            $steps=if($features[$d].tunnel -eq '1'){25}else{20}
            $drift=$before=$after=$null
            if([int]$row.x15 -ge 0 -and [int]$row.y15 -ge 0){
                $a=[int]$row.x15-$x
                $b=[int]$row.y15-$y
                $drift=$dx[$m]*$a+$dy[$m]*$b
                $advance=$dx[$d]*$a+$dy[$d]*$b
                $before=[Math]::Abs($drift)+[Math]::Abs($advance-$steps)
                $after=[Math]::Abs($drift-$lag)+[Math]::Abs($advance-$steps+$lag)
            }
            $nextLag=if($gap){$gap}elseif($m%2 -eq 0){20}else{18}
            $nextError=if($null -ne $drift){[Math]::Abs($drift-$nextLag)+[Math]::Abs($advance-$steps+$nextLag)}
            [pscustomobject]@{run=$name;frame=$case.frame;action=$row.action;repeat=$row.repeat;gap=$gap;motion=$m;lag=$lag;drift=$drift;directError=$before;turnError=$after;nextError=$nextError;grave=$row.grave}
        }
    }
}
if(!$data){throw 'No turns'}
$data|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$data|Where-Object {$null -ne $_.drift}|Group-Object {$_.lag -gt 0}|ForEach-Object {
    $_.Group|Measure-Object lag,drift,directError,turnError,nextError -Average|Select-Object Count,Property,Average
}
