param(
    [ValidateRange(1,1000)][int]$Episodes=3,
    [ValidateRange(10,3600)][int]$Seconds=60,
    [string]$Folder,
    [string]$ModelPath="$PSScriptRoot\rl.bin",
    [switch]$Evaluate
)
$ErrorActionPreference='Stop'
if (!$Folder) {$Folder=Join-Path $PSScriptRoot ('runs\'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$ModelPath=[IO.Path]::GetFullPath($ModelPath)
$mode=if ($Evaluate) {'-RL'} else {'-Learn'}
New-Item -ItemType Directory -Path $Folder | Out-Null
try {
    for ($i=1;$i -le $Episodes;$i++) {
        "$mode episode $i / $Episodes"
        & "$PSScriptRoot\bot.cmd" -NewGame $mode -Items -Seconds $Seconds -ModelPath $ModelPath
        if ($LASTEXITCODE -ne 0) {throw "Episode $i failed in $Folder"}
        $stats=@(& "$PSScriptRoot\report.ps1")
        $stats | Export-Csv "$Folder\$i-rounds.csv" -NoTypeInformation -Encoding UTF8
        foreach ($file in 'tracking.csv','frame.png') {
            Copy-Item -LiteralPath "$PSScriptRoot\$file" -Destination "$Folder\$i-$file"
        }
        if (!$Evaluate) {Copy-Item -LiteralPath $ModelPath -Destination "$Folder\$i-rl.bin"}
        [pscustomobject]@{
            Episode=$i
            Reward=($stats|Measure-Object Reward -Sum).Sum
            Lost=($stats|Measure-Object Lost -Sum).Sum
            Removed=($stats|Measure-Object Removed -Sum).Sum
            Round=$stats[-1].Round
            Returns=($stats|Measure-Object Returns -Sum).Sum
        } | Export-Csv "$Folder\scores.csv" -NoTypeInformation -Append -Encoding UTF8
    }
} finally { & "$PSScriptRoot\game.ps1" stop }
