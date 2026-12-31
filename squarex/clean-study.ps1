param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,100000)][int]$Split=28,
    [ValidateRange(2,100000)][int]$Through=40,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
if($Split -ge $Through){throw 'Use a later period for testing'}
$root=(Resolve-Path $Folder).Path
$out=New-Item -ItemType Directory -Path $Output
$base="$PSScriptRoot\results\network"
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs"
function Write-FilteredTrace($path,$dest,$level,[bool]$omitLaunch,[bool]$collapse=$false){
    $layout=if($level -eq 6){4543812}else{18295249}
    $groups=Import-Csv $path|Group-Object episode
    $seen=@{}
    $kept=foreach($group in $groups){
        $valid=@($group.Group|Where-Object {[int]$_.layout -eq $layout -and (!$omitLaunch -or [int]$_.frame -gt 4)})
        if($collapse){
            $signature=($valid|Select-Object * -ExcludeProperty episode,risk|ConvertTo-Csv -NoTypeInformation) -join "`n"
            if($seen.ContainsKey($signature)){continue}
            $seen[$signature]=$true
        }
        for($i=0;$i -lt $valid.Count;$i++){
            $row=$valid[$i]
            $row.risk=[int]($row.outcome -eq 'loss' -and $valid.Count-$i -le 3)
            $row
        }
    }
    if(!$kept){throw "No decisions in $path"}
    $kept|ConvertTo-Csv -NoTypeInformation|ForEach-Object {$_.Replace('"','')}|Set-Content $dest -Encoding ASCII
}
$variants='raw','layout','decisions'
foreach($variant in $variants){
    $null=New-Item -ItemType Directory -Path "$out\$variant\train","$out\$variant\test","$out\$variant\weights"
}
function Add-TrainingTrace($file,$name,$level){
    Copy-Item $file "$out\raw\train\$name"
    Write-FilteredTrace $file "$out\layout\train\$name" $level $false
    Write-FilteredTrace $file "$out\decisions\train\$name" $level $true
}
foreach($file in Get-ChildItem "$root\data\train\level*.csv"){
    if($file.Name -notmatch '^level([67])-'){throw "Unexpected file $file"}
    Add-TrainingTrace $file.FullName $file.Name ([int]$Matches[1])
}
$log=Import-Csv "$root\matches.csv"
foreach($cycle in 1..$Through){
    $rows=@($log|Where-Object {$_.cycle -eq "$cycle" -and $_.policy -eq 'candidate'})
    if($rows.Count -ne 2){throw "Incomplete cycle $cycle"}
    foreach($row in $rows){
        $id="cycle-$cycle-level-$($row.level)"
        if($cycle -le $Split){
            if($row.training -eq 'True'){Add-TrainingTrace "$root\data\train\$id.csv" "$id.csv" ([int]$row.level)}
        }else{
            $pair=@($log|Where-Object {$_.cycle -eq "$cycle" -and $_.level -eq $row.level})
            if($pair.result -contains 'limit'){continue}
            Write-FilteredTrace "$root\$id\risk.csv" "$out\raw\test\$id.csv" ([int]$row.level) $true $true
            foreach($v in 'layout','decisions'){Copy-Item "$out\raw\test\$id.csv" "$out\$v\test\$id.csv"}
        }
    }
}
$summary=foreach($v in $variants){
    [RiskNet]::Adapt($base,"$out\$v","$out\$v\weights")
    $metrics=Import-Csv "$out\$v\weights\metrics.csv"
    if($v -eq 'raw'){$metrics[0]}
    $metrics[1].policy=$v
    $metrics[1]
}
$summary|Export-Csv "$out\summary.csv" -NoTypeInformation -Encoding ASCII
Get-Content "$out\summary.csv"
