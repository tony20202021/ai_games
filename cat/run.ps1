param([switch]$Watch,[switch]$Train,[ValidateRange(1,100)][int]$Trials=5,[ValidateRange(1,1000000)][int]$Frames=2400,[string]$Folder,[string]$Model)
$ErrorActionPreference='Stop'
if($Watch -and $Train){throw 'Use either -Watch or -Train'}
$shared=Join-Path $PSScriptRoot '..\shared'
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
$game="$local\game"
New-Item -ItemType Directory -Force $game|Out-Null
if(!(Test-Path "$game\CAT.EXE")){
    $source=@('C:\games\cat\CAT.EXE',"$HOME\D-Fend Reloaded\VirtualHD\Alley Cat\CAT.EXE")|Where-Object {Test-Path $_}|Select-Object -First 1
    if(!$source){throw 'Put Alley Cat CAT.EXE in cat\local\game'}
    Copy-Item -LiteralPath $source -Destination $game
}
if(!$Folder){$Folder="$PSScriptRoot\runs\$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=New-Item -ItemType Directory $Folder
if(!$Model){$Model="$PSScriptRoot\results\opening.txt"}
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Cat.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
[Cat]::Run($local,$dir.FullName,[bool]$Watch,[bool]$Train,$Trials,$Frames,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Model))
