param([string]$Game='C:\games\frogger\FROGGER.COM')
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
Add-Type -Path "$shared\Core.cs" -ReferencedAssemblies System.Drawing
Initialize-GameCore
$local="$PSScriptRoot\local"
$dir="$PSScriptRoot\runs"
New-Item -ItemType Directory -Force "$local\game",$dir|Out-Null
if(!(Test-Path "$local\game\FROGGER.COM")){
    Copy-Item -LiteralPath $Game -Destination "$local\game\FROGGER.COM"
}
function Get-FrogCenter([int]$y){
    $red=foreach($x in 300..375){
        if(($pixels[$y*640+$x] -band 0xffffff) -eq 0xaa0000){$x}
    }
    if(@($red).Count -lt 6){return -1}
    return [int](($red[0]+$red[-1])/2)
}
$pixels=New-Object 'int[]' (640*400)
[Core]::Start($local,'FROGGER.COM',800)
try{
    [Core]::Tick(400)
    [Core]::Tap(32)
    [Core]::Tick(280)
    [Core]::Snapshot()
    $rows=foreach($key in 0,39,96,97){
        [Core]::Restore()
        if($key){[Core]::Tap($key)}else{[Core]::Tick(3)}
        [Core]::Tick(23)
        [Core]::Copy($pixels)
        [Core]::Save("$dir\key-$key.png")
        [pscustomobject]@{key=$key;bank=Get-FrogCenter 362;road=Get-FrogCenter 336}
    }
    $rows|Export-Csv "$dir\controls.csv" -NoTypeInformation -Encoding ASCII
    $rows|Format-Table
    $x=$rows[0].bank
    if($x -lt 320 -or $rows[1].bank -ge $x -or $rows[1].bank -lt 0 -or $rows[2].bank -le $x -or
       $rows[3].bank -ne -1 -or $rows[0].road -ne -1 -or [math]::Abs($rows[3].road-$x) -gt 6){
        throw 'Unexpected movement. Check the captured frames in runs.'
    }
}finally{[Core]::Close()}
