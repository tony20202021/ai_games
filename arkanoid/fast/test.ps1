param([switch]$Third)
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
if ($Third) {
    $out=Join-Path $dir 'third'
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Mode Strategy -CompareThird -ShotWeights "$root\results\curriculum\candidate.bin" -Episodes 8 -Train 2 -Seed 17 -Seconds 10 -Folder $out
    if ($LASTEXITCODE) {throw 'Failed third round run'}
    if (@(Import-Csv "$out\scores.csv").Count -ne 2) {throw 'Missing training games'}
    if ((Get-FileHash "$out\shots.bin").Hash -eq (Get-FileHash "$root\results\curriculum\candidate.bin").Hash) {throw 'No training update'}
    & "$PSScriptRoot\compare.ps1" -Folder $out
    foreach ($group in 'reference','candidate') {
        $games=@(Import-Csv "$out\$group\scores.csv")
        if ($games.Count -ne 8) {throw 'Incorrect evaluation count'}
        foreach ($g in $games) {
            $rows=Import-Csv "$out\$group\$($g.Episode)-tracking.csv"
            if ($rows[0].round -ne '3' -or $rows[0].bricks -ne '42' -or [int]$g.Seed -ge 25) {throw 'Invalid evaluation start'}
            if (($rows|Measure-Object reward -Sum).Sum -ne [int]$g.Reward) {throw 'Third round reward mismatch'}
        }
    }
    'Third round checks passed'
}
