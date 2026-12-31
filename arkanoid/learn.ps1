param([ValidateRange(1,1000)][int]$Episodes=3,[ValidateRange(10,3600)][int]$Seconds=60)
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot ('runs\'+(Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $folder | Out-Null
try {
    for ($i=1;$i -le $Episodes;$i++) {
        "Episode $i / $Episodes"
        & "$PSScriptRoot\bot.cmd" -NewGame -Learn -Items -Seconds $Seconds
        if ($LASTEXITCODE -ne 0) {throw "Training failed in episode $i"}
        & "$PSScriptRoot\report.ps1" | Export-Csv "$folder\$i-rounds.csv" -NoTypeInformation -Encoding UTF8
        foreach ($file in 'rl.bin','tracking.csv','frame.png') {
            Copy-Item -LiteralPath "$PSScriptRoot\$file" -Destination "$folder\$i-$file"
        }
    }
} finally { & "$PSScriptRoot\game.ps1" stop }
