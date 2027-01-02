$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. ./setup.ps1
. ./unlimited.ps1
$normal=[IO.File]::ReadAllBytes("$local/game/GOOSE.EXE")
foreach($mode in 'fuel','shield','both'){
    $f=$mode -ne 'shield'
    $s=$mode -ne 'fuel'
    $root=Initialize-GooseTraining $local -NormalLives -FreezeFuel:$f -FreezeShield:$s
    $expected=$normal.Clone()
    if($f){$expected[0x272f]=0xc3}
    if($s){$expected[0x27bf]=0xc3}
    if([Convert]::ToBase64String($expected) -cne [Convert]::ToBase64String([IO.File]::ReadAllBytes("$root/game/GOOSE.EXE"))){throw "Unexpected resource changes $mode"}
}
$rows=Import-Csv results/labels/validation.csv
$valid=@($rows|Where-Object {[int]$_.offset -gt 0})
if($valid.Count -ne 261 -or $rows.Count -ne 268){throw 'Pair count'}
if(@($valid|Where-Object {$_.rawMask -eq $_.mask}).Count -ne 257){throw 'Mask comparison'}
if(@($valid|Where-Object {$_.rawLevel -eq $_.stage}).Count -ne 258){throw 'Level comparison'}
$x=@($valid|Where-Object {$_.tube -eq 0 -and [int]$_.x -ge 84}|ForEach-Object {[Math]::Abs([int]$_.x-[int]$_.xEstimate)}|Sort-Object)
if($x.Count -ne 168 -or $x[84] -ne 2 -or @($x|Where-Object {$_ -le 12}).Count -ne 151){throw 'Ship position'}
'Label and resource checks passed'
$event=Import-Csv results/labels/shield-event.csv
if(!($event|Where-Object {$_.frame -eq '10152' -and $_.shield -eq '56' -and $_.shieldHud -eq '131'}) -or !($event|Where-Object {$_.frame -eq '10188' -and $_.shield -eq '0' -and $_.shieldHud -eq '131'})){throw 'Missing gauge discrepancy'}
'Shield reset check passed'
