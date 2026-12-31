param([Parameter(Mandatory,Position=0)][ValidateSet('start','stop','restart','status')][string]$Action)
$ErrorActionPreference = 'Stop'
$exe = Join-Path ${env:ProgramFiles(x86)} 'D-Fend Reloaded\DOSBox\DOSBox.exe'
$game = Join-Path $HOME 'D-Fend Reloaded\VirtualHD\ARCANOID'
$state = Join-Path $PSScriptRoot '.dosbox.json'
$proc = $null
if (Test-Path -LiteralPath $state) {
    $record = Get-Content -Raw -LiteralPath $state | ConvertFrom-Json
    $candidate = Get-Process -Id $record.id -ErrorAction SilentlyContinue
    if ($candidate -and $candidate.Path -eq $exe -and $candidate.StartTime.Ticks -eq $record.ticks) {
        $proc = $candidate
    } else {
        Remove-Item -LiteralPath $state
    }
}
if ($Action -in 'stop','restart' -and $proc) {
    if (!$proc.CloseMainWindow() -or !$proc.WaitForExit(5000)) {
        throw "DOSBox PID $($proc.Id) did not close."
    }
    "Stopped PID $($proc.Id)"
    Remove-Item -LiteralPath $state
    $proc = $null
}
if ($Action -in 'start','restart' -and !$proc) {
    if (!(Test-Path -LiteralPath "$game\ARKANOID.EXE")) { throw "Game missing in $game" }
    $proc = Start-Process -FilePath $exe -WorkingDirectory $game -ArgumentList "-noconsole -conf `"$PSScriptRoot\arkanoid.conf`"" -PassThru
    @{id=$proc.Id; ticks=$proc.StartTime.Ticks} | ConvertTo-Json | Set-Content -LiteralPath $state
    for ($i=0; $i -lt 100; $i++) {
        Start-Sleep -Milliseconds 100
        $proc.Refresh()
        if ($proc.HasExited) { throw 'DOSBox exited during startup' }
        if ($proc.MainWindowTitle -match 'Program:\s*ARKANOID') { break }
    }
    if ($proc.MainWindowTitle -notmatch 'Program:\s*ARKANOID') { throw "Startup timeout: $($proc.MainWindowTitle)" }
}
if ($proc) { "PID $($proc.Id) $($proc.MainWindowTitle)" } else { 'Stopped' }
