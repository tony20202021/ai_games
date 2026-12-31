$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dir=Join-Path $root ('runs\check-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Mode Strategy -Episodes 2 -Seconds 10 -Folder $dir
if ($LASTEXITCODE) {throw 'Failed to run DOSBox Pure'}
$games=@(Import-Csv "$dir\scores.csv")
if ($games.Count -ne 2) {throw 'Missing episode after state restore'}
foreach ($game in $games) {
    $rows=Import-Csv "$dir\$($game.Episode)-tracking.csv"
    if ($rows.Count -lt 340 -or $rows.Count -ne [int]$game.Updates) {throw 'Frame count'}
    if ($rows[0].bricks -ne '66' -or $rows[0].round -ne '1') {throw 'Invalid initial board'}
    if (@($rows|Where-Object {[int]$_.paddle -gt 250}).Count -eq 0) {throw 'No paddle movement'}
    if (($rows|Measure-Object reward -Sum).Sum -ne [int]$game.Reward) {throw 'Reward mismatch'}
}
if ((Get-FileHash "$dir\shots.bin").Hash -ne (Get-FileHash "$root\strategy\shots.bin").Hash) {throw 'Modified policy during evaluation'}
'Fast emulator checks passed'
