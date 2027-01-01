param([Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$report=foreach($g in Import-Csv -LiteralPath $Data|Group-Object run,frame){
    $rows=$g.Group
    $chosen=@($rows|Where-Object selected -eq 1)
    if($chosen.Count -ne 1 -or $rows.Count -ne 4){throw "Check case $($g.Name)"}
    $pick=$chosen[0]
    $name=$pick.run
    if($name -notmatch '^[A-Za-z0-9_-]+$' -or $pick.frame -notmatch '^[0-9]+$'){throw 'Invalid run'}
    $case=Import-Csv "$PSScriptRoot/runs/$name/crowd-$($pick.frame)/case.csv"
    $best=$rows|Where-Object available -eq 1|Sort-Object @{Expression={[int]$_.deaths}},@{Expression={[int]$_.points};Descending=$true}|Select-Object -First 1
    if(!$best){throw "No moves in $name"}
    $status=if($case.fire -eq '1'){'shot'}
        elseif([int]$best.deaths -eq 2){'all_lost'}
        elseif([int]$best.deaths -lt [int]$pick.deaths){'safer_move'}
        elseif([int]$pick.deaths -eq 0){'survived'}else{'mixed'}
    [pscustomobject]@{
        run=$name;frame=$pick.frame;aim=$case.aim;x=$case.x;y=$case.y;enemies=$case.enemies;near=$pick.group
        status=$status;chosen=$pick.direction;lost=$pick.deaths;points=$pick.points;clearance=$pick.projectedDistance
        best=$best.direction;bestLost=$best.deaths;bestPoints=$best.points;bestClearance=$best.projectedDistance
    }
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object aim,status|Select-Object Count,Name
