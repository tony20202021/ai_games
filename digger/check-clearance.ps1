param([Parameter(Mandatory)][string]$Audit,[Parameter(Mandatory)][string]$Data,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$groups=Import-Csv $Data|Group-Object {"$($_.run)/$($_.frame)"} -AsHashTable -AsString
$report=foreach($g in (Import-Csv $Audit|Where-Object projected -eq '1'|Group-Object position)){
    $moves=$groups[$g.Name]
    $active=@($moves|Where-Object selected -eq '1')
    if($active.Count -ne 1 -or $g.Count -ne 4){throw "Missing actions at $($g.Name)"}
    $active=$active[0]
    $prior=$g.Group|Where-Object direction -eq $active.direction
    $p=[int]$prior.projectedDistance
    if($p -lt 0 -or $p -gt 18 -or $active.fire -eq '1'){continue}
    $other=$g.Group|Where-Object {[int]$_.projectedDistance -ge 35}|Sort-Object {[int]$_.projectedDistance} -Descending|Select-Object -First 1
    if(!$other){continue}
    $next=$moves|Where-Object direction -eq $other.direction
    [pscustomobject]@{position=$g.Name;initial=$active.direction;projected=$p;alternate=$next.direction;
        clearance=$other.projectedDistance;turn=[int]$next.turn;forward=[int]$active.forward;
        oldDeaths=$active.deaths;newDeaths=$next.deaths;oldPoints=$active.points;newPoints=$next.points}
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
