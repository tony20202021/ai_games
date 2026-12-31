param([ValidateRange(1,1000)][int]$Episodes=10,[ValidateRange(10,3600)][int]$Seconds=60,
      [int]$Seed=1,[switch]$Evaluate)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=Join-Path $root ('runs\strategy-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
New-Item -ItemType Directory -Path $dir |Out-Null
$mode=if ($Evaluate) {'-Strategy'} else {'-TrainStrategy'}
Copy-Item "$root\rl.bin" "$dir\base.bin"
if (Test-Path "$PSScriptRoot\shots.bin") {Copy-Item "$PSScriptRoot\shots.bin" "$dir\initial.bin"}
try {
    for ($i=1;$i -le $Episodes;$i++) {
        "Strategy $i / $Episodes"
        & "$root\bot.cmd" -NewGame -RL -Items -Seconds $Seconds $mode -Seed ($Seed+$i-1) -ModelPath "$dir\base.bin"
        if ($LASTEXITCODE -ne 0) {throw 'Strategy run failed'}
        foreach ($file in 'shots.bin','shots.csv') {
            if (Test-Path "$PSScriptRoot\$file") {Copy-Item "$PSScriptRoot\$file" "$dir\$i-$file"}
        }
        Copy-Item "$root\tracking.csv" "$dir\$i-tracking.csv"
        Copy-Item "$root\frame.png" "$dir\$i-frame.png"
        & "$root\report.ps1" | Export-Csv "$dir\$i-rounds.csv" -NoTypeInformation -Encoding UTF8
    }
} finally { & "$root\game.ps1" stop }
"Results: $dir"
