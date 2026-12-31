param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(0,10000)][int]$Batches=1,
    [switch]$Resume
)
$ErrorActionPreference='Stop'
if(!$Resume){
    $root=(New-Item -ItemType Directory -Path $Folder).FullName
    foreach($i in 2..13){Copy-Item "$PSScriptRoot\results\choices\probe$i" $root -Recurse}
    Copy-Item "$PSScriptRoot\results\watch.csv" $root
}else{$root=(Resolve-Path $Folder).Path}
$summary="$root\history.csv"
$batch=1
if(Test-Path $summary){
    $logged=Import-Csv $summary
    $batch=[int]($logged|Measure-Object batch -Maximum).Maximum+1
}
$first=$batch
for(;$Batches -eq 0 -or $batch -lt $first+$Batches;$batch++){
    $split=13+4*($batch-1)
    $last=$split+4
    foreach($i in ($split+1)..$last){
        if(Test-Path "$root\STOP"){return}
        $path="$root\probe$i"
        if(Test-Path "$path\complete"){continue}
        if(Test-Path $path){Rename-Item -LiteralPath $path -NewName ("partial-"+[guid]::NewGuid().ToString())}
        $level=6+$i%2
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Level $level -Probes 5 -Frames 6000 -Folder $path -Model "$root\watch.csv" | Out-Null
        if($LASTEXITCODE){throw "Probe failed in $path"}
        $count=@(Import-Csv "$path\probes.csv").Count
        $count|Set-Content "$path\complete" -Encoding ASCII
        Write-Output "Study $i level $level actions $count"
    }
    $fit="$root\fit-$batch"
    if(!(Test-Path "$fit\metrics.csv")){
        if(Test-Path $fit){Rename-Item -LiteralPath $fit -NewName ("partial-"+[guid]::NewGuid().ToString())}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\choices.ps1" -Prefix "$root\probe" -Split $split -Last $last -Output $fit
        if($LASTEXITCODE){throw "Training failed in $fit"}
    }
    $scores=@(Import-Csv "$fit\metrics.csv"|Where-Object split -eq test)
    if($scores.Count -ne 3){throw "Incomplete validation in $fit"}
    $scores|Select-Object @{n='batch';e={$batch}},@{n='through';e={$last}},*|Export-Csv $summary -Append -NoTypeInformation -Encoding ASCII
}
