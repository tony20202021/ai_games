param(
    [ValidateRange(1,1000)][int]$Episodes=30,
    [ValidateRange(1,1000)][int]$Every=10,
    [ValidateRange(3,100)][int]$Games=5,
    [ValidateRange(10,3600)][int]$Seconds=60,
    [switch]$Fast,[string]$TrainingFolder
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\ranking.ps1"
$live=Join-Path $PSScriptRoot 'rl.bin'
if (!$TrainingFolder) {
    $TrainingFolder=Join-Path $PSScriptRoot ('runs\select-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
    New-Item -ItemType Directory -Path $TrainingFolder |Out-Null
    Copy-Item $live "$TrainingFolder\baseline.bin"
    Copy-Item $live "$TrainingFolder\working.bin"
    if ($Fast) {
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\fast\run.ps1" -Mode Learn -Episodes $Episodes -Seconds $Seconds -Folder "$TrainingFolder\train" -ModelPath "$TrainingFolder\working.bin"
        if ($LASTEXITCODE) {throw "Fast training failed"}
    } else {
        & "$PSScriptRoot\learn.ps1" -Episodes $Episodes -Seconds $Seconds -Folder "$TrainingFolder\train" -ModelPath "$TrainingFolder\working.bin"
    }
}
$root=(Resolve-Path $TrainingFolder).Path
$baseHash=(Get-FileHash "$root\baseline.bin").Hash
if ((Get-FileHash $live).Hash -ne $baseHash) {throw 'Live weights have changed since training began'}
$models=[ordered]@{baseline="$root\baseline.bin"}
for ($i=1;$i -le $Episodes;$i++) {
    if ($i%$Every -eq 0 -or $i -eq $Episodes) {
        $models["episode-$i"]=(Resolve-Path "$root\train\$i-rl.bin").Path
    }
}
$evalFolder=Join-Path $root ('eval-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
New-Item -ItemType Directory -Path $evalFolder | Out-Null
$names=@($models.Keys)
$log="$evalFolder\games.csv"
if ($Fast) {
    foreach ($name in $names) {
        $path=$models[$name]
        $hash=(Get-FileHash $path).Hash
        $dir="$evalFolder\$name"
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\fast\run.ps1" -Mode Evaluate -Episodes $Games -Seconds $Seconds -Folder $dir -ModelPath $path -Seed 25
        if ($LASTEXITCODE -or (Get-FileHash $path).Hash -ne $hash) {throw "Fast evaluation failed"}
        Import-Csv "$dir\scores.csv" | Select-Object @{n="Name";e={$name}},*,@{n="BudgetSeconds";e={$Seconds}},@{n="Hash";e={$hash}} |
            Export-Csv $log -Append -NoTypeInformation -Encoding UTF8
    }
} else {
    # Rotate the order so every policy gets a different place in each block.
    for ($j=0;$j -lt $Games;$j++) {
        for ($k=0;$k -lt $names.Count;$k++) {
            $name=$names[($k+$j)%$names.Count]
            $path=$models[$name]
            $hash=(Get-FileHash $path).Hash
            $dir="$evalFolder\$name-$j"
            "Evaluation $($j+1)/$Games - $name"
            & "$PSScriptRoot\learn.ps1" -Evaluate -Episodes 1 -Seconds $Seconds -Folder $dir -ModelPath $path
            if ((Get-FileHash $path).Hash -ne $hash) {throw 'Weights changed during evaluation'}
            $score=Import-Csv "$dir\scores.csv"
            $score.Episode=$j+1
            $score | Select-Object @{n='Name';e={$name}},*,@{n='BudgetSeconds';e={$Seconds}},@{n='Hash';e={$hash}} |
                Export-Csv $log -Append -NoTypeInformation -Encoding UTF8
        }
    }
}
$rows=Import-Csv $log
$ranking=foreach ($name in $names) {
    Measure-PolicyResults $name @($rows|Where-Object Name -eq $name)
}
$ranking | Export-Csv "$evalFolder\ranking.csv" -NoTypeInformation -Encoding UTF8
$ranking | Format-Table | Out-Host
$winner=Select-PolicyWinner $ranking
$selected=$models[$winner.Name]
if ((Get-FileHash $live).Hash -ne $baseHash) {throw 'Live weights changed, selection cancelled'}
if ($winner.Name -ne 'baseline') {
    $temp="$evalFolder\chosen.bin"
    Copy-Item $selected $temp
    [IO.File]::Replace($temp,$live,"$evalFolder\previous.bin")
}
"Selected $($winner.Name)" | Tee-Object -FilePath "$evalFolder\selection.txt"
"Results: $evalFolder"
