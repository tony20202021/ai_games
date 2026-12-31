param([Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][ValidateRange(0,119)][int]$Target,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
$samples=@(Import-Csv $Data)
$games=@($samples|Group-Object series)
$rank=foreach($g in $samples|Group-Object column,bend,shotY){
    $rows=@($g.Group)
    if([int]$rows[0].shotY -lt 25){throw "Expected route search results"}
    $groups=@($rows|Group-Object series)
    if($groups.Count -ne $games.Count -or @($groups|Where-Object Count -ne 2).Count){throw "Missing route repeats"}
    $success=@($rows|Where-Object {[int]$_.next -gt 0 -and [int]$_.beforeRespawns -eq 0})
    $stable=@($success|Group-Object series|Where-Object Count -eq 2)
    $mean=if($success.Count){($success|Measure-Object next -Average).Average}else{999999}
    [pscustomobject]@{column=[int]$rows[0].column;bend=[int]$rows[0].bend;shotY=[int]$rows[0].shotY;games=$games.Count;repeatClears=$stable.Count;clears=$success.Count;frames=$mean}
}
$sorted=@($rank|Sort-Object @{Expression='repeatClears';Descending=$true},@{Expression='clears';Descending=$true},frames,column,bend,shotY)
$sorted|Export-Csv "$root\rank.csv" -NoTypeInformation -Encoding ASCII
if(!$sorted.Count -or $sorted[0].repeatClears -eq 0){throw 'No repeatable success'}
$pick=$sorted[0]
($Target,$pick.column,$pick.bend,$pick.shotY -join ',')|Set-Content "$root\selected.route" -Encoding ASCII
$sorted|Select-Object -First 4|Format-Table -AutoSize
