$ErrorActionPreference='Stop'
$root="$PSScriptRoot/results/sections"
$pairs=Import-Csv "$root/pairs.csv"
$wins=@($pairs|Where-Object mask -eq '23')
if($pairs.Count -ne 36 -or $wins.Count -ne 2 -or $pairs[0].mask -ne '7'){throw 'Pair study'}
foreach($id in 7,33){
    $plan=Import-Csv "$root/pair$id.csv"
    foreach($key in 'mode','first','start','second','change','brake','release'){
        if($plan.$key -ne $pairs[$id].$key){throw "Missing pair parameter $key"}
    }
}
$links=Import-Csv "$root/links.csv"
$link=Import-Csv "$root/link.csv"
if($link.mask -ne '31' -or $links[$link.trial -as [int]].score -ne $link.score){throw 'Missing fifth crystal branch'}
$trace=Import-Csv "$root/full-five.csv"
$pickups=@($trace|Where-Object {$_.level -eq 2 -and $_.event -like 'pickup*'})
if($trace[0].level -ne 1 -or ($pickups.mask -join ',') -ne '1,5,21,23,31'){throw 'Five pickups in order'}
if($pickups[4].life -ne '2' -or ([int]$pickups[3].t-[int]$pickups[2].t) -ne 48){throw 'Pair timing or reserve'}
$prior=Import-Csv "$root/old-five.csv"
if($prior[-1].mask -ne 31 -or $prior[-1].lives -ne 0){throw 'Old record'}
$returns=Import-Csv "$root/returns.csv"
if($returns.Count -ne 36 -or @($returns|Where-Object {[int]$_.tunnel -ge 60}).Count){throw 'Return study'}
'Section checks passed'
