param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,7)][int[]]$Levels=@(6,7),
    [ValidateRange(0,100000)][int]$Cycles=1,
    [ValidateRange(100,12000)][int]$Frames=8400,[switch]$Calibrated,[switch]$Resume
)
$ErrorActionPreference='Stop'
$first=1
if($Resume){
    $root=(Resolve-Path $Folder).Path
    $data=Get-Item "$root\data"
    $history=@()
    if(Test-Path "$root\matches.csv"){$history=@(Import-Csv "$root\matches.csv")}
    $last=($history|ForEach-Object {[int]$_.cycle}|Measure-Object -Maximum).Maximum
    if($last){
        $first=$last+1
        foreach($level in $Levels){
            $rows=@($history|Where-Object {$_.cycle -eq "$last" -and $_.level -eq "$level"})
            if(!$rows.Count){$first=$last}
            elseif($rows.Count -ne 2){throw 'Last pair incomplete in matches.csv'}
        }
    }
}else{
    $root=(New-Item -ItemType Directory -Path $Folder).FullName
}
$seed="$PSScriptRoot\results\adaptation"
if(!$Resume){
    $data=New-Item -ItemType Directory "$root\data"
    foreach($split in 'train','test'){
        New-Item -ItemType Directory "$data\$split"|Out-Null
        Copy-Item "$seed\$split\*.csv" "$data\$split"
    }
    if($Calibrated){Copy-Item "$PSScriptRoot\results\calibrated\by-layout.csv" $data.FullName}
}
# A repeated starting position must stay on the same side of the split.
$heldout=@{}
foreach($i in 6,7){
    foreach($row in Import-Csv "$seed\pairs$i.csv"){
        if([int]$row.round -ge 3){$heldout["$i/$($row.pink)"]=$true}
    }
}
if(!$Resume){Copy-Item "$PSScriptRoot\results\watch.csv" "$root\policy.csv"}
$summary="$root\matches.csv"
for($cycle=$first;($Cycles -eq 0 -or $cycle -lt $first+$Cycles);$cycle++){
    if(Test-Path "$root\STOP"){break}
    $weights="$root\network-$cycle"
    # A partially played cycle must reuse the pre-trial network.
    if(!(Test-Path "$weights\metrics.csv")){
        if($Resume -and @($history|Where-Object cycle -eq "$cycle").Count){throw "Missing original network $cycle"}
        if(Test-Path $weights){Rename-Item -LiteralPath $weights -NewName ("partial-"+[guid]::NewGuid().ToString())}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\train.ps1" -Adapt $data.FullName -Folder $weights
        if($LASTEXITCODE){throw "Training failed in cycle $cycle"}
    }
    foreach($level in $Levels){
        if(Test-Path "$root\STOP"){return}
        if($Resume -and @($history|Where-Object {$_.cycle -eq "$cycle" -and $_.level -eq "$level"}).Count){continue}
        $path="$root\cycle-$cycle-level-$level"
        $options=@()
        if(($cycle+$level)%2 -eq 0){$options+='-Reverse'}
        if(!(Test-Path "$path\pair.csv") -or @(Import-Csv "$path\pair.csv").Count -ne 2){
            if(Test-Path $path){Rename-Item -LiteralPath $path -NewName ("partial-"+[guid]::NewGuid().ToString())}
            powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Level $level -Frames $Frames -Folder $path -Model "$root\policy.csv" -Compare "$root\policy.csv" -NetworkFolder $weights -CompareNeural @options | Out-Null
            if($LASTEXITCODE){throw "Trial failed in $path"}
        }
        $pair=Import-Csv "$path\pair.csv"
        if($pair.Count -ne 2 -or $pair[0].pink -ne $pair[1].pink){throw "Unmatched starts in $path"}
        $key="$level/$($pair[0].pink)"
        $usable=!$heldout.ContainsKey($key) -and @($pair|Where-Object result -eq 'limit').Count -eq 0
        if($usable){Copy-Item "$path\risk.csv" "$data\train\cycle-$cycle-level-$level.csv"}
        $pair|Select-Object @{n='cycle';e={$cycle}},*,@{n='training';e={$usable}}|Export-Csv $summary -NoTypeInformation -Append -Encoding ASCII
        Write-Output "Cycle $cycle level $level $($pair[0].policy) $($pair[0].result) $($pair[1].policy) $($pair[1].result)"
    }
}
