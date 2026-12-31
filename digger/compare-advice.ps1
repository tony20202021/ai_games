param([Parameter(Mandatory)][string]$Folder,[Parameter(Mandatory)][string]$Baseline)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
& "$PSScriptRoot/evaluate-risk.ps1" -Model $Baseline -Data "$root/outcomes.csv" -OutputFile "$root/baseline.csv"
$old=@{}
foreach($r in Import-Csv "$root/baseline.csv"){$old.Add($r.position,$r)}
$tested=@{}
$choices=Import-Csv "$root/held-out.csv"
$rows=foreach($r in $choices){
    $id=$r.position
    $b=$old[$id]
    if(!$b -or $b.old -ne $r.old -or $b.old_deaths -ne $r.old_deaths -or $b.old_points -ne $r.old_points){
        throw "Mismatched position $id"
    }
    $tested.Add($id,$true)
    $name,$tick=$id.Split('/')
    if($name -notmatch '^[a-zA-Z0-9_-]+$' -or $tick -notmatch '^[0-9]+$'){throw "Invalid position $id"}
    if($name -ne $lastRun){
        $actions=[IO.File]::ReadAllLines("$PSScriptRoot/runs/$name/play.csv")
        $lastRun=$name
    }
    $a=$actions[1+[int]([int]$tick/3)].Split(',')
    $expected='RULD'[[int]$a[6]]
    if($r.type -eq 'advice'){
        $trace=Import-Csv "$PSScriptRoot/runs/$name/advice-$tick/advice.csv"
        if(($trace|Where-Object selected -eq 1).action -ne $expected){throw "Missing selected action $id"}
        $expected=($trace|Where-Object prior -eq 1).action
    }
    if($a[0] -ne $tick -or $expected -cne $r.old){throw "Missing action $id"}
    # Only the immediate strategy veto is observable. A different preceding
    # choice could still change the cooldown and the next observation.
    $veto=$a[7] -eq '1' -or $a[8] -in 'Shoot','Mine','Trap' -or $a[10] -in 'early_turn','chain_turn','falling_bag'
    [pscustomobject]@{
        position=$id;strategy=$a[8];reason=$a[10];veto=[int]$veto
        rules=$r.old;baseline=$b.new;heldOut=$r.new
        deathsRules=$r.old_deaths;deathsBaseline=$b.new_deaths;deathsHeldOut=$r.new_deaths
        gainRules=$r.old_points;gainBaseline=$b.new_points;gainHeldOut=$r.new_points
    }
}
if($tested.Count -ne $old.Count){throw 'Missing held-out predictions'}
$rows|Export-Csv "$root/advice.csv" -Encoding ASCII -NoTypeInformation
$eligible=@($rows|Where-Object veto -eq 0)
foreach($method in 'Rules','Baseline','HeldOut'){
    [pscustomobject]@{
        method=$method;positions=$eligible.Count
        deaths=($eligible|Measure-Object -Property "deaths$method" -Sum).Sum
        gain=($eligible|Measure-Object -Property "gain$method" -Sum).Sum
    }
}
