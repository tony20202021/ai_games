param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,1000000)][int]$Through=1000000,
    [Parameter(Mandatory)][string]$Output,
    [string]$Checkpoints
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
if(!$Checkpoints){$Checkpoints=$root}
if(!('RiskNet' -as [type])){Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs"}
$base="$PSScriptRoot\results\network\risk.txt"
$early="$PSScriptRoot\results\adaptation\weights\risk.txt"
$rows=Import-Csv "$root\matches.csv"|Where-Object {[int]$_.cycle -le $Through}
$observed=@{}
foreach($level in 6,7){
    foreach($row in Import-Csv "$PSScriptRoot\results\adaptation\pairs$level.csv"){
        $observed["$level/$($row.pink)"]=$true
    }
}
$logs=foreach($g in ($rows|Group-Object cycle,level|Sort-Object {[int]$_.Group[0].cycle})){
    if($g.Count -ne 2 -or $g.Group.result -contains 'limit'){continue}
    $r=$g.Group[0]
    if($r.pink -ne $g.Group[1].pink){throw "Mismatched positions in $($g.Name)"}
    $key="$($r.level)/$($r.pink)"
    $first=[int](!$observed.ContainsKey($key))
    $observed[$key]=$true
    $trace="$root\cycle-$($r.cycle)-level-$($r.level)\risk.csv"
    $metrics=[RiskNet]::Forecast($trace,$base,$early,"$Checkpoints\network-$($r.cycle)\risk.txt")
    "$($r.cycle),$($r.level),$first,$metrics"
}
if(!$logs){throw 'No finished pairs'}
$header='cycle,level,newMask,n,risk,originalSE,originalCE,originalSum,earlySE,earlyCE,earlySum,currentSE,currentCE,currentSum'
$dest=New-Item -ItemType Directory -Path $Output
@($header)+@($logs)|Set-Content "$dest\errors.csv" -Encoding ASCII
$data=Import-Csv "$dest\errors.csv"
function Get-ForecastTotal($items,$name){
    $total=0.0
    foreach($item in $items){$total+=[double]::Parse($item.$name,[cultureinfo]::InvariantCulture)}
    return $total
}
$summary=foreach($scope in 'all','newMask'){
    $selected=@($data|Where-Object {$scope -eq 'all' -or $_.newMask -eq '1'})
    if(!$selected){continue}
    $n=Get-ForecastTotal $selected 'n'
    foreach($model in 'original','early','current'){
        $values=@($scope,$model,$selected.Count,$n,(Get-ForecastTotal $selected 'risk'))
        foreach($metric in 'SE','CE','Sum'){
            $values+=((Get-ForecastTotal $selected "$model$metric")/$n).ToString('F6',[cultureinfo]::InvariantCulture)
        }
        $values -join ','
    }
}
@('scope,policy,pairs,decisions,positive,brier,log_loss,mean_risk')+@($summary)|Set-Content "$dest\forecast.csv" -Encoding ASCII
Get-Content "$dest\forecast.csv"
