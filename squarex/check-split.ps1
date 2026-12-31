param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,100000)][int]$Cut=75,
    [ValidateRange(1,100000)][int]$Through=100,
    [string]$Output
)
$ErrorActionPreference='Stop'
if($Through -le $Cut){throw 'Need at least one future cycle'}
$matches=Import-Csv "$Folder\matches.csv"
# Evaluate the decision to adapt, using paired outcomes only. Individual
# candidate weights continue evolving between cycles in the validation set.
$pairs=foreach($g in ($matches|Where-Object {[int]$_.cycle -le $Through}|Group-Object cycle,level)){
    $a=@($g.Group|Where-Object policy -eq candidate)
    $b=@($g.Group|Where-Object policy -eq previous)
    if($a.Count -ne 1 -or $b.Count -ne 1 -or $a[0].pink -ne $b[0].pink){throw "Missing or unmatched trial $($g.Name)"}
    if($a[0].result -notin 'win','loss' -or $b[0].result -notin 'win','loss'){throw "Unfinished trial $($g.Name)"}
    [pscustomobject]@{
        cycle=[int]$a[0].cycle;level=[int]$a[0].level;pink=$a[0].pink
        original=[int]($b[0].result -eq 'win');adapted=[int]($a[0].result -eq 'win')
    }
}
$rows=foreach($g in $pairs|Group-Object level){
    $train=@($g.Group|Where-Object cycle -le $Cut)
    $test=@($g.Group|Where-Object cycle -gt $Cut)
    if($train.Count -ne $Cut -or $test.Count -ne ($Through-$Cut)){throw "Incomplete cycles on level $($g.Name)"}
    $pick=if(($train|Measure-Object adapted -Sum).Sum -gt ($train|Measure-Object original -Sum).Sum){'adapted'}else{'original'}
    foreach($part in 'selection','future'){
        $items=if($part -eq 'selection'){$train}else{$test}
        $items=@($items)
        [pscustomobject]@{
            level=$g.Name;part=$part;pick=$pick;pairs=$items.Count
            starts=@($items.pink|Sort-Object -Unique).Count
            original=($items|Measure-Object original -Sum).Sum
            adapted=($items|Measure-Object adapted -Sum).Sum
            selected=($items|Measure-Object $pick -Sum).Sum
            onlyOriginal=@($items|Where-Object {$_.original -gt $_.adapted}).Count
            onlyAdapted=@($items|Where-Object {$_.original -lt $_.adapted}).Count
        }
    }
}
if($Output){$rows|Export-Csv -NoTypeInformation -Encoding ASCII -NoClobber -Path $Output}
$rows
