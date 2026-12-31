param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,100000)][int]$Split=16,
    [ValidateRange(2,100000)][int]$Through=24,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
if($Split -ge $Through){throw 'Need later trials to test on'}
$root=(Resolve-Path $Folder).Path
$out=New-Item -ItemType Directory -Path $Output
$train=New-Item -ItemType Directory -Path "$out\train"
$test=New-Item -ItemType Directory -Path "$out\test"
Copy-Item "$root\data\train\level*.csv" $train.FullName
$matches=Import-Csv "$root\matches.csv"
foreach($cycle in 1..$Through){
    $rows=@($matches|Where-Object {$_.cycle -eq "$cycle" -and $_.policy -eq 'candidate'})
    if($rows.Count -ne 2){throw "Expected two completed pairs in cycle $cycle"}
    foreach($row in $rows){
        $id="cycle-$cycle-level-$($row.level)"
        if($cycle -le $Split){
            if($row.training -eq 'True'){Copy-Item "$root\data\train\$id.csv" $train.FullName}
        }elseif($row.result -ne 'limit'){Copy-Item "$root\$id\risk.csv" "$test\$id.csv"}
    }
}
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\TurnHistory.cs"
[TurnHistory]::Study("$root\network-$Split\risk.txt",$out.FullName)
Get-Content "$out\metrics.csv"
