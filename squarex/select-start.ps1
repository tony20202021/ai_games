param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Output,
    [ValidateRange(1,100000)][int]$Warmup=20,
    [ValidateRange(2,100000)][int]$Through=50
)
$ErrorActionPreference='Stop'
if($Through -le $Warmup){throw 'Need additional games after warmup'}
$out=New-Item -ItemType Directory -Path $Output
$matches=Import-Csv "$Folder\matches.csv"
$map=@{}
$starts=@{}
$choices=foreach($cycle in 1..$Through){
    foreach($level in 6,7){
        $pair=@($matches|Where-Object {$_.cycle -eq "$cycle" -and $_.level -eq "$level"})
        $a=$pair|Where-Object policy -eq candidate
        $b=$pair|Where-Object policy -eq previous
        if($pair.Count -ne 2 -or !$a -or !$b -or $a.pink -ne $b.pink){throw "Check pair $cycle/$level"}
        if($pair.result -contains 'limit'){continue}
        $key="$level/$($a.pink)"
        if(!$map[$level]){$map[$level]=@{wins=0;n=0}}
        if(!$starts[$key]){$starts[$key]=@{wins=0;n=0}}
        $global=$map[$level]
        $local=$starts[$key]
        # Smooth sparse masks towards two observations at the map average.
        $prior=$global.wins/[Math]::Max(1,$global.n)
        $estimate=($local.wins+2*$prior)/($local.n+2)
        $mapOnly=if($prior -gt 0){$a}else{$b}
        $picked=if($estimate -gt 0){$a}else{$b}
        if($cycle -gt $Warmup){
            [pscustomobject]@{
                cycle=$cycle;level=$level;pink=$a.pink;observed=$local.n
                estimatedGain=$estimate.ToString('F5',[cultureinfo]::InvariantCulture)
                choice=$picked.policy;previous=[int]($b.result -eq 'win');candidate=[int]($a.result -eq 'win')
                mapOnly=[int]($mapOnly.result -eq 'win');selected=[int]($picked.result -eq 'win')
            }
        }
        # The result is only released after selecting both strategies.
        $gain=[int]($a.result -eq 'win')-[int]($b.result -eq 'win')
        $global.wins+=$gain;$global.n++
        $local.wins+=$gain;$local.n++
    }
}
$choices|Export-Csv "$out\decisions.csv" -NoTypeInformation -Encoding ASCII
$summary=foreach($g in ($choices|Group-Object level)){
    $r=$g.Group
    [pscustomobject]@{
        level=$g.Name;pairs=$g.Count;seen=@($r|Where-Object observed -gt 0).Count
        previous=($r|Measure-Object previous -Sum).Sum;candidate=($r|Measure-Object candidate -Sum).Sum
        mapOnly=($r|Measure-Object mapOnly -Sum).Sum;selected=($r|Measure-Object selected -Sum).Sum
    }
}
$summary|Export-Csv "$out\summary.csv" -NoTypeInformation -Encoding ASCII
Get-Content "$out\summary.csv"
