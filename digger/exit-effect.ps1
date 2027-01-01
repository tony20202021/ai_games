param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$prefix=Import-Csv "$root/prefix.csv"|Group-Object start -AsHashTable -AsString
$tactics=Import-Csv "$root/tactics.csv"|Group-Object run -AsHashTable -AsString
$rows=foreach($pair in Import-Csv "$root/pairs.csv"){
    $id=$pair.start
    $p=$prefix[$id]
    $t=$tactics["$id-candidate"]
    if($p.Count -ne 1 -or $t.Count -ne 1 -or $p[0].pixelsChecked -ne '1'){throw "Check pair $id"}
    $p=$p[0];$t=$t[0]
    $group=if([int]$t.firstExit -lt 0){'unused'}
        elseif($p.first -eq 'action' -and $p.candidate -eq 'drop_dodge' -and
               $p.command -eq $t.firstExit){'turn_first'}
        else{'other_first'}
    $next=-1
    $events=@(Import-Csv "$root/$id-candidate/play.csv"|Where-Object reason -eq side_descent)
    if($events.Count){$next=[int]$events[0].frame}
    [pscustomobject]@{
        start=$id;delay=$pair.delay;group=$group;firstExit=$t.firstExit;nextDown=$next
        gainDelta=[int]$pair.candidateGain-[int]$pair.rulesGain
        saved=[int]$pair.rulesDeaths-[int]$pair.candidateDeaths
        clearDelta=[int]$pair.candidateClears-[int]$pair.rulesClears
    }
}
$rows|Export-Csv "$root/exit-effect.csv" -NoTypeInformation -Encoding ASCII
$rows|Group-Object group|ForEach-Object {
    [pscustomobject]@{
        group=$_.Name;pairs=$_.Count
        gainDelta=($_.Group|Measure-Object gainDelta -Sum).Sum
        saved=($_.Group|Measure-Object saved -Sum).Sum
        clearDelta=($_.Group|Measure-Object clearDelta -Sum).Sum
    }
}
