param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,10000)][int]$Through=16,
    [int]$LegacyThrough=0,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$out=New-Item -ItemType Directory -Path $Output
$inputSet=New-Item -ItemType Directory -Path "$out\data"
$train=New-Item -ItemType Directory -Path "$inputSet\train"
Copy-Item "$root\data\test" $inputSet.FullName -Recurse
Copy-Item "$root\data\train\level*.csv" $train.FullName
if(Test-Path "$root\data\by-layout.csv"){Copy-Item "$root\data\by-layout.csv" $inputSet.FullName}
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Levels.cs","$PSScriptRoot\Calibration.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
$simulation=[Levels]::SimulationData($PSScriptRoot)
$base="$PSScriptRoot\results\network"
$rows=Import-Csv "$root\matches.csv"
for($i=1;$i -le $Through;$i++){
    $pairs=@($rows|Where-Object {[int]$_.cycle -eq $i -and $_.policy -eq 'candidate'})
    if(!$pairs){throw "Missing cycle $i"}
    $check=New-Item -ItemType Directory -Path "$out\control-$i"
    [RiskNet]::Adapt($base,$inputSet.FullName,$check.FullName,$null,($i -gt $LegacyThrough))
    if((Get-FileHash "$check\risk.txt").Hash -ne (Get-FileHash "$root\network-$i\risk.txt").Hash){
        throw "Cannot reproduce original network $i"
    }
    $net=New-Item -ItemType Directory -Path "$out\network-$i"
    [RiskNet]::Adapt($base,$inputSet.FullName,$net.FullName,$simulation,($i -gt $LegacyThrough))
    # Release the pair to the next cycle only after both fits.
    foreach($row in $pairs){
        if($row.training -eq 'True'){
            Copy-Item "$root\data\train\cycle-$i-level-$($row.level).csv" $train.FullName
        }
    }
}
& "$PSScriptRoot\forecast.ps1" -Folder $root -Through $Through -Output "$out\analysis" -Checkpoints $out.FullName
