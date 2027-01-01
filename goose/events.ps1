param([string]$Hud="$PSScriptRoot/results/focus-hud.csv",[string]$Pilot="$PSScriptRoot/results/focus-pilot.csv")
$ErrorActionPreference='Stop'
$positions=@{}
foreach($r in Import-Csv $Pilot){$positions[$r.frame]=$r}
$last=$null
$blocked=-1
foreach($r in Import-Csv $Hud){
    $p=$positions[$r.frame]
    if(!$p){throw "Missing observation at $($r.frame)"}
    $t=[int]$r.frame
    if([int]$r.gate -ge 0){$gate=$t}
    if([int]$r.tunnel -ge 36){$tube=$t}
    if($last){
        if([int]$p.lives -lt [int]$prior.lives){$blocked=$t+300}
        foreach($k in 'ammoGreen','shieldBlue','fuelRed','stock'){
            $delta=[int]$r.$k-[int]$last.$k
            if($delta -le 0){continue}
            $cause=if($t -le $blocked){'respawn'}elseif($k -eq 'stock' -and $null -ne $gate -and $t-$gate -le 120){'gate'}elseif($k -ne 'stock' -and $null -ne $tube -and $t-$tube -le 72){'tunnel'}else{'unclassified'}
            [pscustomobject]@{frame=$t;resource=$k;before=$last.$k;after=$r.$k;context=$cause;lives=$p.lives}
        }
    }
    $prior=$p;$last=$r
}
