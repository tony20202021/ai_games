param([switch]$Alternative,[Parameter(Mandatory)][string[]]$Data,[Parameter(Mandatory)][ValidateRange(0,119)][int]$Target,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(New-Item $Folder -ItemType Directory).FullName
$samples=@(Import-Csv -LiteralPath $Data)
foreach($sample in $samples){
    if($null -eq $sample.sweep){$sample|Add-Member -NotePropertyName sweep -NotePropertyValue '0'}
}
$games=@($samples|Group-Object series)
$rank=foreach($g in $samples|Group-Object column,bend,shotY,sweep){
    $rows=@($g.Group)
    foreach($row in $rows){
        if($row.target -and [int]$row.target -ne $Target){throw "Target mismatch in route observations"}
    }
    if([int]$rows[0].shotY -lt 25){throw "Expected route search results"}
    $groups=@($rows|Group-Object series)
    if($groups.Count -ne $games.Count -or @($groups|Where-Object Count -ne 2).Count){throw "Missing route repeats"}
    $success=@($rows|Where-Object {[int]$_.next -gt 0 -and [int]$_.beforeRespawns -eq 0})
    $stable=@($success|Group-Object series|Where-Object Count -eq 2)
    $mean=if($success.Count){($success|Measure-Object next -Average).Average}else{999999}
    [pscustomobject]@{column=[int]$rows[0].column;bend=[int]$rows[0].bend;shotY=[int]$rows[0].shotY;sweep=[int]$rows[0].sweep;games=$games.Count;repeatClears=$stable.Count;clears=$success.Count;frames=$mean}
}
$sorted=@($rank|Sort-Object @{Expression='repeatClears';Descending=$true},@{Expression='clears';Descending=$true},frames,column,bend,shotY)
$sorted|Export-Csv "$root\rank.csv" -NoTypeInformation -Encoding ASCII
if(!$sorted.Count -or $sorted[0].repeatClears -eq 0){throw 'No repeatable success'}
$pick=$sorted[0]
$line=($Target,$pick.column,$pick.bend,$pick.shotY -join ',')
if($pick.sweep){$line+=',1'}
$line|Set-Content "$root\selected.route" -Encoding ASCII
if($Alternative){
    $other=$sorted|Where-Object {$_.repeatClears -gt 0 -and ($_.column -ne $pick.column -or $_.sweep -ne $pick.sweep)}|Select-Object -First 1
    if($other){
        $line=($Target,$other.column,$other.bend,$other.shotY -join ',')
        if($other.sweep){$line+=',1'}
        $line|Add-Content "$root\selected.route" -Encoding ASCII
    }
}
$sorted|Select-Object -First 4|Format-Table -AutoSize
