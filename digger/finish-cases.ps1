param([Parameter(Mandatory)][string]$Prefix,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
if($Prefix -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid prefix'}
$report=foreach($run in Get-ChildItem "$PSScriptRoot/runs" -Filter "$Prefix*" -Directory){
    foreach($folder in Get-ChildItem $run.FullName -Filter 'finish-*' -Directory){
        $data=@(Import-Csv "$($folder.FullName)/turns.csv")
        if($data.Count -ne 4 -or ($data.straight -join '') -ne '0110' -or ($data.order -join '') -ne '0101' -or
           $data[0].direction -ne $data[3].direction -or $data[1].direction -ne $data[2].direction -or
           $data[0].direction -eq $data[1].direction){throw "Incomplete branch $folder"}
        $turn=@($data[0],$data[3])
        $straight=@($data[1],$data[2])
        [pscustomobject]@{
            run=$run.Name;frame=$data[0].frame;x=$data[0].x;y=$data[0].y;target=$data[0].target;reason=$data[0].reason
            turn=$turn[0].direction;straight=$straight[0].direction
            turnClears=@($turn|Where-Object {[int]$_.nextBoard -gt 0}).Count
            straightClears=@($straight|Where-Object {[int]$_.nextBoard -gt 0}).Count
            turnDeaths=@($turn|Where-Object {[int]$_.grave -gt 0}).Count
            straightDeaths=@($straight|Where-Object {[int]$_.grave -gt 0}).Count
            turnFrames=$turn.nextBoard -join '/';straightFrames=$straight.nextBoard -join '/'
        }
    }
}
if(!$report){throw 'No decisions found'}
$report|Sort-Object run,{[int]$_.frame}|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Measure-Object turnClears,straightClears,turnDeaths,straightDeaths -Sum|Select-Object Count,Sum,Property
