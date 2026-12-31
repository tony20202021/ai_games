param([ValidateSet('left','right','space','frame','field','test')][string]$Command,[int]$Milliseconds=100)
$ErrorActionPreference='Stop'
if ($Command -eq 'test') {
    & "$PSScriptRoot\game.ps1" restart
    Start-Sleep -Seconds 3
}
. "$PSScriptRoot\control.ps1"
switch ($Command) {
    'frame' {Save-GameFrame}
    'field' {Save-GameFrame -Field}
    'test' {
        Send-GameKey space
        Start-Sleep -Milliseconds 2500
        $a=Get-PaddleX
        Send-GameKey left 160
        Start-Sleep -Milliseconds 60
        $b=Get-PaddleX
        Send-GameKey right 240
        Start-Sleep -Milliseconds 60
        $c=Get-PaddleX
        Save-GameFrame
        Save-GameFrame -Field
        "Paddle X: $a -> $b -> $c"
        if ($null -in @($a,$b,$c) -or $b -ge $a -or $c -le $b) {throw 'Movement test failed'}
    }
    default {Send-GameKey $Command $Milliseconds}
}
