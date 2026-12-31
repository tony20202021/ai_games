param(
    [ValidateRange(10,10000)][int]$Drills=120,
    [ValidateRange(1,1000)][int]$Tune=8,
    [ValidateRange(3,100)][int]$Games=6,
    [ValidateRange(10,600)][int]$Seconds=20,
    [string]$Folder
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
if (!$Folder) {$Folder=Join-Path $root ('runs\transfer-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$path=(New-Item -ItemType Directory -Path $Folder).FullName
"Transfer results: $path"
Copy-Item "$root\rl.bin" "$path\original.bin"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Episodes $Drills -Seconds 5 -Folder "$path\sim"
if ($LASTEXITCODE) {throw 'Simulator training failed'}
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$root\fast\run.ps1" -Episodes $Tune -Seconds $Seconds -Mode FineTune -ModelPath "$path\sim\base.bin" -Folder "$path\tune"
if ($LASTEXITCODE) {throw 'Fine-tuning failed'}
. "$root\ranking.ps1"
$models=[ordered]@{baseline="$path\original.bin";simulator="$path\sim\base.bin";tuned="$path\tune\weights.bin"}
$stats=@()
foreach ($name in $models.Keys) {
    "Testing $name"
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$root\fast\run.ps1" -Mode Evaluate -Seed 25 -Episodes $Games -Seconds $Seconds -ModelPath $models[$name] -Folder "$path\eval-$name"
    if ($LASTEXITCODE) {throw "Evaluation failed for $name"}
    $stats+=Measure-PolicyResults $name @(Import-Csv "$path\eval-$name\scores.csv")
}
$stats | Export-Csv "$path\ranking.csv" -NoTypeInformation -Encoding UTF8
$stats | Format-Table
$winner=Select-PolicyWinner $stats
Copy-Item $models[$winner.Name] "$path\selected.bin"
"Selected $($winner.Name). Live weights unchanged."
