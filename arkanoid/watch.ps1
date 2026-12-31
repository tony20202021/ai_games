param(
    [ValidateSet('candidate','baseline','tuned')][string]$Version='candidate',
    [ValidateRange(0,3600)][int]$Seconds=0,
    [switch]$Resume
)
$ErrorActionPreference='Stop'
$weights="$PSScriptRoot\rl.bin"
$shots="$PSScriptRoot\strategy\shots.bin"
if ($Version -eq 'candidate') {$shots="$PSScriptRoot\results\curriculum\candidate.bin"}
if ($Version -eq 'tuned') {$weights="$PSScriptRoot\results\transfer\tuned.bin"}
"Watching $Version. Close the DOSBox window to stop."
try {
    & "$PSScriptRoot\bot.ps1" -NewGame:(!$Resume) -WatchMode -RL -Items -Strategy -ShotWeights $shots -ModelPath $weights -Seconds $Seconds
    'Autoplay finished. The game window stays open for manual play.'
} catch {
    $failure=$_
    if (!(Test-Path -LiteralPath "$PSScriptRoot\.dosbox.json")) {throw}
    $state=Get-Content -Raw -LiteralPath "$PSScriptRoot\.dosbox.json" | ConvertFrom-Json
    if (Get-Process -Id $state.id -ErrorAction SilentlyContinue) {throw $failure}
    & "$PSScriptRoot\game.ps1" status
}
