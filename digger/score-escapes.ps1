param([switch]$Replay,[Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][string]$Scores,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
if($Replay){
    $shared="$PSScriptRoot/../shared"
    Add-Type -Path "$shared/Core.cs","$shared/FrameWindow.cs","$PSScriptRoot/Digger.cs","$PSScriptRoot/Scenes.cs","$PSScriptRoot/Strategy.cs","$PSScriptRoot/EscapeStudy.cs","$shared/ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
    [Digger]::ReplayEscapes("$PSScriptRoot/runs",(Resolve-Path -LiteralPath $Data).Path,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Scores))
}
$attempts=@(Import-Csv $Data)
$values=@(Import-Csv $Scores)
if($values.Count -ne $attempts.Count -or $values.Count%4){throw 'Missing directions'}
$report=for($i=0;$i -lt $values.Count;$i+=4){
    $first=$attempts[$i]
    $old=-1
    for($k=$i;$k -lt $i+4;$k++){
        $v=$values[$k];$r=$attempts[$k]
        if($first.run -ne $v.run -or $first.frame -ne $v.frame -or $v.direction -ne $r.direction){throw 'Misaligned data'}
        if($r.selected -eq 1){$old=$k}
    }
    if($old -lt 0){throw 'No initial command'}
    $best=$old
    for($k=$i;$k -lt $i+4;$k++){
        if([int]$values[$k].score -gt [int]$values[$best].score -and $attempts[$k].available -eq 1){$best=$k}
    }
    $a=$attempts[$old];$b=$attempts[$best]
    $change=[int]$values[$best].score-[int]$values[$old].score
    $case=Import-Csv "$PSScriptRoot/runs/$($first.run)/$($first.type)-$($first.frame)/case.csv"
    [pscustomobject]@{
        run=$a.run;tick=$a.frame;aim=$case.aim;original=$a.direction;choice=$b.direction
        increase=$change;origDead=$a.deaths;nextDead=$b.deaths;origGain=$a.points;nextGain=$b.points
    }
}
$report|Export-Csv $OutputFile -Encoding ASCII -NoTypeInformation
$report|Where-Object {$_.increase -ge 10}|Group-Object aim|ForEach-Object {
    [pscustomobject]@{aim=$_.Name;cases=$_.Count;deaths=($_.Group|Measure-Object origDead -Sum).Sum
        after=($_.Group|Measure-Object nextDead -Sum).Sum;gain=($_.Group|Measure-Object origGain -Sum).Sum
        projected=($_.Group|Measure-Object nextGain -Sum).Sum}
}
